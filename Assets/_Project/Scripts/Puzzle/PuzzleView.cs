using Bipolar.ProceduralMeshes;
using System.Collections.Generic;
using Inktober2026.Relic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// Shows the pieces of the <see cref="PuzzleBoard"/> as stones under this object: a stone for every cell of a piece,
    /// and a pointed one for its head. The stones are rigid; they only slide. A removed piece slides out of the grid along its own
    /// path, and a blocked piece bumps into what blocks it. The relic cell sits at the local origin of this object.
    /// </summary>
    public class PuzzleView : MonoBehaviour
    {
        /// <summary>Edge of a stone made by a default mesh, in cells. The rest of the cell is the gap to the neighbor.</summary>
        private const float DefaultStoneSize = 0.82f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");

        [SerializeField]
        private PuzzleBoard board;

        [SerializeField]
        private Material stoneMaterial;

        [Header("Meshes")]
        [Tooltip("Mesh of a stone that is not the head. Stays empty to get a default body block.")]
        [SerializeField]
        private ProceduralMesh blockMesh;

        [Tooltip("Mesh of the head; it must point along +Z. Stays empty to get a default head.")]
        [SerializeField]
        private ProceduralMesh headMesh;

        [Header("Joints")]
        [Tooltip("Mesh of the ball between two stones of a piece, 1 cell across. Stays empty to get a faceted ball.")]
        [SerializeField]
        private ProceduralMesh jointMesh;

        [Tooltip("Diameter of a joint, in cells. Zero shows no joints. Applied when a grid is shown.")]
        [SerializeField, Range(0f, 1f)]
        private float jointSize = 0.45f;

        [Header("Jitter")]
        [Tooltip("How far a body stone can lie from the center of its cell, in cells: a random point inside a ball of this radius. "
            + "The head stays centered. Applied when a grid is shown.")]
        [SerializeField, Range(0f, 0.3f)]
        private float positionJitter = 0.05f;

        [Header("Colors")]
        [SerializeField]
        private Color stoneColor = new Color(0.55f, 0.55f, 0.54f);

        [Tooltip("The tint of a piece is one of these, washed out toward the stone color.")]
        [SerializeField]
        private Color[] tints =
        {
            new Color(0.80f, 0.42f, 0.30f),
            new Color(0.25f, 0.68f, 0.64f),
            new Color(0.80f, 0.64f, 0.32f),
            new Color(0.48f, 0.64f, 0.45f),
            new Color(0.42f, 0.50f, 0.68f),
            new Color(0.70f, 0.50f, 0.58f),
        };

        [Range(0f, 1f)]
        [SerializeField]
        private float tintStrength = 0.45f;

        [Tooltip("How much the brightness of a single stone differs from the rest of its piece.")]
        [Range(0f, 0.3f)]
        [SerializeField]
        private float brightnessVariation = 0.08f;

        [Header("Motion")]
        [Tooltip("How many cells a removed piece travels in a second.")]
        [SerializeField]
        private float slideSpeed = 10f;

        [Tooltip("How many cells beyond the edge of the grid a removed piece flies before it disappears.")]
        [SerializeField, Min(0)]
        private int flyAwayDistance = 20;

        [Tooltip("A removed piece dissolves over this many of the last cells of its flight. Zero makes it vanish at once.")]
        [SerializeField, Min(0f)]
        private float fadeDistance = 12f;

        [Tooltip("Draws the dissolving stones: it takes the values of the stone material and drops a growing share of the pixels.")]
        [SerializeField]
        private Shader fadeShader;

        [Tooltip("What a blocked piece does: moves up to what blocks it, or only nudges.")]
        [SerializeField]
        private BumpMode bumpMode = BumpMode.ToObstacle;

        [Tooltip("How far a blocked piece moves in the Nudge mode, in cells. In the ToObstacle mode it is also used by a piece that touches what blocks it.")]
        [SerializeField]
        private float nudgeDistance = 0.1f;

        [Tooltip("How many cells a blocked piece travels in a second in the ToObstacle mode.")]
        [SerializeField]
        private float bumpSpeed = 8f;

        [Tooltip("The shortest time a blocked piece takes to go out and back, in seconds.")]
        [SerializeField]
        private float bumpDuration = 0.2f;

        private readonly Dictionary<ArrowPiece, GameObject> pieceObjects = new Dictionary<ArrowPiece, GameObject>();
        private readonly Dictionary<ArrowPiece, PieceMotion> bumps = new Dictionary<ArrowPiece, PieceMotion>();
        private readonly List<SlidingPiece> slides = new List<SlidingPiece>();
        private readonly List<ArrowPiece> finishedBumps = new List<ArrowPiece>();
        private ArrowGrid grid;
        private MaterialPropertyBlock propertyBlock;
        private BodyBlockProceduralMesh defaultBlockMesh;
        private HeadProceduralMesh defaultHeadMesh;
        private SphereProceduralMesh defaultJointMesh;
        private Material fadeMaterial;

        private void Reset()
        {
            board = FindAnyObjectByType<PuzzleBoard>();
        }

        private void OnEnable()
        {
            board.OnGridCreated += Show;
            board.OnPieceRemoved += SlideOut;
            board.OnRemovalBlocked += Bump;
        }

        private void Update()
        {
            AdvanceSlides();
            AdvanceBumps();
        }

        private ProceduralMesh DefaultBlockMesh
        {
            get
            {
                if (defaultBlockMesh == null)
                {
                    defaultBlockMesh = ScriptableObject.CreateInstance<BodyBlockProceduralMesh>();
                    defaultBlockMesh.BaseWidth = DefaultStoneSize;
                }

                return defaultBlockMesh;
            }
        }

        private ProceduralMesh DefaultHeadMesh
        {
            get
            {
                if (defaultHeadMesh == null)
                {
                    defaultHeadMesh = ScriptableObject.CreateInstance<HeadProceduralMesh>();
                    defaultHeadMesh.BaseWidth = DefaultStoneSize;
                    defaultHeadMesh.Length = DefaultStoneSize;
                }

                return defaultHeadMesh;
            }
        }

        private ProceduralMesh DefaultJointMesh
        {
            get
            {
                if (defaultJointMesh == null)
                    defaultJointMesh = ScriptableObject.CreateInstance<SphereProceduralMesh>();

                return defaultJointMesh;
            }
        }

        public BumpMode BumpMode
        {
            get => bumpMode;
            set => bumpMode = value;
        }

        public GameObject GetPieceObject(ArrowPiece piece)
        {
            return pieceObjects.TryGetValue(piece, out var pieceObject) ? pieceObject : null;
        }

        /// <summary>Replaces the pieces shown with the ones of the grid.</summary>
        public void Show(ArrowGrid newGrid)
        {
            Clear();
            grid = newGrid;
            propertyBlock ??= new MaterialPropertyBlock();
            var blockSource = (blockMesh ? blockMesh : DefaultBlockMesh).SharedMesh;
            var headSource = (headMesh ? headMesh : DefaultHeadMesh).SharedMesh;
            var jointSource = (jointMesh ? jointMesh : DefaultJointMesh).SharedMesh;

            var offset = -(Vector3)grid.RelicCell;
            for (int i = 0; i < grid.Pieces.Count; i++)
            {
                var piece = grid.Pieces[i];
                var pieceObject = new GameObject($"Piece {i}");
                pieceObject.transform.SetParent(transform, false);
                pieceObject.transform.localPosition = offset;

                var tint = Color.Lerp(stoneColor, tints[i % tints.Length], tintStrength);
                var shifts = CreateShifts(piece.Cells.Count);
                for (int j = 0; j < piece.Cells.Count; j++)
                {
                    bool isHead = j == piece.Cells.Count - 1;
                    var stoneRenderer = CreatePart(pieceObject.transform, isHead ? headSource : blockSource, isHead ? "Head" : $"Stone {j}", shifts[j]);
                    var stone = stoneRenderer.transform.parent;
                    stone.localPosition = (Vector3)piece.Cells[j];
                    if (isHead)
                        stone.localRotation = Quaternion.FromToRotation(Vector3.forward, (Vector3)piece.Direction);

                    SetColor(stoneRenderer, tint, i, j);
                }

                // The joints come after all the stones, so that child number j stays the stone of the cell j.
                if (jointSize > 0f)
                    CreateJoints(piece, pieceObject.transform, jointSource, tint, shifts);

                pieceObjects.Add(piece, pieceObject);
            }
        }

        public void Clear()
        {
            foreach (var pieceObject in pieceObjects.Values)
                DestroyObject(pieceObject);

            foreach (var slide in slides)
                DestroyObject(slide.PieceObject);

            pieceObjects.Clear();
            slides.Clear();
            bumps.Clear();
        }

        /// <summary>Finds the piece of the grid that a ray in the world hits first, through the cells of the grid.</summary>
        public bool TryPick(Ray worldRay, ArrowGrid pickedGrid, out ArrowPiece piece, out bool hitsRelic)
        {
            var origin = transform.InverseTransformPoint(worldRay.origin) + (Vector3)pickedGrid.RelicCell;
            var direction = transform.InverseTransformDirection(worldRay.direction);
            return pickedGrid.TryRaycast(origin, direction, out piece, out hitsRelic);
        }

        /// <summary>Takes the object of the piece away at once.</summary>
        public void Remove(ArrowPiece piece)
        {
            bumps.Remove(piece);
            if (pieceObjects.Remove(piece, out var pieceObject) == false)
                return;

            DestroyObject(pieceObject);
        }

        /// <summary>Sends the piece out of the grid along its own path; its object is destroyed when the last stone is out.</summary>
        public void SlideOut(ArrowPiece piece)
        {
            bumps.Remove(piece);
            if (pieceObjects.Remove(piece, out var pieceObject) == false)
                return;

            var path = new PiecePath(piece, grid.Size, flyAwayDistance);
            int stonesCount = piece.Cells.Count;
            var motion = PieceMotion.CreateSlide(path, GetParts(pieceObject, 0, stonesCount), slideSpeed, GetJoints(pieceObject, stonesCount));
            // Taken now, while every part is switched on.
            var renderers = pieceObject.GetComponentsInChildren<MeshRenderer>();
            slides.Add(new SlidingPiece(pieceObject, motion, path, renderers, stonesCount));
        }

        /// <summary>
        /// Pushes the piece toward what blocks it and back: up to the obstacle in the <see cref="BumpMode.ToObstacle"/> mode,
        /// and by <see cref="nudgeDistance"/> in the <see cref="BumpMode.Nudge"/> mode.
        /// </summary>
        public void Bump(ArrowPiece piece)
        {
            if (pieceObjects.TryGetValue(piece, out var pieceObject) == false)
                return;

            if (bumps.TryGetValue(piece, out var running))
                running.Advance(float.MaxValue);

            var path = new PiecePath(piece, grid.Size);
            int freeCells = CountFreeCellsAhead(piece);
            float distance = bumpMode == BumpMode.ToObstacle && freeCells > 0 ? freeCells : nudgeDistance;
            float duration = Mathf.Max(bumpDuration, 2f * distance / bumpSpeed);
            int stonesCount = piece.Cells.Count;
            bumps[piece] = PieceMotion.CreateBump(path, GetParts(pieceObject, 0, stonesCount), distance, duration, GetJoints(pieceObject, stonesCount));
        }

        private int CountFreeCellsAhead(ArrowPiece piece)
        {
            int count = 0;
            var cell = piece.Head + piece.Direction;
            while (grid.IsInside(cell) && grid.IsEmpty(cell))
            {
                count++;
                cell += piece.Direction;
            }

            return count;
        }

        /// <summary>
        /// Makes an object that stands on the path of the piece, with a child that shows the mesh away from it by the shift.
        /// The motion moves only the parent, so the shift stays while the piece slides.
        /// </summary>
        private MeshRenderer CreatePart(Transform parent, Mesh mesh, string partName, Vector3 shift)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(parent, false);

            var visual = new GameObject("Mesh");
            visual.transform.SetParent(part.transform, false);
            visual.transform.localPosition = shift;
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;

            var partRenderer = visual.AddComponent<MeshRenderer>();
            partRenderer.sharedMaterial = stoneMaterial;
            return partRenderer;
        }

        /// <summary>A random shift for every body stone of a piece; the last one, the head, gets none.</summary>
        private Vector3[] CreateShifts(int stonesCount)
        {
            var shifts = new Vector3[stonesCount];
            for (int i = 0; i < stonesCount - 1; i++)
                shifts[i] = Random.insideUnitSphere * positionJitter;

            return shifts;
        }

        private void CreateJoints(ArrowPiece piece, Transform parent, Mesh mesh, Color tint, Vector3[] stoneShifts)
        {
            for (int i = 0; i < piece.Cells.Count - 1; i++)
            {
                // The joint stays halfway between its two stones, wherever they lie.
                var jointRenderer = CreatePart(parent, mesh, $"Joint {i}", (stoneShifts[i] + stoneShifts[i + 1]) * 0.5f);
                jointRenderer.transform.localScale = Vector3.one * jointSize;
                jointRenderer.transform.parent.localPosition = (Vector3)(piece.Cells[i] + piece.Cells[i + 1]) * 0.5f;
                ApplyColor(jointRenderer, tint);
            }
        }

        private void ApplyColor(MeshRenderer meshRenderer, Color color)
        {
            propertyBlock.SetColor(BaseColorId, color);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        private void SetColor(MeshRenderer meshRenderer, Color tint, int pieceIndex, int stoneIndex)
        {
            // A fixed pseudo-random shade per stone, so a new round looks the same on every machine.
            float noise = Mathf.Repeat(Mathf.Sin(pieceIndex * 12.9898f + stoneIndex * 78.233f) * 43758.5453f, 1f) * 2f - 1f;
            var shade = tint * (1f + noise * brightnessVariation);
            shade.a = 1f;
            ApplyColor(meshRenderer, shade);
        }

        private static Transform[] GetJoints(GameObject pieceObject, int stonesCount)
        {
            return GetParts(pieceObject, stonesCount, pieceObject.transform.childCount - stonesCount);
        }

        private static Transform[] GetParts(GameObject pieceObject, int firstChild, int count)
        {
            var parts = new Transform[count];
            for (int i = 0; i < count; i++)
                parts[i] = pieceObject.transform.GetChild(firstChild + i);

            return parts;
        }

        private void AdvanceSlides()
        {
            for (int i = slides.Count - 1; i >= 0; i--)
            {
                slides[i].Motion.Advance(Time.deltaTime);
                if (slides[i].Motion.IsFinished == false)
                {
                    Fade(slides[i]);
                    continue;
                }

                DestroyObject(slides[i].PieceObject);
                slides.RemoveAt(i);
            }
        }

        private void Fade(SlidingPiece slide)
        {
            if (fadeShader == null || stoneMaterial == null)
                return;

            for (int i = 0; i < slide.Renderers.Length; i++)
            {
                // The stones come first, then the joints, which ride half a cell ahead of the stone with the same number.
                float place = i < slide.StonesCount ? i : i - slide.StonesCount + 0.5f;
                float visibility = PieceMotion.CalculateVisibility(place + slide.Motion.Offset, slide.Path.EndIndex, fadeDistance);
                if (visibility >= 1f)
                    continue;

                var partRenderer = slide.Renderers[i];
                if (partRenderer.sharedMaterial != FadeMaterial)
                {
                    // Only the dissolving stones pay for the dropped pixels; the grid keeps its own material.
                    partRenderer.sharedMaterial = FadeMaterial;
                    partRenderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                partRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(VisibilityId, visibility);
                partRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private Material FadeMaterial
        {
            get
            {
                if (fadeMaterial == null)
                {
                    fadeMaterial = new Material(fadeShader) { name = $"{stoneMaterial.name} (Fading)" };
                    fadeMaterial.CopyPropertiesFromMaterial(stoneMaterial);
                }

                return fadeMaterial;
            }
        }

        private void AdvanceBumps()
        {
            if (bumps.Count == 0)
                return;

            finishedBumps.Clear();
            foreach (var pair in bumps)
            {
                pair.Value.Advance(Time.deltaTime);
                if (pair.Value.IsFinished)
                    finishedBumps.Add(pair.Key);
            }

            foreach (var piece in finishedBumps)
                bumps.Remove(piece);
        }

        private static void DestroyObject(GameObject pieceObject)
        {
            if (pieceObject == null)
                return;

            if (Application.isPlaying)
                Destroy(pieceObject);
            else
                DestroyImmediate(pieceObject);
        }

        private static void DestroyAsset(Object asset)
        {
            if (asset == null)
                return;

            if (Application.isPlaying)
                Destroy(asset);
            else
                DestroyImmediate(asset);
        }

        private void OnDisable()
        {
            board.OnGridCreated -= Show;
            board.OnPieceRemoved -= SlideOut;
            board.OnRemovalBlocked -= Bump;
        }

        private void OnDestroy()
        {
            DestroyAsset(defaultBlockMesh);
            DestroyAsset(defaultHeadMesh);
            DestroyAsset(defaultJointMesh);
            DestroyAsset(fadeMaterial);
        }

        private readonly struct SlidingPiece
        {
            public SlidingPiece(GameObject pieceObject, PieceMotion motion, PiecePath path, MeshRenderer[] renderers, int stonesCount)
            {
                PieceObject = pieceObject;
                Motion = motion;
                Path = path;
                Renderers = renderers;
                StonesCount = stonesCount;
            }

            public PiecePath Path { get; }

            public MeshRenderer[] Renderers { get; }

            public int StonesCount { get; }

            public GameObject PieceObject { get; }

            public PieceMotion Motion { get; }
        }
    }
}
