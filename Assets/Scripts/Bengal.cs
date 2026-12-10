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
    readonly Vector3[] rest;
    readonly Gallop gait, sprint;
    SkinnedMeshRenderer coat;
    readonly System.Collections.Generic.List<SkinnedMeshRenderer> face=new System.Collections.Generic.List<SkinnedMeshRenderer>();
    static readonly int[] feet={1,2,3,0};
    public Vector3 Paw(int beat)=>bone[11+feet[beat%4]*4].position;
    public void Weather(float wet){
        foreach(var m in pigment)if(m)m.SetFloat("_Wet",wet);
    }
    static void Expression(Mesh mesh,Vector3[] vertices,int slot){
        var blink=new Vector3[vertices.Length];var ears=new Vector3[vertices.Length];
        for(int i=0;i<vertices.Length;i++){
            var v=vertices[i];float z=Mathf.Abs(v.z);
            float mask=Mathf.Clamp01(1-Mathf.Abs(z-.117f)/.055f)*Mathf.Clamp01((v.x-1.04f)*21);
            float lid=Mathf.Clamp01(1-Mathf.Abs(v.y-1.109f)/.052f);
            if(slot==2||slot==5)blink[i]=new Vector3(-.022f,(1.109f-v.y)*.97f,0);
            else blink[i]=new Vector3(.014f,(1.109f-v.y)*.94f,0)*mask*lid;
            if(v.x>.77f&&v.x<1.01f&&z>.076f){
                float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,1.28f,v.y));
                ears[i]=new Vector3(-.046f,-.022f,Mathf.Sign(v.z)*.028f)*lift*(v.z>0?1:.4f);
            }
        }
        mesh.AddBlendShapeFrame("Blink",100,blink,null,null);
        mesh.AddBlendShapeFrame("Listen",100,ears,null,null);
    }
    readonly Material[] pigment=new Material[2];
    public void SetCoat(int type)
    {
        foreach(var m in pigment)if(m)m.SetFloat("_Variant",type);
    }
    public void Dispose()
    {
        foreach(var m in pigment)if(m)UnityEngine.Object.Destroy(m);
    }
    public bool Fur
    {
        set => coat.enabled = value;
    }
    static Vector3 V(BinaryReader b) => new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
    public Bengal()
    {
        root = new GameObject("Bengal • player").transform;
        gait = new Gallop(Resources.Load<TextAsset>("Gallop").text);
        sprint = new Gallop(Resources.Load<TextAsset>("Sprint").text);
        body = new GameObject("Stride").transform;
        body.SetParent(root, false);
        var data = Resources.Load<TextAsset>("Wild/Bengal");
        using (var b = new BinaryReader(new MemoryStream(data.bytes)))
        {
            if (b.ReadInt32() != 4301)
                throw new InvalidDataException();
            int n = b.ReadInt32();
            bone = new Transform[n];
            rest = new Vector3[n];
            var bind = new Matrix4x4[n];
            string[] names = { "Back", "Pelvis", "Chest", "Head", "Tail base", "Tail A", "Tail B", "Tail tip" };
            for (int i = 0; i < n; i++)
            {
                int parent = b.ReadInt32();
                bone[i] = new GameObject(i < 8 ? names[i] : "Leg " + ((i - 8) / 4) + " joint " + i % 4).transform;
                bone[i].SetParent(parent < 0 ? body : bone[parent], false);
                rest[i] = bone[i].localPosition = V(b);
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
                if (slot == 1 || slot == 7)
                {
                    // Keep hair coordinates in bind space so the fur follows the skin.
                    mesh.SetUVs(2, new System.Collections.Generic.List<Vector3>(pos));
                    if (slot == 1) mesh.RecalculateTangents();
                }
                var r = new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
                r.transform.SetParent(body, false);
                if(slot!=3){
                    Expression(mesh,pos,slot);
                    face.Add(r);
                }
                r.sharedMesh = mesh;
                r.quality = SkinQuality.Bone4;
                r.bones = bone;
                r.rootBone = bone[0];
                r.localBounds = new Bounds(Vector3.zero, new Vector3(5, 4, 3));
                r.sharedMaterial = Resources.Load<Material>("Art/Skin" + slot);
                if(slot==1||slot==7)
                {
                    var pigmentLayer=new Material(r.sharedMaterial);
                    r.sharedMaterial=pigmentLayer;
                    pigment[slot==1?0:1]=pigmentLayer;
                }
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
    // Secondary motion state: tail springs, gaze, effort.
    readonly float[] tailYaw = new float[4], tailYawV = new float[4], tailPitch = new float[4], tailPitchV = new float[4];
    float last = -1, leanBefore, pressBefore, effort, gasp, lookYaw, lookPitch, lookYawV, lookPitchV, gazeYaw, gazePitch, nextGaze;
    static float Pitch(Quaternion q) { float z = q.eulerAngles.z; return z > 180 ? z - 360 : z; }
    public void Pose(Trail run, float slide, float lean, float idle, float time, float swim)
    {
        float cycles = run.cycles, rise = run.Rise, impact = run.impact;
        float dt = last < 0 ? 0 : Mathf.Clamp(time - last, 0, .05f);
        if (time < last) dt = 0;
        last = time;
        float pace = Mathf.InverseLerp(8, 24, run.Speed) * (1 - idle);
        // Effort builds while sprinting and fades slowly, so the tiger keeps panting after a fast stretch.
        effort = Mathf.MoveTowards(effort, pace, dt * (pace > effort ? .22f : .07f));
        gasp += dt * (2.45f + 5.2f * effort);
        float t = Mathf.Repeat(cycles, 2) * frames * .5f;
        int f = (int)t % frames, g = (f + 1) % frames;
        t -= Mathf.Floor(t);
        float Y(int a) => Mathf.Lerp(lift[a, f], lift[a, g], t);
        Quaternion Q(int a, int j) => Quaternion.Slerp(clips[a, f, j], clips[a, g, j], t);
        float blink=Mathf.SmoothStep(0,1,1-Mathf.Abs(Mathf.Repeat(time+1.37f,4.83f)-2.415f)/.105f);
        // Ears flick while resting and pin back as the run gets fast.
        float listen=Mathf.Max(Mathf.Pow(Mathf.Max(0,Mathf.Sin(time*2.34f)),14)*(.48f+.52f*idle), .7f*pace);
        foreach(var skin in face){skin.SetBlendShapeWeight(0,100*blink);skin.SetBlendShapeWeight(1,100*listen);}
        float breath = (idle+.28f+.55f*effort)*Mathf.Sin(gasp);
        float action = Mathf.Max(rise,slide);
        // Load the legs over the first few frames of contact, then release into the next stride.
        float compression = Mathf.Lerp(impact, Mathf.Sin(Mathf.PI * impact), .82f);
        body.localPosition=Vector3.up*(Y(1)*rise + Y(2)*slide + .004f);
        body.localScale = new Vector3(1 + .021f * compression, 1 - .25f * slide - .067f * compression + .009f*breath, 1+.018f*breath);
        body.localRotation = Quaternion.Euler(0, -90 + lean * 10, 0);
        float stride=Mathf.InverseLerp(11,24,run.Speed);
        float mix = Mathf.Max(idle,action);
        for(int i=0;i<bone.Length;i++)
        {
            gait.Sample(cycles,i,out var p,out var q);
            if(stride>0){
                sprint.Sample(cycles,i,out var reach,out var swing);
                p=Vector3.Lerp(p,reach,stride);
                q=Quaternion.Slerp(q,swing,stride);
            }
            bone[i].localPosition=Vector3.Lerp(p,rest[i],mix);
            if (rise>0) q=Quaternion.Slerp(q,Q(1,i),rise);
            if (slide>0) q=Quaternion.Slerp(q,Q(2,i),slide);
            bone[i].localRotation=Quaternion.Slerp(q,Quaternion.identity,idle);
        }
        if (rise > 0)
        {
            // The chest leads on launch. After the apex the forepaws unfold ahead of the hindquarters.
            float progress = run.JumpProgress;
            float pitch = 21 * rise * (1 - 2 * progress);
            float extend = rise * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .78f, progress));
            float gather = rise - extend;
            bone[0].localRotation *= Quaternion.Euler(0, 0, pitch);
            bone[3].localRotation *= Quaternion.Euler(0, 0, -.6f * pitch);
            for (int leg = 0; leg < 4; leg++)
            {
                bool fore = leg >= 2;
                int upper = 8 + leg * 4;
                float reach = fore ? 10 * extend - 13 * gather : 30 * extend - 15 * gather;
                float flex = fore ? 9 * extend - 18 * gather : -7 * extend;
                bone[upper].localRotation *= Quaternion.Euler(0, 0, reach);
                bone[upper + 1].localRotation *= Quaternion.Euler(0, 0, flex);
                bone[upper + 3].localRotation *= Quaternion.Euler(0, 0, -.6f * (reach + flex));
            }
        }
        if(swim>0){
            for(int j=8;j<24;j++){
                int leg=(j-8)/4;
                float a=cycles*6.283185f+(leg==1||leg==2?Mathf.PI:0);
                float turn=(j%4==0?37*Mathf.Sin(a):j%4==1?24*Mathf.Cos(a):10*Mathf.Sin(a+.5f));
                bone[j].localPosition=Vector3.Lerp(bone[j].localPosition,rest[j],swim);
                bone[j].localRotation=Quaternion.Slerp(bone[j].localRotation,Quaternion.Euler(0,0,turn),swim);
            }
            bone[3].localPosition+=Vector3.up*.16f*swim;
            bone[3].localRotation*=Quaternion.Euler(0,0,16*swim);
        }
        // Head stabilisation: a running cat holds its eyes level while the back pitches through the stride.
        float steady = .62f * (1 - idle) * (1 - swim) * (1 - .75f * rise) * (1 - .5f * slide);
        float sway = Pitch(bone[0].localRotation) + Pitch(bone[2].localRotation);
        // Gaze: into a lane change before the body follows, and around the forest when standing.
        if (idle > .5f && time >= nextGaze)
        {
            float h = Mathf.Sin(time * 12.9898f) * 43758.5453f; h -= Mathf.Floor(h);
            float k = Mathf.Sin(time * 78.233f) * 12345.678f; k -= Mathf.Floor(k);
            gazeYaw = (h * 2 - 1) * 34; gazePitch = (k * 2 - 1) * 7;
            nextGaze = time + 1.4f + 2.6f * k;
        }
        float wantYaw = Mathf.Lerp(Mathf.Clamp(run.velocity * 1.7f, -16, 16), gazeYaw, idle);
        float wantPitch = Mathf.Lerp(-7 * pace, gazePitch, idle);
        if (dt > 0)
        {
            lookYaw = Mathf.SmoothDamp(lookYaw, wantYaw, ref lookYawV, idle > .5f ? .22f : .12f, Mathf.Infinity, dt);
            lookPitch = Mathf.SmoothDamp(lookPitch, wantPitch, ref lookPitchV, .2f, Mathf.Infinity, dt);
        }
        // Spine bends into the turn: chest leads, hips trail the other way. Idle weight shifts side to side.
        bone[0].localRotation *= Quaternion.Euler(idle * 2.2f * Mathf.Sin(time * .61f), 0, 0);
        bone[1].localRotation *= Quaternion.Euler(0, -lean * 4.5f, 0);
        bone[3].localRotation *= Quaternion.Euler(lean*3,lean*8+lookYaw+idle*4*Mathf.Sin(time*.83f),breath*1.65f+compression*2-idle*8-sway*steady+lookPitch);
        bone[2].localRotation *= Quaternion.Euler(0,lean*6+.25f*lookYaw,breath*1.2f-compression*4-2.5f*pace);
        // Tail: a chain of damped springs. Turns swing it out the other way for balance, landings whip it,
        // and it lifts as a counterweight through a leap (positive pitch lowers the tail).
        float leanRate = dt > 0 ? (lean - leanBefore) / dt : 0;
        float pressRate = dt > 0 ? (compression - pressBefore) / dt : 0;
        leanBefore = lean; pressBefore = compression;
        int steps = Mathf.CeilToInt(dt / .008f);
        float h2 = steps > 0 ? dt / steps : 0;
        for (int n = 0; n < steps; n++)
            for (int i = 0; i < 4; i++)
            {
                float follow = i > 0 ? .5f : 0;
                float yawGoal = -lean * (i + 2) * 2.75f + idle * 9 * Mathf.Sin(time * 1.9f - i * .55f) + follow * tailYaw[Mathf.Max(0, i - 1)];
                float pitchGoal = compression * 3 - 13 * rise * (i < 2 ? 1 : .5f) + 5 * slide + 3 * effort + follow * tailPitch[Mathf.Max(0, i - 1)];
                float stiff = 120 - 22 * i, damp = 2 * .42f * Mathf.Sqrt(stiff);
                tailYawV[i] += h2 * (stiff * (yawGoal - tailYaw[i]) - damp * tailYawV[i] - 150 * leanRate);
                tailPitchV[i] += h2 * (stiff * (pitchGoal - tailPitch[i]) - damp * tailPitchV[i] - 55 * pressRate * (i + 1) * .5f);
                tailYaw[i] = Mathf.Clamp(tailYaw[i] + h2 * tailYawV[i], -40, 40);
                tailPitch[i] = Mathf.Clamp(tailPitch[i] + h2 * tailPitchV[i], -30, 35);
            }
        for (int i = 0; i < 4; i++)
            bone[4 + i].localRotation *= Quaternion.Euler(0, tailYaw[i], tailPitch[i]);
    }
}
}
