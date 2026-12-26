// The land: one colour per region from the vertices, a second tone in blobs, sand at the water, darker where it is steep.
Shader "Iron Caravan/Ground"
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
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float fog : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c;
                o.fog = ViewFog(o.ws);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 color = i.c.rgb;
                color *= lerp(half3(0.93, 0.87, 0.82), 1, Step(Noise(i.ws.xz * 0.045) * 0.7 + Noise(i.ws.xz * 0.13) * 0.3, 0.36));
                color = lerp(color * half3(0.80, 0.66, 0.62), color, Step(normalize(i.n).y, 0.86));
                color = lerp(half3(1, 0.88, 0.63), color, Step(i.ws.y + Noise(i.ws.xz * 0.3) * 0.25, -0.75));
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
