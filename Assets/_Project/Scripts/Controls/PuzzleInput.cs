using Inktober2026.Cameras;
using Inktober2026.Puzzle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Inktober2026.Controls
{
    /// <summary>
    /// The only handler of the player's input in the puzzle. A quick press and release on a piece (a tap, or a left click)
    /// removes it, and one on the relic tries to take the relic. Dragging turns the camera, and what drags depends on the platform: in a web build it is the select action
    /// (the left mouse button, or a finger), elsewhere it is the orbit action (the right or the middle mouse button, or a finger).
    /// A press that lasts longer than <see cref="maxTapDuration"/>, or that moves, is not a tap.
    /// </summary>
    public class PuzzleInput : MonoBehaviour
    {
        [SerializeField]
        private PuzzleBoard board;

        [SerializeField]
        private PuzzleView view;

        [SerializeField]
        private OrbitCamera orbitCamera;

        [SerializeField]
        private Camera worldCamera;

        [Header("Actions")]
        [SerializeField]
        private InputActionReference selectAction;

        [SerializeField]
        private InputActionReference orbitAction;

        [SerializeField]
        private InputActionReference positionAction;

        [SerializeField]
        private InputActionReference deltaAction;

        [Tooltip("In the editor, drag to turn the camera the way the web build does.")]
        [SerializeField]
        private bool simulateWebInEditor;

        [Header("Tap")]
        [Tooltip("A press that lasts longer than this many seconds is not a tap.")]
        [SerializeField]
        private float maxTapDuration = 0.5f;

        [Tooltip("A pointer that moved more than this many pixels since the press is dragging, and it is not a tap.")]
        [SerializeField]
        private float dragThreshold = 12f;

        [Header("States")]
        [SerializeField]
        private bool isSelecting;

        [SerializeField]
        private bool isDragging;

        [Tooltip("The current press began on the interface, so the puzzle ignores it.")]
        [SerializeField]
        private bool isStartedOverUi;

        private float selectStartTime;
        private Vector2 selectStartPosition;

        private void Reset()
        {
            board = FindFirstObjectByType<PuzzleBoard>();
            view = FindFirstObjectByType<PuzzleView>();
            orbitCamera = FindFirstObjectByType<OrbitCamera>();
            worldCamera = Camera.main;
        }

        private void OnEnable()
        {
            selectAction.action.started += SelectAction_Started;
            selectAction.action.canceled += SelectAction_Canceled;
        }

        private void Update()
        {
            if (isSelecting && isDragging == false)
                isDragging = (positionAction.action.ReadValue<Vector2>() - selectStartPosition).magnitude > dragThreshold;

            if (DragToOrbitAction.action.IsPressed() == false || isStartedOverUi)
                return;

            // A press that can still be a tap (the left button in a web build, or a finger) turns the view only once it is dragging.
            if (isSelecting && isDragging == false)
                return;

            orbitCamera.Rotate(deltaAction.action.ReadValue<Vector2>());
        }

        private InputActionReference DragToOrbitAction => IsWebControls ? selectAction : orbitAction;

        private bool IsWebControls => Application.platform == RuntimePlatform.WebGLPlayer
            || (Application.isEditor && simulateWebInEditor);

        private void SelectAction_Started(InputAction.CallbackContext context)
        {
            // A press on a button of the interface belongs to the button, not to the puzzle.
            isStartedOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (isStartedOverUi)
                return;

            isSelecting = true;
            isDragging = false;
            selectStartTime = Time.unscaledTime;
            selectStartPosition = positionAction.action.ReadValue<Vector2>();
        }

        private void SelectAction_Canceled(InputAction.CallbackContext context)
        {
            if (isStartedOverUi)
            {
                isStartedOverUi = false;
                return;
            }

            bool isTap = isSelecting && isDragging == false && Time.unscaledTime - selectStartTime <= maxTapDuration;
            isSelecting = false;
            isDragging = false;
            if (isTap)
                Tap(positionAction.action.ReadValue<Vector2>());
        }

        private void Tap(Vector2 screenPosition)
        {
            if (board.Grid == null)
                return;

            var ray = worldCamera.ScreenPointToRay(screenPosition);
            if (view.TryPick(ray, board.Grid, out var piece, out bool hitsRelic))
            {
                board.TryRemove(piece);
                return;
            }

            if (hitsRelic)
                board.TryTakeRelic();
        }

        private void OnDisable()
        {
            selectAction.action.started -= SelectAction_Started;
            selectAction.action.canceled -= SelectAction_Canceled;
            isSelecting = false;
            isDragging = false;
            isStartedOverUi = false;
        }
    }
}
