Shader "PulseDuel/VoidPassage"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Preview ("Preview", Float) = 0
        _Ghost ("Exit locator only", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Name "RiftSurface"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            ZTest [_ZTest]
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Preview;
                float _Ghost;
                float _ZTest;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS); o.uv=v.uv;
                o.normalWS=TransformObjectToWorldNormal(float3(0,0,1)); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv*2-1; float radius=length(p);
                float aa=max(fwidth(radius),.002);
                float coverage=1-smoothstep(.965-aa,.99+aa,radius); clip(coverage-.002);
                // Clip to nearby opaque geometry so the ellipse cannot hang beyond a wall edge.
                // The exit locator intentionally remains a faint outline through walls.
                if(_Ghost<.5)
                {
                    float2 uv=GetNormalizedScreenSpaceUV(i.positionCS);
                    float depth=SampleSceneDepth(uv);
                    #if !UNITY_REVERSED_Z
                        depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                    #endif
                    float3 behind=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                    float gap=abs(dot(behind-i.positionWS,normalize(i.normalWS)));
                    clip(.24-gap);
                }
                float angle=atan2(p.y,p.x),t=_Time.y;
                float swirl=.5+.5*sin(angle*5-radius*19+t*2.2);
                float filaments=pow(saturate(.5+.5*sin(angle*3+radius*33-t*3)),7);
                float edge=exp(-pow((radius-.88)/.048,2));
                float halo=exp(-pow((radius-.87)/.12,2));
                float arc=.65+.35*sin(angle*9-t*2.4);
                half3 core=lerp(half3(.009,.013,.04),half3(.045,.025,.13),swirl);
                core+=filaments*half3(.06,.12,.26)*smoothstep(.1,.78,radius);
                half3 rim=lerp(half3(.27,.22,1.3),half3(.08,1.25,1.6),swirl);
                half3 color=core+rim*(edge*arc*1.5+halo*.19);
                float alpha=coverage*lerp(.97,.25,_Preview);
                if(_Preview>.5) { color=lerp(core*.3,_Tint.rgb, saturate(edge+halo*.3)); alpha=coverage*(.06+edge*.8+halo*.17); }
                else color*=_Tint.rgb;
                if(_Ghost>.5) { color=_Tint.rgb; alpha=coverage*edge*.24; }
                return half4(color,alpha*_Tint.a);
            }
            ENDHLSL
        }
    }
}
