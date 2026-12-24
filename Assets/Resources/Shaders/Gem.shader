// A cut stone without a grab pass or a reflection probe. The view ray is bent into the gem, folded into one of its
// wedges and bounced off two imaginary back facets; where it comes out decides how bright that patch is. Everything is
// worked out in the stone's own space, so the pattern belongs to the gem and glints run across it as it spins.
Shader "GemTD/Gem"
{
    Properties
    {
        [MainColor] _BaseColor("Base colour", Color) = (1, 1, 1, 1)
        _FacetScale("Inner facets", Range(0, 9)) = 4
        _Depth("Depth of colour", Range(0, 2)) = 0.8
        _Sparkle("Inner sparkle", Range(0, 3)) = 1
        _Fire("Rainbow fire", Range(0, 0.2)) = 0.05
        _Fresnel("Rim reflection", Range(0, 2)) = 1
        _Shine("Highlight strength", Range(0, 4)) = 1.4
        _SelfGlow("Glow of its own colour", Range(0, 2)) = 0.1
        _Pulse("Pulse of the glow", Range(0, 2)) = 0.18
        _PulseSpeed("Pulse speed", Range(0, 8)) = 1.6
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
            half4 _Tint;
            half _FacetScale;
            half _Depth;
            half _Sparkle;
            half _Fire;
            half _Fresnel;
            half _Shine;
            half _SelfGlow;
            half _Pulse;
            half _PulseSpeed;
            half _Flash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Gem"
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
                half4 baseAndFog   : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3 normalWS     : TEXCOORD2;
                half4 ambientAndGlow : TEXCOORD3;
                float4 shadowCoord : TEXCOORD4;
                float3 positionOS  : TEXCOORD5;
                float3 normalOS    : TEXCOORD6;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.normalOS = input.normalOS;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.baseAndFog.rgb = VertexColour(input.colour) * _BaseColor.rgb;
                output.baseAndFog.a = ComputeFogFactor(output.positionCS.z);
                output.ambientAndGlow.rgb = max(0.0h, half3(SampleSH(output.normalWS))) + PointLights(output.positionWS, output.normalWS, 0.5h);
                // Neighbouring gems breathe out of step.
                float phase = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(1.7, 2.9));
                output.ambientAndGlow.a = _SelfGlow + _Pulse * half(0.5 + 0.5 * sin(_Time.y * _PulseSpeed + phase));
                output.shadowCoord = TransformWorldToShadowCoord(output.positionWS);
                return output;
            }

            // Where the light leaves the stone: x, y and z are the same patch seen by red, green and blue, a hair apart.
            half3 LightBox(float3 ray, float3 lamp)
            {
                half3 split = half3(-1, 0, 1) * _Fire;
                half key = half(dot(ray, lamp));
                half top = half(ray.y);
                half3 bright = smoothstep(0.38h, 0.46h, key + split) * 0.55h;
                bright += smoothstep(0.8h, 0.84h, key + split) * 1.1h * _Sparkle;
                bright += smoothstep(0.3h, 0.36h, top + split) * 0.35h;
                bright += smoothstep(0.72h, 0.78h, top + split) * 0.3h;
                return bright + 0.06h + 0.1h * saturate(top + 0.5h);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 base = input.baseAndFog.rgb;
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half facingView = saturate(dot(normal, view));

                Light sun = GetMainLight(ShadowCoord(input.shadowCoord, input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                float3 lampOS = normalize(TransformWorldToObjectDir(sun.direction, false));
                float3 viewOS = normalize(TransformWorldToObjectDir(view, false));

                // In through the front facet. A flat facet would show one flat colour, so the entry point nudges the ray too.
                float3 ray = refract(-viewOS, normalize(input.normalOS), 0.62) + input.positionOS * _FacetScale * float3(0.55, 0.25, 0.55);
                // Eight wedges around the spin axis, then three back facets. Each fold and mirror leaves crisp straight edges.
                float2 wedge = abs(ray.xz);
                float seam = min(abs(wedge.x - wedge.y), min(wedge.x, wedge.y) * 1.4);
                wedge = wedge.x > wedge.y ? wedge.xy : wedge.yx;
                ray = normalize(float3(wedge.x, ray.y, wedge.y));
                ray = reflect(ray, float3(0.743, 0.557, 0.371));
                ray.z = abs(ray.z);
                ray = reflect(ray, float3(0.408, -0.816, 0.408));
                ray.xz = abs(ray.xz);
                ray = reflect(ray, float3(-0.566, 0.424, 0.707));

                half3 through = LightBox(ray, lampOS);
                // The arrises where two back facets meet catch a thread of light: the star in a brilliant cut.
                through += half(0.28 * saturate(1.0 - seam * 22.0)) * _Sparkle;

                // What enters on the side away from the sun leaves glowing on the near side, so shadow only half dims a gem.
                half lit = 0.45h + 0.55h * sun.shadowAttenuation;
                half3 light = input.ambientAndGlow.rgb * 0.8h + sun.color * (0.55h * lit);

                // Long paths lose everything but the stone's own colour, so dim patches are deeper, not greyer.
                half3 deep = base * lerp(half3(1, 1, 1), base, saturate(_Depth * (0.6h + 0.4h * facingView)));
                half3 colour = lerp(deep * 0.42h, base * 1.25h + 0.02h, saturate(through)) * light;
                colour += (base * 0.85h + 0.15h) * sun.color * (max(0.0h, through - 1.0h) * lit);

                // The polished outside: sky at glancing angles and a tight glint off the sun.
                half3 mirror = reflect(-view, normal);
                half rim = _Fresnel * (0.03h + 0.75h * Pow4(1.0h - facingView));
                half3 sky = max(0.0h, half3(SampleSH(mirror))) * (0.4h + 0.8h * smoothstep(-0.1h, 0.3h, mirror.y));
                colour += (sky + sun.color * 0.2h) * lerp(half3(1, 1, 1), base * 1.8h, 0.6h) * rim;
                half glint = pow(saturate(dot(mirror, sun.direction)), 48.0h);
                colour += sun.color * (glint * _Shine * sun.shadowAttenuation);

                colour += base * (input.ambientAndGlow.a * (0.35h + 0.65h * saturate(through)));
                colour = ApplyTintAndFlash(colour, UnpackTint(_Tint), UnpackFlash(_Flash));
                return half4(MixFog(colour, input.baseAndFog.a), 1.0h);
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
