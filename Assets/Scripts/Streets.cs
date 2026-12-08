using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Forest
{
    sealed partial class Segment
    {
        readonly Surface asphalt, plaster, ivory, tile, glass, teal, iron, lamp;
        // Local X faces across the road, local Z follows the street.
        Vector3 origin, right, forward;
        Vector3 P(float x,float y,float z) => origin + x*right + y*U + z*forward;
        void Box(Surface mat,float x,float y,float z,float w,float h,float depth)
        {
            Vector3 o=P(x-w*.5f,y,z-depth*.5f), a=right*w, b=U*h,c=forward*depth;
            mat.Face(o,o+b,o+b+a,o+a);
            mat.Face(o+a,o+a+b,o+a+b+c,o+a+c);
            mat.Face(o+c+a,o+c+a+b,o+c+b,o+c);
            mat.Face(o+c,o+c+b,o+b,o);
            mat.Face(o+b,o+b+c,o+b+c+a,o+b+a);
            mat.Face(o,o+a,o+a+c,o+c);
        }
        void Basis(float z)
        {
            origin=Line(z);
            forward=Vector3.ProjectOnPlane(Line(z+.25f)-Line(z-.25f),U).normalized;
            right=Vector3.Cross(U,forward);
        }
        void House(float z,int s,int area)
        {
            Basis(z);
            bool village=area==1,city=area==3;
            int floors=village?1:city?rnd.Next(5,10):rnd.Next(2,4);
            float front=R(5.6f,6.9f), depth=R(4.6f,7.1f), width=R(6.9f,8.8f), h=floors*3.12f;
            Surface wall=city?glass:(rnd.Next(3)==1?teal:ivory);
            Surface trim=rnd.Next(2)==0?ivory:teal;
            Box(wall,s*(front+depth/2),-1,0,depth,h+1,width);
            Box(stone,s*(front+depth/2),-.7f,0,depth+.34f,1.06f,width+.38f);
            for(int f=0;f<floors;f++)
            {
                float y=f*3.12f;
                Box(city?iron:trim,s*(front+depth*.5f),y+2.92f,0,depth+.55f,.19f,width+.52f);
                for(int j=-1;j<=1;j++)
                {
                    float centre=j*width*.305f;
                    bool door=f==0 && j==0;
                    float bottom=door?.27f:y+.87f, high=door?2.23f:1.55f;
                    Box(iron,s*(front-.052f),bottom,centre,.12f,high,1.79f);
                    Box(door?wood:(rnd.Next(6)==0?lamp:glass),s*(front-.13f),bottom+.075f,centre,.065f,high-.15f,1.59f);
                    Box(trim,s*(front-.19f),bottom,centre,.07f,high,.05f);
                    Box(trim,s*(front-.19f),bottom+high*.65f,centre,.07f,.06f,1.72f);
                    if(f>0)
                    {
                        Box(rnd.Next(5)==0?lamp:iron,s*(front+depth*.5f),bottom,-width/2-.06f,depth*.76f,1.42f,.085f);
                        break;
                    }
                }
                if(f>0)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        Box(trim,s*(front+depth*(.5f+.28f*j)),y+.2f,-width*.5f-.12f,.12f,2.75f,.17f);
                        if(j>=0)Box(rnd.Next(4)==0?lamp:iron,s*(front-.1f),y+.87f,j*width*.305f,.12f,1.55f,1.63f);
                    }
                }
            }
            if(village)
            {
                float mid=s*(front+depth*.5f), e=depth*.5f+.8f, l=width*.5f+.74f;
                for(int a=-1;a<=1;a+=2)
                {
                    tile.Face(P(mid+a*e,h,-l),P(mid,h+1.53f,-l),P(mid,h+1.53f,l),P(mid+a*e,h,l),0,0,3,4);
                    ivory.Face(P(mid-e,h,a*l),P(mid,h+1.52f,a*l),P(mid+e,h,a*l),P(mid+e,h,a*l));
                    Box(wood,s*(front-.68f),.19f,a*width*.41f,.17f,2.99f,.17f);
                }
                Box(tile,mid,h+1.5f,0,.24f,.18f,2*l);
            }
            else
            {
                Box(iron,s*(front+depth*.52f),h,1,2.1f,1.2f,2.8f);
                for(int i=0;i<12;i++)
                {
                    var mat=i%2==0?ivory:(s>0?teal:tile);
                    float a=width*(i/12f-.5f), b=a+width/12;
                    mat.Face(P(s*front,2.92f,a),P(s*(front-1.48f),2.41f,a),P(s*(front-1.48f),2.41f,b),P(s*front,2.92f,b));
                    Box(mat,s*(front-1.48f),2.23f,(a+b)/2,.06f,.18f,b-a);
                }
                Box(lamp,s*(front-.46f),2.55f,0,.12f,.09f,width*.65f);
            }
        }
        void Streets(int area,int start)
        {
            for(int s=-1;s<=1;s+=2)
            {
                if(area!=1||s<0){House(start+5,s,area);
                House(start+15,s,area);}
                Basis(start+(s<0?2:12));
                Box(iron,s*3.86f,-.35f,0,.092f,5.75f,.092f);
                Box(iron,s*3.29f,5.33f,0,1.25f,.085f,.085f);
                Box(lamp,s*2.82f,5.24f,0,.67f,.11f,.31f);
                if(area==1)
                {
                    for(int j=0;j<10;j++){
                        Basis(start+1+j*2);
                        Box(wood,s*3.64f,-.17f,0,.11f,1.09f,.12f);
                        for(int k=0;k<2;k++)Box(wood,s*3.64f,.36f+k*.41f,0,.08f,.09f,2.07f);
                    }
                }
            }
        }
        void Pave(float a,float b)
        {
            Vector3 V(float z,float x,float h=0)=>Point(z,x)+U*h;
            void Band(Surface mat,float x,float w,float height)
            {
                mat.Face(V(a,x,height),V(b,x,height),V(b,x+w,height),V(a,x+w,height));
            }
            asphalt.Face(V(a,-3.07f),V(b,-3.07f),V(b,3.07f),V(a,3.07f),0,a/3,2,b/3);
            if((int)a%6<3)Band(ivory,-.045f,.09f,.018f);
            foreach(int s in sides)
            {
                Band(ivory,s*2.83f-.04f,.08f,.018f);
                Band(plaster,s<0?-5.95f:3.05f,2.9f,.14f);
                ivory.Face(V(a,s*3.05f),V(a,s*3.05f,.15f),V(b,s*3.05f,.15f),V(b,s*3.05f));
            }
        }
        static readonly int[] sides={-1,1};
    }
}
}
