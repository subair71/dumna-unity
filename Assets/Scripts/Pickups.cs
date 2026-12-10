using System.Collections.Generic;
using UnityEngine;
namespace Dumna
{
public sealed class Pickups
{
    // Slots 0-6 follow Token; 7 and 8 hold red and blue coins, 9 gems. Gaps are part of the forest.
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
    static Transform Make(Token k, int value = 1)
    {
        Transform t = new GameObject(k.ToString()).transform;
        if (k == Token.Log)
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
            for(int i=-3;i<=3;i++)
                Shape(t,PrimitiveType.Cylinder,"Cane",i*.25f,1.39f,0,.49f,.04f,.49f,90);
        }
        else
        {
            if(k==Token.Gem)
            {
                // A double cone: an octahedron-like gem.
                Shape(t,PrimitiveType.Cube,"Gem",0,0,0,.36f,.36f,.36f,45,45);
                Shape(t,PrimitiveType.Cube,"Light",0,0,0,.18f,.18f,.4f,45,45);
                return t;
            }
            if(k==Token.Magnet)
            {
                for(int i=-1;i<=1;i+=2){
                    Shape(t,PrimitiveType.Cube,"Magnet",.17f*i,.02f,0,.126f,.45f,.125f);
                    Shape(t,PrimitiveType.Cube,"Light",.17f*i,.226f,0,.13f,.10f,.127f);
                }
                Shape(t,PrimitiveType.Cube,"Magnet",0,-.18f,0,.45f,.125f,.125f);
                return t;
            }
            string mat = k == Token.Paw ? (value == 3 ? "Sapphire" : value == 2 ? "Ruby" : "Gold") : k == Token.Shield ? "Jade" : "Violet";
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
            if(m.type==Token.Gap)continue;
            int k=m.type==Token.Paw&&m.value>1?5+m.value:m.type==Token.Gem?9:(int)m.type;
            if (m.at - run.distance > 66 || m.at < run.distance - 4 || (m.used && !m.IsHazard))
                continue;
            int j = counts[k]++;
            if (pool[k].Count <= j)
                pool[k].Add(pool[k].Count==0?Make(m.type,m.value):Object.Instantiate(pool[k][0]));
            var t = pool[k][j];
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            float z=m.Position(run.distance);
            t.position = Forest.Point(z, m.Lane * 1.85f);
            t.rotation = Forest.Heading(z);
            if (!m.IsHazard)
            {
                // Zip line coins hang at the tiger's height under the rope.
                t.position += Vector3.up * (.86f + 2.4f * Trail.ZipAt(m.at) + .08f * Mathf.Sin(m.at + run.distance));
                if(m.type==Token.Paw && (run.magnet>0||run.Boosting)){
                    float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,.55f,m.at-run.distance));
                    t.position=Vector3.Lerp(t.position,Forest.Point(run.distance+.5f,run.Reach*1.85f)+Vector3.up*(.78f+run.Rise),pull);
                }
                t.Rotate(0, 45 * Mathf.Sin(run.distance * .54f + m.at * .1f), 0);
            }
        }
        for (int k = 0; k < pool.Length; k++)
            for (int j = counts[k]; j < pool[k].Count; j++)
                if(pool[k][j].gameObject.activeSelf)pool[k][j].gameObject.SetActive(false);
    }
}
}
