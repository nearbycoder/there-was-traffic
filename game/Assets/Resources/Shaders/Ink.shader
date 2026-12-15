// Draws the whole street in one go: up to 14 atlas pages, premultiplied alpha, additive light, day tint, flash, hue turn and
// a slight line boil that makes the drawings look hand-animated.
Shader "Traffic/Ink"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest Always

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_P0); TEXTURE2D(_P1); TEXTURE2D(_P2); TEXTURE2D(_P3); TEXTURE2D(_P4); TEXTURE2D(_P5); TEXTURE2D(_P6);
            TEXTURE2D(_P7); TEXTURE2D(_P8); TEXTURE2D(_P9); TEXTURE2D(_P10); TEXTURE2D(_P11); TEXTURE2D(_P12); TEXTURE2D(_P13);
            SAMPLER(sampler_P0);

            float4 _DayFar, _DayNear;   // rgb tint at the top and the bottom of the picture
            float4 _ViewY;              // x: bottom, y: 1 / height
            float4 _Boil;               // x: size in texture space, y: step

            struct In  { float3 pos : POSITION; float2 uv : TEXCOORD0; float4 tint : COLOR; float4 fx : TEXCOORD1; };   // fx: page, flash, flags, hue
            struct Mid { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; nointerpolation float4 fx : TEXCOORD1; };

            Mid Vert(In v)
            {
                Mid o;
                o.pos = TransformWorldToHClip(v.pos);
                o.uv = v.uv;
                float flags = round(v.fx.z * 255.0), lit = fmod(flags, 2.0), add = fmod(floor(flags * 0.5), 2.0), boil = fmod(floor(flags * 0.25), 2.0), soft = fmod(floor(flags * 0.125), 2.0);
                float3 day = lerp(_DayNear.rgb, _DayFar.rgb, saturate((v.pos.y - _ViewY.x) * _ViewY.y));
                o.tint = half4(v.tint.rgb * lerp(day, 1.0, max(lit, soft * 0.42)) * v.tint.a, v.tint.a * (1.0 - add));
                o.fx = float4(round(v.fx.x * 255.0), v.fx.y, boil, v.fx.w * 6.2831853);
                return o;
            }

            #define PAGE(n) SAMPLE_TEXTURE2D_GRAD(_P##n, sampler_P0, uv, dx, dy)
            half4 Page(float p, float2 uv, float2 dx, float2 dy)
            {
                if (p < 3.5) { if (p < 1.5) { if (p < 0.5) return PAGE(0); return PAGE(1); } if (p < 2.5) return PAGE(2); return PAGE(3); }
                if (p < 7.5) { if (p < 5.5) { if (p < 4.5) return PAGE(4); return PAGE(5); } if (p < 6.5) return PAGE(6); return PAGE(7); }
                if (p < 10.5) { if (p < 8.5) return PAGE(8); if (p < 9.5) return PAGE(9); return PAGE(10); }
                if (p < 11.5) return PAGE(11); if (p < 12.5) return PAGE(12); return PAGE(13);
            }

            half4 Frag(Mid i) : SV_Target
            {
                float2 uv = i.uv;
                // Same amount of detail as the undistorted picture, slightly sharpened.
                float2 dx = ddx(uv) * 0.75, dy = ddy(uv) * 0.75;
                if (i.fx.z > 0.5)
                {
                    float2 q = uv * 74.0 + _Boil.y * float2(3.7, 5.3);
                    uv += (sin(q.yx * float2(1.0, 1.31) + sin(q * 0.71) * 1.7)) * _Boil.x;
                }
                half4 c = Page(i.fx.x, uv, dx, dy);
                if (i.fx.w > 0.001)
                {
                    float s, k; sincos(i.fx.w, s, k);
                    float3 g = c.rgb, axis = float3(0.57735, 0.57735, 0.57735);
                    float3 turned = clamp(g * k + cross(axis, g) * s + axis * dot(axis, g) * (1.0 - k), 0.0, c.a);
                    c.rgb = lerp(g, turned, smoothstep(0.27, 0.45, max(g.r, max(g.g, g.b)) / max(c.a, 0.01)));   // the ink keeps its colour
                }
                c.rgb = lerp(c.rgb, c.aaa, i.fx.y);
                return half4(c.rgb * i.tint.rgb, c.a * i.tint.a);
            }
            ENDHLSL
        }
    }
}
