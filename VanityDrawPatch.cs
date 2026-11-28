using System;
using HarmonyLib;
using ProjectTower.character;
using ProjectTower.character.draw;
using ProjectTower.gamestate;
using ProjectTower.player;
using xCharEdit.Character;

namespace SaS1VanitySlots
{
    [HarmonyPatch]
    internal static class VanityDrawPatch
    {
        private static readonly AccessTools.FieldRef<CharDraw, Character> DrawChar =
            AccessTools.FieldRefAccess<CharDraw, Character>("c");

        private static bool _active;
        private static Snapshot _snapshot;

        private struct Snapshot
        {
            public Character Character;
            public CharEquipment.EquippedLoot Helm;
            public CharEquipment.EquippedLoot Armor;
            public CharEquipment.EquippedLoot Gloves;
            public CharEquipment.EquippedLoot Boots;
        }

        [HarmonyPatch(typeof(CharDraw), "Draw", new Type[]
        {
            typeof(CharDef), typeof(Microsoft.Xna.Framework.Vector2), typeof(int), typeof(float),
            typeof(int), typeof(int), typeof(bool), typeof(float), typeof(bool), typeof(bool),
            typeof(bool)
        })]
        [HarmonyPrefix]
        private static void Draw_Prefix(CharDraw __instance)
        {
            try
            {
                if (_active)
                    Restore();

                if (SaS1VanitySlots.Enabled == null || !SaS1VanitySlots.Enabled.Value ||
                    GameStateManager.gameState != 1)
                    return;

                Character c = DrawChar(__instance);
                if (c == null || c.playerIdx < 0 || c.equipment == null)
                    return;

                Player player = c.GetPlayer();
                if (player == null)
                    return;

                VanityCatalog.EnsureLoaded();
                VanityPlayer vanity = SaS1VanitySlots.Instance.GetPlayer(player.ID);
                if (vanity == null)
                    return;

                int saveIdx = player.dataIdx;
                int helm = vanity.GetValue(VanitySlots.Helm, saveIdx, false);
                int armor = vanity.GetValue(VanitySlots.Armor, saveIdx, false);
                int gloves = vanity.GetValue(VanitySlots.Gloves, saveIdx, false);
                int boots = vanity.GetValue(VanitySlots.Boots, saveIdx, false);

                if (helm == VanitySlots.NoneValue && armor == VanitySlots.NoneValue &&
                    gloves == VanitySlots.NoneValue && boots == VanitySlots.NoneValue)
                    return;

                _snapshot = new Snapshot
                {
                    Character = c,
                    Helm = c.equipment.helm,
                    Armor = c.equipment.armor,
                    Gloves = c.equipment.gloves,
                    Boots = c.equipment.boots
                };
                _active = true;

                ApplySlot(ref c.equipment.helm, helm);
                ApplySlot(ref c.equipment.armor, armor);
                ApplySlot(ref c.equipment.gloves, gloves);
                ApplySlot(ref c.equipment.boots, boots);
            }
            catch
            {
                Restore();
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharDraw), "Draw", new Type[]
        {
            typeof(CharDef), typeof(Microsoft.Xna.Framework.Vector2), typeof(int), typeof(float),
            typeof(int), typeof(int), typeof(bool), typeof(float), typeof(bool), typeof(bool),
            typeof(bool)
        })]
        private static void Draw_Postfix()
        {
            if (_active)
                Restore();
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(CharDraw), "Draw", new Type[]
        {
            typeof(CharDef), typeof(Microsoft.Xna.Framework.Vector2), typeof(int), typeof(float),
            typeof(int), typeof(int), typeof(bool), typeof(float), typeof(bool), typeof(bool),
            typeof(bool)
        })]
        private static Exception Draw_Finalizer(Exception __exception)
        {
            if (_active)
                Restore();

            return __exception;
        }

        private static void ApplySlot(ref CharEquipment.EquippedLoot slot, int value)
        {
            if (value == VanitySlots.NoneValue)
                return;

            if (value == VanitySlots.NakedValue)
            {
                slot.Reset();
                return;
            }

            slot.category = 2;
            slot.catalogIdx = value;
            slot.invIdx = -1;
        }

        private static void Restore()
        {
            if (!_active)
                return;

            _active = false;
            Character c = _snapshot.Character;
            if (c == null || c.equipment == null)
                return;

            c.equipment.helm = _snapshot.Helm;
            c.equipment.armor = _snapshot.Armor;
            c.equipment.gloves = _snapshot.Gloves;
            c.equipment.boots = _snapshot.Boots;
        }
    }
}
