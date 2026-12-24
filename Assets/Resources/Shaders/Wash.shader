// A thin film over the whole picture, drawn on a quad that ignores the camera: frost creeping in from the edges while
// time is frozen, a red edge when the Core is hit. The middle stays clear, because that's where the player is working.
Shader "GemTD/Wash"
{
    Properties
    {
        [MainColor] _BaseColor("Edge colour", Color) = (0.6, 0.85, 1, 1)
        _Amount("Amount", Range(0, 1)) = 0
        _Frost("Frost crystals", Range(0, 1)) = 1
        _Middle("Colour over the middle", Range(0, 1)) = 0.05
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Wash"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Amount;
                half _Frost;
                half _Middle;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                // The quad's own corners, -0.5 to 0.5, are the corners of the screen.
                output.positionCS = float4(positionOS.xy * 2.0, UNITY_NEAR_CLIP_VALUE, 1.0);
                output.uv = positionOS.xy * 2.0;
                return output;
            }

            // One snowflake per cell, each turned and sized differently. Six arms come from folding the plane into one.
            float Flakes(float2 p, float pixel)
            {
                float2 cell = floor(p);
                float2 chance = frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5453);
                float2 q = p - cell - 0.5 + (chance - 0.5) * 0.3;
                float turn = chance.x * 6.2832;
                q = float2(q.x * cos(turn) - q.y * sin(turn), q.x * sin(turn) + q.y * cos(turn)) / (0.55 + 0.45 * chance.y);
                q = abs(q);
                q -= 2.0 * max(dot(q, float2(-0.5, 0.866)), 0.0) * float2(-0.5, 0.866); // everything onto the arm along x
                q.y = abs(q.y);

                float arm = max(q.y - 0.016 * (1.0 - q.x), q.x - 0.46);
                for (int i = 1; i <= 3; i++)
                {
                    float2 r = q - float2(0.12 * i, 0.0);
                    float outward = dot(r, float2(0.5, 0.866));
                    float twig = max(abs(r.x * 0.866 - r.y * 0.5) - 0.011, max(-outward, outward - 0.2 + 0.045 * i));
                    arm = min(arm, twig);
                }
                return saturate(0.5 - arm / pixel);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 a = abs(input.uv);
                // Distance out from the middle, rounded at the corners of the screen.
                float edge = pow(pow(a.x, 5.0) + pow(a.y, 5.0), 0.2);
                float creep = lerp(1.25, 0.72, _Amount);
                float film = smoothstep(creep, creep + 0.42, edge);

                UNITY_BRANCH
                if (_Frost > 0.0h && film > 0.0)
                {
                    float2 p = input.uv * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
                    float cells = 5.0;
                    float ice = max(Flakes(p * cells, cells * 3.0 / _ScreenParams.y), 0.6 * Flakes(p * cells * 1.7 + 7.3, cells * 5.1 / _ScreenParams.y));
                    film = saturate(film * 0.75 + ice * _Frost * saturate(film * 2.5) * 0.6);
                }

                half cover = saturate(half(film) + _Middle) * _Amount * _BaseColor.a;
                return half4(_BaseColor.rgb, cover);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
