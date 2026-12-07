using UnityEngine;

namespace MergingBlocks.Game.Feel
{
    // A buzz on phones; nothing in the editor or on desktop. Unity's built-in vibration is one fixed
    // length, so it is kept for the moments that earn it (big chains, the end of a level). Finer
    // haptics need a native plugin, which can replace this one method.
    public static class Haptics
    {
        public static void Pulse()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
