using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>All the levels of the game, in the order they are unlocked.</summary>
    [CreateAssetMenu(menuName = "Inktober 2026/Relic/Level Set")]
    public class LevelSet : ScriptableObject
    {
        [SerializeField]
        private List<Level> levels = new List<Level>();
        public IReadOnlyList<Level> Levels => levels;
    }
}
