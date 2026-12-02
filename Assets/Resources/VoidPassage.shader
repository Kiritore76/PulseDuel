Shader "PulseDuel/VoidPassage"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float radius = length(p);
                clip(.99 - radius);
                float angle = atan2(p.y, p.x);
                float wave = .5 + .5 * sin(angle * 7 + radius * 24 - _Time.y * 5);
                float rim = smoothstep(.73, .9, radius);
                float rings = pow(.5 + .5 * sin(radius * 42 - angle * 3 - _Time.y * 4), 5);
                half3 core = lerp(half3(.035, .01, .11), half3(.22, .04, .42), wave);
                half3 edge = lerp(half3(.18, .4, 1.8), half3(.1, 1.8, 2), wave);
                return half4(lerp(core + rings * half3(.05, .12, .3), edge, rim) * _Tint.rgb,
                    (1 - smoothstep(.94, .99, radius)) * .96 * _Tint.a);
            }
            ENDHLSL
        }
    }
}
