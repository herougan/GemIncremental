// Every particle, beam, trail, ring and arrow. The shape is drawn from the UVs, so effects need no textures, and the
// blend is premultiplied: _Additive slides one material from smoke that covers to light that adds.
// Colours arrive in linear: the particle, line and trail renderers convert them (applyActiveColorSpace).
Shader "GemTD/Fx"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        // Must match FxShape in FxMaterials.cs.
        _Shape("Shape", Float) = 0
        _Additive("Additive", Range(0, 1)) = 1
        _Width("Line or ring width", Range(0, 1)) = 0.12
        _Scroll("Scroll speed", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Name "Fx"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Shape;
                float _Scroll;
                half _Additive;
                half _Width;
                float _ZTest;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 colour      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour      : TEXCOORD0;
                float2 uv         : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.colour = input.colour * _BaseColor;
                output.uv = input.uv;
                return output;
            }

            // 1 inside, 0 outside, one pixel of blend between them whatever the size on screen.
            float Cut(float outside, float pixel)
            {
                return saturate(0.5 - outside / pixel);
            }

            // x: coverage, y: brightness (above 1 whitens). p runs -1 to 1 across the sprite.
            float2 Shape(float2 uv)
            {
                float2 p = uv * 2.0 - 1.0;
                float2 a = abs(p);
                float r = length(p);
                float pixel = max(fwidth(p.x) + fwidth(p.y), 1e-4);

                if (_Shape < 0.5) // soft dot
                {
                    float soft = saturate(1.0 - r * r);
                    return float2(soft * soft, 1.0 + soft * soft * 0.6);
                }
                if (_Shape < 1.5) // spark, along whichever way the billboard is stretched: the axis whose UV changes slower
                {
                    float2 rate = float2(length(float2(ddx(uv.x), ddy(uv.x))), length(float2(ddx(uv.y), ddy(uv.y))));
                    float2 q = rate.x < rate.y ? a : a.yx;
                    float left = max(1.0 - q.x, 0.02);
                    float body = left * exp2(-q.y * q.y * 9.0 / left);
                    return float2(saturate(body * 1.3), 1.0 + body * 1.2);
                }
                if (_Shape < 2.5) // four-pointed glint
                {
                    float star = saturate(1.0 - sqrt(a.x) - sqrt(a.y)) + 0.35 * pow(saturate(1.0 - r), 3.0);
                    return float2(saturate(star * 2.2), 1.0 + star * 1.6);
                }
                if (_Shape < 3.5) // shard: a kite with one lit and one shaded face
                {
                    float kite = a.x / 0.62 + (p.y > 0.0 ? p.y / 0.95 : -p.y / 0.6) - 1.0;
                    return float2(Cut(kite, pixel * 1.5), p.x > p.y * 0.25 ? 0.72 : 1.25);
                }
                if (_Shape < 4.5) // puff: a clump of balls, lit from above
                {
                    float ball = length(p - float2(0.0, 0.12)) - 0.62;
                    ball = min(ball, length(p - float2(-0.42, -0.22)) - 0.42);
                    ball = min(ball, length(p - float2(0.44, -0.16)) - 0.46);
                    ball = min(ball, length(p - float2(0.05, -0.48)) - 0.4);
                    return float2(1.0 - smoothstep(-0.09, 0.03, ball), 0.82 + 0.28 * smoothstep(-0.5, 0.6, p.y));
                }
                if (_Shape < 5.5) // shock ring
                {
                    float ring = saturate(1.0 - abs(r - (1.0 - _Width)) / _Width);
                    return float2(ring * ring, 1.0 + ring * 0.5);
                }
                if (_Shape < 6.5) // bubble
                {
                    float rim = saturate(1.0 - abs(r - 0.84) / 0.12) + 0.12 * step(r, 0.84);
                    float shine = Cut(length(p - float2(-0.34, 0.38)) - 0.15, pixel);
                    return float2(saturate(rim + shine), 1.0 + shine);
                }
                if (_Shape < 7.5) // leaf
                {
                    float leaf = max(length(p - float2(0.62, 0.0)), length(p + float2(0.62, 0.0))) - 1.12;
                    return float2(Cut(leaf, pixel), a.x < 0.05 ? 0.7 : (p.x > 0.0 ? 1.15 : 0.95));
                }
                if (_Shape < 8.5) // drop
                {
                    float drop = p.y < -0.25 ? length(p + float2(0.0, 0.25)) - 0.6 : a.x - 0.6 * saturate((0.95 - p.y) / 1.2);
                    float shine = Cut(length(p - float2(-0.2, -0.15)) - 0.13, pixel);
                    return float2(Cut(drop, pixel), 1.0 + shine * 0.9);
                }
                if (_Shape < 9.5) // coin, turning
                {
                    float turn = 0.25 + 0.75 * abs(cos(_Time.y * 7.0));
                    float face = length(float2(p.x / turn, p.y));
                    return float2(Cut((face - 0.86) * turn, pixel), face < 0.6 ? 1.25 : 0.85);
                }
                if (_Shape < 10.5) // chevrons marching along a line: u is length in widths, v is across
                {
                    float along = uv.x - _Time.y * _Scroll + a.y * 0.42;
                    float arrow = abs(frac(along) - 0.5) - 0.14;
                    return float2(Cut(arrow, max(fwidth(along), 1e-4)) * Cut(a.y - 0.86, pixel), 1.0);
                }
                if (_Shape < 11.5) // beam: hot core, soft body, light running along it
                {
                    float body = saturate(1.0 - a.y);
                    float run = 0.82 + 0.18 * sin((uv.x - _Time.y * _Scroll) * 6.2832) * sin((uv.x * 0.37 - _Time.y * _Scroll * 1.7) * 6.2832);
                    float core = 1.0 - smoothstep(_Width * 0.5, _Width * 1.6, a.y);
                    return float2(saturate(body * body * 0.75 * run + core), 1.0 + core * 1.5);
                }
                if (_Shape < 12.5) // range ring: a crisp dashed line, a soft inner edge and a faint floor, turning slowly
                {
                    float outline = Cut(abs(r - (1.0 - _Width * 0.5)) - _Width * 0.5, pixel);
                    float dash = 0.55 + 0.45 * smoothstep(-0.2, 0.2, sin(atan2(p.y, p.x) * 24.0 + _Time.y * _Scroll));
                    float inside = step(r, 1.0) * (0.10 + 0.22 * pow(saturate(r), 8.0));
                    return float2(saturate(outline * dash + inside), 1.0 + outline * 0.4);
                }
                // the outline of a tile, rounded
                float square = length(max(a - 0.62, 0.0)) - 0.26;
                return float2(saturate(Cut(abs(square) - _Width * 0.5, pixel) + 0.22 * Cut(square, pixel)), 1.0);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half2 shape = half2(Shape(input.uv));
                half cover = saturate(shape.x * input.colour.a);
                half3 colour = input.colour.rgb * min(shape.y, 1.25h);
                colour += max(0.0h, shape.y - 1.0h) * 0.5h * dot(input.colour.rgb, half3(0.33h, 0.33h, 0.33h));
                return half4(colour * cover, cover * (1.0h - _Additive));
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
