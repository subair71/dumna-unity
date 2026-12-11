Shader "Dumna/BengalCoat"
{
    Properties
    {
        _BaseMap("Pigment",2D)="white"{}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Wet("Rain",Float)=0
        _Variant("Coat",Float)=0
        _Cull("Cull",Float)=2
        _Fibre("Guard hairs",Float)=0
        _Cutoff("Cutoff",Float)=0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Coat"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float _Wet, _Variant, _Cull, _Fibre, _Cutoff;
            CBUFFER_END
            struct InputDataCat {float4 vertex:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float3 bind:TEXCOORD2;};
            struct Interpolated {float4 clipPos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; float3 bind:TEXCOORD3; half fog:TEXCOORD4;};
            Interpolated Vert(InputDataCat v)
            {
                Interpolated o;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.clipPos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv; o.bind=v.bind; o.fog=ComputeFogFactor(o.clipPos.z);
                return o;
            }
            float hashCat(float2 p)
            {
                float3 c=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                c+=dot(c,c.yzx+33.33);
                return frac((c.x+c.y)*c.z);
            }
            float fibreNoise(float2 uv)
            {
                float2 f=frac(uv),i=floor(uv); f=f*f*(3.-2.*f);
                return lerp(lerp(hashCat(i),hashCat(i+float2(1,0)),f.x),
                            lerp(hashCat(i+float2(0,1)),hashCat(i+float2(1,1)),f.x),f.y);
            }
            float spotCat(float2 q) {return exp(-dot(q,q));}
            half4 Frag(Interpolated i):SV_Target
            {
                float3 p=i.bind; p.z=abs(p.z);
                float2 uv=float2(p.x+.42*p.z,p.y-.24*p.x+.23*p.z+.039*sin(8.*p.x+3.*p.y));
                uv=lerp(uv,float2(p.y,p.x+.39*p.z),1.-smoothstep(.28,.63,p.y));
                float grain=fibreNoise(uv*float2(54.,318.))-.5;
                float fine=fibreNoise(uv*float2(123.,674.))-.5;
                float tuft=fibreNoise(uv*float2(15.,56.))-.5;
                float fibre=grain*.51+fine*.32+tuft*.22;
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv+float2(grain,fine)*.0011).rgb;
                half amber=saturate((albedo.r-albedo.b)*2.8);
                albedo*=lerp(half3(.96,.99,1.),half3(.82,.65,.48),amber);
                if(_Variant>.5 && _Variant<1.5)
                    albedo=lerp(albedo,half3(.83,.84,.8)*(.5+.55*albedo.r),amber);
                else if(_Variant>1.5 && _Variant<2.5)
                    albedo=lerp(albedo,half3(1.,.6,.205)*(.51+.56*albedo.r),amber);
                else if(_Variant>2.5)
                {
                    // Melanistic: near-black coat where the stripes still show faintly in the light ("ghost stripes").
                    half lum=dot(albedo,half3(.3,.59,.11));
                    albedo=half3(.045,.04,.038)+half3(.1,.085,.075)*saturate(lum*1.6);
                }
                float eyeMask=smoothstep(1.01,1.085,p.x);
                float2 eye=float2(p.z-.117,p.y-1.109);
                float brow=spotCat((eye-float2(.012,.031))/float2(.047,.016))*eyeMask;
                float lid=spotCat(float2(eye.x/.035,(eye.y-eye.x*.34)/.019))*eyeMask;
                float tear=spotCat(float2((eye.x-eye.y*.46+.01)/.011,(eye.y+.028)/.04))*eyeMask;
                albedo=lerp(albedo,half3(.83,.745,.57),saturate(brow*1.42));
                albedo=lerp(albedo,half3(.009,.006,.004),saturate(lid*1.74+tear*.94));
                float muzzle=spotCat((p.zy-float2(.082,1.006))/float2(.055,.034))*smoothstep(1.106,1.16,p.x);
                float2 st=frac(p.zy*float2(63.,85.)+float2(p.y*16.,0.))-.5;
                albedo*=1.-.8*muzzle*spotCat(st*5.);
                albedo*=max(.26,1.+fibre+_Fibre*.08);
                half3 n=normalize(i.n);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half nl=dot(n,sun.direction);
                half rim=pow(saturate(1.-abs(dot(n,view))),3.);
                half3 sky=max(half3(.09,.09,.09),SampleSH(n));
                half3 key=sun.color*(.22+.78*sun.shadowAttenuation);
                half3 color=albedo*(sky*(.72+.19*n.y)+key*saturate(.86*nl+.14));
                color+=key*(.025+.21*rim)*saturate(nl+.35)*half3(1.,.69,.39)*(.81+fibre);
                half gleam=pow(saturate(dot(n,SafeNormalize(view+sun.direction))),26.);
                color=color*(1.-.23*_Wet)+key*_Wet*(.29*gleam+.12*rim)*(.8+grain);
                return half4(MixFog(color,i.fog),1.);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Universal Render Pipeline/Lit"
}
