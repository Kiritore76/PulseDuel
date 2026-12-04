Shader "PulseDuel/BulletCrater"
{
 Properties { _Opacity("Opacity",Float)=1 _Seed("Variation",Float)=0 _Metal("Metal",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   ZTest LEqual
   Cull Off
   Offset -1,-1
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Opacity, _Seed, _Metal;
   CBUFFER_END
   struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
   V Vert(A i) { V o; o.world=TransformObjectToWorld(i.vertex.xyz); o.pos=TransformWorldToHClip(o.world); o.uv=i.uv; o.normal=TransformObjectToWorldNormal(float3(0,0,1)); return o; }
   half4 Frag(V i):SV_Target
   {
    float2 uv=GetNormalizedScreenSpaceUV(i.pos); float depth=SampleSceneDepth(uv);
    #if !UNITY_REVERSED_Z
     depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
    #endif
    float3 behind=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
    clip(.18-abs(dot(behind-i.world,normalize(i.normal))));
    float2 p=i.uv*2-1; float r=length(p),a=atan2(p.y,p.x);
    float edge=.44+.055*sin(a*7+_Seed)+.025*sin(a*13-_Seed);
    float aa=max(fwidth(r),.008);
    float pit=1-smoothstep(edge-aa,edge+aa,r);
    float lip=exp(-pow((r-edge-.07)/.065,2));
    float soot=(1-smoothstep(.45,.98,r))*.5;
    float cracks=pow(saturate(.5+.5*sin(a*11+sin(r*24+_Seed)*.8+_Seed)),35)*(1-smoothstep(.45,.83,r));
    half3 rim=lerp(half3(.24,.21,.17),half3(.43,.49,.51),_Metal);
    float directional=.55+.45*dot(normalize(p+float2(.001,0)),normalize(float2(-.6,.8)));
    half3 color=lerp(half3(.035,.03,.026),rim*directional,lip);
    color=lerp(color,half3(.007,.009,.012),pit);
    float alpha=saturate(pit+lip*.75+soot+cracks*.8)*_Opacity;
    clip(alpha-.015); return half4(color,alpha);
   }
   ENDHLSL
  }
 }
}
