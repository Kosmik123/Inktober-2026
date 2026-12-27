using System;
using System.Collections.Generic;
using Inktober2026.Game;
using Inktober2026.Puzzle;
using NaughtyAttributes;
using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Leads the player through the levels: gives the size of the current one to the <see cref="PuzzleBoard"/>,
    /// remembers the solved levels in the player preferences and starts the next round.
    /// The grid is turned to suit the screen at the moment its round starts, not while it is played.
    /// </summary>
    public class LevelProgression : MonoBehaviour
    {
        /// <summary>Raised after another level became the current one; the argument is that level.</summary>
        public event Action<Level> OnLevelChanged;

        [SerializeField]
        private GameFlow gameFlow;

        [SerializeField]
        private PuzzleBoard board;

        [SerializeField]
        private LevelSet levelSet;

        [Tooltip("The aspect ratio of this camera decides how the grid is turned.")]
        [SerializeField]
        private Camera worldCamera;

        [Tooltip("The player preferences key that keeps the number of solved levels.")]
        [SerializeField]
        private string saveKey = "Relic.CompletedLevels";

        private LevelProgress progress;

        // Created at the first use, so that components that wake up earlier can already read the current level.
        private LevelProgress Progress => progress ??= new LevelProgress(levelSet.Levels.Count, PlayerPrefs.GetInt(saveKey, 0));

        public int CurrentIndex => Progress.CurrentIndex;

        public int LevelsCount => Progress.LevelsCount;

        public bool HasNextLevel => Progress.HasNext;

        public Level CurrentLevel => levelSet.Levels[Progress.CurrentIndex];

        public IReadOnlyList<Level> Levels => levelSet.Levels;

        public bool IsLevelUnlocked(int index)
        {
            return Progress.IsUnlocked(index);
        }

        public bool IsLevelCompleted(int index)
        {
            return Progress.IsCompleted(index);
        }

        private void Reset()
        {
            gameFlow = FindAnyObjectByType<GameFlow>();
            board = FindAnyObjectByType<PuzzleBoard>();
            worldCamera = Camera.main;
        }

        private void OnEnable()
        {
            gameFlow.OnStateChanged += GameFlow_OnStateChanged;
            board.OnGridCreated += Board_OnGridCreated;
            // Every OnEnable runs before the first Start, in which the game flow sets up the first round.
            ApplyCurrentLevel();
        }

        private void Start()
        {
            // When the game starts on level select, pre-generate the current level in the background.
            if (board.Grid == null)
                board.PrepareGrids(CurrentLevel.GetGridSize(worldCamera.aspect));
        }

        /// <summary>Starts a new round of the current level, with a new puzzle.</summary>
        public void RestartLevel()
        {
            ApplyCurrentLevel();
            gameFlow.Restart();
        }

        /// <summary>Starts the next level, when there is one and the current level is solved.</summary>
        public void StartNextLevel()
        {
            if (Progress.TryAdvance() == false)
                return;

            ApplyCurrentLevel();
            OnLevelChanged?.Invoke(CurrentLevel);
            gameFlow.Restart();
        }

        /// <summary>Starts any unlocked level by index, with a new puzzle.</summary>
        public void SelectLevel(int index)
        {
            if (Progress.TrySelect(index) == false)
                return;

            ApplyCurrentLevel();
            OnLevelChanged?.Invoke(CurrentLevel);
            gameFlow.Restart();
        }

        [ContextMenu("Reset Progress")]
        [Button]
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(saveKey);
            progress = null;
            if (Application.isPlaying == false)
                return;

            OnLevelChanged?.Invoke(CurrentLevel);
            RestartLevel();
        }

        private void ApplyCurrentLevel()
        {
            board.SetSize(CurrentLevel.GetGridSize(worldCamera.aspect));
        }

        // While a round is played, the board makes the puzzles the player can ask for next.
        private void PrepareUpcomingGrids()
        {
            var restarted = CurrentLevel.GetGridSize(worldCamera.aspect);
            if (HasNextLevel == false)
            {
                board.PrepareGrids(restarted);
                return;
            }

            var next = levelSet.Levels[CurrentIndex + 1].GetGridSize(worldCamera.aspect);
            board.PrepareGrids(next, restarted);
        }

        private void Board_OnGridCreated(ArrowGrid grid)
        {
            PrepareUpcomingGrids();
        }

        private void GameFlow_OnStateChanged(GameState state)
        {
            if (state != GameState.Won)
                return;

            Progress.CompleteCurrent();
            PlayerPrefs.SetInt(saveKey, Progress.CompletedCount);
            PlayerPrefs.Save();
        }

        private void OnDisable()
        {
            gameFlow.OnStateChanged -= GameFlow_OnStateChanged;
            board.OnGridCreated -= Board_OnGridCreated;
        }
    }
}
