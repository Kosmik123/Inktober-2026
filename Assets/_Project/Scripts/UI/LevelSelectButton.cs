using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Inktober2026.UI
{
    /// <summary>
    /// One tile in the level select grid: shows a relic thumbnail (and live preview on hover) when completed,
    /// a question mark when unlocked but unsolved, and a lock icon when locked.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class LevelSelectButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action<int> OnSelected;
        public event Action<int> OnHoverEntered;
        public event Action<int> OnHoverExited;

        [SerializeField]
        private RawImage relicImage;

        [SerializeField]
        private Image lockImage;

        [SerializeField]
        private GameObject unsolvedIndicator;

        private Button button;
        private int levelIndex;
        private bool isCompletedLevel;

        private Button Button
        {
            get
            {
                if (button == null)
                    button = GetComponent<Button>();

                return button;
            }
        }

        private void Awake()
        {
            Button.onClick.AddListener(HandleClick);
        }

        public void Bind(int index, bool isUnlocked, bool isCompleted, Texture relicTexture)
        {
            levelIndex = index;
            isCompletedLevel = isCompleted;
            Button.interactable = isUnlocked;

            if (relicImage)
            {
                relicImage.gameObject.SetActive(isCompleted);
                relicImage.texture = isCompleted ? relicTexture : null;
            }

            if (lockImage)
                lockImage.gameObject.SetActive(isUnlocked == false);

            if (unsolvedIndicator)
                unsolvedIndicator.SetActive(isUnlocked && isCompleted == false);
        }

        public void SetRelicTexture(Texture texture)
        {
            if (relicImage)
                relicImage.texture = texture;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (isCompletedLevel)
                OnHoverEntered?.Invoke(levelIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isCompletedLevel)
                OnHoverExited?.Invoke(levelIndex);
        }

        private void HandleClick()
        {
            OnSelected?.Invoke(levelIndex);
        }

        private void OnDestroy()
        {
            if (button)
                button.onClick.RemoveListener(HandleClick);
        }
    }
}
