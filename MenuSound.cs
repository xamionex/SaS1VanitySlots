using System;
using HarmonyLib;
using ProjectTower.audio;

namespace SaS1VanitySlots
{
    internal static class MenuSound
    {
        private static readonly Action SelectAction = Create("PlaySelect");
        private static readonly Action AcceptAction = Create("PlayAccept");
        private static readonly Action CancelAction = Create("PlayCancel");

        internal static void PlaySelect()
        {
            SelectAction?.Invoke();
        }

        internal static void PlayAccept()
        {
            AcceptAction?.Invoke();
        }

        internal static void PlayCancel()
        {
            CancelAction?.Invoke();
        }

        private static Action Create(string name)
        {
            try
            {
                var method = AccessTools.Method(typeof(Sound), name);
                return method == null ? null : (Action)Delegate.CreateDelegate(typeof(Action), method);
            }
            catch
            {
                return null;
            }
        }
    }
}
