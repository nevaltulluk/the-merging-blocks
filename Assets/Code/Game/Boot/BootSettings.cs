using System;
using UnityEngine;

namespace MergingBlocks.Game.Boot
{
    [Serializable]
    public sealed class BootSettings
    {
        [Tooltip("Floor on how long the loading bar is shown, so a fast boot does not just flash it.")]
        [Min(0f)]
        public float MinimumBarSeconds = 1f;
    }
}
