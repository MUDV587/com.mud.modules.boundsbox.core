using UnityEngine;

using MUD.Modules.Box;
using MUD.Modules.Pointer;

namespace MUD.Modules.BoundsBox
{
    /// <summary>
    /// Runs <see cref="BoundsEditorController"/> from a pointer source and renders the edited bounds
    /// plus eight handles through box renderer backends.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/Bounds Box Driver")]
    public sealed class BoundsBoxDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MonoBehaviour inputSourceBehaviour;
        [SerializeField] private MonoBehaviour boundsRendererBehaviour;
        [SerializeField] private MonoBehaviour[] handleRendererBehaviours = new MonoBehaviour[8];

        [Header("Behavior")]
        [SerializeField] private Rect bounds = new Rect(100f, 100f, 200f, 120f);
        [SerializeField] private float handleSize = 8f;
        [SerializeField] private bool useDefaultStyles = true;
        [SerializeField] private BoxStyle boundsStyle;
        [SerializeField] private BoxStyle handleStyle;

        private static readonly Vector2[] HandleAnchors =
        {
            new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 0.5f),
        };

        private readonly BoundsEditorController _controller = new BoundsEditorController();
        private readonly IBoxRenderer[] _handles = new IBoxRenderer[8];
        private IPointerSource _input;
        private IBoxRenderer _boundsRenderer;

        public BoundsEditorController Controller => _controller;

        private void Awake()
        {
            _input ??= inputSourceBehaviour as IPointerSource;
            _boundsRenderer ??= boundsRendererBehaviour as IBoxRenderer;
            if (handleRendererBehaviours != null)
                for (int i = 0; i < _handles.Length && i < handleRendererBehaviours.Length; i++)
                    _handles[i] ??= handleRendererBehaviours[i] as IBoxRenderer;
        }

        private void OnEnable()
        {
            _controller.HandleSize = handleSize;
            _controller.Bounds = bounds;
            _controller.Changed += Push;
            _controller.Confirmed += Push;
            _controller.Cancelled += Push;

            if (useDefaultStyles)
            {
                boundsStyle = BoxStyle.DefaultScreen;
                handleStyle = BoxStyle.DefaultScreen;
                handleStyle.FillColor = Color.white;
                handleStyle.StrokeEnabled = false;
            }
            Push(bounds);
        }

        private void OnDisable()
        {
            _controller.Changed -= Push;
            _controller.Confirmed -= Push;
            _controller.Cancelled -= Push;
            if (_controller.IsEditing) _controller.Cancel();
            // Cancel() restores the pre-drag rect; keep the serialized copy in sync so
            // re-enabling the driver does not resurrect the half-edited bounds.
            bounds = _controller.Bounds;
            _boundsRenderer?.SetVisible(false);
            for (int i = 0; i < _handles.Length; i++) _handles[i]?.SetVisible(false);
        }

        private void Update()
        {
            if (_input != null && _input.TryGetPointer(out var pointer))
                _controller.Feed(pointer);
            else
                _controller.Feed(PointerSnapshot.None);
            bounds = _controller.Bounds;
        }

        public void SetInputSource(IPointerSource source) => _input = source;

        public void SetBounds(Rect rect)
        {
            bounds = rect;
            _controller.Bounds = rect;
            Push(rect);
        }

        private void Push(Rect rect)
        {
            bounds = rect;
            if (_boundsRenderer != null && _boundsRenderer.IsSupported)
                _boundsRenderer.Apply(Snapshot(rect, boundsStyle));

            // Draw handles with the same size the controller hit-tests against.
            float half = Mathf.Max(1f, _controller.HandleSize) * 0.5f;
            for (int i = 0; i < _handles.Length; i++)
            {
                var handle = _handles[i];
                if (handle == null || !handle.IsSupported) continue;
                var anchor = HandleAnchors[i];
                var center = new Vector2(rect.xMin + rect.width * anchor.x, rect.yMin + rect.height * anchor.y);
                handle.Apply(Snapshot(new Rect(center.x - half, center.y - half, half * 2f, half * 2f), handleStyle));
            }
        }

        private static BoxSnapshot Snapshot(Rect rect, in BoxStyle style)
            => new BoxSnapshot
            {
                Rect = new BoxRectData { State = BoxState.Confirmed, Space = BoxSpace.Screen, Rect = rect, PointerId = -1 },
                Style = style,
                Layering = BoxLayering.Default,
            };
    }
}
