using Inktober2026.Puzzle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Inktober2026.UI
{
    /// <summary>
    /// A test button that switches how a blocked piece moves (see <see cref="BumpMode"/>) and shows the current mode on its label.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BumpModeButton : MonoBehaviour
    {
        [SerializeField]
        private PuzzleView view;

        [SerializeField]
        private Button button;

        [SerializeField]
        private TMP_Text label;

        private void Reset()
        {
            view = FindFirstObjectByType<PuzzleView>();
            button = GetComponent<Button>();
            label = GetComponentInChildren<TMP_Text>();
        }

        private void OnEnable()
        {
            // The view lives in the scene and this button in the HUD prefab, so the prefab cannot keep the reference.
            if (view == null)
                view = FindFirstObjectByType<PuzzleView>();

            button.onClick.AddListener(Button_OnClick);
            Refresh();
        }

        private void Refresh()
        {
            label.text = view.BumpMode == BumpMode.ToObstacle ? "Blocked: to obstacle" : "Blocked: nudge 0.1";
        }

        private void Button_OnClick()
        {
            view.BumpMode = view.BumpMode == BumpMode.ToObstacle ? BumpMode.Nudge : BumpMode.ToObstacle;
            Refresh();
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(Button_OnClick);
        }
    }
}
