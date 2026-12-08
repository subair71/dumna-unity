using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Forest
{
    sealed partial class Segment
    {
        readonly Surface water,grass;
        void Crossing(int z)
        {
            Basis(z+10);
            for(int i=0;i<20;i++){
                float a=z+i;
                water.Face(Point(a,-17),Point(a+1,-17),Point(a+1,17),Point(a,17),0,a*.21f,6,(a+1)*.21f);
                for(int q=0;q<3;q++)
                    Box(wood,0,-.105f,i-10+(q+.5f)/3,1.64f,.18f,.322f);
                foreach(int s in sides){
                    if(i%3==0)Box(wood,.73f*s,-.6f,i-10,.14f,.69f,.16f);
                    Rock(P(s*R(6,12),-.45f,i-10),R(.7f,2));
                    if(i%3==1)Tree(P(s*R(12,15),-.4f,i-10),R(8,13));
                }
            }
            if(z%800==100){
                for(int k=0;k<13;k++)Rock(P(11.6f,-1,k-5),R(3.6f,5.5f));
                for(int k=0;k<8;k++){
                    float a=k*.72f-1.5f;
                    water.Face(P(6.2f,.01f,a),P(8.9f,5.1f,a),P(8.9f,5.1f,a+.74f),P(6.2f,.01f,a+.74f),k*.3f,0,(k+1)*.3f,3);
                }
            }
        }
        void Ridge(int z){
            Basis(z+10);
            foreach(int s in sides){
                float h=R(8,19);
                Vector3 summit=P(22*s,h,1);
                for(int k=0;k<12;k++){
                    Vector3 a=P(s*22,-3,0)+Dir(k*PI/6)*10,b=P(s*22,-3,0)+Dir((k+1)*PI/6)*10;
                    grass.Face(a,summit,summit,b,0,0,3,3);
                }
            }
        }
        void Paddy(int z){
            // One open terrace beside the village road.
            for(int i=0;i<20;i++){
                float a=z+i;
                for(int k=0;k<4;k++){
                    float x=5.6f+2.7f*k,y=.23f+.17f*k;
                    Vector3 V(float d,float l)=>Point(d,l)+U*y;
                    grass.Face(V(a,x),V(a+1,x),V(a+1,x+2.7f),V(a,x+2.7f),0,a*.5f,1,(a+1)*.5f);
                    water.Face(V(a,x)+U*.025f,V(a+1,x)+U*.025f,V(a+1,x+.32f)+U*.025f,V(a,x+.32f)+U*.025f);
                }
            }
            Basis(z+10);
            var p=P(6.35f,.15f,0);var top=p+U*8+right*.84f;
            Limb(p,top,.21f,.12f,8);
            for(int i=0;i<14;i++){
                Vector3 v=Dir(i*2.4f),w=Vector3.Cross(v,U)*.37f;
                var mid=top+v*1.6f+U*R(.2f,1);
                var tip=top+v*3.2f-U*R(.3f,2.1f);
                leaves.Face(top,mid-w,mid+w,top);
                leaves.Face(mid-w,tip,tip,mid+w);
            }
        }
    }
}
}
