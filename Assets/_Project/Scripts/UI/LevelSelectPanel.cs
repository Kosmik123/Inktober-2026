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

        private readonly List<LevelSelectButton> buttons = new List<LevelSelectButton>();

        private void Reset()
        {
            progression = FindAnyObjectByType<LevelProgression>();
            previewRenderer = FindAnyObjectByType<RelicPreviewRenderer>();
        }

        private void OnEnable()
        {
            if (closeButton)
                closeButton.onClick.AddListener(Close);

            if (backdropButton)
                backdropButton.onClick.AddListener(Close);

            if (panelRoot)
                panelRoot.SetActive(false);
        }

        public void Open()
        {
            if (panelRoot == null)
                return;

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
                closeButton.onClick.RemoveListener(Close);

            if (backdropButton)
                backdropButton.onClick.RemoveListener(Close);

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
