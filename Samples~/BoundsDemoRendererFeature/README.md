# Bounds Demo (RendererFeature)

## 场景元信息

| 项 | 内容 |
|----|------|
| 场景名称 | Bounds Demo (RendererFeature) |
| 路径 | `Assets/Samples/MUD.Modules.BoundsBox.Core/0.1.0/Bounds Demo (RendererFeature)/Scenes/Bounds Demo (RendererFeature).unity` |
| 包内镜像 | `Packages/com.mud.modules.boundsbox.core/Samples~/BoundsDemoRendererFeature` |
| 目标 / 展示内容 | 使用 RendererFeature 后端展示 4 个可编辑 bounds 区域；面板修改激活区域矩形与共享样式；支持 Legacy / Input System 切换 |
| 负责人 | 示例场景（未指定） |
| 关联需求/任务 | Box / BoundsBox 示例场景 |
| 依赖项 | `com.mud.modules.boundsbox.core`、`com.mud.modules.pointer`、`com.mud.modules.box.renderer.rendererfeature`、TextMeshPro、URP |
| 起始模板/基线 | 无（场景层级遵循 `docs/SceneCreationSpec.md`） |
| 确定性输入 | 无随机；4 个区域矩形固定写在 `Systems/DemoController` 的 `Regions` 字段 |

## 如何打开与运行

1. 在 Unity 中打开 `Assets/Samples/MUD.Modules.BoundsBox.Core/0.1.0/Bounds Demo (RendererFeature)/Scenes/Bounds Demo (RendererFeature).unity`。
2. 点击 Play。右侧面板、4 个区域与状态栏即进入确定状态（见“首屏确定结果”）。

## 场景结构

```
SceneRoot
├── Environment
│   └── Directional Light
├── Gameplay
│   └── BoundsRegions            # 运行时由 BoundsRegion_RendererFeature.prefab 实例化 4 个区域
├── UI
│   └── RendererFeatureDemoUI
└── Systems
    ├── Main Camera              # Camera + 相机脚本 + URP 数据
    ├── EventSystem
    └── DemoController           # BoundsDemoRendererFeature（场景入口）
```

- 入口组件：`Systems/DemoController` 上的 `BoundsDemoRendererFeature`。初始化顺序：`Awake` 校验引用（缺失时 `Debug.LogError` 并禁用组件）→ 实例化 4 个区域到 `regionRoot` → 绑定面板行；`OnEnable` 重置矩形并订阅编辑器控制器；`OnDisable` 取消进行中的编辑；`OnDestroy` 销毁生成的区域对象。
- 渲染器组件：`RendererFeatureSelectionBoxRenderer`；相机由 `IWorldRectCapable.ConfigureWorld` 在创建点注入。

## 预期操作方式

- 悬停区域边缘/内部：高亮；左键拖动：缩放或移动（`Shift` 等比缩放，`Alt` 以中心缩放）。
- 右侧面板：`X / Y / Width / Height` 修改当前激活区域（最后触碰的区域，默认 Region A）；`Clear` 恢复 4 个初始矩形；`Actions`（Reset）恢复默认样式、吸附与手柄参数。
- `Input` 行或 `Tab` 键：在 Legacy Input 与 Input System 之间切换。
- 相机：中键拖动平移，滚轮缩放，`R` 重置视角。

## 首屏确定结果

- 4 个区域（屏幕像素，原点在左下角）：

| 区域 | X | Y | Width | Height |
|------|---|---|-------|--------|
| Region A | 180 | 620 | 340 | 220 |
| Region B | 620 | 660 | 300 | 180 |
| Region C | 260 | 260 | 420 | 240 |
| Region D | 820 | 300 | 320 | 200 |

- 状态栏：`Active: -`、`Hover: -`、`Input: Legacy`、`Last: none`。
- 面板行：`Header_Rect`、`X`、`Y`、`Width`、`Height`、`Header_Fill`、`Fill`、`FillColor`、`FillAlpha`、`Header_Stroke`、`Header_Dash`、`Stroke`、`StrokeColor`、`StrokeAlpha`、`StrokeWidth`、`Offset`、`Radius`、`Style`、`Dash`、`Gap`、`Animate`、`Speed`、`Header_Layering`、`FillOrder`、`OutlineOrder`、`Actions`、`Clear`、`Caps`、`Input`、`Snap`、`HandleSize`。

## 最小验收步骤

1. 打开场景并 Play：应看到 4 个带填充与描边的区域，右侧面板与状态栏正常显示。
2. 在面板对默认目标（Region A）点击 `Width +`：Region A 变宽，状态栏 `Last: panel Region A`，`X/Y/Width/Height` 数值同步。
3. 在 Region B 内按住左键拖动：Region B 移动；按 `Shift` 拖动边缘：等比缩放；松开后状态栏 `Last: confirmed Region B`。
4. 点击 `Clear`：4 个区域恢复上表初始矩形，状态栏 `Last: cleared`。
5. 按 `Tab`：状态栏 `Input: InputSystem`，再次拖动 Region A 仍可编辑；再按 `Tab` 切回 Legacy。

**预期结果：** 以上 5 步全部成立，控制台无错误/警告。

## 已知问题与限制

- 相机平移/缩放、`Tab` 切换与 `R` 重置使用 Legacy `Input`（项目 Active Input Handling 为 Both）。
- 4 个区域渲染器由 `BoundsRegion_RendererFeature.prefab` 在 `Awake` 中实例化到 `Gameplay/BoundsRegions`，未在场景中手工摆放；场景级引用（`targetCamera` 等）由 `DemoController` 在创建点注入。
- 面板的 `X/Y/Width/Height` 作用于“当前激活区域”；首次进入未触碰任何区域时默认作用于 Region A。
- 本系列仅支持 `Screen` 空间：区域矩形与拖拽命中均以屏幕像素为单位，面板不提供 `Space`（WorldXZ）切换；`WorldXZ` 仅用于 Selection / Box Renderer 系列。
