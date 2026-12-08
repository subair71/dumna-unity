using UnityEngine;
namespace Dumna
{
public sealed class Monsoon
{
    public float Wet { get; private set; }
    readonly Light sun;
    readonly Mesh drops;
    readonly Transform rain;
    readonly Vector3[] points = new Vector3[3 * 540];
    readonly Material mud;
    readonly float gloss;
    readonly Color morning = new Color(.81f, .8f, .63f), storm = new Color(.38f, .49f, .53f);
    public Monsoon()
    {
        sun = new GameObject("First light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(37, 149, 0);
        sun.shadowBias = .036f;
        sun.shadowNormalBias = .33f;
        sun.shadowStrength = .83f;
        RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientGroundColor = new Color(.27f, .22f, .16f);
        RenderSettings.skybox = Resources.Load<Material>("Art/Dawn");
        mud = Resources.Load<Material>("Art/Trail");
        gloss = mud.GetFloat("_Smoothness");
        rain = new GameObject("Monsoon").transform;
        drops = new Mesh();
        drops.MarkDynamic();
        drops.vertices = points;
        int[] order = new int[points.Length];
        for (int j = 0; j < order.Length; j++)
            order[j] = j;
        drops.triangles = order;
        rain.gameObject.AddComponent<MeshFilter>().sharedMesh = drops;
        var render = rain.gameObject.AddComponent<MeshRenderer>();
        render.sharedMaterial = Resources.Load<Material>("Art/Rain");
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Restore()
    {
        if (mud)
            mud.SetFloat("_Smoothness", gloss);
    }
    public void Draw(float d, float time, Camera camera, bool ultra, bool weather)
    {
        float wet = weather ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.25f, .7f, -Mathf.Cos(d * .016f))) : 0;
        Wet = wet;
        float twilight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.83f,Mathf.Cos((d-700)*Mathf.PI/400)));
        float phase=Mathf.Repeat(d/800+.05f,1);
        sun.transform.rotation=Quaternion.Euler(8+52*(1-twilight),113+phase*360,0);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.27f,.22f,.16f),new Color(.06f,.09f,.16f),twilight);
        sun.color = Color.Lerp(new Color(1, .79f, .55f), new Color(.75f, .84f, 1), wet);
        sun.intensity = Mathf.Lerp(1.55f, .64f, wet) * (1-.72f*twilight);
        sun.shadows = ultra ? LightShadows.Soft : LightShadows.None;
        RenderSettings.fogDensity = .021f + wet * .013f;
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(morning, storm, wet),new Color(.44f,.43f,.54f),twilight*.72f);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.75f, .8f, .88f), new Color(.54f, .64f, .73f), wet);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.52f, .53f, .4f), storm, wet);
        RenderSettings.ambientSkyColor=Color.Lerp(RenderSettings.ambientSkyColor,new Color(.17f,.24f,.41f),twilight);
        RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,new Color(.13f,.16f,.26f),twilight);
        RenderSettings.skybox.SetFloat("_Exposure",1-.82f*twilight);
        float hollow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(110,81,Mathf.Abs(Mathf.Repeat(d,800)-500)));
        float bamboo=Mathf.SmoothStep(0,1,Mathf.InverseLerp(110,81,Mathf.Abs(Mathf.Repeat(d,800)-300)));
        RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.14f,.29f,.26f),hollow*.83f);
        RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.67f,.76f,.47f),bamboo*.64f);
        RenderSettings.fogDensity+=.011f*hollow+.006f*bamboo;
        sun.intensity*=1-.52f*hollow;
        mud.SetFloat("_Smoothness", gloss + .42f * wet);
        if(rain.gameObject.activeSelf!=(wet>.03f))rain.gameObject.SetActive(wet > .03f);
        if (!rain.gameObject.activeSelf)
            return;
        rain.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
        int count = (int)((ultra ? 540 : 240) * wet);
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Repeat(i * 17.11f - time * 1.5f, 16) - 8;
            float y = Mathf.Repeat(i * 3.317f - time * 14, 14) - 7;
            float z = Mathf.Repeat(i * 5.37f - d, 15) + 1;
            var p = new Vector3(x, y, z);
            points[i * 3] = p;
            points[i * 3 + 1] = p + new Vector3(.014f, .19f, 0);
            points[i * 3 + 2] = p + new Vector3(.024f, .19f, 0);
        }
        drops.SetVertices(points, 0, points.Length);
        drops.SetTriangles(indices, 0, count * 3, 0, false);
        drops.bounds = new Bounds(Vector3.forward * 8, Vector3.one * 24);
    }
    readonly int[] indices = Order();
    static int[] Order()
    {
        var ix = new int[1620];
        for (int i = 0; i < ix.Length; i++)
            ix[i] = i;
        return ix;
    }
}
}
