// Full-screen VHS look (GDD 10.1): scanlines, chroma offset, tape noise, tracking
// wobble band, vignette, colour crush and a soft horizontal blur.
// _VhsIntensity (0.3-1) and _VhsGlitch (0-1) are globals set by VhsController.
Shader "LowSignal/VHS"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "VHS"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _VhsIntensity;
            float _VhsGlitch;

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            half3 Sample(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float k = saturate(_VhsIntensity);
                float glitch = saturate(_VhsGlitch);
                float t = _Time.y;

                // A tracking band rolls slowly up the picture and tears it sideways.
                float bandY = frac(t * 0.07) * 1.4 - 0.2;
                float band = smoothstep(0.06, 0.0, abs(uv.y - bandY));
                float rowNoise = Hash(float2(floor(uv.y * 120.0), floor(t * 20.0))) - 0.5;
                uv.x += (sin(uv.y * 90.0 + t * 12.0) * 0.0015 + band * 0.012 * rowNoise) * k;
                uv.x += glitch * 0.03 * (Hash(float2(floor(uv.y * 40.0), floor(t * 30.0))) - 0.5);

                float offset = (0.0012 + 0.004 * glitch) * (0.5 + k);
                half3 color;
                color.r = Sample(uv + float2(offset, 0)).r;
                color.g = Sample(uv).g;
                color.b = Sample(uv - float2(offset, 0)).b;

                half3 blur = (Sample(uv + float2(0.0016, 0)) + Sample(uv - float2(0.0016, 0))) * 0.5;
                color = lerp(color, blur, 0.35 * k);

                // Grading works in gamma space so the dark interiors do not band.
                half3 g = LinearToSRGB(saturate(color));
                float levels = lerp(160.0, 72.0, k);
                g = floor(g * levels + 0.5) / levels;
                half luma = dot(g, half3(0.299, 0.587, 0.114));
                g = lerp(g, luma.xxx, 0.18 * k);

                float scan = 0.5 + 0.5 * sin(input.texcoord.y * _ScreenParams.y * 3.14159);
                g *= 1.0 - 0.07 * k * scan;

                float noise = Hash(input.texcoord * _ScreenParams.xy + frac(t) * 61.0) - 0.5;
                g += noise * (0.035 * k + 0.12 * glitch) + band * 0.04 * k;

                float2 centered = input.texcoord - 0.5;
                g *= 1.0 - dot(centered, centered) * 0.7 * k;
                color = SRGBToLinear(saturate(g));
                return half4(saturate(color), 1);
            }
            ENDHLSL
        }
    }
}
