Shader "Custom/SimplePulse"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        [HDR] _EmissionColor("Emission Color", Color) = (1,0.5,0,1)
        _MinEmission("Minimum Emission", Float) = 0.5
        _MaxEmission("Maximum Emission", Float) = 2.0
        _PulseSpeed("Pulse Speed", Float) = 2.0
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
            float _PulseSpeed;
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
                float pulse = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed);
                float strength = lerp(_MinEmission, _MaxEmission, pulse);
                return float4(tex.rgb + tex.rgb * _EmissionColor.rgb * strength, tex.a);
            }
            ENDHLSL
        }
    }
}
