// Comic look for every model. Colour sits in the vertices, uv.x says what a face is:
// 0 plain, 1 glowing (lit windows, lamps), 2 multiplied by the tint of the material.
// The outline is the same mesh once more, blown up along its smooth normals and turned inside out.
// Those normals sit in the tangents, see ToonModelImporter.
Shader "Iron Caravan/Toon"
{
    Properties
    {
        [MainColor] _Tint ("Tint", Color) = (1,1,1,1)
        _LineColor ("Line colour", Color) = (0.176, 0.141, 0.219, 1)
        _LineWidth ("Line width, share of the view", Range(0, 0.02)) = 0.0052
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }

        HLSLINCLUDE
        #include "Toon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint, _LineColor;
        float _LineWidth, _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float fog : TEXCOORD2; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = half4(i.uv.x > 1.5 ? i.c.rgb * _Tint.rgb : i.c.rgb, i.uv.x > 0.5 && i.uv.x < 1.5);
                o.fog = ViewFog(o.ws);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 color = i.c.a > 0.5 ? i.c.rgb : ToonLight(i.c.rgb, i.n, i.ws);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; float4 smooth : TANGENT; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float fog : TEXCOORD0; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                // Grows with the zoom, so the line stays as thick on the screen
                ws += TransformObjectToWorldDir(i.smooth.xyz) * clamp(_LineWidth * unity_OrthoParams.y, 0.03, 0.15);
                o.cs = TransformWorldToHClip(ws);
                o.fog = ViewFog(ws);
                return o;
            }
            half4 Frag(V i) : SV_Target { return half4(MixFog(_LineColor.rgb, i.fog), 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.pos.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
