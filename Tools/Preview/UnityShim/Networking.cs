// Короткий сетевой запрос. Отправляет его страница или приложение Android, здесь только состояние запроса.
using System;
using System.Collections.Generic;

namespace UnityEngine.Networking
{
    public class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }

        private static readonly Dictionary<int, UnityWebRequest> s_Waiting = new Dictionary<int, UnityWebRequest>();
        private static int s_Next = 1;
        private readonly int m_Id = s_Next++;
        private string m_Date;

        public string url { get; private set; }
        public int timeout { get; set; }
        public Result result { get; private set; }
        public long responseCode { get; private set; }
        public string error => result == Result.ConnectionError ? "Cannot connect" : result == Result.ProtocolError ? "HTTP " + responseCode : null;
        public bool isDone => result != Result.InProgress;

        public static UnityWebRequest Head(string uri) => new UnityWebRequest { url = uri };
        public UnityWebRequestAsyncOperation SendWebRequest() { s_Waiting[m_Id] = this; PreviewEngine.Host.Request(m_Id, url); return new UnityWebRequestAsyncOperation(this); }
        public string GetResponseHeader(string name) => string.Equals(name, "Date", StringComparison.OrdinalIgnoreCase) ? m_Date : null;
        public void Abort() { if (!isDone) Finish(0, null); }
        public void Dispose() => s_Waiting.Remove(m_Id);

        private void Finish(long code, string date) { s_Waiting.Remove(m_Id); responseCode = code; m_Date = date; result = code <= 0 ? Result.ConnectionError : code >= 400 ? Result.ProtocolError : Result.Success; }
        internal static void Answer(int id, long code, double unixSeconds)
        {
            if (!s_Waiting.TryGetValue(id, out UnityWebRequest r)) return;
            r.Finish(code, unixSeconds > 0d ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(Math.Floor(unixSeconds)).ToString("r", System.Globalization.CultureInfo.InvariantCulture) : null);
        }
    }

    public class UnityWebRequestAsyncOperation
    {
        public UnityWebRequest webRequest { get; }
        internal UnityWebRequestAsyncOperation(UnityWebRequest r) { webRequest = r; }
        public bool isDone => webRequest.isDone;
    }
}
