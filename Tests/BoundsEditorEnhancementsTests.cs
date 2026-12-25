using NUnit.Framework;
using UnityEngine;
using MUD.Modules.Pointer;

namespace MUD.Modules.BoundsBox.Tests
{
    public sealed class BoundsEditorEnhancementsTests
    {
        private static PointerSnapshot Down(Vector2 p, PointerModifiers mods = PointerModifiers.None)
            => new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = p, Modifiers = mods };

        private static PointerSnapshot Held(Vector2 p)
            => new PointerSnapshot { IsPresent = true, IsHeld = true, PointerId = 1, ScreenPosition = p };

        [Test]
        public void Shift_Keeps_Aspect_On_Corner_Drag()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 50f), HandleSize = 8f };
            b.Feed(Down(new Vector2(100f, 0f), PointerModifiers.Shift));
            b.Feed(Held(new Vector2(150f, 0f)));

            Assert.AreEqual(2f, b.Bounds.width / b.Bounds.height, 1e-3f);
        }

        [Test]
        public void Alt_Resizes_From_Center()
        {
            var b = new BoundsEditorController { Bounds = new Rect(50f, 50f, 100f, 100f), HandleSize = 8f };
            b.Feed(Down(new Vector2(150f, 100f), PointerModifiers.Alt));
            b.Feed(Held(new Vector2(170f, 100f)));

            Assert.AreEqual(100f, b.Bounds.center.x, 1e-3f);
            Assert.AreEqual(140f, b.Bounds.width, 1e-3f);
        }

        [Test]
        public void SnapStep_Rounds_Resolved_Edges()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 100f), HandleSize = 8f, SnapStep = 10f };
            b.Feed(Down(new Vector2(0f, 50f)));
            b.Feed(Held(new Vector2(-13f, 50f)));

            Assert.AreEqual(-10f, b.Bounds.xMin, 1e-3f);
        }

        [Test]
        public void Shift_Keeps_Aspect_On_SingleAxis_CornerDrag_Keeps_OppositeCorner()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 50f), HandleSize = 8f };
            b.Feed(Down(new Vector2(0f, 50f), PointerModifiers.Shift));
            b.Feed(Held(new Vector2(0f, 60f)));

            Assert.AreEqual(-20f, b.Bounds.xMin, 1e-3f);
            Assert.AreEqual(100f, b.Bounds.xMax, 1e-3f);
            Assert.AreEqual(0f, b.Bounds.yMin, 1e-3f);
            Assert.AreEqual(60f, b.Bounds.yMax, 1e-3f);
            Assert.AreEqual(2f, b.Bounds.width / b.Bounds.height, 1e-3f);
        }

        [Test]
        public void AltShift_CornerDrag_KeepsCenter_And_Aspect()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 50f), HandleSize = 8f };
            b.Feed(Down(new Vector2(100f, 50f), PointerModifiers.Shift | PointerModifiers.Alt));
            b.Feed(Held(new Vector2(110f, 50f)));

            Assert.AreEqual(50f, b.Bounds.center.x, 1e-3f);
            Assert.AreEqual(25f, b.Bounds.center.y, 1e-3f);
            Assert.AreEqual(2f, b.Bounds.width / b.Bounds.height, 1e-3f);
        }

        [Test]
        public void DownAndUp_InOneSnapshot_Confirms_WithoutSticking()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 50f), HandleSize = 8f };
            int confirmed = 0;
            b.Confirmed += _ => confirmed++;

            b.Feed(new PointerSnapshot
            {
                IsPresent = true, IsDown = true, IsUp = true, PointerId = 1,
                ScreenPosition = new Vector2(50f, 25f),
            });

            Assert.AreEqual(1, confirmed);
            Assert.IsFalse(b.IsEditing);
        }

        [Test]
        public void MissingUp_CancelsEditing()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 100f, 50f), HandleSize = 8f };
            bool cancelled = false;
            b.Cancelled += _ => cancelled = true;

            b.Feed(Down(new Vector2(50f, 25f)));
            b.Feed(new PointerSnapshot { IsPresent = true, PointerId = 1, ScreenPosition = new Vector2(60f, 25f) });

            Assert.IsTrue(cancelled);
            Assert.IsFalse(b.IsEditing);
            Assert.AreEqual(new Rect(0f, 0f, 100f, 50f), b.Bounds);
        }

        [Test]
        public void Thin_Rect_Interior_Drag_Moves_Whole_Bounds()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 4f, 50f), HandleSize = 8f, MinSize = 1f };
            b.Feed(Down(new Vector2(2f, 25f)));
            b.Feed(Held(new Vector2(12f, 25f)));

            Assert.AreEqual(new Rect(10f, 0f, 4f, 50f), b.Bounds);
        }

        [Test]
        public void Nudge_Moves_Bounds_When_Not_Editing()
        {
            var b = new BoundsEditorController { Bounds = new Rect(0f, 0f, 10f, 10f) };
            b.Nudge(new Vector2(5f, -5f));
            Assert.AreEqual(new Vector2(5f, -5f), b.Bounds.position);
        }
    }
}
