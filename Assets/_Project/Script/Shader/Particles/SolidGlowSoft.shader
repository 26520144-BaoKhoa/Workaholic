Shader "Curved World/SolidGlowSoft"
{
    Properties
    {
        Intensity ("Intensity", Range(0, 20)) = 5
        SoftParticle_ ("Soft Particles Factor", Range(0.1, 10)) = 1
        [ToggleUI] SoftParticleToggle_ ("Soft Particles", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; };
            half Intensity;

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(i.color.rgb * Intensity, i.color.a);
            }
            ENDHLSL
        }
    }
}
