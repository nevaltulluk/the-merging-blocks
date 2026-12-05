using System;

namespace MergingBlocks.Services.Progress
{
    // Everything persisted about the player. Fields, not properties, because JsonUtility only writes
    // fields; a field added later simply reads as its default from an older save.
    [Serializable]
    public sealed class UserData
    {
        public int CurrentLevel;

        public override string ToString() => $"CurrentLevel: {CurrentLevel}";
    }
}
