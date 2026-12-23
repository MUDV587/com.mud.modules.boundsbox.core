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
        public bool IsEditing { get; private set; }

        public event Action<Rect> Changed;
        public event Action<Rect> Confirmed;
        public event Action<Rect> Cancelled;

        private Handle _handle = Handle.None;
        private Rect _startBounds;
        private Vector2 _startPointer;
        private int _pointerId = int.MinValue;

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
                case Handle.Move: return new Rect(b.position + delta, b.size);
                case Handle.Left: xMin += delta.x; break;
                case Handle.Right: xMax += delta.x; break;
                case Handle.Bottom: yMin += delta.y; break;
                case Handle.Top: yMax += delta.y; break;
                case Handle.TopLeft: xMin += delta.x; yMax += delta.y; break;
                case Handle.TopRight: xMax += delta.x; yMax += delta.y; break;
                case Handle.BottomLeft: xMin += delta.x; yMin += delta.y; break;
                case Handle.BottomRight: xMax += delta.x; yMin += delta.y; break;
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

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
