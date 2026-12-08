using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
sealed class Wildlife
{
    // Two streamed meshes for the flock, prints and displaced river water.
    sealed class Batch{
        readonly Vector3[] v;
        readonly Mesh mesh=new Mesh();
        readonly int[] ix;
        int n;
        public Batch(string name,string material,int count){
            var go=new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=Resources.Load<Material>("Art/"+material);
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            v=new Vector3[count*3];ix=new int[v.Length];
            for(int i=0;i<ix.Length;i++)ix[i]=i;
            mesh.MarkDynamic();
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c){
            if(n+3>v.Length)return;
            v[n++]=a;v[n++]=b;v[n++]=c;
        }
        public void Commit(){
            mesh.Clear(false);
            if(n==0)return;
            mesh.SetVertices(v,0,n);
            mesh.SetTriangles(ix,0,n,0,true);
            n=0;
        }
    }
    readonly Batch black=new Batch("Swifts and tracks","Silt",900),white=new Batch("River spray","Rain",160);
    readonly Vector3[] prints=new Vector3[16], axes=new Vector3[16];
    readonly Batch flies=new Batch("Fireflies","Glow",120);
    int stamp,last;
    public void Reset(){last=stamp=0;}
    void Pad(Vector3 p,Vector3 f,Vector3 r){
        for(int k=0;k<7;k++){
            float a=k*2*PI/7,b=(k+1)*2*PI/7;
            black.Tri(p,p+f*Cos(a)+r*Sin(a),p+f*Cos(b)+r*Sin(b));
        }
    }
    public void Draw(Trail run,Bengal cat,float t,bool active,bool detail){
        float d=run.distance;
        int beat=Gallop.Beat(run.cycles);
        if(active&&beat!=last&&run.air<=0&&run.zone!=2&&!Trail.Ford(d)){
            int j=stamp++%16;
            var p=cat.Paw(beat);
            var forward=Forest.Heading(d)*Vector3.forward;
            float at=d+Vector3.Dot(p-Forest.Line(d),forward);
            p.y=Forest.Line(at).y+.018f;
            prints[j]=p;axes[j]=Forest.Heading(at)*Vector3.forward;
        }
        last=beat;
        for(int i=0;i<Min(stamp,16);i++){
            Vector3 f=axes[i],r=Vector3.Cross(Vector3.up,f).normalized,p=prints[i];
            Pad(p,f*.049f,r*.061f);
            for(int j=0;j<4;j++)Pad(p+f*(j==0||j==3?.054f:.077f)+r*(j-1.5f)*.039f,f*.025f,r*.018f);
        }
        if(detail){
            for(int i=0;i<7;i++){
                float a=t*1.6f+i*.64f;
                var p=Forest.Point(d+17+i*1.9f,7*Sin(a*.43f))+Vector3.up*(5+i*.47f+.35f*Cos(a));
                var dir=Forest.Heading(d+17)*Vector3.right;
                for(int s=-1;s<=1;s+=2){
                    var w=dir*s*.4f+Vector3.up*(.16f*Sin(t*13+i));
                    black.Tri(p,p+w*.54f+Vector3.up*.052f,p+w-Forest.Heading(d)*Vector3.forward*.17f);
                    black.Tri(p,p+w*.54f+Vector3.up*.052f,p-Forest.Heading(d)*Vector3.forward*.13f);
                }
            }
        }
        if(run.Swim>.05f)for(int i=0;i<60;i++){
            float a=Repeat(t*2.7f+i*.371f,1);
            var p=Forest.Point(d+.54f-2.3f*a,run.x*1.85f+(i%2==0?1:-1)*(.18f+.69f*a));
            p.y+=.03f+run.Swim*Sin(PI*a)*(.1f+.025f*(i%8));
            white.Tri(p,p+Vector3.up*(.045f*(1-a)),p+Vector3.right*.035f);
        }
        if(detail&&run.zone==3)for(int i=0;i<52;i++){
            float z=Floor(d/30)*30+i*.57f;
            if(z<d-3)z+=30;
            var a=Forest.Point(z,(i%2==0?-1:1)*(3+.94f*Sin(i*7.2f+t)))+Vector3.up*(1.6f+1.18f*Cos(i*1.4f+t*.96f));
            var v=Forest.Heading(z)*Vector3.right*(.024f+.019f*Sin(i*6.72f+t*3));
            flies.Tri(a-v,a+Vector3.up*.045f,a+v);
        }
        flies.Commit();black.Commit();white.Commit();
    }
}
}
