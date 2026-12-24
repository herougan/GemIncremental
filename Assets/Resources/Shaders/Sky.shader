// The zone's backdrop: ground, horizon and top colours with a soft bloom where the sun is. Set by SceneMood.
Shader "GemTD/Sky"
{
    Properties
    {
        _Top("Top", Color) = (0.35, 0.6, 0.85, 1)
        _Horizon("Horizon", Color) = (0.8, 0.88, 0.85, 1)
        _Ground("Ground", Color) = (0.3, 0.35, 0.3, 1)
        [HDR] _Sun("Sun haze", Color) = (0.3, 0.25, 0.15, 1)
        _SunDirection("Towards the sun", Vector) = (0.3, 0.8, 0.4, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Sky"
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Horizon;
                half4 _Ground;
                half4 _Sun;
                float4 _SunDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction  : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half up = half(direction.y);
                half3 colour = up > 0.0h
                    ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(up), 0.6h))
                    : lerp(_Horizon.rgb, _Ground.rgb, pow(saturate(-up), 0.45h));
                colour += _Sun.rgb * pow(saturate(half(dot(direction, normalize(_SunDirection.xyz)))), 6.0h);
                // A dark gradient bands badly in 8 bits; a pixel of noise hides it.
                float grain = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                return half4(max(0.0h, colour + half(grain - 0.5) / 128.0h), 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
