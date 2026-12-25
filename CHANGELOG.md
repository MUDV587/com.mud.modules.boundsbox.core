# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-25

### Added

- `Samples~` mirrors for the eight Bounds Demo scenes (ALINE, LineRenderer, RendererFeature, Shader, Shapes, SpriteRenderer, UGUI, UIToolkit) with READMEs, deterministic initial state and acceptance steps.
- `BoundsBoxDriver` renders the edited bounds plus eight handles through `IBoxRenderer` backends.
- Shift (keep aspect on corner drags), Alt (resize from center), `SnapStep` snapping, `MinSize` clamp and `Nudge(delta)` on `BoundsEditorController`.
- README with usage examples and behavior notes.

### Fixed

- `BoundsBoxDriver.OnDisable` cancels an in-flight edit, syncs the serialized rect and hides its renderers; re-enabling no longer resurrects a half-edited rect.
- `BoundsBoxDriver.Update` feeds `PointerSnapshot.None` when no input source is present, so a lost pointer cancels the edit; handles use the controller's `HandleSize`.
- `BoundsEditorController` accepts a source that delivers down and up in one snapshot, cancels on a lost pointer or missing button state, and only raises `Changed` when the rect actually changes.
- Hit-testing a rect thinner than two handle bands keeps only the nearer edge; points strictly inside remain interior so the rect can still be moved.
- Aspect lock now anchors the corner opposite the dragged handle even when the pointer moves along a single axis.

## [0.1.0] - 2026-12-23

### Added

- Initial package: `BoundsEditorController` and `BoundsBoxDriver` for editing an existing screen-space rect with edge/corner handles.
