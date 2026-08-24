Shader "Custom/URP_DirtVertexScrub"
{
    Properties
    {
        _MainTex ("Clean Texture (Albedo)", 2D) = "white" {}
        _CleanColor ("Clean Tint Color", Color) = (1,1,1,1)
        _CleanSmoothness ("Clean Smoothness", Range(0,1)) = 0.5

        _DirtTex ("Dirty Texture (Albedo)", 2D) = "gray" {}
        _DirtColor ("Dirty Tint Color", Color) = (0.5, 0.45, 0.4, 1)
        _DirtSmoothness ("Dirty Smoothness", Range(0,1)) = 0.1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR; // Vertex Color (Alpha channel controls dirt opacity)
                float3 normalOS     : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
                float3 normalWS     : TEXCOORD1;
                float4 fogFactor    : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DirtTex);
            SAMPLER(sampler_DirtTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _CleanColor;
                float _CleanSmoothness;
                float4 _DirtColor;
                float _DirtSmoothness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color; // Pass vertex colors to fragment shader
                
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, float4(0,0,0,1));
                output.normalWS = normalInput.normalWS;

                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. Sample the clean texture and multiply by clean tint
                half4 cleanColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _CleanColor;

                // 2. Sample the dirty texture and multiply by dirty tint
                half4 dirtyColor = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, input.uv) * _DirtColor;

                // 3. Blend between clean and dirty based on the VERTEX COLOR ALPHA (input.color.a)
                half dirtOpacity = input.color.a;
                half4 finalColor = lerp(cleanColor, dirtyColor, dirtOpacity);

                // Simple Lambertian Lighting for Mobile VR performance
                float3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half3 diffuseLight = LightingLambert(mainLight.color, mainLight.direction, normalWS);

                // Add ambient light
                half3 ambientLight = half3(0.2, 0.2, 0.25);

                finalColor.rgb *= (diffuseLight + ambientLight);

                // Apply Fog
                finalColor.rgb = MixFog(finalColor.rgb, input.fogFactor.x);

                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
