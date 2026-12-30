using System.IO;
using System.Text;
using MonsterMart.Core;

namespace MonsterMart.Game
{
    /// <summary>Файлы сохранений в личной папке приложения.</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _folder;

        public FileSaveStorage(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        private string PathOf(string name) { return Path.Combine(_folder, name); }

        public bool Exists(string name) { return File.Exists(PathOf(name)); }

        public string Read(string name) { return File.ReadAllText(PathOf(name), Encoding.UTF8); }

        public void Write(string name, string text)
        {
            using (var stream = new FileStream(PathOf(name), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] data = Encoding.UTF8.GetBytes(text);
                stream.Write(data, 0, data.Length);
                // Данные должны оказаться на диске раньше, чем временный файл заменит основной.
                stream.Flush(true);
            }
        }

        public void Replace(string from, string to)
        {
            string target = PathOf(to);
            if (File.Exists(target)) File.Delete(target);
            File.Move(PathOf(from), target);
        }

        public void Delete(string name)
        {
            if (File.Exists(PathOf(name))) File.Delete(PathOf(name));
        }
    }
}
