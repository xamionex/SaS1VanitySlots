using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;

namespace SaS1VanitySlots
{
    internal sealed class VanityPlayer
    {
        private const string GlobalSuffix = "_global";
        private const string NakedSuffix = ".naked";

        private readonly int _playerId;
        private readonly ConfigEntry<string>[] _entries = new ConfigEntry<string>[4];
        private readonly Dictionary<string, int>[] _maps = new Dictionary<string, int>[4];
        private readonly string[] _lastRaw = new string[4];

        internal VanityPlayer(ConfigFile config, int playerId, string section)
        {
            _playerId = playerId;

            _entries[VanitySlots.Helm] = config.Bind(section, "Helm", "",
                "Visible helm for this player. The Main menu edits the global set, the Pause menu edits the character set.");
            _entries[VanitySlots.Armor] = config.Bind(section, "Armor", "",
                "Visible armor for this player. The Main menu edits the global set, the Pause menu edits the character set.");
            _entries[VanitySlots.Gloves] = config.Bind(section, "Gloves", "",
                "Visible gloves for this player. The Main menu edits the global set, the Pause menu edits the character set.");
            _entries[VanitySlots.Boots] = config.Bind(section, "Boots", "",
                "Visible boots for this player. The Main menu edits the global set, the Pause menu edits the character set.");

            for (int slot = 0; slot < 4; slot++)
                _maps[slot] = new Dictionary<string, int>();
        }

        internal ConfigEntry<string> GetEntry(int slot)
        {
            return slot >= 0 && slot < 4 ? _entries[slot] : null;
        }

        internal bool CanEdit(int saveIdx, bool useGlobal)
        {
            return useGlobal || saveIdx >= 0;
        }

        internal int GetValue(int slot, int saveIdx, bool useGlobal)
        {
            return GetValue(slot, saveIdx, useGlobal, out _);
        }

        internal int GetValue(int slot, int saveIdx, bool useGlobal, out bool fromGlobal)
        {
            fromGlobal = true;
            if (slot < 0 || slot > 3)
                return VanitySlots.NoneValue;

            EnsureParsed(slot);
            string key = KeyFor(saveIdx, useGlobal);
            string globalKey = GlobalKey;

            if (_maps[slot].TryGetValue(key, out int value))
            {
                fromGlobal = key == globalKey;
                return value;
            }

            if (key != globalKey && _maps[slot].TryGetValue(globalKey, out int globalValue))
            {
                fromGlobal = true;
                return globalValue;
            }

            return VanitySlots.NoneValue;
        }

        internal void SetValue(int slot, int saveIdx, bool useGlobal, int value)
        {
            SetValue(slot, saveIdx, useGlobal, value, false);
        }

        internal void SetValue(int slot, int saveIdx, bool useGlobal, int value, bool keepExplicitNone)
        {
            if (slot < 0 || slot > 3)
                return;
            // In-game edits belong to a loaded character. Never let a missing save index write global.
            if (!useGlobal && saveIdx < 0)
                return;

            EnsureParsed(slot);
            string key = KeyFor(saveIdx, useGlobal);

            if (value != VanitySlots.NakedValue)
                _maps[slot].Remove(key + NakedSuffix);

            if (value == VanitySlots.NoneValue && (!keepExplicitNone || key == GlobalKey))
                _maps[slot].Remove(key);
            else
                _maps[slot][key] = value;

            Save(slot);
        }

        internal void Clear(int slot, int saveIdx, bool useGlobal)
        {
            SetValue(slot, saveIdx, useGlobal, VanitySlots.NoneValue, false);
        }

        internal void ToggleNaked(int slot, int saveIdx, bool useGlobal)
        {
            int current = GetValue(slot, saveIdx, useGlobal, out bool fromGlobal);
            string key = KeyFor(saveIdx, useGlobal);
            string restoreKey = (fromGlobal ? GlobalKey : key) + NakedSuffix;

            if (current == VanitySlots.NakedValue)
            {
                int restore = _maps[slot].TryGetValue(restoreKey, out int stored)
                    ? stored
                    : VanitySlots.NoneValue;

                _maps[slot].Remove(restoreKey);
                SetValue(slot, saveIdx, useGlobal, restore, true);
                return;
            }

            if (current >= 0)
                _maps[slot][key + NakedSuffix] = current;

            SetValue(slot, saveIdx, useGlobal, VanitySlots.NakedValue, true);
        }

        private string GlobalKey => "p" + _playerId + ":" + GlobalSuffix;

        private string KeyFor(int saveIdx, bool useGlobal)
        {
            if (useGlobal || saveIdx < 0)
                return GlobalKey;
            return "p" + _playerId + ":" + saveIdx;
        }

        private void EnsureParsed(int slot)
        {
            ConfigEntry<string> entry = _entries[slot];
            string raw = entry != null ? entry.Value : "";
            if (raw == _lastRaw[slot])
                return;

            var map = new Dictionary<string, int>();
            if (!string.IsNullOrEmpty(raw))
            {
                if (raw.IndexOf('=') < 0)
                {
                    VanityCatalog.EnsureLoaded();
                    int legacy = VanityCatalog.ResolveLegacy(slot, raw);
                    // Retry later when the catalog has not loaded yet, instead of caching a lost value.
                    if (legacy == VanitySlots.NoneValue && !VanityCatalog.Loaded)
                        return;
                    if (legacy != VanitySlots.NoneValue)
                        map[GlobalKey] = legacy;
                }
                else
                {
                    foreach (string pair in raw.Split(';'))
                    {
                        if (string.IsNullOrEmpty(pair))
                            continue;
                        int equals = pair.IndexOf('=');
                        if (equals < 0)
                            continue;
                        string key = pair.Substring(0, equals);
                        string valueText = pair.Substring(equals + 1);
                        if (key.IndexOf(':') < 0)
                            key = "p" + _playerId + ":" + key;
                        if (key.EndsWith(":-1"))
                            continue;
                        if (int.TryParse(valueText, out int value))
                            map[key] = value;
                    }
                }
            }

            _maps[slot] = map;
            _lastRaw[slot] = raw;
        }

        private void Save(int slot)
        {
            ConfigEntry<string> entry = _entries[slot];
            if (entry == null)
                return;

            var keys = new List<string>(_maps[slot].Keys);
            keys.Sort(StringComparer.Ordinal);

            var builder = new StringBuilder();
            foreach (string key in keys)
            {
                int value = _maps[slot][key];
                if (value == VanitySlots.NoneValue && key == GlobalKey)
                    continue;
                if (builder.Length > 0)
                    builder.Append(';');
                builder.Append(key).Append('=').Append(value);
            }

            string serialized = builder.ToString();
            entry.Value = serialized;
            _lastRaw[slot] = serialized;
            entry.ConfigFile.Save();
        }
    }
}
