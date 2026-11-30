using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>Shows the relic of the current level as a child of this object, which stands in the relic cell.</summary>
    public class RelicView : MonoBehaviour
    {
        [SerializeField]
        private LevelProgression progression;

        private GameObject relic;

        private void Reset()
        {
            progression = FindAnyObjectByType<LevelProgression>();
        }

        private void OnEnable()
        {
            progression.OnLevelChanged += Show;
            Show(progression.CurrentLevel);
        }

        private void Show(Level level)
        {
            if (relic)
                Destroy(relic);

            relic = Instantiate(level.RelicPrefab, transform);
        }

        private void OnDisable()
        {
            progression.OnLevelChanged -= Show;
        }
    }
}
