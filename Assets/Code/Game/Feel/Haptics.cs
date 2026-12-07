using UnityEngine;

namespace MergingBlocks.Game.Feel
{
    // A buzz on phones; nothing in the editor or on desktop. Unity's built-in vibration is one fixed
    // length, so it is kept for the moments that earn it (big chains, the end of a level). Finer
    // haptics need a native plugin, which can replace this one method.
    public static class Haptics
    {
        // The player's setting; SettingsApplier keeps it in step with the save file.
        public static bool Enabled { get; set; } = true;

        public static void Pulse()
        {
            if (!Enabled)
            {
                return;
            }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
