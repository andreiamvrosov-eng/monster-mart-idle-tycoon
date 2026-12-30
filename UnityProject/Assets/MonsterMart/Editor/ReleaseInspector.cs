using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Осматривает готовый APK или AAB: в версии для игроков не должно быть ничего из инструментов разработчика.
    /// Весь такой код живёт в пространстве имён MonsterMart.Developer, поэтому его легко найти в собранном файле.
    /// </summary>
    public static class ReleaseInspector
    {
        /// <summary>Следы, которых не может быть в версии для игроков.</summary>
        public static readonly string[] Forbidden = { "MonsterMart.Developer", "NovaAdmin", "NOVA ADMIN", "MM_DEVELOPER", "com.novagames.monstermart.dev" };

        /// <summary>Список находок: «что — в каком файле». Пустой список — всё чисто.</summary>
        public static List<string> Inspect(string file)
        {
            var found = new List<string>();
            var needles = new List<KeyValuePair<string, byte[]>>();
            foreach (string mark in Forbidden)
            {
                needles.Add(new KeyValuePair<string, byte[]>(mark, Encoding.UTF8.GetBytes(mark)));
                needles.Add(new KeyValuePair<string, byte[]>(mark, Encoding.Unicode.GetBytes(mark)));
            }
            using (ZipArchive zip = ZipFile.OpenRead(file))
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (entry.Length == 0) continue;
                    byte[] data = Read(entry);
                    string last = null;
                    foreach (KeyValuePair<string, byte[]> n in needles)
                        if (n.Key != last && Contains(data, n.Value))
                        {
                            found.Add(n.Key + " — " + entry.FullName);
                            last = n.Key;
                        }
                }
            return found;
        }

        /// <summary>Разрешения Android, которые просит готовое приложение.</summary>
        public static List<string> Permissions(string file)
        {
            var found = new SortedSet<string>(StringComparer.Ordinal);
            using (ZipArchive zip = ZipFile.OpenRead(file))
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (!entry.FullName.EndsWith("AndroidManifest.xml", StringComparison.Ordinal)) continue;
                    byte[] data = Read(entry);
                    // В APK строки записаны по два байта на букву, в AAB — по одному.
                    foreach (int step in new[] { 1, 2 })
                        for (int start = 0; start < step; start++)
                            Collect(data, start, step, found);
                }
            return new List<string>(found);
        }

        private static void Collect(byte[] data, int start, int step, ICollection<string> found)
        {
            const string head = "android.permission.";
            var text = new StringBuilder((data.Length - start) / step + 1);
            for (int i = start; i < data.Length; i += step)
                text.Append(data[i] >= 32 && data[i] < 127 && (step == 1 || i + 1 >= data.Length || data[i + 1] == 0) ? (char)data[i] : ' ');
            string line = text.ToString();
            for (int at = line.IndexOf(head, StringComparison.Ordinal); at >= 0; at = line.IndexOf(head, at + 1, StringComparison.Ordinal))
            {
                int end = at + head.Length;
                while (end < line.Length && (line[end] >= 'A' && line[end] <= 'Z' || line[end] >= '0' && line[end] <= '9' || line[end] == '_')) end++;
                if (end > at + head.Length) found.Add(line.Substring(at, end - at));
            }
        }

        private static byte[] Read(ZipArchiveEntry entry)
        {
            using (Stream s = entry.Open())
            using (var m = new MemoryStream((int)Math.Min(entry.Length, int.MaxValue)))
            {
                s.CopyTo(m);
                return m.ToArray();
            }
        }

        private static bool Contains(byte[] data, byte[] needle)
        {
            int end = data.Length - needle.Length;
            for (int i = 0; i <= end; i++)
            {
                i = Array.IndexOf(data, needle[0], i, end - i + 1);
                if (i < 0) return false;
                int k = 1;
                while (k < needle.Length && data[i + k] == needle[k]) k++;
                if (k == needle.Length) return true;
            }
            return false;
        }
    }
}
