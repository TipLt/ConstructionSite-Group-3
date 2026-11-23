Shader "Hidden/HDRP/ThermalUAV"
{
    Properties
    {
        _EnvIntensity("Environment Brightness", Range(0, 2)) = 0.3
        _NoiseStrength("Sensor Noise Strength", Range(0, 0.5)) = 0.05
    }

    HLSLINCLUDE

    #pragma vertex Vert
    #pragma fragment FullScreenPass

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    float _EnvIntensity;
    float _NoiseStrength;

    float3 GetThermalColor(float value)
    {
        value = saturate(value);
        float3 c0 = float3(0.00, 0.00, 0.00); 
        float3 c1 = float3(0.15, 0.00, 0.40); 
        float3 c2 = float3(0.60, 0.00, 0.50); 
        float3 c3 = float3(1.00, 0.40, 0.00); 
        float3 c4 = float3(1.00, 0.80, 0.00); 
        float3 c5 = float3(1.00, 1.00, 1.00); 

        float3 color = c0;
        color = lerp(color, c1, smoothstep(0.00, 0.20, value));
        color = lerp(color, c2, smoothstep(0.20, 0.40, value));
        color = lerp(color, c3, smoothstep(0.40, 0.60, value));
        color = lerp(color, c4, smoothstep(0.60, 0.80, value));
        color = lerp(color, c5, smoothstep(0.80, 1.00, value));

        return color;
    }

    float RandomNoise(float2 uv, float time)
    {
        return frac(sin(dot(uv + time, float2(12.9898, 78.233))) * 43758.5453);
    }

    float4 FullScreenPass(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        uint2 pixelCoord = uint2(varyings.positionCS.xy);

        // Read Temperature (R) and Mask (A) from Custom Color Buffer
        float4 customColor = LoadCustomColor(pixelCoord);
        float temperature = customColor.r;
        float objectMask = customColor.a;

        // Read Background (Camera Color Buffer)
        float3 bgColor = LoadCameraColor(pixelCoord);
        float bgLuminance = dot(bgColor, float3(0.299, 0.587, 0.114));
        float3 coldEnvironment = bgLuminance * float3(0.1, 0.2, 0.4) * _EnvIntensity;

        // Generate Thermal Color and Blend
        float3 thermalColor = GetThermalColor(temperature);
        float3 finalColor = lerp(coldEnvironment, thermalColor, objectMask);

        // Add Noise
        float noise = (RandomNoise(varyings.positionCS.xy, _Time.y) - 0.5) * _NoiseStrength;
        finalColor = saturate(finalColor + noise);

        return float4(finalColor, 1.0);
    }
    ENDHLSL

    SubShader
    {
        Pass
        {
            Name "ThermalUAVPass"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            ENDHLSL
        }
    }
}