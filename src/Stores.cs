namespace NotifyVice
{
    using System;
    using System.Collections.Generic;

    // Where settings are kept, so tests can use memory instead of HKCU\Software\NotifyVice.
    public interface ISettingStore
    {
        string Get(string name);
        // A null value removes the setting, so its default applies again.
        void Set(string name, string value);
    }

    public sealed class MemorySettingStore : ISettingStore
    {
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Get(string name)
        {
            string v;
            return Values.TryGetValue(name, out v) ? v : null;
        }

        public void Set(string name, string value)
        {
            if (value == null) Values.Remove(name);
            else Values[name] = value;
        }
    }

    public sealed class PrefsSettingStore : ISettingStore
    {
        public string Get(string name) { return Prefs.Get(name, null); }
        public void Set(string name, string value) { Prefs.Set(name, value); }
    }
}
