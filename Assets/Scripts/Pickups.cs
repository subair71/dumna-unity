using System.Collections.Generic;
using UnityEngine;
namespace Dumna
{
public sealed class Pickups
{
    readonly List<Transform>[] pool = new List<Transform>[10];
    readonly int[] counts = new int[10];
    public Pickups()
    {
        for (int i = 0; i < pool.Length; i++)
            pool[i] = new List<Transform>();
    }
    static void Shape(Transform t, PrimitiveType type, string mat, float x, float y, float z, float w, float h,
                      float d, float angle = 0, float pitch = 0)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(t, false);
        g.transform.localPosition = new Vector3(x, y, z);
        g.transform.localScale = new Vector3(w, h, d);
        g.transform.localRotation = Quaternion.Euler(pitch, 0, angle);
        g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Art/" + mat);
    }
    static void StreetObstacle(Transform t,Token k)
    {
        void Part(string m,float x,float y,float z,float w,float h,float d,float angle=0)
            =>Shape(t,PrimitiveType.Cube,m,x,y,z,w,h,d,angle);
        if(k==Token.Log)
        {
            Part("Iron",0,.33f,0,1.64f,.51f,.34f);
            for(int i=-2;i<=2;i++)Part("Gold",i*.32f,.33f,-.18f,.142f,.49f,.035f,-22);
            foreach(int side in new[]{-1,1})Part("Ivory",side*.67f,.08f,0,.21f,.16f,.66f);
        }
        else if(k==Token.Arch)
        {
            foreach(int side in new[]{-1,1})Part("Iron",side*.85f,1,0,.115f,2,.16f);
            Part("Teal",0,1.58f,0,1.84f,.85f,.16f);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2)
                Part("Light",i*.55f+j*.108f,1.57f,-.10f,.31f,.075f,.055f,j*40);
        }
        else
        {
            // Rear silhouette of a stopped delivery van.
            Part("Ivory",0,.94f,.76f,1.54f,1.46f,2.04f);
            Part("Teal",0,.55f,-.28f,1.55f,.55f,.12f);
            Part("Iron",0,.25f,-.3f,1.62f,.13f,.17f);
            Part("Light",0,.49f,-.35f,.46f,.14f,.05f);
            Part("Iron",0,1.16f,-.28f,.034f,.87f,.06f);
            foreach(int side in new[]{-1,1}){
                Part("Glass",side*.36f,1.20f,-.295f,.60f,.57f,.07f);
                Part("TailLight",side*.65f,.61f,-.36f,.135f,.275f,.06f);
                Part("Iron",side*.62f,.19f,.29f,.24f,.38f,.44f);
                Part("Iron",side*.62f,.19f,1.48f,.24f,.38f,.44f);
            }
        }
    }
    static Transform Make(Token k,bool street)
    {
        Transform t = new GameObject(k.ToString()).transform;
        if(street)StreetObstacle(t,k);
        else if (k == Token.Log)
        {
            Shape(t, PrimitiveType.Cylinder, "Wood", 0, .32f, 0, .66f, .87f, .66f, 90);
            Shape(t, PrimitiveType.Cylinder, "Wood", .31f, .58f, 0, .16f, .21f, .16f, -35);
        }
        else if (k == Token.Rock)
        {
            Shape(t, PrimitiveType.Sphere, "Stone", .12f, .57f, 0, 1.54f, 2.13f, 1.32f, 21);
            Shape(t, PrimitiveType.Sphere, "Stone", -.43f, .34f, 0, .92f, 1.43f, 1.28f, -26);
        }
        else if (k == Token.Arch)
        {
            for (int i = -1; i <= 1; i += 2)
                Shape(t, PrimitiveType.Cylinder, "Wood", i * .86f, 1.04f, 0, .16f, 1.1f, .16f);
            Shape(t, PrimitiveType.Cylinder, "Wood", 0, 1.36f, 0, .47f, 1.02f, .47f, 90);
            for (int i = -3; i <= 3; i++)
                Shape(t, PrimitiveType.Cylinder, "Gold", i * .26f, 1.36f, 0, .49f, .038f, .49f, 90);
        }
        else
        {
            if(k==Token.Magnet)
            {
                for(int i=-1;i<=1;i+=2){
                    Shape(t,PrimitiveType.Cube,"Magnet",.17f*i,.02f,0,.126f,.45f,.125f);
                    Shape(t,PrimitiveType.Cube,"Light",.17f*i,.226f,0,.13f,.10f,.127f);
                }
                Shape(t,PrimitiveType.Cube,"Magnet",0,-.18f,0,.45f,.125f,.125f);
                return t;
            }
            string mat = k == Token.Paw ? "Gold" : k == Token.Shield ? "Jade" : "Violet";
            Shape(t, PrimitiveType.Cylinder, mat, 0, 0, 0, .55f, .048f, .55f, 0, 90);
            Shape(t, PrimitiveType.Sphere, "Ink", 0, -.056f, -.05f, .22f, .177f, .046f);
            for (int i = 0; i < 4; i++)
                Shape(t, PrimitiveType.Sphere, "Ink", (i - 1.5f) * .088f, i == 1 || i == 2 ? .114f : .065f, -.05f,
                      .071f, .093f, .035f);
        }
        return t;
    }
    public void Draw(Trail run)
    {
        System.Array.Clear(counts, 0, counts.Length);
        foreach (var m in run.markers)
        {
            bool street=m.IsHazard && m.District>0;
            int k = (int)m.type+(street?4:0);
            if (m.at - run.distance > 66 || m.at < run.distance - 4 || (m.used && !m.IsHazard))
                continue;
            int j = counts[k]++;
            if (pool[k].Count <= j)
                pool[k].Add(pool[k].Count==0?Make(m.type,street):Object.Instantiate(pool[k][0]));
            var t = pool[k][j];
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            float z=m.Position(run.distance);
            t.position = Forest.Point(z, m.lane * 1.85f);
            t.rotation = Forest.Heading(z);
            if (!m.IsHazard)
            {
                t.position += Vector3.up * (.86f + .08f * Mathf.Sin(m.at + run.distance));
                if(m.type==Token.Paw && run.magnet>0){
                    float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,.55f,m.at-run.distance));
                    t.position=Vector3.Lerp(t.position,Forest.Point(run.distance+.5f,run.x*1.85f)+Vector3.up*(.78f+run.Rise),pull);
                }
                t.Rotate(0, 34 * Mathf.Sin(run.distance * .54f + m.at * .1f), 0);
            }
        }
        for (int k = 0; k < pool.Length; k++)
            for (int j = counts[k]; j < pool[k].Count; j++)
                if(pool[k][j].gameObject.activeSelf)pool[k][j].gameObject.SetActive(false);
    }
}
}
