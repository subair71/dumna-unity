using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Forest
{
    sealed partial class Segment
    {
        static readonly int[] sides={-1,1};
        Vector3 origin, right, forward;
        Vector3 P(float x,float y,float z) => origin + x*right + y*U + z*forward;
        void Basis(float z)
        {
            origin=Line(z);
            forward=Vector3.ProjectOnPlane(Line(z+.25f)-Line(z-.25f),U).normalized;
            right=Vector3.Cross(U,forward);
        }
        readonly Surface cane,mosshill,glow;
        void Bamboo(Vector3 p,int s)
        {
            int count=dense?7:4;
            for(int j=0;j<count;j++){
                var bottom=p+Dir(j*2.4f)*R(.08f,.56f)-U*.23f;
                var top=bottom+U*R(8,15)+Dir(j*2.4f)*R(.4f,1.8f);
                float radius=R(.056f,.115f);
                for(int k=0;k<6;k++){
                    var a=Dir(k*PI/3)*radius;var b=Dir((k+1)*PI/3)*radius;
                    cane.Face(bottom+a,top+a*.58f,top+b*.58f,bottom+b,0,0,1,6);
                }
                for(int k=1;k<10;k++){
                    Vector3 joint=Vector3.Lerp(bottom,top,k*.095f);
                    if(k%3==0)Limb(joint,joint+U*.04f,radius*1.06f,radius,5);
                    if(k<4)continue;
                    var b=joint+Dir(k*1.71f+j)*1.8f-U*.38f;
                    var w=Vector3.Cross(b-joint,U)*.29f;
                    leaves.Face(joint-w,b-w,b+w,joint+w,.14f,.54f,.99f,.99f);
                }
            }
        }
        void Grotto(int start){
            for(int i=0;i<20;i+=4){
                Basis(start+i+2);
                foreach(int s in sides){
                    var p=P(s*R(6.4f,7.5f),-.4f,0);
                    Rock(p,R(2.45f,3.25f));
                    for(int j=0;j<5;j++){
                        var a=j*PI/10;var b=(j+1)*PI/10;
                        Vector3 Q(float angle,float offset)=>P(s*5.3f*Cos(angle),2.2f+5.5f*Sin(angle),offset);
                        if(start%60!=0||j<3)
                            mosshill.Face(Q(a,-2.2f),Q(b,-2.2f),Q(b,2.2f),Q(a,2.2f),0,0,1,1);
                    }
                    if(i%8==0){
                        var q=P(s*3.95f,5.7f,0);
                        Limb(q,q-U*2.8f,.035f,.014f,4);
                        Plant(q-U*2.71f,.57f);
                    }
                }
            }
        }
        void Fig(Vector3 p,float h){
            Tree(p,h);
            for(int i=0;i<6;i++){
                var u=Dir(i*PI/3);
                var root=p+u*1.36f-U*.25f;
                Limb(root,p+U*2.08f,.115f,.29f,6);
                var high=p+U*(h*.66f)+u*1.58f;
                Limb(p+U*(h*.52f),high,.14f,.058f,5);
                Limb(high,high-U*R(2,5),.051f,.012f,4);
            }
        }
        void Mushrooms(Vector3 p){
            for(int i=0;i<5;i++){
                var a=p+Dir(i*2.4f)*R(.08f,.41f);
                var b=a+U*R(.1f,.31f);
                Limb(a-U*.06f,b,.021f,.012f,4);
                float size=R(.07f,.135f);
                for(int j=0;j<6;j++){
                    Vector3 v=b+Dir(j*PI/3)*size,w=b+Dir((j+1)*PI/3)*size;
                    glow.Face(v,b+U*.06f,b+U*.06f,w);
                }
            }
        }
    }
}
}
