using Inktober2026.Cameras;
using Inktober2026.Game;
using Inktober2026.Levels;
using Inktober2026.Puzzle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Inktober2026.UI
{
    /// <summary>
    /// The buttons and messages of the round: the number of the level, the button that starts the level again,
    /// and the won panel with the button that goes to the next level. The panel of a won round waits for the
    /// <see cref="VictoryCamera"/> to arrive.
    /// The size fields are a testing tool and are switched off for the player. When they are switched on,
    /// the restart button reads them instead of using the size of the level; a field that is empty or is not a number
    /// keeps the current size of its axis, and the fields show the size that was really used.
    /// </summary>
    public class RoundHud : MonoBehaviour
    {
        [SerializeField]
        private GameFlow gameFlow;

        [SerializeField]
        private PuzzleBoard board;

        [SerializeField]
        private LevelProgression progression;

        [SerializeField]
        private Button restartButton;
        [SerializeField]
        private Button resetProgressButton;

        [SerializeField]
        private Button levelSelectButton;

        [SerializeField]
        private LevelSelectPanel levelSelectPanel;

        [Header("Level")]
        [SerializeField]
        private TMP_Text levelLabel;

        [Tooltip("Text format. {0} is the number of the level, {1} is the number of levels.")]
        [SerializeField]
        private string levelFormat = "Level {0}/{1}";

        [Header("Size fields (testing)")]
        [SerializeField]
        private GameObject sizeFields;

        [SerializeField]
        private TMP_InputField sizeXField;

        [SerializeField]
        private TMP_InputField sizeYField;

        [SerializeField]
        private TMP_InputField sizeZField;

        [Header("Won")]
        [SerializeField]
        private VictoryCamera victoryCamera;

        [Tooltip("Shown only when the round is won.")]
        [SerializeField]
        private GameObject wonPanel;

        [Tooltip("Shown in the won panel to open level selection.")]
        [SerializeField]
        private Button wonLevelSelectButton;

        private void Reset()
        {
            gameFlow = FindAnyObjectByType<GameFlow>();
            board = FindAnyObjectByType<PuzzleBoard>();
            progression = FindAnyObjectByType<LevelProgression>();
            victoryCamera = FindAnyObjectByType<VictoryCamera>();
            levelSelectPanel = FindAnyObjectByType<LevelSelectPanel>();
        }

        private void OnEnable()
        {
            gameFlow.OnStateChanged += GameFlow_OnStateChanged;
            progression.OnLevelChanged += Progression_OnLevelChanged;
            restartButton.onClick.AddListener(RestartButton_OnClick);
            resetProgressButton.onClick.AddListener(progression.ResetProgress);

            if (levelSelectButton && levelSelectPanel)
                levelSelectButton.onClick.AddListener(levelSelectPanel.Open);

            if (wonLevelSelectButton && levelSelectPanel)
                wonLevelSelectButton.onClick.AddListener(WonLevelSelectButton_OnClick);

            victoryCamera.OnFinished += VictoryCamera_OnFinished;
            wonPanel.SetActive(false);
            bool hasRound = board.Grid != null;
            SetGameplayHudVisible(hasRound);
            if (hasRound)
                ShowLevel();
            ShowSize(board.Size);
        }

        private void ShowLevel()
        {
            levelLabel.text = string.Format(levelFormat, progression.CurrentIndex + 1, progression.LevelsCount);
        }

        private void ShowWonPanel(bool isShown)
        {
            wonPanel.SetActive(isShown);
            if (isShown)
                SetGameplayHudVisible(false);
        }

        private void SetGameplayHudVisible(bool isVisible)
        {
            levelLabel.gameObject.SetActive(isVisible);
            if (levelSelectButton)
                levelSelectButton.gameObject.SetActive(isVisible);
        }

        private void ShowSize(Vector3Int size)
        {
            sizeXField.text = size.x.ToString();
            sizeYField.text = size.y.ToString();
            sizeZField.text = size.z.ToString();
        }

        private Vector3Int ReadSize()
        {
            var current = board.Size;
            return new Vector3Int(
                ReadAxis(sizeXField, current.x),
                ReadAxis(sizeYField, current.y),
                ReadAxis(sizeZField, current.z));
        }

        private static int ReadAxis(TMP_InputField field, int fallback)
        {
            return int.TryParse(field.text, out int value) ? value : fallback;
        }

        private void RestartWithTypedSize()
        {
            board.SetSize(ReadSize());
            gameFlow.Restart();
        }

        private void GameFlow_OnStateChanged(GameState state)
        {
            if (state != GameState.Won)
                wonPanel.SetActive(false);

            if (state == GameState.Ready)
            {
                SetGameplayHudVisible(true);
                ShowLevel();
                ShowSize(board.Size);
            }
        }

        private void VictoryCamera_OnFinished()
        {
            ShowWonPanel(true);
        }

        private void Progression_OnLevelChanged(Level level)
        {
            ShowLevel();
        }

        private void RestartButton_OnClick()
        {
            if (sizeFields.activeInHierarchy)
            {
                RestartWithTypedSize();
                return;
            }

            progression.RestartLevel();
        }

        private void WonLevelSelectButton_OnClick()
        {
            wonPanel.SetActive(false);
            SetGameplayHudVisible(false);
            levelSelectPanel.Open(allowClose: false);
        }

        private void OnDisable()
        {
            gameFlow.OnStateChanged -= GameFlow_OnStateChanged;
            progression.OnLevelChanged -= Progression_OnLevelChanged;
            restartButton.onClick.RemoveListener(RestartButton_OnClick);
            resetProgressButton.onClick.RemoveListener(progression.ResetProgress);

            if (levelSelectButton && levelSelectPanel)
                levelSelectButton.onClick.RemoveListener(levelSelectPanel.Open);

            if (wonLevelSelectButton && levelSelectPanel)
                wonLevelSelectButton.onClick.RemoveListener(WonLevelSelectButton_OnClick);

            victoryCamera.OnFinished -= VictoryCamera_OnFinished;
        }
    }
}
