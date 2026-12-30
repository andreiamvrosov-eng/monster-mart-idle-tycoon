using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum BonusKind { Money, Experience }

    /// <summary>
    /// Действующие множители денег и опыта. Каждый бонус хранится под своим именем,
    /// поэтому применить один и тот же бонус дважды невозможно: повторная установка заменяет значение.
    /// </summary>
    public sealed class MultiplierManager
    {
        public struct Entry
        {
            public string Id;
            public BonusKind Kind;
            public double Value;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public List<Entry> Entries { get { return _entries; } }

        public void Set(BonusKind kind, string id, double value)
        {
            Remove(kind, id);
            if (value > 0d && value != 1d && !double.IsNaN(value) && !double.IsInfinity(value))
                _entries.Add(new Entry { Id = id, Kind = kind, Value = value });
        }

        public void Remove(BonusKind kind, string id)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].Kind == kind && _entries[i].Id == id) _entries.RemoveAt(i);
        }

        public double Total(BonusKind kind)
        {
            double total = 1d;
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Kind == kind) total *= _entries[i].Value;
            return total;
        }
    }
}
