using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Forest
{
    sealed partial class Segment
    {
        readonly Surface water,grass;
        void RiverJunction(int start)
        {
            for (int z = start; z < start + Length; z++)
            {
                var left = RunnerPoint(z, -1.85f);
                var nextLeft = RunnerPoint(z + 1, -1.85f);
                var bank = RunnerPoint(z, 1.85f);
                var nextBank = RunnerPoint(z + 1, 1.85f);
                var right = Heading(z) * Vector3.right;
                var nextRight = Heading(z + 1) * Vector3.right;
                float v = z * .2f, end = (z + 1) * .2f;
                water.Face(Point(z, -18) - U * .42f, Point(z + 1, -18) - U * .42f,
                    nextBank - U * .42f, bank - U * .42f, 0, v, 6, end);
                floor.Face(bank - right, nextBank - nextRight, nextBank + nextRight, bank + right, 0, v, 1, end);
                earth.Face(bank - right - U * .55f, nextBank - nextRight - U * .55f,
                    nextBank - nextRight, bank - right, 0, v, 1, end);
                grass.Face(bank + right, nextBank + nextRight, Point(z + 1, 21), Point(z, 21), 0, v, 5, end);
                if (Trail.RiverLocal(z) < Trail.BridgeBreak || Trail.RiverLocal(z) >= Trail.BridgeBreak + 2)
                {
                    for (int log = -1; log <= 1; log++)
                        Limb(left + right * (.48f * log) - U * .25f,
                             nextLeft + nextRight * (.48f * log) - U * .25f, .29f, .29f, 8);
                }
                if (z % 5 == 0) Plant(bank + right * R(1.7f, 3), R(.5f, 1));
                if (z % 7 == 0) Rock(Point(z, -9) - U * .55f, R(.7f, 1.4f));
            }
        }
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
        // Sample both hills from course distance, including each section end.
        // Shared endpoints keep the skyline continuous when sections recycle.
        readonly struct Hillside
        {
            public readonly Vector3 foot, spur, saddle, crest;
            public Hillside(float z, int side)
            {
                Vector3 center = Line(z), outward = Heading(z) * Vector3.right * side;
                float spurHeight = 6.4f + 2.1f * Sin(z * .08f + side) + 1.2f * Cos(z * .22f - side);
                float crestHeight = 14 + 3.7f * Sin(z * .041f - side * 2) + 2.1f * Cos(z * .119f + side);
                foot = center + outward * (10.3f + .8f * Cos(z * .14f + side)) - U * .7f;
                spur = center + outward * (15 + 1.1f * Sin(z * .11f - side)) + U * spurHeight;
                saddle = center + outward * 18.6f + U * (spurHeight * .47f);
                // Keep the inner wall within the smallest bend radius (80 / pi).
                crest = center + outward * (23.4f + .75f * Cos(z * .063f + side)) + U * crestHeight;
            }
        }
        void Ridge(int start)
        {
            foreach (int side in sides)
            {
                if (Cleared(side)) continue;
                var near = new Hillside(start, side);
                int step = dense ? 4 : 5;
                for (int k = 0; k < Length; k += step)
                {
                    var far = new Hillside(start + k + step, side);
                    float v = (start + k) / 8f, end = (start + k + step) / 8f;
                    if (side < 0)
                    {
                        grass.Face(near.spur, far.spur, far.foot, near.foot, 1, v, 0, end);
                        grass.Face(near.saddle, far.saddle, far.spur, near.spur, 2, v, 1, end);
                        grass.Face(near.crest, far.crest, far.saddle, near.saddle, 3, v, 2, end);
                    }
                    else
                    {
                        grass.Face(near.foot, far.foot, far.spur, near.spur, 0, v, 1, end);
                        grass.Face(near.spur, far.spur, far.saddle, near.saddle, 1, v, 2, end);
                        grass.Face(near.saddle, far.saddle, far.crest, near.crest, 2, v, 3, end);
                    }
                    near = far;
                }
            }
        }
    }
}
}
