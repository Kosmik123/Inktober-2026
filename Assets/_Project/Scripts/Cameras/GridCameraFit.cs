using Inktober2026.Puzzle;
using UnityEngine;

namespace Inktober2026.Cameras
{
    /// <summary>
    /// Moves the orbit camera back or closer so that the whole grid of the round fits the screen, whatever the grid size
    /// and the screen aspect ratio are. The view is centered on the relic, so the fit uses the farthest corner of the grid.
    /// </summary>
    [RequireComponent(typeof(OrbitCamera), typeof(Camera))]
    public class GridCameraFit : MonoBehaviour
    {
        [SerializeField]
        private PuzzleBoard board;

        [SerializeField]
        private OrbitCamera orbitCamera;

        [SerializeField]
        private Camera fittedCamera;

        [Tooltip("Free space around the grid: 1 means the grid touches the edge of the screen.")]
        [SerializeField, Min(1f)]
        private float margin = 1.15f;

        [Header("States")]
        [SerializeField]
        private float radius;

        private float lastAspect;
        private float lastFieldOfView;

        private void Reset()
        {
            board = FindFirstObjectByType<PuzzleBoard>();
            orbitCamera = GetComponent<OrbitCamera>();
            fittedCamera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            board.OnGridCreated += Board_OnGridCreated;
            if (board.Grid != null)
                SetGrid(board.Grid);
        }

        private void LateUpdate()
        {
            if (radius <= 0f)
                return;

            if (Mathf.Approximately(fittedCamera.aspect, lastAspect) == false ||
                Mathf.Approximately(fittedCamera.fieldOfView, lastFieldOfView) == false)
                Fit();
        }

        /// <summary>Radius of the sphere around the relic that holds every cell of a grid of the given size.</summary>
        public static float CalculateRadius(Vector3Int size, Vector3Int relicCell)
        {
            // Cells are unit cubes centered on integer positions, so the grid reaches half a cell past the first and the last one.
            var min = new Vector3(-relicCell.x - 0.5f, -relicCell.y - 0.5f, -relicCell.z - 0.5f);
            var max = new Vector3(size.x - relicCell.x - 0.5f, size.y - relicCell.y - 0.5f, size.z - relicCell.z - 0.5f);
            var farthest = new Vector3(
                Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)),
                Mathf.Max(Mathf.Abs(min.y), Mathf.Abs(max.y)),
                Mathf.Max(Mathf.Abs(min.z), Mathf.Abs(max.z)));
            return farthest.magnitude;
        }

        /// <summary>Distance from the target at which a sphere of the given radius fits the narrower field of view.</summary>
        public static float CalculateDistance(float sphereRadius, float verticalFov, float aspect)
        {
            float halfVertical = verticalFov * 0.5f * Mathf.Deg2Rad;
            float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * aspect);
            return sphereRadius / Mathf.Sin(Mathf.Min(halfVertical, halfHorizontal));
        }

        private void SetGrid(ArrowGrid grid)
        {
            radius = CalculateRadius(grid.Size, grid.RelicCell);
            Fit();
        }

        private void Fit()
        {
            lastAspect = fittedCamera.aspect;
            lastFieldOfView = fittedCamera.fieldOfView;
            orbitCamera.SetDistance(CalculateDistance(radius * margin, lastFieldOfView, lastAspect));
        }

        private void Board_OnGridCreated(ArrowGrid grid)
        {
            SetGrid(grid);
        }

        private void OnDisable()
        {
            board.OnGridCreated -= Board_OnGridCreated;
        }
    }
}
