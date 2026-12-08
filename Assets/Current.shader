Shader "Dumna/Current"
{
 Properties { _BaseMap("Riverbed",2D)="white"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Cull Off
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
   V VS(float4 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.w=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.w);
    o.uv=uv;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 PS(V i):SV_Target{
    float2 q=i.uv;float t=_Time.y;
    float fall=1.-smoothstep(.1,.9,abs(normalize(cross(ddx(i.w),ddy(i.w))).y));
    q.y+=t*(.12+fall*1.3);q.x+=t*.32*(1.-fall);
    half a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,q*float2(1.1,1.8)).r;
    half b=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,q.yx*1.4+float2(.07,-.09)*t).g;
    half glint=pow(saturate((a+b)*1.8),5.);
    half3 col=lerp(half3(.018,.16,.15),half3(.38,.66,.64),saturate(.17+a+b+fall*.48));
    col+=glint*.48+fall*.16;
    return half4(MixFog(col,i.fog),1);
   }
   ENDHLSL
  }
 }
}
