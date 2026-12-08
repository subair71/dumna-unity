using System;
using UnityEngine;
namespace Dumna
{
    // Two strides include a full tail wave. Transforms are expressed in parent space.
    public sealed class Gallop
    {
        public const int Count = 192, Joints = 24;
        public const float Length = 5.12f;
        readonly Vector3[,] position = new Vector3[Count,Joints];
        readonly Quaternion[,] rotation = new Quaternion[Count,Joints];
        public Gallop(string data)
        {
            var bytes = Convert.FromBase64String(data);
            if (bytes.Length != Count*Joints*8) throw new FormatException("Invalid Bengal motion data");
            int n = 0;
            float Next()
            {
                int i=n; n+=2;
                return unchecked((short)(bytes[i] | bytes[i+1]<<8))*.0001f;
            }
            for(int f=0;f<Count;f++)
                for(int j=0;j<Joints;j++)
                {
                    position[f,j] = new Vector3(Next(),Next(),Next());
                    rotation[f,j] = Quaternion.AngleAxis(Next()*Mathf.Rad2Deg,Vector3.forward);
                }
        }
        public void Sample(float cycles, int j, out Vector3 p, out Quaternion r)
        {
            float t=Mathf.Repeat(cycles,2)*96;
            int f=Mathf.FloorToInt(t), a=f%Count, b=(a+1)%Count;
            p=Vector3.Lerp(position[a,j],position[b,j],t-f);
            r=Quaternion.Slerp(rotation[a,j],rotation[b,j],t-f);
        }
        public static int Beat(float cycles)
        {
            int i=Mathf.FloorToInt(cycles);
            float t=cycles-i;
            return i*4+(t<.08f?0:t<.168f?1:t<.565f?2:t<.653f?3:4);
        }
    }
}
