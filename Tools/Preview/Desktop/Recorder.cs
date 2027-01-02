// Запись ролика: кадры игры уходят в ffmpeg, а звуки и касания — в список с точным временем. Монтирует их Tools/Store/trailer.py.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace MonsterMart.Preview
{
    /// <summary>Длина звуков и список звучащих голосов: по ним видно, какие звуки уже кончились.</summary>
    internal sealed class Voices
    {
        private sealed class Voice { public string Path; public float Volume, Pitch; public bool Loop; public double Ends; }
        private readonly Dictionary<int, Voice> m_On = new Dictionary<int, Voice>();
        private readonly Dictionary<string, float> m_Length = new Dictionary<string, float>();
        private readonly IReadOnlyDictionary<string, byte[]> m_Files;
        private int m_Last;
        /// <summary>Время игры в секундах: его двигает стенд.</summary>
        public double Time;
        public Action<string> Heard;

        public Voices(IReadOnlyDictionary<string, byte[]> files) { m_Files = files; }

        public int Play(string path, float volume, float pitch, bool loop)
        {
            m_On[++m_Last] = new Voice { Path = path, Volume = volume, Pitch = pitch, Loop = loop, Ends = loop ? double.MaxValue : Time + Length(path) / Math.Max(0.05f, pitch) };
            Heard?.Invoke(Line(m_Last)); return m_Last;
        }
        public void Stop(int v) { if (m_On.Remove(v)) Heard?.Invoke($"stop {v}"); }
        public void Volume(int v, float x) { if (m_On.TryGetValue(v, out Voice o) && Math.Abs(o.Volume - x) > 0.0005f) { o.Volume = x; Heard?.Invoke($"volume {v} {N(x)}"); } }
        public void Pitch(int v, float x) { if (m_On.TryGetValue(v, out Voice o) && Math.Abs(o.Pitch - x) > 0.0005f) { o.Pitch = x; Heard?.Invoke($"pitch {v} {N(x)}"); } }
        public bool On(int v) { if (!m_On.TryGetValue(v, out Voice o)) return false; if (o.Ends > Time) return true; m_On.Remove(v); return false; }
        /// <summary>Непрерывные звуки, начавшиеся до записи.</summary>
        public IEnumerable<string> Loops() { foreach (var p in m_On) if (p.Value.Loop) yield return Line(p.Key); }

        private string Line(int id) { Voice o = m_On[id]; return $"play {id} {(o.Loop ? 1 : 0)} {N(o.Volume)} {N(o.Pitch)} {o.Path}"; }
        public static string N(double x) => x.ToString("0.####", CultureInfo.InvariantCulture);

        /// <summary>Длина записи WAV из её заголовка. Мелодии (OGG) играют по кругу, их длина не нужна.</summary>
        public float Length(string path)
        {
            if (m_Length.TryGetValue(path, out float known)) return known;
            float length = 1f;
            if (m_Files.TryGetValue(path + ".wav", out byte[] w) || m_Files.TryGetValue(path, out w))
                for (int at = 12, rate = 88200; at + 8 <= w.Length;)
                {
                    int size = BitConverter.ToInt32(w, at + 4);
                    if (w[at] == 'f' && w[at + 1] == 'm') rate = BitConverter.ToInt32(w, at + 16);
                    if (w[at] == 'd' && w[at + 1] == 'a') { length = Math.Min(size, w.Length - at - 8) / (float)rate; break; }
                    at += 8 + size + (size & 1);
                }
            return m_Length[path] = length;
        }
    }

    internal sealed class Recorder : IDisposable
    {
        private readonly Process m_Film;
        private readonly StreamWriter m_List;
        private readonly double m_From;
        private readonly Voices m_Voices;
        private readonly Stopwatch m_Watch = Stopwatch.StartNew();
        private Task m_Write = Task.CompletedTask;
        private readonly string m_Name;
        public int Frames { get; private set; }

        public Recorder(string path, int w, int h, float dt, Voices voices)
        {
            m_Voices = voices; m_From = voices.Time; m_Name = Path.GetFileName(path);
            string rate = Voices.N(1f / dt);
            var info = new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r {rate} -i - -vf vflip -an -c:v libx264 -preset veryfast -crf 8 -pix_fmt yuv444p -threads 2 \"{path}.mkv\"") { RedirectStandardInput = true, UseShellExecute = false };
            m_Film = Process.Start(info);
            m_List = new StreamWriter(path + ".txt");
            m_List.WriteLine($"size {w} {h} {rate}");
            foreach (string line in voices.Loops()) Note(line);
            voices.Heard = Note;
        }

        public void Note(string line) => m_List.WriteLine(Voices.N(m_Voices.Time - m_From) + " " + line);

        /// <summary>Готовый кадр, строки снизу вверх. Пока ffmpeg его забирает, стенд рисует следующий.</summary>
        public void Frame(byte[] rgba) { m_Write.Wait(); m_Write = m_Film.StandardInput.BaseStream.WriteAsync(rgba, 0, rgba.Length); Frames++; }

        public void Dispose()
        {
            m_Voices.Heard = null; m_Write.Wait(); m_Film.StandardInput.Close(); m_Film.WaitForExit(); m_List.WriteLine($"end {Frames}"); m_List.Dispose();
            Console.WriteLine($"запись {m_Name}: кадров {Frames}, по {m_Watch.Elapsed.TotalMilliseconds / Math.Max(1, Frames):0} мс" + (m_Film.ExitCode == 0 ? "" : ", ОШИБКА СЦЕНАРИЯ: ffmpeg " + m_Film.ExitCode));
        }
    }
}
