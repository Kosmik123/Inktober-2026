namespace Inktober2026.Puzzle
{
    /// <summary>How a piece that cannot be removed moves when the player taps it.</summary>
    public enum BumpMode
    {
        /// <summary>The piece moves only a little (a fixed distance) and goes back.</summary>
        Nudge,

        /// <summary>The piece moves through all the free cells in front of it, up to what blocks it, and goes back.</summary>
        ToObstacle,
    }
}
