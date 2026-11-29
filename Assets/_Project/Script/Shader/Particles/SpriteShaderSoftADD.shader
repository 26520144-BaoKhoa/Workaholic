Shader "Curved World/SpriteShaderSoftADD"
{
    Properties
    {
        [NoScaleOffset] Texture2D_SpriteShaderSoftADD ("Texture2D", 2D) = "white" {}
        Intensity_SpriteShaderSoftADD ("Intensity", Range(0, 10)) = 1
        SPF_SpriteShaderSoftADD ("Soft Particles Factor", Range(0, 10)) = 1
        [ToggleUI] SP_SpriteShaderSoftADD ("Soft Particles", Float) = 1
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

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            TEXTURE2D(Texture2D_SpriteShaderSoftADD);
            SAMPLER(samplerTexture2D_SpriteShaderSoftADD);
            half Intensity_SpriteShaderSoftADD;

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(Texture2D_SpriteShaderSoftADD, samplerTexture2D_SpriteShaderSoftADD, i.uv);
                return half4(tex.rgb * i.color.rgb * Intensity_SpriteShaderSoftADD, tex.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
