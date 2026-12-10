using UnityEngine;
namespace Dumna
{
// Moving parts of the set pieces: the mine cart around the tiger and the strap and pulley on the zip line.
public sealed class Rides
{
    Transform cart, strap, pulley;
    static Transform Shape(Transform parent, PrimitiveType type, string mat, Vector3 at, Vector3 size, Vector3 euler = default)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>());
        var t = g.transform;
        t.SetParent(parent, false);
        t.localPosition = at; t.localScale = size; t.localRotation = Quaternion.Euler(euler);
        g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Art/" + mat);
        return t;
    }
    void Build()
    {
        cart = new GameObject("Mine cart").transform;
        // Open wooden box with steel rims, low enough that the tiger's head and shoulders show.
        Shape(cart, PrimitiveType.Cube, "Wood", new Vector3(0, .32f, 0), new Vector3(1.02f, .08f, 1.9f));
        foreach (int s in new[] { -1, 1 })
        {
            Shape(cart, PrimitiveType.Cube, "Wood", new Vector3(s * .51f, .6f, 0), new Vector3(.07f, .56f, 1.9f));
            Shape(cart, PrimitiveType.Cube, "Wood", new Vector3(0, .6f, s * .95f), new Vector3(1.02f, .56f, .07f));
            Shape(cart, PrimitiveType.Cube, "Steel", new Vector3(s * .52f, .9f, 0), new Vector3(.09f, .06f, 1.96f));
            Shape(cart, PrimitiveType.Cube, "Steel", new Vector3(0, .9f, s * .97f), new Vector3(1.08f, .06f, .09f));
            foreach (int f in new[] { -1, 1 })
                Shape(cart, PrimitiveType.Cylinder, "Steel", new Vector3(s * .42f, .17f, f * .62f), new Vector3(.32f, .05f, .32f), new Vector3(0, 0, 90));
        }
        strap = Shape(null, PrimitiveType.Cylinder, "Wood", Vector3.zero, Vector3.one);
        pulley = Shape(null, PrimitiveType.Sphere, "Steel", Vector3.zero, Vector3.one * .26f);
        strap.name = "Zip strap"; pulley.name = "Zip pulley";
    }
    public void Draw(Trail run, Transform tiger)
    {
        if (cart == null) Build();
        float c = run.Cart, h = run.Hang;
        cart.gameObject.SetActive(c > 0);
        if (c > 0)
        {
            // Rises out of the rails at the portal, sinks back at the end, and jumps with the tiger.
            cart.SetPositionAndRotation(tiger.position + Vector3.up * (.75f * run.Rise - 1.3f * (1 - c)), tiger.rotation);
        }
        bool zip = h > 0;
        strap.gameObject.SetActive(zip); pulley.gameObject.SetActive(zip);
        if (!zip) return;
        Vector3 back = tiger.position + Vector3.up * .95f;
        Vector3 rope = Forest.Line(run.distance) + Vector3.up * Forest.RopeHeight(run.distance);
        float length = Mathf.Max(.1f, (rope - back).magnitude);
        strap.SetPositionAndRotation((rope + back) / 2, Quaternion.FromToRotation(Vector3.up, rope - back));
        strap.localScale = new Vector3(.05f, length / 2, .05f);
        pulley.position = rope;
    }
}
}
