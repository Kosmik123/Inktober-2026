namespace Inktober2026.Relic
{
    /// <summary>
    /// A cross-section of a <see cref="ChamferedLoft"/>: a square across the Z axis, centered on it, with its corners cut off.
    /// </summary>
    public readonly struct ChamferedSection
    {
        public ChamferedSection(float z, float halfWidth, float chamfer)
        {
            Z = z;
            HalfWidth = halfWidth;
            Chamfer = chamfer;
        }

        public float Z { get; }

        /// <summary>Distance from the axis to a side of the square.</summary>
        public float HalfWidth { get; }

        /// <summary>How far from a corner of the square the cut starts, along both sides. Zero keeps the corner sharp.</summary>
        public float Chamfer { get; }
    }
}
