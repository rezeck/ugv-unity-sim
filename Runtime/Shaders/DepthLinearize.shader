Shader "Hidden/UGV/DepthLinearize"
{
    // Linearizes the URP camera depth (bound as _BlitTexture by the RenderGraph
    // blit pass) into eye-space distance in meters, for a 32FC1 depth image.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "DepthLinearize"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float deviceDepth = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord).r;

                // No geometry (sky / far plane) => 0, like a real depth sensor.
                #if UNITY_REVERSED_Z
                if (deviceDepth <= 0.0)
                    return 0.0;
                #else
                if (deviceDepth >= 1.0)
                    return 0.0;
                #endif

                return LinearEyeDepth(deviceDepth, _ZBufferParams);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
