using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;
using ProjectTower.gamestate;
using ProjectTower.player;

namespace SaS1VanitySlots
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("LeonUzumakiX.SaSTogether", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1VanitySlots : BasePlugin
    {
        internal static SaS1VanitySlots Instance;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> WrapDown;
        internal static ConfigEntry<bool> WrapUp;
        internal static ConfigEntry<float> MenuScale;
        internal static ConfigEntry<string> NakedToggleKeybindEntry;
        internal static Keybind NakedKeybind;

        internal VanityPlayer Player1 { get; private set; }
        internal VanityPlayer Player2 { get; private set; }

        internal VanityPlayer GetPlayer(int playerId)
        {
            return PlayerSlot(playerId) == 1 ? Player1 : Player2;
        }

        /// <summary>
        ///     Maps a raw Player.ID to the Player 1 or Player 2 tab. Player 1 is the main player and
        ///     Player 2 is the co-op player, regardless of which object index the game assigned.
        /// </summary>
        internal static int PlayerSlot(int playerId)
        {
            if (playerId == GameStateManager.mainPlayerIdx)
                return 1;
            if (playerId == GameStateManager.coopPlayerIdx)
                return 2;
            return playerId == 1 ? 2 : 1;
        }

        public override void Load()
        {
            // SaSTogether provides its own appearance editor.
            // This mod stays out of the way when SaSTogether is installed.
            if (Type.GetType("SaSTogether.SaSTogetherPlugin, LeonUzumakiX.SaSTogether") != null)
            {
                Log.LogInfo("SaSTogether is installed and provides its own appearance editor; SaS1VanitySlots is disabled.");
                return;
            }

            Instance = this;

            Enabled = Config.Bind("General", "Enabled", true,
                "Enable vanity armor appearances.");

            NakedToggleKeybindEntry = Config.Bind("Vanity - Keybinds", "NakedToggleKeybind",
                "None|N|0|-17|1",
                new ConfigDescription(
                    "Toggle naked mode for the selected vanity slot in the in-game Vanity menu."));
            NakedKeybind = new Keybind(NakedToggleKeybindEntry);

            WrapDown = Config.Bind("Vanity - General", "WrapDown", true,
                new ConfigDescription(
                    "When on, pressing down on the last row wraps around to the top of the slot list and the item picker."));

            WrapUp = Config.Bind("Vanity - General", "WrapUp", true,
                new ConfigDescription(
                    "When on, pressing up on the first row wraps around to the bottom of the slot list and the item picker."));

            MenuScale = Config.Bind("Vanity - General", "MenuScale", 1.0f,
                new ConfigDescription(
                    "Scales the in-game Vanity menu. 1.0 is the default size, usable range 0.5 to 2.0.",
                    new AcceptableValueRange<float>(0.5f, 2.0f)));

            Player1 = new VanityPlayer(Config, 0, "Player 1");
            Player2 = new VanityPlayer(Config, 1, "Player 2");

            var modOptionsType = Type.GetType("SaS1ModOptions.SaS1ModOptions, amione.SaS1ModOptions");
            if (modOptionsType != null)
            {
                TryRegisterModOptions();
                Log.LogInfo("Registered configs with SaS1ModOptions.");
            }
            else
            {
                Log.LogInfo("SaS1ModOptions not present, config file only.");
            }

            HarmonyInstance.PatchAll();
            Log.LogInfo(PluginInfo.PluginName + " v" + PluginInfo.PluginVersion + " loaded.");
        }

        public override bool Unload()
        {
            HarmonyInstance.UnpatchSelf();
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterModOptions()
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(Enabled, "Vanity Slots", "General", "Enabled", 1);
            SaS1ModOptions.SaS1ModOptions.RegisterKeybind(NakedToggleKeybindEntry, "Vanity Slots", "General",
                "Naked Toggle", 2);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(WrapDown, "Vanity Slots", "General",
                "Wrap Around When Going Down", 3);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(WrapUp, "Vanity Slots", "General",
                "Wrap Around When Going Up", 4);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(MenuScale, "Vanity Slots", "General",
                "Menu Scale", 5);
        }
    }

    [HarmonyPatch]
    internal static class VanityBootstrap
    {
        [HarmonyPatch(typeof(PlayerMgr), "Update")]
        [HarmonyPostfix]
        private static void Postfix()
        {
            VanityCatalog.EnsureLoaded();
        }
    }
}
