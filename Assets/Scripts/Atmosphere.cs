using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
namespace Dumna
{
sealed class Atmosphere
{
    readonly AudioSource wind, ground, effects;
    readonly AudioClip dirt, hard, splash, rustle, crash;
    readonly Bloom bloom;
    readonly ColorAdjustments grade;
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
        wind=eye.gameObject.AddComponent<AudioSource>();
        ground=eye.gameObject.AddComponent<AudioSource>();
        effects=eye.gameObject.AddComponent<AudioSource>();
        wind.clip=Noise("Wind through leaves",6,.054f,0);
        wind.volume=0;wind.loop=true;wind.Play();
        dirt=Noise("Paw on soil",.145f,.087f,3);
        hard=Noise("Paw on road",.095f,.39f,3.7f);
        splash=Noise("Wet gravel",.24f,.71f,3);
        rustle=Noise("Brush",.32f,.47f,2.4f);
        crash=Noise("Impact",.54f,.14f,3);
    }
    public void Draw(Trail run,bool inRun,bool ultra,bool sound,float wet,bool justHit,bool picked)
    {
        data.renderPostProcessing=ultra;
        eye.allowHDR=ultra;
        grade.postExposure.value=Lerp(.24f,.52f,wet);
        bloom.intensity.value=run.zone==3?.32f:.16f;
        wind.volume=sound?.13f+wet*.17f:0;
        wind.pitch=.83f+wet*.94f+run.Speed*.012f;
        effects.mute=ground.mute=!sound;
        if(!inRun){step=0;previous=0;return;}
        int next=Gallop.Beat(run.cycles);
        if(justHit)effects.PlayOneShot(crash,.95f);
        else if(picked)effects.PlayOneShot(rustle,.27f);
        if(run.air>0 && previous==0)effects.PlayOneShot(rustle,.64f);
        bool landing=run.air==0 && previous>0;
        if((step!=next && run.air==0)||landing)
        {
            ground.pitch=.85f+(float)rng.NextDouble()*.27f;
            ground.PlayOneShot(run.zone==0?dirt:hard,landing?.92f:(next%2==0?.41f:.55f));
            if(wet>.26f)ground.PlayOneShot(splash,wet*.42f);
        }
        step=next;previous=run.air;
    }
}
}
