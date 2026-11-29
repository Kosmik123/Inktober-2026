using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>One level of the game: how big the puzzle is and which relic it hides.</summary>
    [CreateAssetMenu(menuName = "Inktober 2026/Relic/Level")]
    public class Level : ScriptableObject
    {
        [Tooltip("The three sides of the grid, in any order: the screen decides which one is the height.")]
        [SerializeField]
        private Vector3Int dimensions = new Vector3Int(5, 5, 5);
        public Vector3Int Dimensions => dimensions;

        [Tooltip("Shown in the middle of the grid, and won by solving the level.")]
        [SerializeField]
        private GameObject relicPrefab;
        public GameObject RelicPrefab => relicPrefab;

        /// <summary>The size of the grid for a screen with the given aspect ratio (width divided by height).</summary>
        public Vector3Int GetGridSize(float aspect)
        {
            return GridOrientation.Arrange(dimensions, aspect);
        }

        private void OnValidate()
        {
            dimensions = Vector3Int.Max(dimensions, Vector3Int.one);
        }
    }
}
