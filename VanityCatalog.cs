using System;
using System.Collections.Generic;
using LootEdit;
using LootEdit.loot;
using ProjectTower;

namespace SaS1VanitySlots
{
    internal static class VanityCatalog
    {
        private const int ArmorCategory = 2;

        private static readonly string[][] Values = new string[4][];
        private static readonly Dictionary<string, int>[] IndexByName = new Dictionary<string, int>[4];
        private static readonly List<int>[] Candidates = new List<int>[4];

        internal static bool Loaded { get; private set; }

        internal static void EnsureLoaded()
        {
            if (Loaded)
                return;

            if (LootCatalog.category == null || LootCatalog.category.Length <= ArmorCategory ||
                LootCatalog.category[ArmorCategory] == null ||
                LootCatalog.category[ArmorCategory].loot == null)
                return;

            LootDef[] loot = LootCatalog.category[ArmorCategory].loot;
            for (int slot = 0; slot < 4; slot++)
            {
                var values = new List<string> { "None", "Naked" };
                var map = new Dictionary<string, int>();

                for (int i = 0; i < loot.Length; i++)
                {
                    LootDef def = loot[i];
                    if (def == null || def.type != slot)
                        continue;

                    string value = (def.name ?? "item") + " [" + i + "]";
                    values.Add(value);
                    map[value] = i;
                }

                Values[slot] = values.ToArray();
                IndexByName[slot] = map;
            }

            Loaded = true;
            if (SaS1VanitySlots.Instance != null)
                SaS1VanitySlots.Instance.Log.LogInfo("Vanity armor catalog loaded.");
        }

        internal static int Resolve(int slot, string value)
        {
            if (slot < 0 || slot > 3)
                return VanitySlots.NoneValue;

            if (string.IsNullOrEmpty(value) || value == "None")
                return VanitySlots.NoneValue;

            if (value == "Naked")
                return VanitySlots.NakedValue;

            EnsureLoaded();
            if (IndexByName[slot] != null && IndexByName[slot].TryGetValue(value, out int index))
                return index;

            return VanitySlots.NoneValue;
        }

        internal static int ResolveLegacy(int slot, string value)
        {
            return Resolve(slot, value);
        }

        internal static List<int> BuildCandidates(int slot)
        {
            if (slot < 0 || slot > 3)
                return new List<int>();

            EnsureLoaded();
            if (!Loaded)
                return new List<int>();

            if (Candidates[slot] != null)
                return Candidates[slot];

            var list = new List<int>();
            LootDef[] loot = LootCatalog.category[ArmorCategory].loot;
            for (int i = 0; i < loot.Length; i++)
            {
                LootDef def = loot[i];
                if (def != null && def.type == slot)
                    list.Add(i);
            }

            list.Sort((a, b) => string.Compare(DisplayName(a), DisplayName(b), StringComparison.OrdinalIgnoreCase));
            Candidates[slot] = list;
            return list;
        }

        internal static string DisplayName(int catalogIdx)
        {
            if (LootCatalog.category == null || LootCatalog.category.Length <= ArmorCategory ||
                LootCatalog.category[ArmorCategory] == null ||
                LootCatalog.category[ArmorCategory].loot == null)
                return "item " + catalogIdx;

            LootDef[] loot = LootCatalog.category[ArmorCategory].loot;
            if (catalogIdx < 0 || catalogIdx >= loot.Length)
                return "item " + catalogIdx;

            LootDef def = loot[catalogIdx];
            if (def == null)
                return "item " + catalogIdx;

            if (def.title != null && def.title.Length > Game1.language &&
                !string.IsNullOrEmpty(def.title[Game1.language]))
                return def.title[Game1.language];

            return string.IsNullOrEmpty(def.name) ? "item " + catalogIdx : def.name;
        }

        internal static string FormatValue(int slot, int value, bool inherited)
        {
            if (value == VanitySlots.NoneValue)
                return "Default";

            string text = value == VanitySlots.NakedValue ? "Naked" : DisplayName(value);
            return inherited ? text + " (global)" : text;
        }
    }
}
