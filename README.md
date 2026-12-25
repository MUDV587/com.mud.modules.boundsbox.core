# MUD.Modules.BoundsBox.Core

Bounds box interaction for Unity: move and resize an existing rect by dragging its edges, corners, or interior, driven by the shared pointer abstraction and rendered through any `com.mud.modules.box.renderer.*` backend.

![Bounds Demo](Documentation~/screenshot.png)

*Bounds Demo (ALINE): four editable regions, hover highlight, drag to move/resize, Shift keeps aspect, Alt resizes from center; the panel edits the active region and shared style.*

## Features

- **`BoundsEditorController`** - Plain C# controller fed with `PointerSnapshot`:
  - Drag an edge or corner to resize, drag the interior to move; hit bands follow `HandleSize`.
  - `Shift` keeps the original aspect ratio on corner drags; `Alt` resizes symmetrically from the center.
  - `MinSize` clamp, optional `SnapStep` grid snapping for edges and moves, and `Nudge(delta)` for keyboard nudges.
  - `Changed` / `Confirmed` / `Cancelled` events; `Cancel()` restores the pre-drag rect; a lost pointer or cancel request aborts an in-flight edit.
  - Handles rects thinner than two handle bands (nearest edge wins, interior still moves).
- **`BoundsBoxDriver`** - Optional `MonoBehaviour` that runs a `BoundsEditorController` from an `IPointerSource`, renders the edited bounds plus eight handles through `IBoxRenderer` backends, and exposes `Controller`, `SetInputSource` and `SetBounds`.
- **Backend agnostic** - Works with every renderer backend (ALINE, LineRenderer, RendererFeature, Shader, Shapes, SpriteRenderer, UGUI, UIToolkit); `IStyleCapable`, `IWorldRectCapable` and `ISpriteLayeredCapable` are honored when present.

## Requirements

- Unity **2022.3 LTS** or newer.
- [`com.mud.modules.box.core`](https://github.com/MUDV587/com.mud.modules.box.core) 0.2.0
- [`com.mud.modules.pointer.core`](https://github.com/MUDV587/com.mud.modules.pointer.core) 0.1.0

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.boundsbox.core.git#v0.2.0
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.boundsbox.core": "https://github.com/MUDV587/com.mud.modules.boundsbox.core.git#v0.2.0"
```

## Quick Start

### Controller only

```csharp
using MUD.Modules.BoundsBox;
using MUD.Modules.Pointer;
using UnityEngine;

public sealed class BoundsExample : MonoBehaviour
{
    private readonly BoundsEditorController _controller = new BoundsEditorController
    {
        Bounds = new Rect(180f, 620f, 340f, 220f),
        HandleSize = 8f,
        MinSize = 16f,
        SnapStep = 0f,
    };

    private void OnEnable()
    {
        _controller.Changed += rect => { /* live preview */ };
        _controller.Confirmed += rect => { /* commit */ };
        _controller.Cancelled += rect => { /* rollback */ };
    }

    private void Update()
    {
        if (pointerSource.TryGetPointer(out var pointer))
            _controller.Feed(pointer);
        else
            _controller.Feed(PointerSnapshot.None);
    }
}
```

### Driver + renderer backend

Add `BoundsBoxDriver` to a GameObject, assign an `IPointerSource` component, a bounds renderer and up to eight handle renderers (any `IBoxRenderer` backend) in the Inspector, then configure it in code:

```csharp
using MUD.Modules.BoundsBox;
using UnityEngine;

var driver = gameObject.AddComponent<BoundsBoxDriver>();
driver.SetBounds(new Rect(180f, 620f, 340f, 220f));
driver.Controller.Confirmed += rect => Debug.Log($"bounds = {rect}");
```

## Behavior notes

- **Screen space only**: rects, hit-testing, `HandleSize`, `MinSize` and `SnapStep` are all in screen pixels (origin bottom-left), matching `PointerSnapshot.ScreenPosition`. `BoxSpace.WorldXZ` is not supported by the bounds editor; use the SelectionBox demos for WorldXZ rects.
- A press must start with `IsDown`; the drag only edits on subsequent `IsHeld`/`IsUp` snapshots of the same `PointerId`. A synthetic source may deliver down and up in one snapshot, which confirms without a drag.
- `Shift` aspect locking applies to corner handles only; edge handles resize one axis. `Alt` applies to edge and corner handles.
- When a rect becomes thinner than two handle bands, only the nearer edge is hit-tested and points strictly inside stay interior so the rect can still be moved.
- `BoundsBoxDriver.Push` draws the bounds with `boundsStyle` and eight handles with `handleStyle` (white fill, no stroke by default); handle centers follow the same rect as the hit test.
- Disabling `BoundsBoxDriver` cancels an in-flight edit and hides its renderers; re-enabling does not resurrect the half-edited rect.

## Samples

Import any sample from Package Manager (`Samples~/BoundsDemo<Backend>`):

- **Bounds Demo (UGUI)**, **(ALINE)**, **(LineRenderer)**, **(RendererFeature)**, **(Shader)**, **(Shapes)**, **(SpriteRenderer)**, **(UIToolkit)** - four editable regions, hover highlight, drag to move/resize, Shift/Alt modifiers, panel editing of the active region and shared style, Legacy ↔ Input System switching, and a `Clear` reset.

Each demo folder includes a `README.md` with its scene layout, deterministic initial state and acceptance steps. The sample scenes are also mirrored in `Samples~/` of this package.

## License

MIT. See [LICENSE](./LICENSE).
