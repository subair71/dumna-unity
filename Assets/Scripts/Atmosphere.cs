using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
namespace Dumna
{
sealed class Atmosphere
{
    readonly AudioSource wind, ground, effects, stream, canopy, breath;
    readonly AudioClip growl;
    readonly MotionBlur blur;
    AudioSource Source(string name,float range){
        var a=new GameObject(name).AddComponent<AudioSource>();
        a.spatialBlend=1;a.minDistance=3;a.maxDistance=range;a.dopplerLevel=0;
        a.loop=true;a.volume=0;return a;
    }
    public void Hit(){effects.PlayOneShot(crash,.9f);}
    // Pickup and milestone feedback on three rotating 2D sources, so a new pitch never bends a
    // chime that is still ringing or the foley. Coins taken within 0.6 s of each other climb a
    // major scale; red and blue coins sit higher.
    static readonly float[] Scale={1,1.1225f,1.2599f,1.3348f,1.4983f,1.6818f,1.8877f,2};
    readonly AudioSource[] chimes=new AudioSource[3];
    readonly AudioClip coin,token,sting;
    int climb,voice;float lastCoin=-9;
    void Chime(AudioClip clip,float pitch,float volume){
        var a=chimes[voice=(voice+1)%chimes.Length];
        a.pitch=pitch;a.PlayOneShot(clip,volume);
    }
    public void Coin(int value){
        float now=Time.unscaledTime;
        climb=now-lastCoin<.6f?Min(climb+1,Scale.Length-1):0;lastCoin=now;
        Chime(coin,Scale[climb]*(value>=3?1.26f:value==2?1.12f:1)*(.96f+.08f*(float)rng.NextDouble()),.3f);
    }
    public void Token()=>Chime(token,1,.5f);
    public void Win()=>Chime(sting,1,.7f);
    public void Call(){effects.PlayOneShot(growl,.72f);}
    AudioClip Growl(){
        var data=new float[30870];
        float phase=0,rumble=0;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/data.Length;
            float n=(float)rng.NextDouble()*2-1;
            rumble+=.054f*(n-rumble);
            phase+=(61+51*Sin(PI*Pow(t,.6f))+rumble*45)*2*PI/22050;
            float throat=Sin(phase+rumble*1.7f)+.42f*Sin(phase*2.02f)+.22f*Sin(phase*4.05f);
            data[i]=Clamp((.34f*throat+rumble*1.9f)*Min(1,t*9)*Pow(1-t,.76f),-.95f,.95f);
        }
        var clip=AudioClip.Create("Low growl",data.Length,1,22050,false);clip.SetData(data,0);return clip;
    }
    readonly AudioClip rustle, crash, thunder;
    readonly AudioClip[] litter, stone, mud, water;
    readonly AudioSource lightRain, downpour, sky;
    float thunderAt;
    int lastTake = -1;
    readonly Bloom bloom;
    readonly ColorAdjustments grade;
    readonly DepthOfField focus;
    // Per-jungle colour grade in Trail.Areas order: filter tint, saturation and contrast.
    static readonly Color[] Tint = { new Color(1, .97f, .92f), new Color(1, .99f, .86f), new Color(.9f, 1, .97f), new Color(.93f, .9f, 1) };
    static readonly float[] Saturation = { 8, 12, 2, 10 }, Contrast = { 7, 9, 12, 11 };
    Color tint = Color.white;
    float saturation = 7, contrast = 6, depth;
    readonly Camera eye;
    readonly UniversalAdditionalCameraData data;
    readonly System.Random rng=new System.Random(71);
    int step;
    float previous;
    AudioClip Noise(string label,float duration,float smoothing,float exponent)
    {
        int n=(int)(22050*duration);
        var samples=new float[n];
        float low=0,deep=0;
        for(int i=0;i<n;i++)
        {
            float u=i/(float)n;
            float random=(float)rng.NextDouble()*2-1;
            low+=smoothing*(random-low);
            deep+=.042f*(low-deep);
            float envelope=exponent==0?.55f+.14f*Sin(u*2*PI)+.11f*Sin(u*6*PI):Min(1,i/60f)*Pow(1-u,exponent);
            samples[i]=Clamp((deep*3.2f+low*.45f)*envelope,-.98f,.98f);
        }
        AudioClip clip=AudioClip.Create(label,n,1,22050,false);
        clip.SetData(samples,0);
        return clip;
    }
    public Atmosphere(Camera camera)
    {
        eye=camera;
        eye.gameObject.AddComponent<AudioListener>();
        data=eye.GetUniversalAdditionalCameraData();
        var volume=eye.gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        var profile=volume.profile;
        blur=profile.Add<MotionBlur>();
        blur.intensity.Override(0);blur.clamp.Override(.025f);
        var tone=profile.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.ACES);
        bloom=profile.Add<Bloom>();
        bloom.threshold.Override(1.03f);
        bloom.intensity.Override(.18f);
        bloom.scatter.Override(.56f);
        var vignette=profile.Add<Vignette>();
        vignette.intensity.Override(.205f);
        vignette.smoothness.Override(.53f);
        grade=profile.Add<ColorAdjustments>();
        grade.postExposure.Override(.27f);
        grade.contrast.Override(6);
        grade.saturation.Override(7);
        grade.colorFilter.Override(Color.white);
        // Soft background blur on the home screen so the tiger reads as the hero; off during runs.
        focus=profile.Add<DepthOfField>();
        focus.mode.Override(DepthOfFieldMode.Off);
        focus.gaussianStart.Override(5.5f);
        focus.gaussianEnd.Override(22);
        focus.gaussianMaxRadius.Override(1);
        focus.highQualitySampling.Override(false);
        wind=eye.gameObject.AddComponent<AudioSource>();
        ground=eye.gameObject.AddComponent<AudioSource>();
        effects=eye.gameObject.AddComponent<AudioSource>();
        stream=Source("River",55);canopy=Source("Canopy",42);breath=Source("Breath",10);
        stream.clip=Noise("Current",4,.56f,0);
        canopy.clip=Noise("Leaves in wind",5,.029f,0);
        breath.clip=Noise("Breathing",1.12f,.3f,0);
        stream.Play();canopy.Play();breath.Play();
        growl=Growl();
        wind.clip=Noise("Wind through leaves",6,.054f,0);
        wind.volume=0;wind.loop=true;wind.Play();
        litter=Foley.Paws(Foley.Floor.Litter,6);
        stone=Foley.Paws(Foley.Floor.Stone,4);
        mud=Foley.Paws(Foley.Floor.Mud,4);
        water=Foley.Paws(Foley.Floor.Water,4);
        lightRain=Loop(Foley.Rain(false));
        downpour=Loop(Foley.Rain(true));
        thunder=Foley.Thunder();
        sky=eye.gameObject.AddComponent<AudioSource>();
        rustle=Noise("Brush",.32f,.47f,2.4f);
        for(int i=0;i<chimes.Length;i++){chimes[i]=eye.gameObject.AddComponent<AudioSource>();chimes[i].playOnAwake=false;}
        coin=Foley.Coin();token=Foley.Token();sting=Foley.Sting();
        crash=Noise("Impact",.54f,.14f,3);
    }
    AudioSource Loop(AudioClip clip){
        var a=eye.gameObject.AddComponent<AudioSource>();
        a.clip=clip;a.loop=true;a.volume=0;a.Play();return a;
    }
    public void Draw(Trail run,bool inRun,bool ultra,bool sound,float wet,bool justHit,bool picked,bool steady,bool home=false)
    {
        data.renderPostProcessing=ultra;
        // Ease toward each jungle's grade so zone changes feel like the light changing, not a cut.
        float k=1-Exp(-1.6f*Min(Time.unscaledDeltaTime,.1f));
        int zone=Clamp(run.zone,0,Tint.Length-1);
        tint=Color.Lerp(tint,Tint[zone],k);saturation=Lerp(saturation,Saturation[zone],k);contrast=Lerp(contrast,Contrast[zone],k);
        grade.colorFilter.value=tint;grade.saturation.value=saturation;grade.contrast.value=contrast;
        depth=Lerp(depth,home?1:0,1-Exp(-6*Min(Time.unscaledDeltaTime,.1f)));
        focus.mode.value=depth>.02f?DepthOfFieldMode.Gaussian:DepthOfFieldMode.Off;
        focus.gaussianStart.value=Lerp(40,5.5f,depth);
        blur.intensity.value=steady||!inRun?0:InverseLerp(10,24,run.Speed)*.22f;
        float d=run.distance, ford=Floor(d/800)*800+112;
        stream.transform.position=Forest.Point(ford,7);
        stream.volume=sound?.62f*Clamp01(1-Abs(d-ford)/44):0;
        canopy.volume=sound&&run.zone>=2?.24f:0;
        canopy.transform.position=Forest.Point(d+7,3.5f);
        breath.transform.position=Forest.Point(d,run.x*1.85f)+Vector3.up;
        breath.volume=sound&&inRun?.135f:0;breath.pitch=.84f+run.Speed*.025f;
        eye.allowHDR=ultra;
        grade.postExposure.value=Lerp(.24f,.52f,wet);
        bloom.intensity.value=run.zone==3?.32f:.16f;
        wind.volume=sound?.13f+wet*.07f:0;
        wind.pitch=.83f+wet*.4f+run.Speed*.012f;
        effects.mute=ground.mute=sky.mute=!sound;
        foreach(var c in chimes)c.mute=!sound;
        // Rain: separate drops on leaves when it starts, a dense roar at the height of the storm.
        // Under the Moss Caverns rock it is only heard faintly from outside.
        float shelter=run.zone==2?.3f:1;
        float heavy=SmoothStep(0,1,InverseLerp(.35f,.95f,wet));
        lightRain.volume=sound?.5f*SmoothStep(0,1,InverseLerp(.03f,.4f,wet))*(1-.55f*heavy)*shelter:0;
        downpour.volume=sound?.58f*heavy*shelter:0;
        // Distant thunder now and then in heavy rain.
        float now=Time.unscaledTime;
        if(wet<.6f)thunderAt=0;
        else if(thunderAt==0)thunderAt=now+6+14*(float)rng.NextDouble();
        else if(now>=thunderAt){
            sky.pitch=.8f+.3f*(float)rng.NextDouble();
            sky.PlayOneShot(thunder,(.3f+.4f*wet)*shelter);
            thunderAt=now+18+30*(float)rng.NextDouble();
        }
        if(!inRun){step=0;previous=0;return;}
        int next=Gallop.Beat(run.cycles);
        if(picked)effects.PlayOneShot(rustle,.27f);
        if(run.air>0 && previous==0)effects.PlayOneShot(rustle,.64f);
        bool landing=run.air==0 && previous>0;
        if((step!=next && run.air==0)||landing)
        {
            // Padded paws: soft thuds with leaf litter, stone in the caverns, mud in the rain, water at fords.
            var takes=run.Swim>.05f||Trail.Ford(d)?water:run.zone==2?stone:wet>.45f?mud:litter;
            int take=rng.Next(takes.Length);
            if(take==lastTake)take=(take+1)%takes.Length;
            lastTake=take;
            float effort=.85f+.3f*InverseLerp(8,24,run.Speed);
            ground.pitch=.9f+(float)rng.NextDouble()*.2f;
            ground.PlayOneShot(takes[take],landing?.95f:(next%2==0?.42f:.56f)*effort);
            // Light rain still leaves the litter damp: a little squelch under the crackle.
            if(takes==litter&&wet>.2f)ground.PlayOneShot(mud[take%mud.Length],wet*.35f);
        }
        step=next;previous=run.air;
    }
}
}
