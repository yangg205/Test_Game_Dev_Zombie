Shader "ZombieWar/URP/ZombieDissolveLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1.0
        _Smoothness("Smoothness", Range(0, 1)) = 0.25
        _Metallic("Metallic", Range(0, 1)) = 0.0
        _EmissionMap("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)

        [Header(Hit Flash)]
        _HitFlash("Hit Flash", Range(0, 1)) = 0.0
        [HDR] _HitColor("Hit Flash Color", Color) = (2.5, 0.45, 0.25, 1)

        [Header(Dissolve)]
        _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0.0
        _DissolveScale("Noise Scale", Float) = 12.0
        _EdgeWidth("Edge Width", Range(0.01, 0.25)) = 0.09
        [HDR] _EdgeColor("Dissolve Edge Color", Color) = (3.5, 0.95, 0.15, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _Smoothness;
            half _Metallic;
            half4 _EmissionColor;
            half _HitFlash;
            half4 _HitColor;
            half _DissolveAmount;
            half _DissolveScale;
            half _EdgeWidth;
            half4 _EdgeColor;
        CBUFFER_END

        TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);        SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap);    SAMPLER(sampler_EmissionMap);

        float Hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float Noise3D(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);

            float n000 = Hash31(i + float3(0, 0, 0));
            float n100 = Hash31(i + float3(1, 0, 0));
            float n010 = Hash31(i + float3(0, 1, 0));
            float n110 = Hash31(i + float3(1, 1, 0));
            float n001 = Hash31(i + float3(0, 0, 1));
            float n101 = Hash31(i + float3(1, 0, 1));
            float n011 = Hash31(i + float3(0, 1, 1));
            float n111 = Hash31(i + float3(1, 1, 1));

            float nx00 = lerp(n000, n100, f.x);
            float nx10 = lerp(n010, n110, f.x);
            float nx01 = lerp(n001, n101, f.x);
            float nx11 = lerp(n011, n111, f.x);

            float nxy0 = lerp(nx00, nx10, f.y);
            float nxy1 = lerp(nx01, nx11, f.y);

            return lerp(nxy0, nxy1, f.z);
        }

        float DissolveNoise(float3 posOS, float scale)
        {
            float3 p = posOS * scale;
            float n = Noise3D(p) * 0.65 + Noise3D(p * 2.13 + 7.3) * 0.35;
            // Slight bottom-to-top bias so zombie burns upward cleanly
            float heightBias = saturate((posOS.y + 0.1) * 0.28);
            return saturate(n * 0.78 + heightBias * 0.22);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS   = normInputs.normalWS;
                OUT.tangentWS  = float4(normInputs.tangentWS, IN.tangentOS.w);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float noise = DissolveNoise(IN.positionOS, _DissolveScale);
                float dissolveCutoff = _DissolveAmount * 1.05;
                clip(noise - dissolveCutoff);

                half4 albedoSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 nWS = normalize(IN.normalWS) * (facing < 0 ? -1.0 : 1.0);
                float3 normalWS = nWS;
                if (dot(IN.tangentWS.xyz, IN.tangentWS.xyz) > 0.0001)
                {
                    float3 tWS = normalize(IN.tangentWS.xyz);
                    float3 bWS = cross(nWS, tWS) * (IN.tangentWS.w == 0 ? 1.0 : IN.tangentWS.w);
                    if (dot(bWS, bWS) > 0.0001)
                        normalWS = normalize(tWS * normalTS.x + normalize(bWS) * normalTS.y + nWS * normalTS.z);
                }

                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Soft wrapped diffuse so zombies remain crisp and readable even on shadow side from top-down camera
                half rawNdotL = dot(normalWS, mainLight.direction);
                half wrapNdotL = saturate(rawNdotL * 0.65 + 0.35);
                half shadowTerm = lerp(0.45, 1.0, mainLight.shadowAttenuation);
                half3 diffuse = mainLight.color * (mainLight.distanceAttenuation * shadowTerm * wrapNdotL);

                // Specular highlight
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                half specPow = exp2(8.0 * _Smoothness + 1.0);
                half spec = pow(saturate(dot(normalWS, halfVec)), specPow) * _Smoothness * 0.45;
                half3 specular = mainLight.color * (shadowTerm * spec);

                // Additional point/spot lights (camp floodlights, muzzle flash)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light addLight = GetAdditionalLight(li, IN.positionWS);
                    half addNdotL = saturate(dot(normalWS, addLight.direction) * 0.7 + 0.3);
                    diffuse += addLight.color * (addLight.distanceAttenuation * addLight.shadowAttenuation * addNdotL);
                }
                #endif

                half3 ambient = max(SampleSH(normalWS), half3(0.36, 0.38, 0.42));
                half3 color = albedoSample.rgb * (ambient + diffuse) + specular;

                // Crisp top-down readability rim highlight
                half rim = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 2.5);
                color += rim * half3(0.42, 0.48, 0.44);

                // Base emission (e.g., zombie glowing eyes)
                half3 baseEmission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb * _EmissionColor.rgb;
                color += baseEmission;

                // Hit flash overlay
                color = lerp(color, _HitColor.rgb, _HitFlash * 0.85);

                // Dissolve glowing edge band
                float edgeMask = step(0.001, _DissolveAmount) * (1.0 - smoothstep(0.0, _EdgeWidth, noise - dissolveCutoff));
                color = lerp(color, _EdgeColor.rgb, edgeMask);

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = positionCS;
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                float noise = DissolveNoise(IN.positionOS, _DissolveScale);
                clip(noise - _DissolveAmount * 1.05);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                float noise = DissolveNoise(IN.positionOS, _DissolveScale);
                clip(noise - _DissolveAmount * 1.05);
                return 0;
            }
            ENDHLSL
        }
    }
}
