using System;

namespace MonsterMart.Core
{
    /// <summary>Облачное хранилище: Google Play Игры или проверочное.</summary>
    public interface ICloudBackend
    {
        /// <summary>Облако подключено владельцем игры, и игрок вошёл в свой аккаунт.</summary>
        bool Ready { get; }
        /// <summary>Прочитать копию. Ответ: удалось ли и сам текст; пустой текст — копии ещё нет.</summary>
        void Read(Action<bool, string> done);
        /// <summary>Записать копию. Если её успело изменить другое устройство, ответ должен быть false.</summary>
        void Write(string text, Action<bool> done);
    }

    /// <summary>Облако ещё не подключено: прогресс хранится только на устройстве.</summary>
    public sealed class NoCloud : ICloudBackend
    {
        public bool Ready { get { return false; } }
        public void Read(Action<bool, string> done) { done(false, null); }
        public void Write(string text, Action<bool> done) { done(false); }
    }

    public enum CloudState { Idle, Working, Synced, Conflict, Failed }

    /// <summary>Главное о сохранении, чтобы игрок мог выбрать между двумя.</summary>
    public struct SaveSummary
    {
        public int Shop, Profile;
        public long Prestige, Crystals;
        public BigNumber Coins;
        public double PlaySeconds;

        public static SaveSummary Of(JsonNode data)
        {
            return new SaveSummary
            {
                Shop = Math.Max(1, data["building"]["shopLevel"].AsInt()),
                Profile = Math.Max(1, data["experience"]["level"].AsInt()),
                Prestige = data["prestige"]["count"].AsLong(),
                Crystals = data["wallet"]["crystalsFree"].AsLong() + data["wallet"]["crystalsPaid"].AsLong(),
                Coins = data["wallet"]["coins"].AsBig(),
                PlaySeconds = data["stats"]["playSeconds"].AsDouble()
            };
        }
    }

    /// <summary>
    /// Копия прогресса в облаке. Новый прогресс никогда не заменяется старым: если играли только на одном устройстве,
    /// побеждает оно, если на обоих — выбирает игрок. Отвергнутая копия остаётся рядом отдельным файлом.
    /// Награды не выдаются дважды: вместе с прогрессом переносится и журнал выданных наград.
    /// </summary>
    public sealed class CloudSyncManager
    {
        public const double Interval = 300d;
        public const string KeptLocal = "save.before_cloud.json";
        public const string KeptCloud = "save.cloud_copy.json";
        private const string StateFile = "cloud.json";
        private const string TempFile = "save.from_cloud.json";

        private readonly ISaveStorage _storage;
        private readonly SaveManager _saves;
        private readonly Func<GameSimulation> _game;
        private string _mark = "", _remote;
        private double _play, _wait;

        public event Action Changed;
        /// <summary>Прогресс из облака записан в файл: игру нужно загрузить заново, не сохраняя текущую.</summary>
        public event Action Replaced;

        public CloudSyncManager(ISaveStorage storage, SaveManager saves, Func<GameSimulation> game)
        {
            _storage = storage;
            _saves = saves;
            _game = game;
            Backend = new NoCloud();
            Enabled = true;
            JsonNode n;
            if (!storage.Exists(StateFile) || !JsonNode.TryParse(storage.Read(StateFile), out n)) return;
            _mark = n["mark"].AsString("");
            _play = n["play"].AsDouble();
            Enabled = n["enabled"].AsBool(true);
        }

        public ICloudBackend Backend { get; set; }
        public CloudState State { get; private set; }
        public string LastError { get; private set; }
        public bool Enabled { get; private set; }
        /// <summary>Две копии, между которыми выбирает игрок.</summary>
        public SaveSummary Local { get; private set; }
        public SaveSummary Remote { get; private set; }

        public void SetEnabled(bool on)
        {
            if (Enabled == on) return;
            Enabled = on;
            Remember();
            _wait = 0d;
            Set(CloudState.Idle, null);
        }

        /// <summary>Раз в пять минут, когда есть интернет.</summary>
        public void Tick(double seconds, bool online)
        {
            _wait -= seconds;
            if (_wait > 0d || !online || !Enabled || !Backend.Ready || State == CloudState.Conflict) return;
            Sync();
        }

        public void Sync()
        {
            if (!Enabled || !Backend.Ready || State == CloudState.Working) return;
            _wait = Interval;
            _remote = null;
            Set(CloudState.Working, null);
            Backend.Read(OnRead);
        }

        private void OnRead(bool ok, string text)
        {
            if (!ok) { Set(CloudState.Failed, "облако не ответило"); return; }
            if (string.IsNullOrEmpty(text)) { Upload(); return; }
            JsonNode cloud;
            string error;
            if (!_saves.TryDecode(text, out cloud, out error))
            {
                // Копию другой сборки или более новой версии игры не трогаем.
                if (!SaveManager.IsBroken(text)) { Set(CloudState.Failed, error); return; }
                _storage.Write(KeptCloud, text);
                Upload();
                return;
            }
            GameSimulation game = _game();
            bool played = Math.Abs(game.Stats.PlaySeconds - _play) > 1d;
            if (Mark(text) == _mark)
            {
                if (played) Upload(); else Set(CloudState.Synced, null);
                return;
            }
            // Копию в облаке изменило другое устройство. Если здесь с тех пор не играли или игра только что установлена — берём её.
            if (_mark.Length > 0 ? !played : IsFresh(game)) { Accept(text, cloud); return; }
            _remote = text;
            Remote = SaveSummary.Of(cloud);
            Local = SaveSummary.Of(game.Save());
            Set(CloudState.Conflict, null);
        }

        /// <summary>Игрок выбрал одну из двух копий. Вторая остаётся отдельным файлом.</summary>
        public void Resolve(bool keepLocal)
        {
            if (State != CloudState.Conflict || _remote == null) return;
            string text = _remote;
            _remote = null;
            JsonNode cloud;
            string error;
            if (!keepLocal && _saves.TryDecode(text, out cloud, out error)) { Accept(text, cloud); return; }
            _storage.Write(KeptCloud, text);
            Set(CloudState.Working, null);
            Upload();
        }

        private void Upload()
        {
            GameSimulation game = _game();
            double play = game.Stats.PlaySeconds;
            string text = _saves.Encode(game.Save());
            Backend.Write(text, ok =>
            {
                if (!ok) { Set(CloudState.Failed, "копия не записалась"); return; }
                _mark = Mark(text);
                _play = play;
                Remember();
                Set(CloudState.Synced, null);
            });
        }

        private void Accept(string text, JsonNode cloud)
        {
            _storage.Write(KeptLocal, _saves.Encode(_game().Save()));
            _storage.Write(TempFile, text);
            _storage.Replace(TempFile, SaveManager.MainFile);
            _mark = Mark(text);
            _play = cloud["stats"]["playSeconds"].AsDouble();
            Remember();
            Set(CloudState.Synced, null);
            if (Replaced != null) Replaced();
        }

        /// <summary>Игра только что начата: терять на этом устройстве ещё нечего.</summary>
        private static bool IsFresh(GameSimulation game)
        {
            return game.Building.ShopLevel <= 1 && game.Prestige.Count == 0 && game.Purchases.OwnedCount == 0 && game.Stats.PlaySeconds < 300d;
        }

        private static string Mark(string text)
        {
            JsonNode n;
            return JsonNode.TryParse(text, out n) ? n["checksum"].AsString("") : "";
        }

        private void Remember()
        {
            _storage.Write(StateFile, JsonNode.Object().Set("mark", _mark).Set("play", _play).Set("enabled", Enabled).ToString());
        }

        private void Set(CloudState state, string error)
        {
            State = state;
            LastError = error;
            if (Changed != null) Changed();
        }
    }
}
