Shader "PulseDuel/PhaseGhost"
{
    Properties { _PhaseColor ("Phase Color", Color) = (0.15,0.8,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _PhaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Fresnel 轮廓 + 慢速扫描线，虚化可辨认但不制造快速明暗闪烁。
                float3 view = SafeNormalize(GetCameraPositionWS() - i.positionWS);
                half rim = pow(1 - saturate(dot(normalize(i.normalWS), view)), 2);
                half stripe = .5h + .5h * sin(i.positionWS.y * 18 - _Time.y * 1.5);
                half3 tint = lerp(_PhaseColor.rgb, half3(.65, .25, 1), stripe * .4h);
                return half4(tint * (.75h + rim * .9h), .23h + rim * .55h + stripe * .05h);
            }
            ENDHLSL
        }
    }
}
