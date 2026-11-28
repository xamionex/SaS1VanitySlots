using System;
using DialogEdit;
using HarmonyLib;
using ProjectTower.menu;
using ProjectTower.menu.levels;
using ProjectTower.player;

namespace SaS1VanitySlots
{
    [HarmonyPatch]
    internal static class VanityMenuPatch
    {
        private const int VanityLevel = 46;
        private const int RequiredLevelCount = 47;
        private const int MainLevel = 1;
        private const int PauseLevel = 17;
        private const string VanityItemText = "Vanity";

        [HarmonyPatch(typeof(MenuMgr), "Init")]
        [HarmonyPostfix]
        private static void Init_Postfix(MenuMgr __instance)
        {
            try
            {
                if (__instance.menuLevel == null)
                    return;

                if (__instance.menuLevel.Length < RequiredLevelCount)
                    Array.Resize(ref __instance.menuLevel, RequiredLevelCount);

                EnsurePlaceholder(__instance, 44);
                EnsurePlaceholder(__instance, 45);
                if (__instance.menuLevel[VanityLevel] == null)
                    __instance.menuLevel[VanityLevel] = new LevelVanity();

                EnsureItem(__instance, MainLevel, LocStrings.GetLocStr(240));
                EnsureItem(__instance, PauseLevel, LocStrings.GetLocStr(1124));
                SaS1VanitySlots.Instance?.Log.LogInfo("Vanity menu injection complete.");
            }
            catch (Exception ex)
            {
                SaS1VanitySlots.Instance?.Log.LogError("Vanity menu injection failed: " + ex);
            }
        }

        private static void EnsurePlaceholder(MenuMgr mgr, int index)
        {
            if (index >= 0 && index < mgr.menuLevel.Length && mgr.menuLevel[index] == null)
                mgr.menuLevel[index] = new MenuLevel();
        }

        private static void EnsureItem(MenuMgr mgr, int levelIndex, string beforeText)
        {
            if (levelIndex < 0 || levelIndex >= mgr.menuLevel.Length)
                return;

            MenuLevel level = mgr.menuLevel[levelIndex];
            if (level?.item == null)
                return;

            if (FindItemIndex(level, VanityItemText) >= 0)
                return;

            int insertAt = FindItemIndex(level, beforeText);
            if (insertAt < 0)
                insertAt = level.item.Length;

            var items = new MenuItem[level.item.Length + 1];
            for (int i = 0; i < insertAt; i++)
                items[i] = level.item[i];

            items[insertAt] = new MenuItem(insertAt, VanityItemText);

            for (int i = insertAt; i < level.item.Length; i++)
                items[i + 1] = level.item[i];

            level.item = items;
            for (int i = 0; i < level.item.Length; i++)
                level.item[i].idx = i;
        }

        private static int FindItemIndex(MenuLevel level, string text)
        {
            if (level?.item == null || text == null)
                return -1;

            for (int i = 0; i < level.item.Length; i++)
            {
                MenuItem item = level.item[i];
                if (item?.str == null || item.str.Length == 0 || item.str[0] == null)
                    continue;
                if (item.str[0].ToString() == text)
                    return i;
            }

            return -1;
        }

        private static bool IsSelected(MenuLevel level, string text)
        {
            int index = FindItemIndex(level, text);
            return index >= 0 && level.selected == index;
        }

        [HarmonyPatch(typeof(Main), "Select")]
        [HarmonyPrefix]
        private static bool Main_Select_Prefix(Main __instance, Player p)
        {
            if (IsSelected(__instance, VanityItemText))
            {
                Open(p, true);
                return false;
            }

            if (IsSelected(__instance, LocStrings.GetLocStr(240)))
            {
                p?.menuMgr.DoLevelTrans(2);
                return false;
            }

            return true;
        }

        [HarmonyPatch(typeof(Pause), "Select")]
        [HarmonyPrefix]
        private static bool Pause_Select_Prefix(Pause __instance, Player p)
        {
            if (IsSelected(__instance, VanityItemText))
            {
                Open(p, false);
                return false;
            }

            if (IsSelected(__instance, LocStrings.GetLocStr(1124)))
            {
                p?.menuMgr.DoLevelTrans(18);
                return false;
            }

            if (IsSelected(__instance, LocStrings.GetLocStr(240)))
            {
                p?.menuMgr.DoLevelTrans(42);
                return false;
            }

            return true;
        }

        private static void Open(Player p, bool useGlobal)
        {
            if (p?.menuMgr?.menuLevel == null || p.menuMgr.menuLevel.Length <= VanityLevel)
                return;

            if (p.menuMgr.menuLevel[VanityLevel] is not LevelVanity level)
            {
                level = new LevelVanity();
                p.menuMgr.menuLevel[VanityLevel] = level;
            }

            int parent = p.menuMgr.curLev;
            level.Prepare(p, parent, useGlobal);
            p.menuMgr.DoLevelTrans(VanityLevel);
        }
    }
}
