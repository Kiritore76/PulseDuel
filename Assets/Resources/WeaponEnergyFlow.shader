Shader "PulseDuel/WeaponEnergyFlow"
{
 Properties { _Color("Energy",Color)=(0.02,0.7,1,1) _EnergyTime("Clock",Float)=0 _Charge("Charge",Range(0,1))=1 _Pulse("Discharge",Float)=0 _Intensity("Controlled luminance",Range(0,1.2))=1 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 vertex:POSITION;float3 normal:NORMAL;};
 struct V {float4 pos:SV_POSITION;float3 local:TEXCOORD0;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;};
 CBUFFER_START(UnityPerMaterial)
 float4 _Color;float _EnergyTime,_Charge,_Pulse,_Intensity;
 CBUFFER_END
 V vert(A v){V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.local=v.vertex.xyz;o.world=TransformObjectToWorld(v.vertex.xyz);o.normal=TransformObjectToWorldNormal(v.normal);return o;}
 half4 frag(V i):SV_Target{
 // 显式防护非有限参数与零长度法线，避免 NaN/Inf 经 Bloom 扩散为大片白屏。
 float clock=(_EnergyTime>=0 && _EnergyTime<1000000)?_EnergyTime:0;
 float charge=(_Charge>=0 && _Charge<=1)?_Charge:1;
 float pulse=(_Pulse>=0 && _Pulse<=1)?_Pulse:0;
 float intensity=(_Intensity>=0 && _Intensity<=1.2)?_Intensity:1;
 float3 tint=all(_Color.rgb>=0) && all(_Color.rgb<=4)?saturate(_Color.rgb):float3(.025,.8,1);
 float flow=pow(saturate(sin((i.local.z+i.local.y*.25)*95-clock*7)*.5+.5),8);
 float3 view=GetCameraPositionWS()-i.world;
 float3 normal=i.normal*rsqrt(max(dot(i.normal,i.normal),.00001));
 view*=rsqrt(max(dot(view,view),.00001));
 float rim=pow(1-saturate(dot(normal,view)),2);
 float power=.16+.84*charge;
 float3 result=tint*power*intensity*(.35+flow*.9+rim*.2+pulse*.4);
 return half4(clamp(result,0,1.5),1);
 }
 ENDHLSL
 }
 }
}


