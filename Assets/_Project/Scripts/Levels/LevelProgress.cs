using System;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Which level is played and how many are solved. Levels are solved in order, and solving one unlocks the next.
    /// A new progress starts at the first level that is not solved yet, or at the last level when all of them are.
    /// </summary>
    public sealed class LevelProgress
    {
        public LevelProgress(int levelsCount, int completedCount)
        {
            LevelsCount = Math.Max(1, levelsCount);
            CompletedCount = Math.Min(Math.Max(0, completedCount), LevelsCount);
            CurrentIndex = Math.Min(CompletedCount, LevelsCount - 1);
        }

        public int LevelsCount { get; }

        public int CompletedCount { get; private set; }

        public int CurrentIndex { get; private set; }

        public bool HasNext => CurrentIndex < LevelsCount - 1;

        public bool IsUnlocked(int index)
        {
            return index >= 0 && index <= CompletedCount && index < LevelsCount;
        }

        public bool IsCompleted(int index)
        {
            return index >= 0 && index < CompletedCount;
        }

        public void CompleteCurrent()
        {
            CompletedCount = Math.Max(CompletedCount, CurrentIndex + 1);
        }

        /// <summary>Goes to the next level, when there is one and the current level is solved.</summary>
        public bool TryAdvance()
        {
            if (HasNext == false || CurrentIndex >= CompletedCount)
                return false;

            CurrentIndex++;
            return true;
        }

        /// <summary>Switches to any unlocked level by index.</summary>
        public bool TrySelect(int index)
        {
            if (IsUnlocked(index) == false)
                return false;

            CurrentIndex = index;
            return true;
        }
    }
}
