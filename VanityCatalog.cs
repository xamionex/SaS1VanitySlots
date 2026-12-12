using System;
using System.Collections.Generic;
using LootEdit;
using LootEdit.loot;
using ProjectTower;
using ProjectTower.character;
using ProjectTower.player;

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
            return BuildCandidates(slot, null, VanitySlots.NoneValue, true);
        }

        internal static List<int> BuildCandidates(int slot, Player player, int currentValue, bool showAll)
        {
            List<int> all = BuildAllCandidates(slot);
            if (all.Count == 0 || showAll || player == null)
                return all;

            HashSet<int> owned = BuildOwnedArmor(player);
            if (currentValue >= 0)
                owned.Add(currentValue);

            // No loaded character or no known armor yet: keep the full list usable.
            if (owned.Count == 0)
                return all;

            var filtered = new List<int>();
            foreach (int idx in all)
            {
                if (owned.Contains(idx))
                    filtered.Add(idx);
            }

            return filtered.Count > 0 ? filtered : all;
        }

        private static List<int> BuildAllCandidates(int slot)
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

        private static HashSet<int> BuildOwnedArmor(Player player)
        {
            var owned = new HashSet<int>();
            if (player == null)
                return owned;

            if (player.playerInv?.inventory != null)
            {
                foreach (InvLoot item in player.playerInv.inventory)
                {
                    if (item != null && item.category == ArmorCategory && item.catalogIdx >= 0)
                        owned.Add(item.catalogIdx);
                }
            }

            Character c = GetCharacter(player);
            if (c?.equipment != null)
            {
                AddEquipped(owned, c.equipment.helm);
                AddEquipped(owned, c.equipment.armor);
                AddEquipped(owned, c.equipment.gloves);
                AddEquipped(owned, c.equipment.boots);
            }

            return owned;
        }

        private static Character GetCharacter(Player player)
        {
            if (player == null || CharMgr.character == null ||
                player.charIdx < 0 || player.charIdx >= CharMgr.character.Length)
                return null;

            return CharMgr.character[player.charIdx];
        }

        private static void AddEquipped(HashSet<int> owned, CharEquipment.EquippedLoot equipped)
        {
            if (equipped.category == ArmorCategory && equipped.catalogIdx >= 0)
                owned.Add(equipped.catalogIdx);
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
