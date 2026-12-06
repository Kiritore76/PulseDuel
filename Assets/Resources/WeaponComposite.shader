Shader "PulseDuel/WeaponComposite"
{
    Properties
    {
        _BaseColor("Surface tint",Color)=(.19,.215,.245,1)
        _Finish("0 carbon / 1 brushed / 2 coated",Range(0,2))=0
        _Metallic("Metallic",Range(0,1))=.04
        _Smoothness("Smoothness",Range(.05,.9))=.57
        _Coat("Resin clear coat",Range(0,1))=.48
        _PatternScale("Pattern cycles per meter",Float)=420
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #define _CLEARCOAT 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor;
        float _Finish,_Metallic,_Smoothness,_Coat,_PatternScale;
        CBUFFER_END
        struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL; };
        struct Varyings
        {
            float4 positionCS:SV_POSITION;
            float3 positionWS:TEXCOORD0;
            float3 normalWS:TEXCOORD1;
            float3 metricOS:TEXCOORD2;
            float3 normalOS:TEXCOORD3;
            float fog:TEXCOORD4;
        };
        Varyings Vert(Attributes input)
        {
            Varyings o=(Varyings)0;VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);
            o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(input.normalOS);
            float3 axisScale=float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
            o.metricOS=input.positionOS.xyz*axisScale;o.normalOS=input.normalOS;o.fog=ComputeFogFactor(p.positionCS.z);return o;
        }
        // 三平面投影不要求模型具有 UV；局部坐标让编织纹随武器移动，不在表面滑动。
        // 返回亮度、粗糙度扰动、微表面高度。fwidth 抑制远距离摩尔纹。
        float3 SurfacePattern(float2 uv)
        {
            float footprint=max(fwidth(uv.x),fwidth(uv.y));float detail=1-smoothstep(.35,1.3,footprint);
            if(_Finish<.5)
            {
                float2 cell=floor(uv),f=frac(uv);float over=step(2,fmod(cell.x+cell.y,4));
                float crossThread=lerp(f.y,f.x,over);float rounded=sin(crossThread*PI);
                float fibers=sin(lerp(uv.y,uv.x,over)*TWO_PI*6)*.035*(1-smoothstep(.04,.16,footprint));
                float brightness=.69+.26*rounded+lerp(-.06,.06,over)+fibers;
                return float3(lerp(.84,brightness,detail),(.5-rounded)*.09*detail,rounded*.000018*detail);
            }
            float fineFade=1-smoothstep(.02,.12,footprint);
            float brush=sin(uv.y*TWO_PI*9+sin(uv.x*1.7)*.4)*fineFade;
            float grain=sin(uv.x*53+sin(uv.y*23))*sin(uv.y*47)*fineFade;
            if(_Finish<1.5)return float3(1+brush*.045+grain*.015,brush*.055,brush*.0000018);
            return float3(1+grain*.018,grain*.025,grain*.0000008);
        }
        half4 CompositeFrag(Varyings i):SV_Target
        {
            float3 n=normalize(i.normalWS),weights=pow(abs(normalize(i.normalOS)),6);weights/=max(dot(weights,1),.00001);
            float3 p=i.metricOS*max(_PatternScale,1);
            float3 pattern=SurfacePattern(p.zy)*weights.x+SurfacePattern(p.xz)*weights.y+SurfacePattern(p.xy)*weights.z;
            float3 dpdx=ddx(i.positionWS),dpdy=ddy(i.positionWS),r1=cross(dpdy,n),r2=cross(n,dpdx);
            float determinant=dot(dpdx,r1);
            float3 slope=ddx(pattern.z)*r1+ddy(pattern.z)*r2;
            float3 bumped=abs(determinant)*n-sign(determinant)*slope;
            if(dot(bumped,bumped)>1e-20)n=normalize(bumped);
            SurfaceData surface=(SurfaceData)0;
            surface.albedo=saturate(_BaseColor.rgb*pattern.x);surface.metallic=saturate(_Metallic);
            surface.smoothness=clamp(_Smoothness+pattern.y,.12,.84);surface.normalTS=half3(0,0,1);
            surface.occlusion=1;surface.alpha=1;surface.clearCoatMask=saturate(_Coat);surface.clearCoatSmoothness=.72;
            InputData data=(InputData)0;data.positionWS=i.positionWS;data.positionCS=i.positionCS;data.normalWS=n;
            data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);data.shadowCoord=TransformWorldToShadowCoord(i.positionWS);
            data.bakedGI=SampleSH(n);data.vertexLighting=VertexLighting(i.positionWS,n);data.fogCoord=i.fog;
            data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);data.shadowMask=half4(1,1,1,1);
            half4 color=UniversalFragmentPBR(data,surface);color.rgb=MixFog(color.rgb,i.fog);return color;
        }
        ENDHLSL
        Pass
        {
            Name "CompositeForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment CompositeFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            ENDHLSL
        }
        Pass
        {
            Name "CompositeShadow"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;float3 _LightPosition;
            float4 ShadowVert(Attributes input):SV_POSITION
            {
                float3 position=TransformObjectToWorld(input.positionOS.xyz),normal=TransformObjectToWorldNormal(input.normalOS);
                float3 light=_LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                light=normalize(_LightPosition-position);
                #endif
                float4 clip=TransformWorldToHClip(ApplyShadowBias(position,normal,light));
                #if UNITY_REVERSED_Z
                clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 ShadowFrag():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "CompositeDepth"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings input):SV_Target{return input.positionCS.z;}
            ENDHLSL
        }
        Pass
        {
            Name "CompositeNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 NormalsFrag(Varyings input):SV_Target
            {
                float3 normal=normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct=PackNormalOctQuadEncode(normal);float2 remapped=saturate(oct*.5+.5);return half4(PackFloat2To888(remapped),0);
                #else
                return half4(normal,0);
                #endif
            }
            ENDHLSL
        }
    }
}
