using System;
using Inktober2026.Controls;
using Inktober2026.Game;
using UnityEngine;

namespace Inktober2026.Cameras
{
    /// <summary>
    /// The camera of the won round: it takes the control from the player and comes closer to the relic.
    /// The field of view and the local Z (the place of the camera on its line of sight, the relic is at 0, so Z is negative)
    /// go from what they are when the round is won to the end values. A curve says how: over the time from 0 to 1,
    /// its value 0 means the start value and 1 the end value; values outside of that overshoot.
    /// The next round gets everything back.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(OrbitCamera), typeof(GridCameraFit))]
    public class VictoryCamera : MonoBehaviour
    {
        /// <summary>Raised when the camera arrived.</summary>
        public event Action OnFinished;

        [SerializeField]
        private GameFlow gameFlow;

        [Tooltip("Switched off while the round is won, so that the player cannot turn the camera.")]
        [SerializeField]
        private PuzzleInput puzzleInput;

        [Tooltip("Seconds of the whole move; the time axis of both curves is a part of it.")]
        [SerializeField, Min(0.01f)]
        private float duration = 3f;

        [Header("Field of view")]
        [SerializeField, Range(1f, 179f)]
        private float endFieldOfView = 40f;

        [SerializeField]
        private AnimationCurve fieldOfViewCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Local Z")]
        [SerializeField]
        private float endLocalZ = -4f;

        [SerializeField]
        private AnimationCurve localZCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("States")]
        [SerializeField]
        private bool isTakingOver;

        [SerializeField]
        private bool isMoving;

        [SerializeField]
        private float time;

        private Camera movedCamera;
        private OrbitCamera orbitCamera;
        private GridCameraFit gridFit;
        private float startFieldOfView;
        private float startLocalZ;

        private void Reset()
        {
            gameFlow = FindAnyObjectByType<GameFlow>();
            puzzleInput = FindAnyObjectByType<PuzzleInput>();
        }

        private void Awake()
        {
            movedCamera = GetComponent<Camera>();
            orbitCamera = GetComponent<OrbitCamera>();
            gridFit = GetComponent<GridCameraFit>();
        }

        private void OnEnable()
        {
            gameFlow.OnStateChanged += GameFlow_OnStateChanged;
        }

        /// <summary>The value on the way from the start to the end that the curve gives for a part of the time (0 to 1).</summary>
        public static float Evaluate(float start, float end, AnimationCurve curve, float progress)
        {
            return Mathf.LerpUnclamped(start, end, curve.Evaluate(progress));
        }

        private void Update()
        {
            if (isMoving == false)
                return;

            time += Time.deltaTime;
            float progress = Mathf.Clamp01(time / duration);
            movedCamera.fieldOfView = Evaluate(startFieldOfView, endFieldOfView, fieldOfViewCurve, progress);
            orbitCamera.SetDistance(-Evaluate(startLocalZ, endLocalZ, localZCurve, progress));
            if (progress < 1f)
                return;

            isMoving = false;
            OnFinished?.Invoke();
        }

        private void TakeOver()
        {
            isTakingOver = true;
            isMoving = true;
            time = 0f;
            startFieldOfView = movedCamera.fieldOfView;
            startLocalZ = -orbitCamera.Distance;
            puzzleInput.enabled = false;
            // The fit would move the camera back every time the field of view changes.
            gridFit.enabled = false;
        }

        private void GiveBack()
        {
            if (isTakingOver == false)
                return;

            isTakingOver = false;
            isMoving = false;
            movedCamera.fieldOfView = startFieldOfView;
            orbitCamera.SetDistance(-startLocalZ);
            // Switched on again, the fit frames the grid that there is now.
            gridFit.enabled = true;
            puzzleInput.enabled = true;
        }

        private void GameFlow_OnStateChanged(GameState state)
        {
            if (state == GameState.Won)
            {
                TakeOver();
                return;
            }

            GiveBack();
        }

        private void OnDisable()
        {
            gameFlow.OnStateChanged -= GameFlow_OnStateChanged;
        }
    }
}
