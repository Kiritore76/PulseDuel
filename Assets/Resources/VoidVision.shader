Shader "PulseDuel/VoidVision"
{
    Properties { _Strength("Strength", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _Strength;
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.uv=v.uv; return o; }
            float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(saturate(uv)),_ZBufferParams); }
            half4 Frag(Varyings i):SV_Target
            {
                // 深度一阶变化显示遮挡轮廓，二阶变化显示建筑转角。只显示正常可见表面。
                float2 uv=i.uv, pixel=1.4/_ScaledScreenParams.xy;
                float c=Eye(uv), l=Eye(uv-float2(pixel.x,0)), r=Eye(uv+float2(pixel.x,0));
                float b=Eye(uv-float2(0,pixel.y)), t=Eye(uv+float2(0,pixel.y));
                float discontinuity=max(max(abs(l-c),abs(r-c)),max(abs(t-c),abs(b-c)))/max(.25,c);
                float curvature=(abs(l+r-2*c)+abs(t+b-2*c))/max(.25,c);
                half edge=saturate(smoothstep(.006,.025,discontinuity)+smoothstep(.0004,.004,curvature));
                half3 base=half3(.022,.006,.055);
                half3 outlineColor=lerp(half3(.38,.13,.72),half3(.82,.5,1),edge);
                float vignette=saturate(length(uv-.5)*1.1);
                return half4(base*(1-vignette*.5)+outlineColor*edge,_Strength);
            }
            ENDHLSL
        }
    }
}
