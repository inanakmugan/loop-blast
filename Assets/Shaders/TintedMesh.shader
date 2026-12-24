// Loop Blast tinted mesh (Module 54): the picture of TintedSprite.shader for meshes made in code, which are drawn by
// a MeshRenderer (the Snake's body and its shadow). Unity fills the per-sprite tint and flip only for SpriteRenderers,
// and a MeshRenderer has a sure value for them only while the SRP Batcher is on, so this shader does not use them:
// the vertices hold the whole position and the whole colour (already linear, see ViewColor).
// _Gloss is how much of the texture's gloss mask shows: 1 for a body, 0 for a shadow, which stays black.
Shader "LoopBlast/Tinted Mesh"
{
    Properties
    {
        _MainTex ("Packed Texture", 2D) = "white" {}
        _Gloss ("Gloss", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex MeshVertex
            #pragma fragment MeshFragment

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Gloss;
            CBUFFER_END

            Varyings MeshVertex(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 MeshFragment(Varyings input) : SV_Target
            {
                half4 packed = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 shaded = input.color.rgb * packed.r;
                half3 rgb = lerp(shaded, half3(1, 1, 1), packed.g * _Gloss);
                return half4(rgb, input.color.a * packed.a);
            }
            ENDHLSL
        }
    }
}
