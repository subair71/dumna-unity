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
                // Three fallen trunks form the dry crossing.
                if(i==0)for(int k=-1;k<=1;k++)
                    Limb(P(k*.51f,-.24f,-10),P(k*.51f,-.24f,10),.30f,.30f,10);
                foreach(int s in sides){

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
    }
}
}
