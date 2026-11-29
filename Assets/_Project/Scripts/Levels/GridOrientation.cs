using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Turns the three sides of a grid so that they suit the screen. A landscape (or square) screen gets the two longest
    /// sides as X and Z, a portrait screen gets the longest side as the height (Y). X is never shorter than Z.
    /// </summary>
    public static class GridOrientation
    {
        public static Vector3Int Arrange(Vector3Int dimensions, float aspect)
        {
            int longest = Mathf.Max(dimensions.x, dimensions.y, dimensions.z);
            int shortest = Mathf.Min(dimensions.x, dimensions.y, dimensions.z);
            int middle = dimensions.x + dimensions.y + dimensions.z - longest - shortest;

            return aspect >= 1f
                ? new Vector3Int(longest, shortest, middle)
                : new Vector3Int(middle, longest, shortest);
        }
    }
}
