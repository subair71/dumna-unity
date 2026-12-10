// Flipbook frames from green-screen video: one atlas cell per frame, tinted by the scene light and fogged.
// _Rect picks the cell (xy offset, zw size). _ZWrite is off for the soft ground shadow.
Shader "Dumna/Photo"
{
 Properties {
  _BaseMap("Atlas",2D)="white"{}
  _Rect("Cell",Vector)=(0,0,1,1)
  _Tint("Light",Color)=(1,1,1,1)
  _Cutoff("Cutoff",Float)=.04
  [Enum(Off,0,On,1)]_ZWrite("ZWrite",Float)=1
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Cull Off
   ZWrite [_ZWrite]
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _Rect; half4 _Tint; half _Cutoff; half _ZWrite;
   CBUFFER_END
   struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
   V VS(float4 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.p=TransformObjectToHClip(p.xyz);
    o.uv=_Rect.xy+uv*_Rect.zw;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 PS(V i):SV_Target{
    half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
    clip(c.a-_Cutoff);
    c*=_Tint;
    return half4(MixFog(c.rgb,i.fog),c.a);
   }
   ENDHLSL
  }
 }
}
