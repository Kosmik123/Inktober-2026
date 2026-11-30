using Inktober2026.Game;
using Inktober2026.Puzzle;
using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Turns the relic around its Y axis. A relic that cannot be taken yet shakes (the curve gives the angle);
    /// the relic of a won round turns slowly and does not stop. A new round puts it back.
    /// It turns this object, which the <see cref="RelicView"/> keeps the relic under.
    /// </summary>
    public class RelicRotation : MonoBehaviour
    {
        [SerializeField]
        private GameFlow gameFlow;

        [SerializeField]
        private PuzzleBoard board;

        [Header("Blocked")]
        [Tooltip("The Y angle in degrees over the time of the shake, from 0 to 1.")]
        [SerializeField]
        private AnimationCurve shakeAngle = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.25f, 10f), new Keyframe(0.75f, -10f), new Keyframe(1f, 0f));

        [SerializeField, Min(0.01f)]
        private float shakeDuration = 0.4f;

        [Header("Won")]
        [Tooltip("Degrees per second.")]
        [SerializeField]
        private float spinSpeed = 30f;

        [Tooltip("Seconds the spin takes to reach its speed.")]
        [SerializeField, Min(0f)]
        private float spinUpDuration = 1f;

        [Header("States")]
        [SerializeField]
        private bool isShaking;

        [SerializeField]
        private bool isSpinning;

        [SerializeField]
        private float time;

        private Quaternion restRotation;
        private float spinAngle;

        private void Reset()
        {
            gameFlow = FindAnyObjectByType<GameFlow>();
            board = FindAnyObjectByType<PuzzleBoard>();
        }

        private void Awake()
        {
            restRotation = transform.localRotation;
        }

        private void OnEnable()
        {
            gameFlow.OnStateChanged += GameFlow_OnStateChanged;
            board.OnRelicBlocked += Shake;
        }

        public void Shake()
        {
            if (isSpinning)
                return;

            isShaking = true;
            time = 0f;
        }

        private void Update()
        {
            if (isSpinning)
            {
                Spin(Time.deltaTime);
                return;
            }

            if (isShaking == false)
                return;

            time += Time.deltaTime;
            isShaking = time < shakeDuration;
            Turn(isShaking ? shakeAngle.Evaluate(time / shakeDuration) : 0f);
        }

        private void Spin(float deltaTime)
        {
            time += deltaTime;
            float speedPart = spinUpDuration > 0f ? Mathf.Clamp01(time / spinUpDuration) : 1f;
            spinAngle = Mathf.Repeat(spinAngle + spinSpeed * speedPart * deltaTime, 360f);
            Turn(spinAngle);
        }

        private void Turn(float angle)
        {
            transform.localRotation = restRotation * Quaternion.Euler(0f, angle, 0f);
        }

        private void GameFlow_OnStateChanged(GameState state)
        {
            isShaking = false;
            isSpinning = state == GameState.Won;
            time = 0f;
            spinAngle = 0f;
            Turn(0f);
        }

        private void OnDisable()
        {
            gameFlow.OnStateChanged -= GameFlow_OnStateChanged;
            board.OnRelicBlocked -= Shake;
        }
    }
}
