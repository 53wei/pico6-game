using System.Collections.Generic;
using UnityEngine;

namespace TinyAlpineMR
{
    /// <summary>Replace the two temporary glowing pebbles in Play mode. Keep their colliders and names.</summary>
    public sealed class MRWoodenMarkers
    {
        const int Sides = 16;
        // Two discs with four rings, star relief and lock relief, minus the two baked icosahedra.
        public const int ExtraTriangles = 2 * Sides * 8 + 8 * 4 + 5 * 12 - 2 * 20;
        readonly Mesh open, closed, star;
        readonly MeshFilter pin;
        readonly Material inlay;

        public MRWoodenMarkers(MRTabletopInputRouter router)
        {
            var time = router.timeController;
            if (!time || !time.lampDimMat || !time.lampLitMat) return;
            inlay = new Material(time.lampLitMat) { name = "Alpine_Brass_Inlay" };
            inlay.SetColor("_BaseColor", new Color(.72f, .45f, .17f));
            inlay.SetColor("_EmissionColor", new Color(.34f, .185f, .053f));
            inlay.SetFloat("_Smoothness", .2f);
            var pair = new[] { time.lampDimMat, inlay };
            Transform knob = router.focusLockPinVisual;
            if (knob && knob.TryGetComponent<MeshFilter>(out var filter) && knob.TryGetComponent<Renderer>(out var renderer))
            {
                pin = filter;
                open = MakeButton(false, false);
                closed = MakeButton(false, true);
                renderer.sharedMaterials = pair;
                SetLocked(router.workFocusSafeLock);
            }
            var slot = router.lanternSlotIndicator;
            if (slot && slot.TryGetComponent<MeshFilter>(out var plate) && slot.TryGetComponent<Renderer>(out var slotRenderer))
            {
                star = MakeButton(true, false);
                plate.sharedMesh = star;
                slotRenderer.sharedMaterials = pair;
                slot.transform.localScale = new Vector3(.013f, .0034f, .013f);
            }
        }

        public void SetLocked(bool locked)
        {
            if (pin) pin.sharedMesh = locked ? closed : open;
        }

        public void Dispose()
        {
            if (open) Object.Destroy(open);
            if (closed) Object.Destroy(closed);
            if (star) Object.Destroy(star);
            if (inlay) Object.Destroy(inlay);
        }

        static Mesh MakeButton(bool isStar, bool locked)
        {
            var vertices = new List<Vector3>(570);
            var wood = new List<int>();
            var brass = new List<int>();
            void Tri(List<int> group, Vector3 a, Vector3 b, Vector3 c)
            {
                group.Add(vertices.Count); vertices.Add(a);
                group.Add(vertices.Count); vertices.Add(b);
                group.Add(vertices.Count); vertices.Add(c);
            }
            void Quad(List<int> group, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(group, a, b, c); Tri(group, c, d, a);
            }
            void Disc(Vector3[] outline, float low, float high, List<int> group, bool rim)
            {
                Vector3 bottom = Vector3.up * low, top = Vector3.up * high;
                for (int j = 0; j < outline.Length; j++)
                {
                    var a = outline[j];
                    var b = outline[(j + 1) % outline.Length];
                    var shoulder = rim ? Vector3.up * .32f : top;
                    Tri(group, bottom, bottom + b, bottom + a);
                    Quad(group, bottom + a, bottom + b, shoulder + b, shoulder + a);
                    if (rim)
                    {
                        Quad(wood, shoulder + a, shoulder + b, top + b * .89f, top + a * .89f);
                        Quad(brass, top + a * .89f, top + b * .89f, top + b * .76f, top + a * .76f);
                        a *= .76f; b *= .76f;
                    }
                    Tri(group, top, top + a, top + b);
                }
            }
            void Bar(List<int> group, float x, float z, float width, float depth, float height)
            {
                Vector3 p = new Vector3(x, .65f, z);
                Vector3 u = Vector3.right * width, v = Vector3.forward * depth;
                Vector3 h = Vector3.up * (height - .65f);
                Quad(group, p, p + u, p + u + v, p + v);
                Quad(group, p + h, p + h + v, p + h + u + v, p + h + u);
                Quad(group, p, p + h, p + h + u, p + u);
                Quad(group, p + u, p + h + u, p + h + u + v, p + u + v);
                Quad(group, p + v, p + u + v, p + h + u + v, p + h + v);
                Quad(group, p, p + v, p + h + v, p + h);
            }
            var rim = new Vector3[Sides];
            for (int i = 0; i < Sides; i++)
            {
                float a = -2f * Mathf.PI * i / Sides;
                rim[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            }
            Disc(rim, -.85f, .68f, wood, true);
            if (isStar)
            {
                var points = new Vector3[8];
                for (int i = 0; i < 8; i++) points[i] = rim[i * 2] * (i % 2 == 0 ? .67f : .23f);
                Disc(points, .65f, .87f, brass, false);
            }
            else
            {
                Bar(brass, -.385f, -.45f, .77f, .53f, .79f);
                Bar(wood, -.068f, -.30f, .136f, .25f, .84f);
                Bar(brass, -.28f, .06f, .14f, .36f, .76f);
                Bar(brass, -.28f, .41f, .56f, .13f, .77f);
                Bar(brass, .14f, locked ? .06f : .26f, .14f, locked ? .36f : .16f, .76f);
            }

            var mesh = new Mesh { name = isStar ? "Lantern_Inlay" : "Focus_Inlay", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(wood, 0);
            mesh.SetTriangles(brass, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
