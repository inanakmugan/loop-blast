// Loop Blast tinted sprite (Module 21, round 4): a copy of URP 17.3's 2D Sprite-Unlit-Default whose fragment
// reads a packed texture instead of a colour image. R is the shade map (faces 1, edges darker), G the specular
// mask with the sprite's gloss strength baked in, A the alpha. The vertex colour is the tint (already linear).
// For SpriteRenderers only: a mesh draws with TintedMesh.shader. Output: tint x shade, mixed toward white by the mask.
// One material serves every tinted sprite, so the Board keeps batching.
Shader "LoopBlast/Tinted Sprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties, kept as in Sprite-Unlit-Default so sprite tooling treats it alike.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex TintedVertex
            #pragma fragment TintedFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings TintedVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 TintedFragment(Varyings input) : SV_Target
            {
                half4 packed = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 shaded = input.color.rgb * packed.r;
                half3 rgb = lerp(shaded, half3(1, 1, 1), packed.g);
                return half4(rgb, input.color.a * packed.a);
            }
            ENDHLSL
        }
    }
}
