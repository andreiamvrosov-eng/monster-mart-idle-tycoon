using System;
using System.Collections.Generic;
using System.Globalization;

namespace MonsterMart.Core
{
    /// <summary>Доступ к файлам сохранения. В игре — папка приложения, в тестах — память.</summary>
    public interface ISaveStorage
    {
        bool Exists(string name);
        string Read(string name);
        void Write(string name, string text);
        /// <summary>Переименовать с заменой существующего файла.</summary>
        void Replace(string from, string to);
        void Delete(string name);
    }

    public enum LoadOutcome
    {
        /// <summary>Сохранения ещё нет — новая игра.</summary>
        NewGame,
        Loaded,
        /// <summary>Основной файл повреждён, прогресс восстановлен из резервной копии.</summary>
        RestoredFromBackup,
        /// <summary>Повреждены и файл, и копия. Файлы сохранены под другим именем для разбора.</summary>
        Corrupted
    }

    /// <summary>
    /// Сохранения: версия формата, контрольная сумма, запись через временный файл и резервная копия.
    /// Сохранение версии разработчика (env = developer) публичная сборка не загрузит.
    /// </summary>
    public sealed class SaveManager
    {
        public const int CurrentVersion = 1;
        public const string MainFile = "save.json";
        public const string BackupFile = "save.backup.json";
        private const string TempFile = "save.tmp.json";
        private const string Format = "monster_mart_save";

        private readonly ISaveStorage _storage;
        private readonly string _environment;
        private readonly Func<DateTime> _utcNow;

        /// <summary>Преобразования старых версий: ключ — версия, из которой переходим.</summary>
        private readonly Dictionary<int, Func<JsonNode, JsonNode>> _migrations = new Dictionary<int, Func<JsonNode, JsonNode>>();

        public SaveManager(ISaveStorage storage, string environment, Func<DateTime> utcNow)
        {
            _storage = storage;
            _environment = environment;
            _utcNow = utcNow;
        }

        /// <summary>Время последнего сохранения (UTC) из загруженного файла.</summary>
        public DateTime LastSavedUtc { get; private set; }
        public string LastError { get; private set; }

        public bool TrySave(GameSimulation game)
        {
            try
            {
                string text = Encode(game.Save());
                _storage.Write(TempFile, text);

                // Проверяем записанное, прежде чем заменить рабочий файл: полный диск не должен испортить прогресс.
                JsonNode check;
                string error;
                if (!TryDecode(_storage.Read(TempFile), out check, out error))
                {
                    LastError = "Проверка записи не прошла: " + error;
                    return false;
                }

                // Резервная копия делается только из исправного файла.
                if (_storage.Exists(MainFile) && TryDecode(_storage.Read(MainFile), out check, out error))
                    _storage.Replace(MainFile, BackupFile);
                _storage.Replace(TempFile, MainFile);
                LastError = null;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return false;
            }
        }

        public LoadOutcome Load(GameSimulation game)
        {
            bool hasMain = _storage.Exists(MainFile), hasBackup = _storage.Exists(BackupFile);
            if (!hasMain && !hasBackup) return LoadOutcome.NewGame;

            if (TryLoadFile(MainFile, game)) return LoadOutcome.Loaded;
            if (TryLoadFile(BackupFile, game)) return LoadOutcome.RestoredFromBackup;

            string stamp = _utcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            Quarantine(MainFile, "save.corrupt." + stamp + ".json");
            Quarantine(BackupFile, "save.backup.corrupt." + stamp + ".json");
            return LoadOutcome.Corrupted;
        }

        private bool TryLoadFile(string file, GameSimulation game)
        {
            if (!_storage.Exists(file)) return false;
            try
            {
                JsonNode data;
                string error;
                if (!TryDecode(_storage.Read(file), out data, out error))
                {
                    LastError = file + ": " + error;
                    return false;
                }

                game.Load(data);
                return true;
            }
            catch (Exception e)
            {
                LastError = file + ": " + e.Message;
                return false;
            }
        }

        private void Quarantine(string file, string newName)
        {
            try
            {
                if (_storage.Exists(file)) _storage.Replace(file, newName);
            }
            catch (Exception e)
            {
                LastError = e.Message;
            }
        }

        public void DeleteAll()
        {
            _storage.Delete(MainFile);
            _storage.Delete(BackupFile);
            _storage.Delete(TempFile);
        }

        /// <summary>Файл испорчен. Сохранение другой сборки или более новой версии игры испорченным не считается.</summary>
        public static bool IsBroken(string text)
        {
            JsonNode root;
            if (!JsonNode.TryParse(text, out root) || root["format"].AsString() != Format) return true;
            return root["data"].Kind != JsonKind.Object || Checksum(root["data"].ToString()) != root["checksum"].AsString();
        }

        public string Encode(JsonNode data)
        {
            return JsonNode.Object()
                .Set("format", Format)
                .Set("version", CurrentVersion)
                .Set("env", _environment)
                .Set("savedUtc", _utcNow().ToString("o", CultureInfo.InvariantCulture))
                .Set("checksum", Checksum(data.ToString()))
                .Set("data", data)
                .ToString();
        }

        public bool TryDecode(string text, out JsonNode data, out string error)
        {
            data = null;
            JsonNode root;
            if (!JsonNode.TryParse(text, out root) || root["format"].AsString() != Format)
            {
                error = "файл повреждён или это не сохранение игры";
                return false;
            }

            if (root["env"].AsString() != _environment)
            {
                error = "сохранение создано в другой версии приложения (" + root["env"].AsString("?") + ")";
                return false;
            }

            JsonNode body = root["data"];
            if (body.Kind != JsonKind.Object || Checksum(body.ToString()) != root["checksum"].AsString())
            {
                error = "контрольная сумма не совпадает";
                return false;
            }

            int version = root["version"].AsInt();
            if (version > CurrentVersion)
            {
                error = "сохранение создано более новой версией игры";
                return false;
            }

            while (version < CurrentVersion)
            {
                Func<JsonNode, JsonNode> migrate;
                if (!_migrations.TryGetValue(version, out migrate))
                {
                    error = "нет преобразования из версии " + version;
                    return false;
                }

                body = migrate(body);
                version++;
            }

            DateTime saved;
            LastSavedUtc = DateTime.TryParse(root["savedUtc"].AsString(), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out saved)
                ? saved
                : default(DateTime);
            data = body;
            error = null;
            return true;
        }

        /// <summary>FNV-1a, 128 бит из двух независимых проходов. Защищает от повреждения файла, а не от взлома.</summary>
        private static string Checksum(string text)
        {
            unchecked
            {
                ulong a = 14695981039346656037UL, b = 0x6E6F76612D67616DUL;
                foreach (char c in text)
                {
                    a = (a ^ c) * 1099511628211UL;
                    b = (b ^ (ulong)(c + 31)) * 0x100000001B3UL;
                    b ^= b >> 29;
                }

                return a.ToString("x16", CultureInfo.InvariantCulture) + b.ToString("x16", CultureInfo.InvariantCulture);
            }
        }
    }
}
