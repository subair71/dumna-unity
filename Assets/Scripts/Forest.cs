using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dumna
{
public sealed partial class Forest
{
    const int Length = 20, Count = 7;
    readonly Segment[] sections = new Segment[Count];
    // Two tangent quarter circles with continuous heading and unit horizontal arc length; Route adds forks.
    public static Vector3 Line(float z)
    {
        Route.Center(z, out float x, out float h, out float f);
        return new Vector3(x, h, f);
    }
    public static Quaternion Heading(float z) => Quaternion.LookRotation(Line(z + .12f) - Line(z - .12f),
                                                                         Vector3.up);
    public static Vector3 Point(float z, float x) => Line(z) + Heading(z) * Vector3.right * x;
    public static Vector3 RunnerPoint(float z, float side) =>
        Point(z, side + Trail.RiverOffset(z, side / 1.85f));
    // Forest floor beside the trail, following the rising banks. x is metres right of the centreline.
    public static Vector3 ForestFloor(float z, float x) => Point(z, x) + Vector3.up * Segment.BankHeight(z, x < 0 ? -1 : 1, Abs(x));
    public Forest()
    {
        for (int i = 0; i < Count; i++)
            sections[i] = new Segment();
        Update(0);
    }
    public void Update(float d,bool dense=true)
    {
        int start = FloorToInt(d / Length) - 1;
        for (int i = start; i < start + Count; i++)
        {
            var s = sections[(i + Count) % Count];
            // A fork choice changes the course past it, so those sections rebuild once.
            bool moved = s.version != Route.Version && (Route.LastFlip == float.MinValue || (i + 1) * Length > Route.LastFlip - 40);
            if (i != s.index || dense!=s.dense || moved)
                s.Populate(i,dense);
            s.version = Route.Version;
        }
    }
    sealed class Surface
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        readonly Mesh mesh = new Mesh();
        readonly bool needsTangents;
        public Surface(string name, Transform parent)
        {
            mesh.MarkDynamic();
            needsTangents=name=="Trail"||name=="Wood"||name=="Stone";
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
            if(v.Count==0)return;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            if(needsTangents)mesh.RecalculateTangents();
            v.Clear();
            indices.Clear();
            uv.Clear();
        }
    }
    sealed partial class Segment
    {
        public int index = int.MinValue;
        readonly Surface floor, earth, wood, leaves, fern, stone;
        System.Random rnd;
        float R(float a, float b) => Lerp(a, b, (float)rnd.NextDouble());
        static Vector3 Dir(float a) => new Vector3(Cos(a), 0, Sin(a));
        static Vector3 U => Vector3.up;
        public Segment()
        {
            var t = new GameObject("Shola canopy").transform;
            water=new Surface("River",t);
            grass=new Surface("Rice",t);
            floor = new Surface("Trail", t);
            earth = new Surface("Earth", t);
            wood = new Surface("Wood", t);
            leaves = new Surface("Leaves", t);
            fern = new Surface("Fern", t);
            stone = new Surface("Stone", t);
            cane=new Surface("Cane",t);mosshill=new Surface("Moss",t);glow=new Surface("Glow",t);
            SetPieceSurfaces(t);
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
        // Keep the worn earth wide enough for all three lanes. Ferns grow on
        // the softer, higher verge, which follows the same profile as the bank.
        static float WornWidth(float z, int side) =>
            2.52f + .14f * Sin(z * .31f + side) + .07f * Sin(z * .77f - side);
        static float VergeWidth(float z, int side) =>
            .47f + .15f * Sin(z * .54f - side) + .08f * Cos(z * 1.13f + side);
        internal static float BankHeight(float z, int side, float x)
        {
            float fromPath = x - WornWidth(z, side);
            float width = VergeWidth(z, side);
            return .12f * Clamp01(fromPath / width)
                + Max(0, fromPath - width) * (.23f + .14f * Sin(z * .21f + side));
        }
        readonly struct TrailRow
        {
            public readonly Vector3 leftBank, leftVerge, leftPath, rightPath, rightVerge, rightBank;
            // 'flat' (+1 or -1) levels that side's bank so a fork's other branch can run across it.
            public TrailRow(float z, int flat = 0)
            {
                var center = Line(z);
                var right = Heading(z) * Vector3.right;
                float left = WornWidth(z, -1), rightWidth = WornWidth(z, 1);
                leftPath = center - right * left;
                rightPath = center + right * rightWidth;
                leftVerge = leftPath - right * VergeWidth(z, -1) + U * .12f;
                rightVerge = rightPath + right * VergeWidth(z, 1) + U * .12f;
                leftBank = center - right * 21 + U * (flat < 0 ? -.02f : BankHeight(z, -1, 21));
                rightBank = center + right * 21 + U * (flat > 0 ? -.02f : BankHeight(z, 1, 21));
            }
        }
        void Ground(int z, Surface path, Surface verge)
        {
            var near = new TrailRow(z, open);
            for (int k = 0; k < Length; k++)
            {
                var far = new TrailRow(z + k + 1, open);
                float v = (z + k) * .2f, end = (z + k + 1) * .2f;
                if (Gap(z + k)) Chasm(near, far, z + k);
                else
                {
                    path.Face(near.leftPath, far.leftPath, far.rightPath, near.rightPath, 0, v, 1, end);
                    verge.Face(near.leftVerge, far.leftVerge, far.leftPath, near.leftPath, .06f, v, .18f, end);
                    verge.Face(near.rightPath, far.rightPath, far.rightVerge, near.rightVerge, .74f, v, .86f, end);
                }
                earth.Face(near.leftBank, far.leftBank, far.leftVerge, near.leftVerge, 0, v, 4, end);
                earth.Face(near.rightVerge, far.rightVerge, far.rightBank, near.rightBank, 0, v, 4, end);
                near = far;
            }
        }
        public bool dense;
        public void Populate(int id,bool detail)
        {
            dense=detail;
            index = id;
            rnd = new System.Random(unchecked(id * 7919 + 311));
            int z0 = id * Length;
            int area=Max(0,z0)/200%4;
            PrepareFork(z0);
            Ridge(z0);
            if (Trail.RiverFork(z0)) { RiverJunction(z0); Flush(); return; }
            if(Trail.Ford(z0)){Crossing(z0);Flush();return;}
            if(area==2)Grotto(z0);
            var path = area == 2 || z0 % 800 == 160 ? stone : area == 3 ? earth : floor;
            var verge = area == 2 ? mosshill : area == 0 ? earth : grass;
            Ground(z0, path, verge);
            Branch(z0); Rails(z0); Rope(z0);
            Vector3 Bank(float z,int side,float x)=>Point(z,x*side)+U*BankHeight(z,side,x);
            foreach(int s in sides){
                if(Cleared(s))continue;
                int count=area==2?4:area==1?7:area==3?9:13;
                if(!dense)count=(count+1)/2;
                for(int k=0;k<count;k++){
                    float z=z0+R(0,20),x=k%2==0?R(4.95f,7.8f):R(8.5f,17);
                    var p=Bank(z,s,x);
                    if(area==1)Bamboo(p,s);
                    else if(area==3)Fig(p,R(10,16));
                    else Tree(p,R(6.7f,13));
                }
                for(int k=0;k<(dense?37:18);k++){
                    float z=z0+R(0,20),x=R(2.96f,6.18f);
                    var p=Bank(z,s,x);
                    Plant(p,R(.36f,1.29f));
                    if(k%4==0)Rock(p-U*.13f,Min(x-2.67f,R(.25f,.93f)));
                    if(area==3&&k%5==0)Mushrooms(p);
                }
                if(area!=2){
                    Basis(z0+9);
                    var high=P(s*3.8f,6.6f,0);
                    Limb(P(s*6.7f,4.1f,0),high,.21f,.1f,7);
                    for(int k=0;k<5;k++){
                        var a=high+forward*(k*.16f);
                        Limb(a,a-U*R(1,4.1f),.037f,.011f,4);
                    }
                }
            }
            Flush();
        }
        void Flush(){
            water.Commit();grass.Commit();
            floor.Commit();
            earth.Commit();
            wood.Commit();
            leaves.Commit();
            fern.Commit();
            stone.Commit();
            cane.Commit();mosshill.Commit();glow.Commit();
            SetPieceFlush();
        }
    }
}
}
