Shader "Custom/PortalPulse"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        [HDR] _EmissionColor("Blue Emission", Color) = (0.1,0.55,1,1)
        _MinEmission("Minimum Emission", Float) = 0.3
        _MaxEmission("Maximum Emission", Float) = 2.5
        _PulsePeriod("Pulse Period (Seconds)", Float) = 2.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _EmissionColor;
            float _MinEmission;
            float _MaxEmission;
            float _PulsePeriod;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            float4 Frag(Varyings input) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                float phase = _Time.y * 6.2831853 / max(_PulsePeriod, 0.01);
                float pulse = 0.5 - 0.5 * cos(phase);
                float2 centered = input.uv - 0.5;
                float radius = length(centered);
                float angle = atan2(centered.y, centered.x);
                // Outward-moving energy rings, smoothly fading toward the center.
                float wave = pow(0.5 + 0.5 * sin(radius * 42.0 - phase * 2.0), 6.0);
                // Integer angular frequency keeps the rotating spiral seamless.
                float spiral = pow(0.5 + 0.5 * sin(angle * 3.0 - radius * 18.0 + phase), 8.0);
                spiral *= smoothstep(0.04, 0.18, radius);
                float energy = pulse * 0.45 + wave * 0.3 + spiral * 0.25;
                float strength = lerp(_MinEmission, _MaxEmission, energy);
                float3 cyan = float3(0.08, 0.85, 1.0);
                float3 emission = lerp(_EmissionColor.rgb, cyan, wave * 0.6);
                float3 detailLight = tex.rgb * emission * strength;
                return float4(tex.rgb + detailLight, tex.a);
            }
            ENDHLSL
        }
    }
}
