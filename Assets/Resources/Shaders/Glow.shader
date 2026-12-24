// Light you can see: auras, halos, crystal cores, the lit parts of models. Adds to what's behind it, brightest where the
// surface turns away (a halo) or faces you (a core), whichever _Edge asks for.
Shader "GemTD/Glow"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Strength("Strength", Range(0, 6)) = 1.2
        _Edge("Core (0) to halo (1)", Range(0, 1)) = 0.35
        _Power("Falloff", Range(0.5, 6)) = 1.6
        _Pulse("Pulse", Range(0, 1)) = 0.2
        _PulseSpeed("Pulse speed", Range(0, 8)) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "GemTD.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Strength;
                half _Edge;
                half _Power;
                half _Pulse;
                half _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4 colour      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 colour      : TEXCOORD0;
                half3 normalWS    : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                float phase = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(1.7, 2.9));
                half breath = 1.0h - _Pulse * half(0.5 + 0.5 * sin(_Time.y * _PulseSpeed + phase));
                output.colour = VertexColour(input.colour) * _BaseColor.rgb * (_Strength * _BaseColor.a * breath);
                // Light has no colour of its own to fade into fog, so distance only dims it: fog mixed towards black.
                output.colour = MixFogColor(output.colour, half3(0, 0, 0), ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half shape = lerp(pow(facing, _Power), pow(1.0h - facing, _Power), _Edge);
                return half4(input.colour * shape, 0.0h);
            }
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
