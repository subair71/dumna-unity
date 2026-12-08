using UnityEngine;
using System.IO;
namespace Dumna
{
public sealed class Bengal
{
    public readonly Transform root;
    readonly Transform body;
    readonly Transform[] bone;
    readonly Quaternion[,,] clips;
    readonly float[,] lift;
    readonly int frames;
    SkinnedMeshRenderer coat;
    public bool Fur
    {
        set => coat.enabled = value;
    }
    static Vector3 V(BinaryReader b) => new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
    public Bengal()
    {
        root = new GameObject("Bengal • player").transform;
        body = new GameObject("Stride").transform;
        body.SetParent(root, false);
        var data = Resources.Load<TextAsset>("Wild/Bengal");
        using (var b = new BinaryReader(new MemoryStream(data.bytes)))
        {
            if (b.ReadInt32() != 4301)
                throw new InvalidDataException();
            int n = b.ReadInt32();
            bone = new Transform[n];
            var bind = new Matrix4x4[n];
            string[] names = { "Back", "Pelvis", "Chest", "Head", "Tail base", "Tail A", "Tail B", "Tail tip" };
            for (int i = 0; i < n; i++)
            {
                int parent = b.ReadInt32();
                bone[i] = new GameObject(i < 8 ? names[i] : "Leg " + ((i - 8) / 4) + " joint " + i % 4).transform;
                bone[i].SetParent(parent < 0 ? body : bone[parent], false);
                bone[i].localPosition = V(b);
                bind[i] = bone[i].worldToLocalMatrix * body.localToWorldMatrix;
            }
            int parts = b.ReadInt32();
            for (int k = 0; k < parts; k++)
            {
                int slot = b.ReadInt32(), count = b.ReadInt32();
                var pos = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var weights = new BoneWeight[count];
                for (int i = 0; i < count; i++)
                {
                    pos[i] = V(b);
                    normals[i] = V(b);
                    uv[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                    weights[i] =
                        new BoneWeight { boneIndex0 = (int)b.ReadSingle(), boneIndex1 = (int)b.ReadSingle(),
                                         boneIndex2 = (int)b.ReadSingle(), boneIndex3 = (int)b.ReadSingle(),
                                         weight0 = b.ReadSingle(),         weight1 = b.ReadSingle(),
                                         weight2 = b.ReadSingle(),         weight3 = b.ReadSingle() };
                }
                int[] tris = new int[b.ReadInt32()];
                for (int i = 0; i < tris.Length; i++)
                    tris[i] = b.ReadInt32();
                var mesh = new Mesh { name = "Bengal " + slot, vertices = pos,   normals = normals,    uv = uv,
                                      triangles = tris,        bindposes = bind, boneWeights = weights };
                if (slot == 1)
                    mesh.RecalculateTangents();
                var r = new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
                r.transform.SetParent(body, false);
                r.sharedMesh = mesh;
                r.bones = bone;
                r.rootBone = bone[0];
                r.localBounds = new Bounds(Vector3.zero, new Vector3(5, 4, 3));
                r.sharedMaterial = Resources.Load<Material>("Art/Skin" + slot);
                if (slot == 7)
                {
                    coat = r;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            frames = b.ReadInt32();
            lift = new float[3, frames];
            clips = new Quaternion[3, frames, n];
            for (int a = 0; a < 3; a++)
                for (int f = 0; f < frames; f++)
                {
                    lift[a, f] = b.ReadSingle();
                    for (int i = 0; i < n; i++)
                        clips[a, f, i] =
                            new Quaternion(b.ReadSingle(), b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                }
        }
        Resources.UnloadAsset(data);
    }
    public void Pose(float distance, float rise, float slide, float lean, float impact, float idle, float time)
    {
        float t = Mathf.Repeat(distance / 10.68f, 1) * frames;
        int f = (int)t % frames, g = (f + 1) % frames;
        t -= Mathf.Floor(t);
        float Y(int a) => Mathf.Lerp(lift[a, f], lift[a, g], t);
        Quaternion Q(int a, int j) => Quaternion.Slerp(clips[a, f, j], clips[a, g, j], t);
        body.localPosition = Vector3.up * Mathf.Lerp(Mathf.Lerp(Y(0), Y(1), rise), Y(2), slide);
        float breath = idle * Mathf.Sin(time * 2.45f);
        body.localScale = new Vector3(1 + .025f * impact, 1 - .25f * slide - .068f * impact + breath * .012f, 1);
        body.localRotation = Quaternion.Euler(0, -90 + lean * 13, 0);
        for (int i = 0; i < bone.Length; i++)
            bone[i].localRotation = Quaternion.Slerp(Quaternion.Slerp(Q(0, i), Q(1, i), rise), Q(2, i), slide);
        bone[3].localRotation *= Quaternion.Euler(lean * 4, lean * 9 + idle * 8 * Mathf.Sin(time * .83f), breath * 2 - impact * 4);
        bone[2].localRotation *= Quaternion.Euler(0, lean * 4, breath * 1.4f);
        for (int i = 4; i < 8; i++)
            bone[i].localRotation *= Quaternion.Euler(0, -lean * (i-2) * 2.6f + idle * 8 * Mathf.Sin(time * 1.9f-i*.5f), impact * 3);
    }
}
}
