namespace NotifyVice
{
    using System;
    using System.Collections.Generic;

    // One place in the main window: the tab, and the sent message that was selected there (null for none).
    public sealed class NavEntry
    {
        public readonly int Tab;
        public readonly string ScriptId;

        public NavEntry(int tab, string scriptId)
        {
            Tab = tab;
            ScriptId = string.IsNullOrEmpty(scriptId) ? null : scriptId;
        }

        public string Key
        {
            get { return Tab + "|" + (ScriptId ?? ""); }
        }
    }

    // Back and Forward, as in a browser. A new place drops what was ahead. The same place twice in a row is kept once.
    public sealed class NavHistory
    {
        public const int Max = 30;
        readonly List<NavEntry> items = new List<NavEntry>();
        int pos = -1;

        public NavEntry Current
        {
            get { return pos >= 0 && pos < items.Count ? items[pos] : null; }
        }

        public int Count
        {
            get { return items.Count; }
        }

        public bool CanBack
        {
            get { return pos > 0; }
        }

        public bool CanForward
        {
            get { return pos >= 0 && pos < items.Count - 1; }
        }

        public void Push(NavEntry e)
        {
            if (e == null) return;
            NavEntry cur = Current;
            if (cur != null && cur.Key == e.Key) return;
            if (pos < items.Count - 1) items.RemoveRange(pos + 1, items.Count - pos - 1);
            items.Add(e);
            while (items.Count > Max) items.RemoveAt(0);
            pos = items.Count - 1;
        }

        public NavEntry Back()
        {
            if (!CanBack) return null;
            pos--;
            return Current;
        }

        public NavEntry Forward()
        {
            if (!CanForward) return null;
            pos++;
            return Current;
        }

        public void Clear()
        {
            items.Clear();
            pos = -1;
        }
    }
}
