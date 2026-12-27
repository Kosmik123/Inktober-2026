using System.Collections.Generic;
using Inktober2026.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Inktober2026.UI
{
    /// <summary>
    /// Controls the 3x3 level select overlay: populates level tiles, renders relic snapshots,
    /// and switches a completed tile to a live spinning preview while hovered.
    /// </summary>
    public class LevelSelectPanel : MonoBehaviour
    {
        [SerializeField]
        private LevelProgression progression;

        [SerializeField]
        private RelicPreviewRenderer previewRenderer;

        [SerializeField]
        private GameObject panelRoot;

        [SerializeField]
        private Transform gridRoot;

        [SerializeField]
        private LevelSelectButton buttonPrefab;

        [SerializeField]
        private Button closeButton;

        [SerializeField]
        private Button backdropButton;

        [Tooltip("Open the level select screen on Start and require choosing a level before closing it.")]
        [SerializeField]
        private bool openOnStart = true;

        private readonly List<LevelSelectButton> buttons = new List<LevelSelectButton>();
        private bool canClose = true;

        private void Reset()
        {
            progression = FindAnyObjectByType<LevelProgression>();
            previewRenderer = FindAnyObjectByType<RelicPreviewRenderer>();
        }

        private void OnEnable()
        {
            if (closeButton)
                closeButton.onClick.AddListener(RequestClose);

            if (backdropButton)
                backdropButton.onClick.AddListener(RequestClose);

            if (panelRoot)
                panelRoot.SetActive(false);
        }

        private void Start()
        {
            if (openOnStart)
                Open(allowClose: false);
        }

        public void Open()
        {
            Open(allowClose: true);
        }

        public void Open(bool allowClose)
        {
            if (panelRoot == null)
                return;

            canClose = allowClose;
            UpdateCloseControls();
            panelRoot.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (previewRenderer)
                previewRenderer.StopLivePreview();

            if (panelRoot)
                panelRoot.SetActive(false);
        }

        private void RequestClose()
        {
            if (canClose == false)
                return;

            Close();
        }

        private void UpdateCloseControls()
        {
            if (closeButton)
                closeButton.gameObject.SetActive(canClose);

            if (backdropButton)
                backdropButton.interactable = canClose;
        }

        private void Refresh()
        {
            var levels = progression.Levels;
            EnsureButtons(levels.Count);

            for (int i = 0; i < levels.Count; i++)
            {
                bool isUnlocked = progression.IsLevelUnlocked(i);
                bool isCompleted = progression.IsLevelCompleted(i);
                var snapshot = isCompleted && previewRenderer
                    ? previewRenderer.GetSnapshot(levels[i].RelicPrefab)
                    : null;

                buttons[i].Bind(i, isUnlocked, isCompleted, snapshot);
            }
        }

        private void EnsureButtons(int count)
        {
            while (buttons.Count < count)
            {
                var tile = Instantiate(buttonPrefab, gridRoot);
                tile.OnSelected += HandleButtonSelected;
                tile.OnHoverEntered += HandleHoverEntered;
                tile.OnHoverExited += HandleHoverExited;
                buttons.Add(tile);
            }
        }

        private void HandleButtonSelected(int index)
        {
            Close();
            progression.SelectLevel(index);
        }

        private void HandleHoverEntered(int index)
        {
            if (previewRenderer == null || progression.IsLevelCompleted(index) == false)
                return;

            var live = previewRenderer.StartLivePreview(progression.Levels[index].RelicPrefab);
            if (live)
                buttons[index].SetRelicTexture(live);
        }

        private void HandleHoverExited(int index)
        {
            if (previewRenderer == null)
                return;

            previewRenderer.StopLivePreview();
            if (progression.IsLevelCompleted(index) == false)
                return;

            var snapshot = previewRenderer.GetSnapshot(progression.Levels[index].RelicPrefab);
            buttons[index].SetRelicTexture(snapshot);
        }

        private void OnDisable()
        {
            if (closeButton)
                closeButton.onClick.RemoveListener(RequestClose);

            if (backdropButton)
                backdropButton.onClick.RemoveListener(RequestClose);

            Close();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i] == null)
                    continue;

                buttons[i].OnSelected -= HandleButtonSelected;
                buttons[i].OnHoverEntered -= HandleHoverEntered;
                buttons[i].OnHoverExited -= HandleHoverExited;
            }
        }
    }
}
