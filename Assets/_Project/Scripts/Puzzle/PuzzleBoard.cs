using System;
using Inktober2026.Game;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// The component that holds the <see cref="ArrowGrid"/> of the round. The grid stays a plain C# class,
    /// this component creates a new one every time the round is set up (the Ready state of <see cref="GameFlow"/>),
    /// forwards its changes as events and tells <see cref="GameFlow"/> when the player starts and when they take the relic,
    /// which wins the round and is possible once the grid is empty.
    /// </summary>
    public class PuzzleBoard : MonoBehaviour
    {
        /// <summary>Raised after a new grid was created; the argument is that grid.</summary>
        public event Action<ArrowGrid> OnGridCreated;

        /// <summary>Raised after a piece was removed from the current grid; the argument is that piece.</summary>
        public event Action<ArrowPiece> OnPieceRemoved;

        /// <summary>Raised when the player tried to remove a piece that is blocked; the argument is that piece.</summary>
        public event Action<ArrowPiece> OnRemovalBlocked;

        /// <summary>Raised when the player tried to take the relic while there are pieces in the grid.</summary>
        public event Action OnRelicBlocked;

        [SerializeField]
        private GameFlow gameFlow;

        [Header("Generation")]
        [SerializeField]
        private Vector3Int size = new Vector3Int(5, 5, 5);

        [Tooltip("The largest number of cells along an axis that SetSize accepts. Big grids take a long time to generate.")]
        [SerializeField]
        private int maxAxisSize = 12;

        [SerializeField]
        private int minLength = 3;

        [SerializeField]
        private int maxLength = 7;

        [Range(0f, 1f)]
        [SerializeField]
        private float randomness = 0.3f;

        [Tooltip("How many times the generator tries to fill the whole grid before it accepts holes.")]
        [SerializeField]
        private int attempts = 40;

        [Header("Relic guardians")]
        [Tooltip("Wrap the relic in two U-shaped pieces that cover all its sides.")]
        [SerializeField]
        private bool hasRelicGuardians = true;

        [Tooltip("The generator compares grids until the share of pieces that has to go before the first guardian reaches this.")]
        [SerializeField, Range(0f, 1f)]
        private float burialGoal = 0.5f;

        [Tooltip("Milliseconds spent on looking for a better grid when one is needed at once (the first round of the game).")]
        [SerializeField, Min(0f)]
        private float immediateSearchTime = 200f;

        [Tooltip("Generate the same puzzle every round, with the seed below.")]
        [SerializeField]
        private bool useFixedSeed;

        [SerializeField]
        private int fixedSeed;

        [Header("Preparing in the background")]
        [Tooltip("Milliseconds of every frame spent on generating the grids that will be needed next.")]
        [SerializeField, Min(0.1f)]
        private float backgroundBudget = 4f;

        [Header("States")]
        [SerializeField]
        private int seed;

        private readonly PreparedPuzzles prepared = new PreparedPuzzles();

        public ArrowGrid Grid { get; private set; }

        /// <summary>The number of cells along each axis that the next generated grid has.</summary>
        public Vector3Int Size => size;

        private void Reset()
        {
            gameFlow = FindFirstObjectByType<GameFlow>();
        }

        private void OnEnable()
        {
            gameFlow.OnStateChanged += GameFlow_OnStateChanged;
        }

        private void Update()
        {
            prepared.Advance(backgroundBudget);
        }

        /// <summary>
        /// Starts to generate, a little in every frame, grids that are likely to be needed next, the most urgent first.
        /// Sizes that are not on the list any more are forgotten. A round whose size was prepared uses that grid,
        /// also when the sides come in another order; what is not finished yet is then done at once.
        /// </summary>
        public void PrepareGrids(params Vector3Int[] sizes)
        {
            var clamped = new Vector3Int[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
                clamped[i] = Clamp(sizes[i]);

            prepared.Prepare(clamped, CreateJob);
        }

        /// <summary>
        /// Sets the size of the next generated grid, every axis kept between 1 and the maximum.
        /// The grid that is shown now does not change until the round is set up again.
        /// </summary>
        public void SetSize(Vector3Int newSize)
        {
            size = Clamp(newSize);
        }

        private Vector3Int Clamp(Vector3Int newSize)
        {
            return new Vector3Int(
                Mathf.Clamp(newSize.x, 1, maxAxisSize),
                Mathf.Clamp(newSize.y, 1, maxAxisSize),
                Mathf.Clamp(newSize.z, 1, maxAxisSize));
        }

        /// <summary>
        /// Removes the piece when its line is clear. The first removal starts the round.
        /// Nothing is removed once the round is won. A piece that is blocked raises <see cref="OnRemovalBlocked"/>.
        /// Returns whether the piece was removed.
        /// </summary>
        public bool TryRemove(ArrowPiece piece)
        {
            if (Grid == null || gameFlow.State == GameState.Won)
                return false;

            if (Grid.CanRemove(piece) == false)
            {
                OnRemovalBlocked?.Invoke(piece);
                return false;
            }

            gameFlow.BeginRound();
            Grid.Remove(piece);
            return true;
        }

        /// <summary>
        /// Takes the relic and wins the round, when no piece is left in the grid, near the relic or not.
        /// Otherwise raises <see cref="OnRelicBlocked"/>. Nothing happens once the round is won. Returns whether the relic was taken.
        /// </summary>
        public bool TryTakeRelic()
        {
            if (Grid == null || gameFlow.State == GameState.Won)
                return false;

            if (Grid.Pieces.Count > 0)
            {
                OnRelicBlocked?.Invoke();
                return false;
            }

            // A grid that never had a piece is won without a move before.
            gameFlow.BeginRound();
            gameFlow.Win();
            return true;
        }

        private void CreateGrid()
        {
            if (Grid != null)
                Grid.OnPieceRemoved -= Grid_OnPieceRemoved;

            if (prepared.TryTake(size, out var grid, out int usedSeed) == false)
            {
                var job = CreateJob(size);
                // A fixed seed has to give the same puzzle however fast the machine is, so it uses all the attempts.
                grid = job.Complete(useFixedSeed ? double.MaxValue : immediateSearchTime);
                usedSeed = job.Seed;
            }

            seed = usedSeed;
            Grid = grid;
            Grid.OnPieceRemoved += Grid_OnPieceRemoved;
            OnGridCreated?.Invoke(Grid);
        }

        private PuzzleGenerationJob CreateJob(Vector3Int gridSize)
        {
            int newSeed = useFixedSeed ? fixedSeed : UnityEngine.Random.Range(0, int.MaxValue);
            var settings = new PuzzleGenerationSettings(gridSize, minLength, maxLength, randomness, attempts, hasRelicGuardians, burialGoal);
            return new PuzzleGenerationJob(settings, newSeed);
        }

        private void GameFlow_OnStateChanged(GameState state)
        {
            if (state != GameState.Ready)
                return;

            CreateGrid();
        }

        private void Grid_OnPieceRemoved(ArrowPiece piece)
        {
            OnPieceRemoved?.Invoke(piece);
        }

        private void OnDisable()
        {
            gameFlow.OnStateChanged -= GameFlow_OnStateChanged;
        }
    }
}
