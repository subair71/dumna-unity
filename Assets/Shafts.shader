// Sun shafts through the canopy: additive beams that thin out at the edges, fade near the ground
// and the canopy, shimmer with drifting dust and vanish into the fog with distance.
Shader "Dumna/Shafts"
{
 Properties { _Tint("Light",Color)=(1,.86,.62,1) }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" "IgnoreProjector"="True" }
  Pass {
   Cull Off ZWrite Off
   Blend One One
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Tint;
   CBUFFER_END
   struct A {float4 p:POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;};
   struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;float fog:TEXCOORD1;float3 w:TEXCOORD2;};
   V VS(A i){
    V o;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);
    o.uv=i.uv;o.c=i.c;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 PS(V i):SV_Target{
    half edge=sin(i.uv.x*3.14159);edge*=edge;
    half along=smoothstep(0,.22,i.uv.y)*pow(saturate(1.-i.uv.y),1.4);
    float t=_Time.y;
    half dust=.78+.22*sin(i.w.x*3.1+i.w.z*2.3+t*.7)*sin(i.uv.y*17.+t*.45+i.w.x);
    half3 col=_Tint.rgb*i.c.rgb*(edge*along*dust*i.c.a);
    return half4(MixFogColor(col,half3(0,0,0),i.fog),1);
   }
   ENDHLSL
  }
 }
}
