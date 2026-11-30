using System;
using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// The puzzles made before they are needed. There is at most one for every set of side lengths:
    /// a grid with the same sides in another order is the same puzzle turned.
    /// </summary>
    public sealed class PreparedPuzzles
    {
        private readonly List<Entry> entries = new List<Entry>();

        public int Count => entries.Count;

        /// <summary>
        /// Makes the list hold puzzles for these sizes, the most urgent first. A puzzle that fits one of them is kept
        /// with the work done on it, the others are dropped.
        /// </summary>
        public void Prepare(IReadOnlyList<Vector3Int> sizes, Func<Vector3Int, PuzzleGenerationJob> createJob)
        {
            var kept = new List<Entry>();
            foreach (var size in sizes)
            {
                if (IndexOf(kept, size) >= 0)
                    continue;

                int index = IndexOf(entries, size);
                kept.Add(index >= 0 ? entries[index] : new Entry(size, createJob(size)));
            }

            entries.Clear();
            entries.AddRange(kept);
        }

        /// <summary>Works on the first puzzle that is not finished.</summary>
        public void Advance(double milliseconds)
        {
            foreach (var entry in entries)
            {
                if (entry.Job.IsDone)
                    continue;

                entry.Job.Advance(milliseconds);
                return;
            }
        }

        public bool IsReady(Vector3Int size)
        {
            int index = IndexOf(entries, size);
            return index >= 0 && entries[index].Job.IsDone;
        }

        /// <summary>
        /// Takes the puzzle for the size off the list, finishing it at once when it is not ready,
        /// and turns it when it was prepared with the sides in another order.
        /// </summary>
        public bool TryTake(Vector3Int size, out ArrowGrid grid, out int seed)
        {
            int index = IndexOf(entries, size);
            if (index < 0)
            {
                grid = null;
                seed = 0;
                return false;
            }

            var job = entries[index].Job;
            entries.RemoveAt(index);
            grid = GridTurner.Turn(job.Complete(), size);
            seed = job.Seed;
            return true;
        }

        private static int IndexOf(List<Entry> list, Vector3Int size)
        {
            for (int i = 0; i < list.Count; i++)
                if (GridTurner.HaveSameSides(list[i].Size, size))
                    return i;

            return -1;
        }

        private readonly struct Entry
        {
            public Entry(Vector3Int size, PuzzleGenerationJob job)
            {
                Size = size;
                Job = job;
            }

            public Vector3Int Size { get; }

            public PuzzleGenerationJob Job { get; }
        }
    }
}
