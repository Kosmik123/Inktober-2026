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

        /// <summary>The best grid so far, or null before the first attempt ends.</summary>
        public ArrowGrid Result { get; private set; }

        /// <summary>No more work is left: the result will not get better.</summary>
        public bool IsDone => steps == null;

        private bool HasFullResult => Result != null && Result.EmptyCellCount == 0;

        /// <summary>
        /// Works until the given time passed or the job is done. At least one step is made;
        /// a step is not interrupted, so the call can take a little longer than asked.
        /// </summary>
        public void Advance(double milliseconds)
        {
            stopwatch.Restart();
            do
                MakeStep();
            while (IsDone == false && stopwatch.Elapsed.TotalMilliseconds < milliseconds);
        }

        /// <summary>
        /// Works at once until there is a grid without holes, then goes on looking for a better one until the minimum time
        /// passed since the call. Returns the best grid. Ends earlier when the job is done.
        /// </summary>
        public ArrowGrid Complete(double minimumMilliseconds = 0)
        {
            var spent = Stopwatch.StartNew();
            while (IsDone == false && (HasFullResult == false || spent.Elapsed.TotalMilliseconds < minimumMilliseconds))
                MakeStep();

            return Result;
        }

        private void MakeStep()
        {
            if (IsDone)
                return;

            if (steps.MoveNext())
            {
                Result = steps.Current ?? Result;
                return;
            }

            steps.Dispose();
            steps = null;
        }
    }
}
