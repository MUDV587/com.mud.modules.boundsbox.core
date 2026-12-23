using System;
using UnityEngine;

using MUD.Modules.Pointer;
namespace MUD.Modules.BoundsBox
{
    /// <summary>
    /// Edits an existing screen-space rect: drag inside to move, drag an edge or corner to resize.
    /// Uses the same <see cref="PointerSnapshot"/> input as the selection box controller.
    /// </summary>
    public sealed class BoundsEditorController
    {
        private enum Handle { None, Move, TopLeft, Top, TopRight, Right, BottomRight, Bottom, BottomLeft, Left }

        public Rect Bounds { get; set; }
        public float HandleSize { get; set; } = 8f;
        public float MinSize { get; set; } = 1f;
        /// <summary>Snap resolved edges to this grid. 0 disables snapping.</summary>
        public float SnapStep { get; set; }
        public bool IsEditing { get; private set; }

        public event Action<Rect> Changed;
        public event Action<Rect> Confirmed;
        public event Action<Rect> Cancelled;

        private Handle _handle = Handle.None;
        private Rect _startBounds;
        private Vector2 _startPointer;
        private int _pointerId = int.MinValue;
        private bool _keepAspect;
        private bool _fromCenter;

        public void Feed(in PointerSnapshot pointer)
        {
            if (!IsEditing)
            {
                if (!pointer.IsPresent || !pointer.IsDown) return;
                _handle = HitTest(pointer.ScreenPosition);
                if (_handle == Handle.None) return;
                IsEditing = true;
                _pointerId = pointer.PointerId;
                _startBounds = Bounds;
                _startPointer = pointer.ScreenPosition;
                _keepAspect = (pointer.Modifiers & PointerModifiers.Shift) != 0;
                _fromCenter = (pointer.Modifiers & PointerModifiers.Alt) != 0;
                return;
            }

            if (pointer.CancelRequested || !pointer.IsPresent) { Cancel(); return; }
            if (pointer.PointerId != _pointerId) return;

            Bounds = Resolve(pointer.ScreenPosition - _startPointer);
            Changed?.Invoke(Bounds);

            if (pointer.IsUp)
            {
                IsEditing = false;
                _handle = Handle.None;
                _pointerId = int.MinValue;
                Confirmed?.Invoke(Bounds);
            }
        }

        public void Cancel()
        {
            if (!IsEditing) return;
            Bounds = _startBounds;
            IsEditing = false;
            _handle = Handle.None;
            _pointerId = int.MinValue;
            Cancelled?.Invoke(Bounds);
        }

        private Handle HitTest(Vector2 p)
        {
            var b = Bounds;
            float h = Mathf.Max(1f, HandleSize);
            if (p.x < b.xMin - h || p.x > b.xMax + h || p.y < b.yMin - h || p.y > b.yMax + h)
                return Handle.None;

            bool left = Mathf.Abs(p.x - b.xMin) <= h;
            bool right = Mathf.Abs(p.x - b.xMax) <= h;
            bool bottom = Mathf.Abs(p.y - b.yMin) <= h;
            bool top = Mathf.Abs(p.y - b.yMax) <= h;

            if (left && top) return Handle.TopLeft;
            if (right && top) return Handle.TopRight;
            if (left && bottom) return Handle.BottomLeft;
            if (right && bottom) return Handle.BottomRight;
            if (left) return Handle.Left;
            if (right) return Handle.Right;
            if (top) return Handle.Top;
            if (bottom) return Handle.Bottom;
            return b.Contains(p) ? Handle.Move : Handle.None;
        }

        private Rect Resolve(Vector2 delta)
        {
            var b = _startBounds;
            float xMin = b.xMin, xMax = b.xMax, yMin = b.yMin, yMax = b.yMax;

            switch (_handle)
            {
                case Handle.Move: return SnapRect(new Rect(b.position + delta, b.size));
                case Handle.Left: xMin += delta.x; break;
                case Handle.Right: xMax += delta.x; break;
                case Handle.Bottom: yMin += delta.y; break;
                case Handle.Top: yMax += delta.y; break;
                case Handle.TopLeft: xMin += delta.x; yMax += delta.y; break;
                case Handle.TopRight: xMax += delta.x; yMax += delta.y; break;
                case Handle.BottomLeft: xMin += delta.x; yMin += delta.y; break;
                case Handle.BottomRight: xMax += delta.x; yMin += delta.y; break;
            }

            bool movedLeft = xMin != b.xMin, movedRight = xMax != b.xMax;
            bool movedBottom = yMin != b.yMin, movedTop = yMax != b.yMax;

            if (_keepAspect && IsCorner(_handle))
            {
                float aspect = Mathf.Max(1e-5f, b.width / Mathf.Max(1e-5f, b.height));
                float w = xMax - xMin, h = yMax - yMin;
                if (Mathf.Abs(w) > Mathf.Abs(h) * aspect)
                    h = (h < 0f ? -1f : 1f) * Mathf.Abs(w) / aspect;
                else
                    w = (w < 0f ? -1f : 1f) * Mathf.Abs(h) * aspect;
                if (movedLeft) xMin = xMax - w; else xMax = xMin + w;
                if (movedBottom) yMin = yMax - h; else yMax = yMin + h;
            }

            if (_fromCenter)
            {
                var c = b.center;
                if (movedLeft) xMax = 2f * c.x - xMin; else if (movedRight) xMin = 2f * c.x - xMax;
                if (movedBottom) yMax = 2f * c.y - yMin; else if (movedTop) yMin = 2f * c.y - yMax;
            }

            float min = Mathf.Max(0f, MinSize);
            if (xMax - xMin < min)
            {
                if (Mathf.Approximately(xMin, b.xMin)) xMax = xMin + min;
                else xMin = xMax - min;
            }
            if (yMax - yMin < min)
            {
                if (Mathf.Approximately(yMin, b.yMin)) yMax = yMin + min;
                else yMin = yMax - min;
            }

            return SnapRect(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
        }

        private Rect SnapRect(Rect r)
        {
            if (SnapStep <= 0.0001f) return r;
            float xMin = Mathf.Round(r.xMin / SnapStep) * SnapStep;
            float xMax = Mathf.Round(r.xMax / SnapStep) * SnapStep;
            float yMin = Mathf.Round(r.yMin / SnapStep) * SnapStep;
            float yMax = Mathf.Round(r.yMax / SnapStep) * SnapStep;
            float min = Mathf.Max(0f, MinSize);
            if (xMax - xMin < min) xMax = xMin + min;
            if (yMax - yMin < min) yMax = yMin + min;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static bool IsCorner(Handle h) =>
            h == Handle.TopLeft || h == Handle.TopRight || h == Handle.BottomLeft || h == Handle.BottomRight;

        /// <summary>Move the bounds by <paramref name="delta"/> (keyboard nudge); ignored while editing.</summary>
        public void Nudge(Vector2 delta)
        {
            if (IsEditing) return;
            Bounds = SnapRect(new Rect(Bounds.position + delta, Bounds.size));
            Changed?.Invoke(Bounds);
        }
    }
}
