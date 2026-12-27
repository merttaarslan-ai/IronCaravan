// Water: foam, shallow and deep in three flat colours. uv.x is the height of the land below. The edges move a little.
Shader "Iron Caravan/Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Toon.hlsl"
        half Step(float value, float edge) { float w = max(fwidth(value), 0.0001); return smoothstep(edge - w, edge + w, value); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float height : TEXCOORD2; float fog : TEXCOORD3; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c;
                o.height = i.uv.x;
                o.fog = ViewFog(o.ws);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float wave = sin(i.ws.x * 0.45 + _Time.y * 0.9) * 0.09 + sin(i.ws.z * 0.6 - _Time.y * 0.7) * 0.09 + (Noise(i.ws.xz * 0.5 + _Time.y * 0.15) - 0.5) * 0.3;
                float ground = i.height + wave;
                half3 color = lerp(half3(0.05, 0.456, 0.463), half3(0.17, 0.62, 0.6), Step(ground, -2.75));
                color = lerp(color, half3(0.80, 0.95, 0.90), Step(ground, -2.0));
                float2 ripple = i.ws.xz * float2(0.16, 0.9) + float2(_Time.y * 0.12, 0);
                color = lerp(color, half3(0.17, 0.62, 0.6), Step(Noise(ripple), 0.83));
                return half4(MixFog(ToonLight(color, i.n, i.ws), i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
