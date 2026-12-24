// Everything that isn't a gem's crystal: enemies, plinths, rocks, floors, props. Vertex colour times base colour,
// soft wrapped light, a slight rim, optional shine. One texture-free pass, meant to be shared by nearly every model.
Shader "GemTD/Toy"
{
    Properties
    {
        [MainColor] _BaseColor("Base colour", Color) = (1, 1, 1, 1)
        _Wrap("Light wrap", Range(0, 1)) = 0.35
        _RimStrength("Rim strength", Range(0, 2)) = 0.35
        _RimPower("Rim tightness", Range(1, 8)) = 3
        _Shine("Highlight strength", Range(0, 2)) = 0.12
        _Gloss("Highlight tightness", Range(0, 1)) = 0.35
        _Metal("Metal", Range(0, 1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 1)
        _SelfGlow("Glow of its own colour", Range(0, 4)) = 0
        [HideInInspector] _Flash("Hit flash", Range(0, 1)) = 0
        [HideInInspector] _Tint("Tint (alpha is strength)", Color) = (1, 1, 1, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "GemTD.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _Tint;
            half _Wrap;
            half _RimStrength;
            half _RimPower;
            half _Shine;
            half _Gloss;
            half _Metal;
            half _SelfGlow;
            half _Flash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Toy"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4 colour      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                half4 albedoAndFog : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3 normalWS     : TEXCOORD2;
                half3 ambient      : TEXCOORD3; // sky, bounce and point lights
                float4 shadowCoord : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.albedoAndFog.rgb = VertexColour(input.colour) * _BaseColor.rgb;
                output.albedoAndFog.a = ComputeFogFactor(output.positionCS.z);
                output.ambient = max(0.0h, half3(SampleSH(output.normalWS))) + PointLights(output.positionWS, output.normalWS, _Wrap);
                output.shadowCoord = TransformWorldToShadowCoord(output.positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 albedo = input.albedoAndFog.rgb;

                Light sun = GetMainLight(ShadowCoord(input.shadowCoord, input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                half facing = dot(normal, sun.direction);
                half3 direct = sun.color * WrappedLight(facing, sun.shadowAttenuation, _Wrap);

                half3 colour = albedo * (input.ambient + direct) * (1.0h - 0.7h * _Metal);

                float3 between = normalize(float3(sun.direction) + float3(view));
                half spread = exp2(2.0h + 7.0h * _Gloss);
                half highlight = pow(saturate(half(dot(normal, between))), spread) * (0.4h + _Gloss) * _Shine;
                half3 shineColour = lerp(half3(1, 1, 1), albedo * 1.5h, _Metal);
                colour += shineColour * sun.color * (highlight * saturate(facing * 4.0h) * sun.shadowAttenuation);

                UNITY_BRANCH
                if (_Metal > 0.01h)
                {
                    // No reflection probe: the zone's own ambient, seen in the mirror direction with a hard horizon, reads as polished metal.
                    half3 mirror = reflect(-view, normal);
                    half horizon = smoothstep(-0.1h, 0.25h, mirror.y) * 0.9h + 0.35h;
                    colour += albedo * max(0.0h, half3(SampleSH(mirror))) * (horizon * 1.6h * _Metal);
                }

                // Lit from above and behind, so silhouettes lift off the floor.
                half edge = pow(1.0h - saturate(dot(normal, view)), _RimPower);
                colour += (input.ambient * 0.8h + sun.color * 0.25h) * (edge * _RimStrength * saturate(normal.y * 0.6h + 0.5h));

                colour += _EmissionColor.rgb + albedo * _SelfGlow;
                colour = ApplyTintAndFlash(colour, UnpackTint(_Tint), UnpackFlash(_Flash));
                return half4(MixFog(colour, input.albedoAndFog.a), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Back
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowCasterVertex
            #pragma fragment NoColour
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Back
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVertex
            #pragma fragment NoColour
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
