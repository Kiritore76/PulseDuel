Shader "PulseDuel/RiftRim"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 normalWS:TEXCOORD1; float3 positionWS:TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float depth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 behind=ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(i.positionCS),depth,UNITY_MATRIX_I_VP);
                // 防止洞唇在墙边悬空；保留墙面前方的真实厚度。
                clip(.48-distance(behind,i.positionWS));
                float a=i.uv.x*6.28318;
                float energy=.65+.25*sin(a*7-_Time.y*1.6);
                float ridge=1-abs(i.uv.y-.5)*2;
                half3 dark=half3(.09,.025,.18)*(1+dot(normalize(i.normalWS),normalize(float3(.4,1,.5)))*.3);
                return half4(dark+half3(.65,.17,1.1)*pow(saturate(ridge),3)*energy,1);
            }
            ENDHLSL
        }
    }
}
