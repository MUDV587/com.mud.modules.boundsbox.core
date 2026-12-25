using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MUD.Modules.Box;
using MUD.Modules.Pointer;
using MUD.Modules.Pointer.Input.Legacy;
using MUD.Modules.Pointer.Input.InputSystem;
using MUD.Modules.BoundsBox;
using MUD.Modules.Box.Renderer.UIToolkit;

namespace MUD.Modules.BoundsBox.Samples
{
    /// <summary>
    /// Multi-region bounds editing demo (UIToolkit backend). Four regions are instantiated once from
    /// <see cref="regionPrefab"/> under <see cref="regionRoot"/>; hovering an edge or corner
    /// highlights it, dragging resizes it (Shift keeps aspect, Alt resizes from center).
    /// The uGUI panel edits the active region's rect, shared style, input source, snap and handle size.
    ///
    /// Initialization order: Awake validates the serialized wiring and builds the region renderers;
    /// OnEnable resets the rects and subscribes to the editor controller; OnDisable unsubscribes and
    /// cancels any in-flight edit; OnDestroy destroys the generated region objects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoundsDemoUIToolkit : MonoBehaviour
    {
        static readonly Color Panel2 = new Color(0.945f, 0.953f, 0.961f);
        static readonly Color TextMain = new Color(0.067f, 0.094f, 0.110f);
        static readonly Color Accent = new Color(0.275f, 0.655f, 0.345f);
        static readonly Color HoverColor = new Color(0.20f, 0.70f, 1f);
        static readonly Color EditColor = new Color(0.95f, 0.60f, 0.10f);

        static readonly Color[] Swatches =
        {
            new Color(0.27f, 0.65f, 0.35f), new Color(0.20f, 0.70f, 1.00f), new Color(0.90f, 0.30f, 0.30f),
            new Color(0.95f, 0.75f, 0.20f), new Color(0.95f, 0.95f, 0.95f), new Color(0.10f, 0.12f, 0.14f),
        };

        [Serializable] public sealed class Region
        {
            [Tooltip("区域矩形（屏幕像素，原点在左下角）。")]
            public Rect rect;
        }

        [Serializable] public sealed class Row
        {
            public string key;
            public Button[] options;
            public Button minus, plus;
            public TMP_Text value;
            public Slider slider;
        }

        [Header("Scene wiring")]
        [Tooltip("区域预制体资源（BoundsRegion_UIToolkit.prefab），按 Regions 数量实例化。")]
        [SerializeField] GameObject regionPrefab;
        [Tooltip("运行时生成的区域父节点（Gameplay/BoundsRegions），便于统一清理。")]
        [SerializeField] Transform regionRoot;
        [Tooltip("相机引用（Main Camera），用于屏幕↔世界投影与渲染器配置。")]
        [SerializeField] Camera targetCamera;
        [Tooltip("UI Toolkit 渲染目标 UIDocument（Main Camera 上），运行时注入到生成的渲染器。")]
        [SerializeField] UnityEngine.UIElements.UIDocument uiDocument;
        [Tooltip("可编辑区域列表（4 个，屏幕像素坐标，原点在左下角）。")]
        [SerializeField] Region[] regions;
        [Tooltip("参数面板的行列表（场景中静态搭建，键名对应 BindRow 分支）。")]
        [SerializeField] Row[] rows;
        [Tooltip("状态文本（面板底部），显示激活区域、输入模式与最近事件。")]
        [SerializeField] TMP_Text stats;
        [Tooltip("吸附步长（像素）；0 表示不吸附。")]
        [SerializeField] float snapStep;
        [Tooltip("边缘命中带宽度（像素，1..64）。")]
        [SerializeField] float handleSize = 8f;
        [Tooltip("区域最小宽高（像素）。")]
        [SerializeField] float minSize = 16f;
        [Tooltip("是否以 Input System 模式启动（可在面板或按 Tab 切换）。")]
        [SerializeField] bool useInputSystem;

        [Header("Shared style")]
        [Tooltip("描边宽度、虚线线长/间隔、动画速度、圆角半径与描边内缩偏移（单位随空间变化）。")]
        [SerializeField] float strokeW = 2f, dash = 8f, gap = 4f, speed = 24f, cornerRadius = 0f, strokeOffset = 0f;
        [Tooltip("填充颜色（alpha 为 0 时关闭填充）。")]
        [SerializeField] Color fillColor = new Color(0.27f, 0.65f, 0.35f, 0.12f);
        [Tooltip("描边颜色（alpha 为 0 时关闭描边）。")]
        [SerializeField] Color strokeColor = new Color(0.16f, 0.49f, 0.23f, 1f);
        [Tooltip("填充 / 描边 / 虚线动画开关。")]
        [SerializeField] bool fillOn = true, strokeOn = true, anim = false;
        [Tooltip("线型（0 实线、1 虚线、2 点线）、虚线端点形状（0 Basic、1 Rounded）、填充/描边排序层。")]
        [SerializeField] int line = 0, dashShape = 0, fillOrder = -1, outlineOrder = 1;

        readonly BoundsEditorController _controller = new BoundsEditorController();
        IBoxRenderer[] _renderers;
        GameObject[] _regionObjects;
        Rect[] _rects;
        int _activeIndex = -1;
        int _hoverIndex = -1;
        LegacySelectionBoxInputSource _legacy;
        InputSystemSelectionBoxInputSource _inputSystem;
        string _lastEvent = "none";

        IPointerSource CurrentSource => useInputSystem ? (IPointerSource)_inputSystem : _legacy;

        void Awake()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }
            BuildRegions();
            foreach (var row in rows) BindRow(row);
        }

        void OnEnable()
        {
            if (_renderers == null) return; // Awake 校验失败，错误已输出。
            _rects = regions.Select(r => r.rect).ToArray();
            _activeIndex = -1;
            _hoverIndex = -1;
            _lastEvent = "none";
            _legacy = new LegacySelectionBoxInputSource();
            _inputSystem = new InputSystemSelectionBoxInputSource();
            _controller.HandleSize = handleSize;
            _controller.SnapStep = snapStep;
            _controller.MinSize = minSize;
            _controller.Changed += OnChanged;
            _controller.Confirmed += OnConfirmed;
            _controller.Cancelled += OnCancelled;
            Draw();
        }

        void OnDisable()
        {
            _controller.Changed -= OnChanged;
            _controller.Confirmed -= OnConfirmed;
            _controller.Cancelled -= OnCancelled;
            if (_controller.IsEditing) _controller.Feed(PointerSnapshot.None);
            _activeIndex = -1;
            _hoverIndex = -1;
        }

        void OnDestroy()
        {
            DestroyRegions();
        }

        bool ValidateReferences()
        {
            bool ok = true;
            if (regionPrefab == null) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] regionPrefab is not assigned.", this); ok = false; }
            if (regionRoot == null) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] regionRoot is not assigned (Gameplay/BoundsRegions).", this); ok = false; }
            if (targetCamera == null) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] targetCamera is not assigned (Main Camera).", this); ok = false; }
            if (regions == null || regions.Length == 0) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] regions is empty; at least one region is required.", this); ok = false; }
            if (rows == null || rows.Length == 0) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] rows is empty; the control panel is not wired.", this); ok = false; }
            else foreach (var row in rows) if (row == null || string.IsNullOrEmpty(row.key)) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] rows contains an empty entry.", this); ok = false; }
            if (stats == null) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] stats is not assigned.", this); ok = false; }
            if (uiDocument == null) { Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] uiDocument is not assigned (Main Camera).", this); ok = false; }
            return ok;
        }

        void BuildRegions()
        {
            int count = regions.Length;
            _renderers = new IBoxRenderer[count];
            _regionObjects = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                var go = Instantiate(regionPrefab, regionRoot);
                go.name = regionPrefab.name + "_" + i;
                go.SetActive(true);
                var renderer = go.GetComponent(typeof(IBoxRenderer)) as IBoxRenderer;
                if (renderer == null) renderer = go.GetComponentInChildren(typeof(IBoxRenderer)) as IBoxRenderer;
                if (renderer == null)
                {
                    Debug.LogError($"[{nameof(BoundsDemoUIToolkit)}] prefab '{regionPrefab.name}' has no IBoxRenderer component.", go);
                    continue;
                }
                ConfigureRenderer(renderer);
                renderer.SetVisible(false);
                _renderers[i] = renderer;
                _regionObjects[i] = go;
            }
        }

        void ConfigureRenderer(IBoxRenderer renderer)
        {
            if (renderer is IWorldRectCapable world) world.ConfigureWorld(targetCamera, 0f);
            if (renderer is UIToolkitSelectionBoxRenderer toolkit) toolkit.ConfigureDocument(uiDocument);
        }

        void DestroyRegions()
        {
            if (_regionObjects == null) return;
            for (int i = 0; i < _regionObjects.Length; i++)
            {
                if (_regionObjects[i] != null) Destroy(_regionObjects[i]);
                _regionObjects[i] = null;
            }
            _regionObjects = null;
            _renderers = null;
        }

        void Update()
        {
            var source = CurrentSource;
            if (source == null || _rects == null) return;

            if (UnityEngine.Input.GetKeyDown(KeyCode.Tab)) ToggleInput();
            _controller.SnapStep = snapStep;
            _controller.HandleSize = handleSize;
            _controller.MinSize = minSize;

            if (!source.TryGetPointer(out var pointer) || !pointer.IsPresent)
            {
                if (_controller.IsEditing || _hoverIndex != -1)
                {
                    // A lost pointer must cancel an in-flight edit instead of freezing it.
                    _controller.Feed(PointerSnapshot.None);
                    _hoverIndex = -1;
                    Draw();
                }
                return;
            }

            if (_controller.IsEditing)
            {
                _controller.Feed(pointer);
                Draw();
                return;
            }

            bool overPanel = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            _hoverIndex = overPanel ? -1 : HitRegion(pointer.ScreenPosition);
            if (!overPanel && pointer.IsDown && _hoverIndex >= 0)
            {
                _activeIndex = _hoverIndex;
                _controller.Bounds = _rects[_activeIndex];
                _controller.Feed(pointer);
                _lastEvent = "edit " + RegionName(_activeIndex);
            }
            Draw();
        }

        void OnChanged(Rect rect)
        {
            if (_activeIndex < 0) return;
            _rects[_activeIndex] = rect;
        }

        void OnConfirmed(Rect rect)
        {
            if (_activeIndex >= 0) _rects[_activeIndex] = rect;
            _lastEvent = "confirmed " + RegionName(_activeIndex);
        }

        void OnCancelled(Rect rect)
        {
            if (_activeIndex >= 0) _rects[_activeIndex] = rect;
            _lastEvent = "cancelled " + RegionName(_activeIndex);
        }

        /// <summary>Topmost region whose edge band or interior contains the point, -1 if none.</summary>
        int HitRegion(Vector2 p)
        {
            float h = Mathf.Max(1f, handleSize);
            for (int i = _rects.Length - 1; i >= 0; i--)
            {
                var b = _rects[i];
                if (p.x < b.xMin - h || p.x > b.xMax + h || p.y < b.yMin - h || p.y > b.yMax + h) continue;
                if (Mathf.Abs(p.x - b.xMin) <= h || Mathf.Abs(p.x - b.xMax) <= h || Mathf.Abs(p.y - b.yMin) <= h || Mathf.Abs(p.y - b.yMax) <= h)
                    return i;
            }
            for (int i = _rects.Length - 1; i >= 0; i--)
                if (_rects[i].Contains(p)) return i;
            return -1;
        }

        IBoxRenderer RegionRenderer(int i) => (_renderers != null && i >= 0 && i < _renderers.Length) ? _renderers[i] : null;

        void Draw()
        {
            for (int i = 0; i < _rects.Length; i++)
            {
                RegionRenderer(i)?.Apply(new BoxSnapshot
                {
                    Rect = new BoxRectData { State = BoxState.Confirmed, Space = BoxSpace.Screen, Rect = _rects[i], PointerId = -1 },
                    Style = StyleFor(i),
                    Layering = BoxLayering.SplitByOrder(0, fillOrder, outlineOrder),
                });
            }
            UpdateStats();
        }

        BoxStyle BaseStyle()
        {
            var style = BoxStyle.DefaultScreen;
            style.FillEnabled = fillOn && fillColor.a > 0.001f;
            style.FillColor = fillColor;
            style.StrokeEnabled = strokeOn && strokeColor.a > 0.001f;
            style.StrokeColor = strokeColor;
            style.StrokeWidth = strokeW;
            style.StrokeSpace = StrokeSpace.ScreenPixels;
            style.LineMode = (BoxLineMode)line;
            style.DashLength = dash; style.GapLength = gap;
            style.DashAnimated = anim; style.DashSpeed = speed;
            style.DashDirection = 1f; style.DashTimeSource = DashTimeSource.UnscaledDeltaTime;
            style.CornerRadius = cornerRadius;
            style.StrokeOffset = strokeOffset;
            style.DashShape = (DashShape)dashShape;
            return style;
        }

        BoxStyle StyleFor(int i)
        {
            var style = BaseStyle();
            if (i == _activeIndex && _controller.IsEditing)
            {
                style.FillColor = new Color(EditColor.r, EditColor.g, EditColor.b, 0.18f);
                style.StrokeColor = EditColor;
                style.StrokeWidth = Mathf.Max(style.StrokeWidth, 3f);
            }
            else if (i == _hoverIndex)
            {
                style.StrokeColor = HoverColor;
                style.StrokeWidth = Mathf.Max(style.StrokeWidth, 3f);
            }
            return style;
        }

        void BindRow(Row row)
        {
            switch (row.key)
            {
                case "Input":
                    row.options[0].onClick.AddListener(() => SetInputSystem(false));
                    row.options[1].onClick.AddListener(() => SetInputSystem(true));
                    break;
                case "Fill":
                    row.options[0].onClick.AddListener(() => { fillOn = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { fillOn = true; Apply(); });
                    break;
                case "Stroke":
                    row.options[0].onClick.AddListener(() => { strokeOn = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { strokeOn = true; Apply(); });
                    break;
                case "Style":
                    for (int i = 0; i < row.options.Length; i++) { int v = i; row.options[i].onClick.AddListener(() => { line = v; Apply(); }); }
                    break;
                case "Animate":
                    row.options[0].onClick.AddListener(() => { anim = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { anim = true; Apply(); });
                    break;
                case "Actions":
                    row.options[0].onClick.AddListener(() => { ResetDefaults(); Apply(); });
                    break;
                case "FillColor":
                    for (int i = 0; i < row.options.Length && i < Swatches.Length; i++)
                    {
                        int v = i;
                        row.options[i].onClick.AddListener(() => { fillColor = new Color(Swatches[v].r, Swatches[v].g, Swatches[v].b, fillColor.a); Apply(); });
                    }
                    break;
                case "StrokeColor":
                    for (int i = 0; i < row.options.Length && i < Swatches.Length; i++)
                    {
                        int v = i;
                        row.options[i].onClick.AddListener(() => { strokeColor = new Color(Swatches[v].r, Swatches[v].g, Swatches[v].b, strokeColor.a); Apply(); });
                    }
                    break;
                case "FillAlpha":
                    row.slider.onValueChanged.AddListener(v => { fillColor.a = v; Apply(); });
                    break;
                case "StrokeAlpha":
                    row.slider.onValueChanged.AddListener(v => { strokeColor.a = v; Apply(); });
                    break;
                case "StrokeWidth": BindNumeric(row, () => strokeW, v => strokeW = Mathf.Max(0.001f, v), () => 0.5f); break;
                case "Radius": BindNumeric(row, () => cornerRadius, v => cornerRadius = Mathf.Max(0f, v), () => 1f); break;
                case "Offset": BindNumeric(row, () => strokeOffset, v => strokeOffset = v, () => 1f); break;
                case "Caps":
                    row.options[0].onClick.AddListener(() => { dashShape = 0; Apply(); });
                    row.options[1].onClick.AddListener(() => { dashShape = 1; Apply(); });
                    break;
                case "Dash": BindNumeric(row, () => dash, v => dash = Mathf.Max(0.001f, v), () => 1f); break;
                case "Gap": BindNumeric(row, () => gap, v => gap = Mathf.Max(0.001f, v), () => 1f); break;
                case "Speed": BindNumeric(row, () => speed, v => speed = v, () => 1f); break;
                case "FillOrder": BindNumeric(row, () => fillOrder, v => fillOrder = Mathf.RoundToInt(v), () => 1f); break;
                case "OutlineOrder": BindNumeric(row, () => outlineOrder, v => outlineOrder = Mathf.RoundToInt(v), () => 1f); break;
                case "Snap":
                    BindNumeric(row, () => snapStep, v => snapStep = Mathf.Clamp(v, 0f, 100f), () => 1f);
                    break;
                case "HandleSize":
                    BindNumeric(row, () => handleSize, v => handleSize = Mathf.Clamp(v, 1f, 64f), () => 1f);
                    break;
                case "X": BindNumeric(row, () => TargetRect.x, v => { var r = TargetRect; r.x = v; SetTargetRect(r); }, () => 10f); break;
                case "Y": BindNumeric(row, () => TargetRect.y, v => { var r = TargetRect; r.y = v; SetTargetRect(r); }, () => 10f); break;
                case "Width": BindNumeric(row, () => TargetRect.width, v => { var r = TargetRect; r.width = v; SetTargetRect(r); }, () => 10f); break;
                case "Height": BindNumeric(row, () => TargetRect.height, v => { var r = TargetRect; r.height = v; SetTargetRect(r); }, () => 10f); break;
                case "Clear":
                    row.options[0].onClick.AddListener(() => { ClearRegions(); Apply(); });
                    break;
            }
        }

        void BindNumeric(Row row, Func<float> get, Action<float> set, Func<float> step)
        {
            row.minus.onClick.AddListener(() => { set(get() - step()); Apply(); });
            row.plus.onClick.AddListener(() => { set(get() + step()); Apply(); });
        }

        /// <summary>Region edited by the panel rect rows: the last region touched on screen, else region A.</summary>
        int TargetIndex => (_rects != null && _activeIndex >= 0 && _activeIndex < _rects.Length) ? _activeIndex : 0;

        Rect TargetRect => (_rects != null && _rects.Length > 0) ? _rects[TargetIndex] : default;

        void SetTargetRect(Rect rect)
        {
            if (_rects == null || _rects.Length == 0) return;
            int index = TargetIndex;
            rect.width = Mathf.Max(minSize, rect.width);
            rect.height = Mathf.Max(minSize, rect.height);
            _rects[index] = rect;
            _activeIndex = index;
            _lastEvent = "panel " + RegionName(index);
        }

        void ClearRegions()
        {
            if (_rects == null || regions == null) return;
            for (int i = 0; i < _rects.Length && i < regions.Length; i++) _rects[i] = regions[i].rect;
            _activeIndex = -1;
            _hoverIndex = -1;
            _lastEvent = "cleared";
        }

        void Apply()
        {
            _controller.SnapStep = snapStep;
            _controller.HandleSize = handleSize;
            _controller.MinSize = minSize;
            Draw();
        }

        void UpdateStats()
        {
            if (stats != null)
            {
                string active = _activeIndex >= 0 ? RegionName(_activeIndex) + " " + _rects[_activeIndex] : "-";
                string hover = _hoverIndex >= 0 ? RegionName(_hoverIndex) : "-";
                stats.text = $"Active: {active}\nHover: {hover}  Handle: {handleSize:0.#}  Snap: {snapStep:0.#}\nInput: {(useInputSystem ? "InputSystem" : "Legacy")}  Shift: keep aspect  Alt: from center\nLast: {_lastEvent}";
            }

            foreach (var row in rows)
            {
                if (row.value != null)
                    row.value.text = row.key switch
                    {
                        "StrokeWidth" => strokeW.ToString("0.###"), "Dash" => dash.ToString("0.###"),
                        "Gap" => gap.ToString("0.###"), "Speed" => speed.ToString("0.###"),
                        "Radius" => cornerRadius.ToString("0.###"), "Offset" => strokeOffset.ToString("0.###"),
                        "FillOrder" => fillOrder.ToString(), "OutlineOrder" => outlineOrder.ToString(),
                        "Snap" => snapStep.ToString("0.###"), "HandleSize" => handleSize.ToString("0.###"),
                        "X" => TargetRect.x.ToString("0.###"), "Y" => TargetRect.y.ToString("0.###"),
                        "Width" => TargetRect.width.ToString("0.###"), "Height" => TargetRect.height.ToString("0.###"),
                        _ => row.value.text,
                    };
                if (row.slider != null)
                    row.slider.SetValueWithoutNotify(row.key == "FillAlpha" ? fillColor.a : row.key == "StrokeAlpha" ? strokeColor.a : row.slider.value);

                if (row.options == null || row.options.Length == 0) continue;
                if (row.key is "Input" or "Fill" or "Stroke" or "Style" or "Animate" or "Caps")
                {
                    int active = row.key switch
                    {
                        "Input" => useInputSystem ? 1 : 0, "Fill" => fillOn ? 1 : 0,
                        "Stroke" => strokeOn ? 1 : 0, "Style" => line, "Caps" => dashShape, _ => anim ? 1 : 0,
                    };
                    for (int i = 0; i < row.options.Length; i++)
                    {
                        row.options[i].GetComponent<Image>().color = i == active ? Accent : Panel2;
                        var t = row.options[i].GetComponentInChildren<TMP_Text>();
                        if (t != null) t.color = i == active ? Color.white : TextMain;
                    }
                }
            }
        }

        void ResetDefaults()
        {
            fillOn = true; strokeOn = true; line = 0; anim = false; fillOrder = -1; outlineOrder = 1;
            cornerRadius = 0f; strokeOffset = 0f; dashShape = 0; snapStep = 0f; handleSize = 8f;
            fillColor = new Color(0.27f, 0.65f, 0.35f, 0.12f); strokeColor = new Color(0.16f, 0.49f, 0.23f, 1f);
            strokeW = 2f; dash = 8f; gap = 4f; speed = 24f;
            for (int i = 0; i < _rects.Length; i++) _rects[i] = regions[i].rect;
            _activeIndex = -1;
            _hoverIndex = -1;
        }

        static string RegionName(int index) => "Region " + (char)('A' + Mathf.Clamp(index, 0, 25));

        void ToggleInput() => SetInputSystem(!useInputSystem);

        void SetInputSystem(bool next)
        {
            if (useInputSystem == next) return;
            useInputSystem = next;
            _lastEvent = "input: " + (useInputSystem ? "InputSystem" : "Legacy");
            UpdateStats();
        }
    }
}
