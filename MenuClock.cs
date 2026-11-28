using HarmonyLib;
using ProjectTower.hud;

namespace SaS1VanitySlots
{
    internal static class MenuClock
    {
        internal static int Frame;
    }

    [HarmonyPatch(typeof(MouseMgr), "Update")]
    internal static class MenuClockPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            MenuClock.Frame++;
        }
    }
}
