using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dumna
{
public sealed class Forest
{
    const int Length = 20, Count = 7;
    readonly Segment[] sections = new Segment[Count];
    public static Vector3 Line(float z) => new Vector3(6.7f * Sin(z * .054f) + 3.8f * Sin(z * .092f),
                                                       1.8f * Sin(z * .061f) + .7f * Sin(.119f * z), z);
    public static Quaternion Heading(float z) => Quaternion.LookRotation(Line(z + .12f) - Line(z - .12f),
                                                                         Vector3.up);
    public static Vector3 Point(float z, float x) => Line(z) + Heading(z) * Vector3.right * x;
    public Forest()
    {
        for (int i = 0; i < Count; i++)
            sections[i] = new Segment();
        Update(0);
    }
    public void Update(float d)
    {
        int start = FloorToInt(d / Length) - 1;
        for (int i = start; i < start + Count; i++)
        {
            var s = sections[(i + Count) % Count];
            if (i != s.index)
                s.Populate(i);
        }
    }
    sealed class Surface
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        readonly Mesh mesh = new Mesh();
        public Surface(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Art/" + name);
        }
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u = 0, float t = 0, float x = 1,
                         float y = 1)
        {
            int n = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            v.Add(d);
            uv.Add(new Vector2(u, t));
            uv.Add(new Vector2(u, y));
            uv.Add(new Vector2(x, y));
            uv.Add(new Vector2(x, t));
            indices.Add(n);
            indices.Add(n + 1);
            indices.Add(n + 2);
            indices.Add(n);
            indices.Add(n + 2);
            indices.Add(n + 3);
        }
        public void Commit()
        {
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            v.Clear();
            indices.Clear();
            uv.Clear();
        }
    }
    sealed class Segment
    {
        public int index = int.MinValue;
        readonly Surface road, earth, wood, leaves, fern, stone;
        System.Random rnd;
        float R(float a, float b) => Lerp(a, b, (float)rnd.NextDouble());
        static Vector3 Dir(float a) => new Vector3(Cos(a), 0, Sin(a));
        static Vector3 U => Vector3.up;
        public Segment()
        {
            var t = new GameObject("Shola canopy").transform;
            road = new Surface("Trail", t);
            earth = new Surface("Earth", t);
            wood = new Surface("Wood", t);
            leaves = new Surface("Leaves", t);
            fern = new Surface("Fern", t);
            stone = new Surface("Stone", t);
        }
        void Limb(Vector3 a, Vector3 b, float r, float top, int sides)
        {
            Quaternion rot = Quaternion.FromToRotation(U, b - a);
            for (int i = 0; i < sides; i++)
            {
                float s = (float)i / sides, t = (i + 1f) / sides;
                Vector3 p = rot * Dir(s * 2 * PI), q = rot * Dir(t * 2 * PI);
                wood.Face(a + p * r, b + p * top, b + q * top, a + q * r, s, 0, t, Max(1, (b - a).magnitude / 2));
            }
        }
        void Tree(Vector3 p, float h)
        {
            var apex = p + U * h + Dir(R(0, 6.28f)) * R(.3f, 1.7f);
            var mid = Vector3.Lerp(p, apex, .53f) + Dir(R(0, 6.28f)) * .38f;
            float r = h * .041f;
            Limb(p - U * .45f, mid, r, r * .64f, 9);
            Limb(mid, apex, r * .64f, .09f, 7);
            for (int i = 0; i < 5; i++)
            {
                Vector3 a = Dir(i * 2.4f + h);
                Limb(p + a * r * 2.9f - U * .11f, p + U * 1.04f, r * .34f, r * .68f, 5);
                var tip = apex + a * R(1.65f, 3.35f) - U * R(.1f, h * .24f);
                Limb(Vector3.Lerp(mid, apex, R(0, .67f)), tip, r * .41f, .046f, 5);
                for (int j = 0; j < 10; j++)
                {
                    var outwards = Dir(j * 2.4f + i);
                    var side = Vector3.Cross(outwards, U) * R(.57f, 1.1f);
                    var end = tip + outwards * R(1.8f, 3.6f) + U * R(-1.36f, 1.8f);
                    leaves.Face(tip - side, end - side + U * .3f, end + side, tip + side, .145f, .53f, .998f,
                                .998f);
                }
            }
        }
        void Plant(Vector3 p, float size)
        {
            for (int k = 0; k < 9; k++)
            {
                Vector3 axis = Dir(k * 2.4f + p.z) * size, side = Vector3.Cross(axis, U) * .119f;
                Vector3 mid = p + axis * .48f + U * size * R(.35f, .58f),
                        end = p + axis + U * size * R(.16f, .68f);
                float u = k % 2 == 0 ? .174f : .379f;
                fern.Face(p - side, mid - side, mid + side, p + side, u - .073f, .03f, u + .073f, .51f);
                fern.Face(mid - side, end - side, end + side, mid + side, u - .073f, .51f, u + .073f, .985f);
            }
        }
        void Rock(Vector3 p, float r)
        {
            float h = R(.42f, 1.32f) * r;
            for (int j = 0; j < 8; j++)
            {
                var a = Dir(j * PI / 4) * r;
                var b = Dir((j + 1) * PI / 4) * r;
                var t = p + U * h;
                stone.Face(p + a - U * .19f, t + a * .54f, t + b * .54f, p + b - U * .19f);
                stone.Face(t + a * .54f, t + U * .14f, t + U * .14f, t + b * .54f);
            }
        }
        public void Populate(int id)
        {
            index = id;
            rnd = new System.Random(unchecked(id * 7919 + 311));
            int z0 = id * Length;
            Vector3 Bank(float z, int s, float x) =>
                Point(z, x * s) + U * ((x - 3.05f) * (.22f + .15f * Sin(.21f * z + s)));
            for (int k = 0; k < Length; k++)
            {
                float a = z0 + k, b = a + 1;
                road.Face(Point(a, -3.06f), Point(b, -3.06f), Point(b, 3.06f), Point(a, 3.06f), 0, a / 6, 1,
                          b / 6);
                for (int s = -1; s <= 1; s += 2)
                {
                    float l = s < 0 ? 21 : 3.05f, r = s < 0 ? 3.05f : 21;
                    earth.Face(Bank(a, s, l), Bank(b, s, l), Bank(b, s, r), Bank(a, s, r), 0, a / 4, 4.5f, b / 4);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 13; k++)
                {
                    float z = z0 + R(0, 20), x = k < 6 ? R(4.4f, 7.9f) : R(8, 17);
                    Tree(Bank(z, s, x), R(6.6f, 12.8f));
                }
                for (int k = 0; k < 44; k++)
                {
                    float z = z0 + R(0, 20), x = R(3.09f, 6.1f);
                    Plant(Bank(z, s, x), R(.44f, 1.45f));
                    if (k % 3 == 0)
                        Rock(Bank(z, s, x) - U * .09f, R(.21f, .88f));
                }
            }
            road.Commit();
            earth.Commit();
            wood.Commit();
            leaves.Commit();
            fern.Commit();
            stone.Commit();
        }
    }
}
}
