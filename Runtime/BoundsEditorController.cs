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
                // Do not return here: a synthetic source can deliver down and up in one snapshot.
            }

            if (pointer.CancelRequested || !pointer.IsPresent) { Cancel(); return; }
            if (pointer.PointerId != _pointerId) return;
            if (!pointer.IsDown && !pointer.IsHeld && !pointer.IsUp) { Cancel(); return; }

            var delta = pointer.ScreenPosition - _startPointer;
            if (delta != Vector2.zero)
            {
                var next = Resolve(delta);
                if (next != Bounds)
                {
                    Bounds = next;
                    Changed?.Invoke(Bounds);
                }
            }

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

            float dLeft = Mathf.Abs(p.x - b.xMin), dRight = Mathf.Abs(p.x - b.xMax);
            float dBottom = Mathf.Abs(p.y - b.yMin), dTop = Mathf.Abs(p.y - b.yMax);

            bool left = dLeft <= h, right = dRight <= h;
            bool bottom = dBottom <= h, top = dTop <= h;

            // A rect thinner than two handle bands is near both edges of an axis: keep only the
            // nearer one, so a collapsed rect can be dragged back open from the side the pointer
            // is on instead of being pinned to the opposite side. Points strictly inside such a
            // thin rect stay interior so the rect can still be moved as a whole.
            if (left && right)
            {
                if (b.xMin < p.x && p.x < b.xMax) { left = false; right = false; }
                else if (dLeft <= dRight) right = false; else left = false;
            }
            if (bottom && top)
            {
                if (b.yMin < p.y && p.y < b.yMax) { bottom = false; top = false; }
                else if (dBottom <= dTop) top = false; else bottom = false;
            }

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

            if (_keepAspect && IsCorner(_handle))
            {
                float aspect = Mathf.Max(1e-5f, b.width / Mathf.Max(1e-5f, b.height));
                float w = xMax - xMin, h = yMax - yMin;
                if (Mathf.Abs(w) > Mathf.Abs(h) * aspect)
                    h = (h < 0f ? -1f : 1f) * Mathf.Abs(w) / aspect;
                else
                    w = (w < 0f ? -1f : 1f) * Mathf.Abs(h) * aspect;
                // Anchor the corner opposite the dragged handle. Deriving the anchor from the
                // handle (not from whether an axis happened to move) keeps the opposite corner
                // fixed even when the pointer moves along a single axis.
                bool anchorRight = _handle == Handle.TopLeft || _handle == Handle.BottomLeft;
                bool anchorTop = _handle == Handle.BottomLeft || _handle == Handle.BottomRight;
                if (anchorRight) xMin = xMax - w; else xMax = xMin + w;
                if (anchorTop) yMin = yMax - h; else yMax = yMin + h;
            }

            if (_fromCenter)
            {
                var c = b.center;
                bool dragLeft = _handle == Handle.Left || _handle == Handle.TopLeft || _handle == Handle.BottomLeft;
                bool dragRight = _handle == Handle.Right || _handle == Handle.TopRight || _handle == Handle.BottomRight;
                bool dragBottom = _handle == Handle.Bottom || _handle == Handle.BottomLeft || _handle == Handle.BottomRight;
                bool dragTop = _handle == Handle.Top || _handle == Handle.TopLeft || _handle == Handle.TopRight;
                if (dragLeft) xMax = 2f * c.x - xMin; else if (dragRight) xMin = 2f * c.x - xMax;
                if (dragBottom) yMax = 2f * c.y - yMin; else if (dragTop) yMin = 2f * c.y - yMax;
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
