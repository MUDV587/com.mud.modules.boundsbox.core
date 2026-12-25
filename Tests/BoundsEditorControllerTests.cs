using NUnit.Framework;
using UnityEngine;

using MUD.Modules.Pointer;
namespace MUD.Modules.BoundsBox.Tests
{
    public sealed class BoundsEditorControllerTests
    {
        private static PointerSnapshot Pointer(Vector2 pos, bool down = false, bool held = false, bool up = false, bool present = true, int id = 1)
            => new PointerSnapshot { PointerId = id, ScreenPosition = pos, IsPresent = present, IsDown = down, IsHeld = held, IsUp = up };

        private static BoundsEditorController Create(Rect bounds)
            => new BoundsEditorController { Bounds = bounds, HandleSize = 8f, MinSize = 10f };

        [Test]
        public void DragInside_MovesBounds_AndConfirms()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            int confirmed = 0;
            c.Confirmed += _ => confirmed++;

            c.Feed(Pointer(new Vector2(50, 25), down: true));
            c.Feed(Pointer(new Vector2(60, 35), held: true));
            Assert.AreEqual(new Rect(10, 10, 100, 50), c.Bounds);

            c.Feed(Pointer(new Vector2(60, 35), up: true));
            Assert.AreEqual(1, confirmed);
            Assert.IsFalse(c.IsEditing);
        }

        [Test]
        public void DragRightEdge_ResizesWidth()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            c.Feed(Pointer(new Vector2(100, 25), down: true));
            c.Feed(Pointer(new Vector2(120, 25), held: true));
            Assert.AreEqual(120f, c.Bounds.width);
        }

        [Test]
        public void DragTopLeftCorner_ResizesBothAxes()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            c.Feed(Pointer(new Vector2(0, 50), down: true));
            c.Feed(Pointer(new Vector2(-10, 60), held: true));
            Assert.AreEqual(-10f, c.Bounds.xMin);
            Assert.AreEqual(60f, c.Bounds.yMax);
        }

        [Test]
        public void ResizeBelowMinSize_Clamps()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            c.Feed(Pointer(new Vector2(100, 25), down: true));
            c.Feed(Pointer(new Vector2(-500, 25), held: true));
            Assert.AreEqual(10f, c.Bounds.width);
        }

        [Test]
        public void CollapsedRect_Can_Be_Grown_From_The_Side_Under_The_Pointer()
        {
            var c = new BoundsEditorController { Bounds = new Rect(0f, 0f, 2f, 50f), HandleSize = 8f, MinSize = 10f };
            c.Feed(Pointer(new Vector2(2f, 25f), down: true)); // right edge is nearer than the left one
            c.Feed(Pointer(new Vector2(40f, 25f), held: true));
            Assert.AreEqual(40f, c.Bounds.width);
        }

        [Test]
        public void Cancel_RestoresStart_AndDoesNotConfirm()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            bool cancelled = false, confirmed = false;
            c.Cancelled += _ => cancelled = true;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(50, 25), down: true));
            c.Feed(Pointer(new Vector2(70, 45), held: true));
            c.Cancel();

            Assert.AreEqual(new Rect(0, 0, 100, 50), c.Bounds);
            Assert.IsTrue(cancelled);
            Assert.IsFalse(confirmed);
        }

        [Test]
        public void PointerLostWhileEditing_Cancels()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            bool cancelled = false;
            c.Cancelled += _ => cancelled = true;

            c.Feed(Pointer(new Vector2(50, 25), down: true));
            c.Feed(Pointer(Vector2.zero, present: false));
            Assert.IsTrue(cancelled);
            Assert.IsFalse(c.IsEditing);
        }

        [Test]
        public void PointerOutside_DoesNotStartEditing()
        {
            var c = Create(new Rect(0, 0, 100, 50));
            c.Feed(Pointer(new Vector2(500, 500), down: true));
            Assert.IsFalse(c.IsEditing);
        }
    }
}
