using System.Collections.Generic;
using System.Diagnostics;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// A puzzle that is being generated. It works only when it is asked to, for a short time or to the end,
    /// so it can run beside the game also where there are no threads (WebGL).
    /// </summary>
    public sealed class PuzzleGenerationJob
    {
        private readonly Stopwatch stopwatch = new Stopwatch();
        private IEnumerator<ArrowGrid> steps;

        public PuzzleGenerationJob(PuzzleGenerationSettings settings, int seed)
        {
            Seed = seed;
            steps = ArrowPuzzleGenerator.GenerateInSteps(settings, seed);
        }

        public int Seed { get; }

        /// <summary>The finished grid, or null while there is work left.</summary>
        public ArrowGrid Result { get; private set; }

        public bool IsDone => Result != null;

        /// <summary>
        /// Works until the given time passed or the grid is finished. At least one step is made;
        /// a step is not interrupted, so the call can take a little longer than asked.
        /// </summary>
        public void Advance(double milliseconds)
        {
            stopwatch.Restart();
            do
                MakeStep();
            while (IsDone == false && stopwatch.Elapsed.TotalMilliseconds < milliseconds);
        }

        /// <summary>Does all the work that is left and returns the grid.</summary>
        public ArrowGrid Complete()
        {
            while (IsDone == false)
                MakeStep();

            return Result;
        }

        private void MakeStep()
        {
            if (IsDone)
                return;

            steps.MoveNext();
            Result = steps.Current;
            if (IsDone == false)
                return;

            steps.Dispose();
            steps = null;
        }
    }
}
