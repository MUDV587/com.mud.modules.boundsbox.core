using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MUD.Modules.Box;
using MUD.Modules.Pointer;

namespace MUD.Modules.BoundsBox.Tests
{
    public sealed class BoundsBoxDriverTests
    {
        private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

        private sealed class FakeInput : MonoBehaviour, IPointerSource
        {
            public PointerSnapshot Pointer;
            public bool HasPointer;
            public bool TryGetPointer(out PointerSnapshot pointer) { pointer = Pointer; return HasPointer; }
        }

        private sealed class FakeRenderer : MonoBehaviour, IBoxRenderer
        {
            public BoxSnapshot Last;
            public int ApplyCount;
            public bool IsSupported => true;
            public bool IsVisible { get; private set; }
            public void SetVisible(bool visible) => IsVisible = visible;
            public void Apply(in BoxSnapshot snapshot) { Last = snapshot; ApplyCount++; IsVisible = snapshot.IsVisible; }
            public bool Supports(BoxFeature feature) => false;
            public void Dispose() { }
        }

        [Test]
        public void Drag_Inside_Moves_Bounds_And_Pushes_To_Renderer()
        {
            var host = new GameObject("host");
            var inputGo = new GameObject("input");
            var renderGo = new GameObject("render");
            try
            {
                var driver = host.AddComponent<BoundsBoxDriver>();
                var input = inputGo.AddComponent<FakeInput>();
                var renderer = renderGo.AddComponent<FakeRenderer>();
                var t = typeof(BoundsBoxDriver);
                t.GetField("inputSourceBehaviour", F).SetValue(driver, input);
                t.GetField("boundsRendererBehaviour", F).SetValue(driver, renderer);
                t.GetMethod("Awake", F).Invoke(driver, null);
                t.GetMethod("OnEnable", F).Invoke(driver, null);
                driver.SetBounds(new Rect(10f, 10f, 100f, 100f));

                input.HasPointer = true;
                input.Pointer = new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = new Vector2(60f, 60f) };
                t.GetMethod("Update", F).Invoke(driver, null);
                input.Pointer = new PointerSnapshot { IsPresent = true, IsHeld = true, PointerId = 1, ScreenPosition = new Vector2(80f, 60f) };
                t.GetMethod("Update", F).Invoke(driver, null);

                Assert.AreEqual(new Vector2(30f, 10f), driver.Controller.Bounds.position);
                Assert.AreEqual(driver.Controller.Bounds, renderer.Last.Rect.Rect);
                Assert.Greater(renderer.ApplyCount, 1);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(inputGo);
                Object.DestroyImmediate(renderGo);
            }
        }
    }
}
