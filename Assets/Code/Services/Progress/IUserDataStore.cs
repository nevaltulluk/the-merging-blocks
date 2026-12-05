namespace MergingBlocks.Services.Progress
{
    public interface IUserDataStore
    {
        // 1-based. A fresh save reads as level 1.
        int CurrentLevel { get; }

        void SetCurrentLevel(int number);

        void AdvanceLevel();

        bool Save();
    }
}
