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

        // Powerups held. A save from before powerups reads both as 0 with StarterPowerupsGiven false,
        // and the store then hands out the starter ones once.
        public int HintCount;
        public int FreshTrayCount;
        public bool StarterPowerupsGiven;

        // Coins; a save from before gold reads as 0.
        public int Gold;

        public override string ToString() =>
            $"CurrentLevel: {CurrentLevel}, SoundOff: {SoundOff}, HapticsOff: {HapticsOff}, " +
            $"Hints: {HintCount}, FreshTrays: {FreshTrayCount}, Gold: {Gold}";
    }
}
