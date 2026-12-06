Shader "PulseDuel/WeatherSky"
{
 Properties { _Clouds("Cloud cover",Range(0,1))=.2 _WeatherTime("Time",Float)=0 _Storm("Storm",Float)=0 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 vertex:POSITION;};struct V {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 float _Clouds,_WeatherTime,_Storm;
 V vert(A v){V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.ray=v.vertex.xyz;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 frag(V i):SV_Target {
 float3 d=normalize(i.ray);float horizon=saturate(d.y);
 float3 sky=lerp(float3(.58,.7,.79),float3(.09,.25,.48),pow(horizon,.45));
 float2 uv=d.xz/max(.15,d.y+.12)*1.7+_WeatherTime*float2(.006,.002);
 float n=noise(uv)*.57+noise(uv*2.1)*.28+noise(uv*4.3)*.15;
 float cloud=smoothstep(1-_Clouds,1.15-_Clouds,n)*smoothstep(-.02,.18,d.y);
 sky=lerp(sky,lerp(float3(.9,.93,.95),float3(.32,.39,.45),_Storm),cloud);
 float sun=pow(saturate(dot(d,normalize(float3(-.5,.55,.65)))),650);
 sky+=sun*float3(1,.82,.55)*(1-_Clouds);
 sky=lerp(float3(.15,.19,.24),sky,smoothstep(-.2,.02,d.y));return half4(sky,1);
 }
 ENDHLSL
 }
 }
}
