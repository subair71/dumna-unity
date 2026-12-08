using System.Collections.Generic;
using UnityEngine;
namespace Dumna
{
public sealed class Pickups
{
    readonly List<Transform>[] pool = new List<Transform>[6];
    readonly int[] counts = new int[6];
    public Pickups()
    {
        for (int i = 0; i < 6; i++)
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
    static Transform Make(Token k)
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
            for (int i = -3; i <= 3; i++)
                Shape(t, PrimitiveType.Cylinder, "Gold", i * .26f, 1.36f, 0, .49f, .038f, .49f, 90);
        }
        else
        {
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
        System.Array.Clear(counts, 0, 6);
        foreach (var m in run.markers)
        {
            int k = (int)m.type;
            if (m.at - run.distance > 66 || m.at < run.distance - 4 || (m.used && k < 3))
                continue;
            int j = counts[k]++;
            if (pool[k].Count <= j)
                pool[k].Add(Make(m.type));
            var t = pool[k][j];
            t.gameObject.SetActive(true);
            t.position = Forest.Point(m.at, m.lane * 1.85f);
            t.rotation = Forest.Heading(m.at);
            if (k < 3)
            {
                t.position += Vector3.up * (.86f + .08f * Mathf.Sin(m.at + run.distance));
                t.Rotate(0, 34 * Mathf.Sin(run.distance * .54f + m.at * .1f), 0);
            }
        }
        for (int k = 0; k < 6; k++)
            for (int j = counts[k]; j < pool[k].Count; j++)
                pool[k][j].gameObject.SetActive(false);
    }
}
}
