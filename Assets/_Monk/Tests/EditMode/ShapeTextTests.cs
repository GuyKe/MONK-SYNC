using Monk.Core;
using NUnit.Framework;
using UnityEngine;

namespace Monk.Tests
{
    public class ShapeTextTests
    {
        [Test]
        public void TextBecomesGeometry()
        {
            var go = new GameObject("t");
            var t = go.AddComponent<ShapeText>();
            t.size = 0.1f;
            t.Text = "MONK.MAC";
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(mesh.vertexCount, 40, "the letters should be built from quads");
            Assert.Greater(mesh.bounds.size.x, 0.3f);
            t.Text = "";
            Assert.AreEqual(0, go.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            Object.DestroyImmediate(go);
        }
    }
}
