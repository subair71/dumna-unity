using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dumna
{
public sealed partial class Forest
{
    const int Length = 20, Count = 7;
    readonly Segment[] sections = new Segment[Count];
    // Two tangent quarter circles with continuous heading and unit horizontal arc length.
    public static Vector3 Line(float z)
    {
        const float r=80/PI;
        float block=Floor(z/400), d=z-block*400;
        float x=block*(230+2*r), f=block*(90+2*r);
        if(d<40)f+=d;
        else if(d<80){float a=(d-40)/r;x+=r*(1-Cos(a));f+=40+r*Sin(a);}
        else if(d<310){x+=r+d-80;f+=40+r;}
        else if(d<350){float a=(d-310)/r;x+=r+230+r*Sin(a);f+=40+r+r*(1-Cos(a));}
        else {x+=230+2*r;f+=40+2*r+d-350;}
        float h=(1.25f*Sin(z*.043f)+.38f*Sin(.078f*z));
        float loc=Repeat(z,800);
        h*=SmoothStep(0,1,InverseLerp(20,37,Abs(loc-120)));
        if(loc>=160&&loc<180)h+=1.65f*Pow(Sin((loc-160)*PI/20),2);
        return new Vector3(x,h,f);
    }
    public static Quaternion Heading(float z) => Quaternion.LookRotation(Line(z + .12f) - Line(z - .12f),
                                                                         Vector3.up);
    public static Vector3 Point(float z, float x) => Line(z) + Heading(z) * Vector3.right * x;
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
            if (i != s.index || dense!=s.dense)
                s.Populate(i,dense);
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
        public bool dense;
        public void Populate(int id,bool detail)
        {
            dense=detail;
            index = id;
            rnd = new System.Random(unchecked(id * 7919 + 311));
            int z0 = id * Length;
            int area=Max(0,z0)/200%4;
            if(Trail.Ford(z0)){Crossing(z0);Flush();return;}
            if(area==2)Grotto(z0);
            Ridge(z0);
            float Edge(float z,int side)=>2.98f+.32f*Sin(z*.45f+side)+.18f*Sin(z*1.24f-side);
            Vector3 Bank(float z,int side,float x)=>Point(z,x*side)+U*(Max(0,x-Edge(z,side))*(.23f+.14f*Sin(z*.21f+side)));
            for(int k=0;k<Length;k++){
                float a=z0+k,b=a+1;
                float al=Edge(a,-1),ar=Edge(a,1),bl=Edge(b,-1),br=Edge(b,1);
                var surface=area==2?mosshill:area==1?earth:area==3?grass:floor;
                if(a%800>=160&&a%800<180)surface=stone;
                surface.Face(Point(a,-al),Point(b,-bl),Point(b,br),Point(a,ar),0,a/5,1,b/5);
                foreach(int s in sides){
                    float x=Edge(a,s),y=Edge(b,s);
                    if(s<0)earth.Face(Bank(a,s,21),Bank(b,s,21),Bank(b,s,y),Bank(a,s,x),0,a/5,4,b/5);
                    else earth.Face(Bank(a,s,x),Bank(b,s,y),Bank(b,s,21),Bank(a,s,21),0,a/5,4,b/5);
                }
            }
            foreach(int s in sides){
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
        }
    }
}
}
