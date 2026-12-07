using System;

namespace MergingBlocks.Services.Progress
{
    // Everything persisted about the player. Fields, not properties, because JsonUtility only writes
    // fields; a field added later simply reads as its default from an older save.
    [Serializable]
    public sealed class UserData
    {
        public int CurrentLevel;

        // Stored as "off" so that a save written before settings existed, where a missing bool reads
        // as false, keeps sound and haptics on.
        public bool SoundOff;
        public bool HapticsOff;

        public override string ToString() => $"CurrentLevel: {CurrentLevel}, SoundOff: {SoundOff}, HapticsOff: {HapticsOff}";
    }
}
