Shader "MasteryCamo/UberWeaponCamo"
{
    Properties
    {
        [Header(Original EFT Surface)]
        _MainTex ("Original Albedo (RGB) + Gloss (A)", 2D) = "white" {}
        _BumpMap ("Original Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 1.0
        _OriginalDetailStrength ("Original AO/Wear Strength", Range(0, 1)) = 0.55
        _OriginalGlossStrength ("Original Gloss Preservation", Range(0, 1)) = 0.65

        [Header(Zone Masking and Projection)]
        _ZoneMaskTex ("RGB Zone Mask", 2D) = "black" {}
        _UseZoneMask ("Use RGB Zone Mask", Float) = 0
        _FallbackLayer ("Fallback Layer (1-3)", Float) = 1
        _ProjectionMode ("0=WeaponTriplanar 1=UV", Float) = 0
        _UseWeaponSpace ("Use _WeaponRootInvMatrix", Float) = 0
        _TriplanarScale ("Triplanar Base Scale", Float) = 4.0
        _GlobalTextureScale ("User Texture Scale", Float) = 1.0

        [Header(Layer 1 Primary)]
        _Layer1Color ("Layer 1 Color", Color) = (0.35, 0.12, 0.65, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Texture", Float) = 0
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1, 1, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.45
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.65
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2 Secondary)]
        _Layer2Color ("Layer 2 Color", Color) = (0.16, 0.16, 0.20, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Texture", Float) = 0
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1, 1, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.65
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.55
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3 Accent)]
        _Layer3Color ("Layer 3 Color", Color) = (0.15, 0.85, 0.98, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Texture", Float) = 0
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.85
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.82
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery FX)]
        _MasteryMode ("0=Standard 1=DarkMatter 2=Polyatomic 3=MasteryMetal", Float) = 0
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 0, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins (R=Crack G=Cell B=Stars)", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.01, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.36, 0.06, 0.72, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.92, 0.18, 0.98, 1)
        _FresnelColor ("Fresnel Iridescence Color", Color) = (0.12, 0.88, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.6
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 1.15
        _ScrollParams ("Scroll Speeds (Ax, Ay, Bx, By)", Vector) = (0.06, 0.04, -0.04, 0.07)
        _ParallaxDepth ("Cosmic Parallax Depth", Range(0, 0.15)) = 0.035
        _VeinColor ("Vein Glow Color", Color) = (0.78, 0.28, 1.0, 1)
        _VeinIntensity ("Vein Emission Intensity", Range(0, 4)) = 1.45
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Starfield Sparkle", Range(0, 2)) = 0.45
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 4.0
        #include "UnityCG.cginc"
        #include "UnityStandardUtils.cginc"

        struct Input
        {
            float2 uv_MainTex;
            float3 localPos;
            float3 localNormal;
            float3 localViewDir;
        };

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _BumpScale;
        half _OriginalDetailStrength;
        half _OriginalGlossStrength;

        sampler2D _ZoneMaskTex;
        half _UseZoneMask;
        half _FallbackLayer;
        half _ProjectionMode;
        half _UseWeaponSpace;
        half _TriplanarScale;
        half _GlobalTextureScale;

        float4x4 _AttachmentToWeaponMatrix;

        fixed4 _Layer1Color;
        sampler2D _Layer1Tex;
        half _Layer1UseTex;
        float4 _Layer1Tiling;
        half _Layer1Metallic;
        half _Layer1Smoothness;
        fixed4 _Layer1Emission;
        half _Layer1EmissionIntensity;

        fixed4 _Layer2Color;
        sampler2D _Layer2Tex;
        half _Layer2UseTex;
        float4 _Layer2Tiling;
        half _Layer2Metallic;
        half _Layer2Smoothness;
        fixed4 _Layer2Emission;
        half _Layer2EmissionIntensity;

        fixed4 _Layer3Color;
        sampler2D _Layer3Tex;
        half _Layer3UseTex;
        float4 _Layer3Tiling;
        half _Layer3Metallic;
        half _Layer3Smoothness;
        fixed4 _Layer3Emission;
        half _Layer3EmissionIntensity;

        half _MasteryMode;
        float4 _MasteryTargetMask;
        sampler2D _NoiseTex;
        sampler2D _VeinTex;
        fixed4 _MasteryColorDeep;
        fixed4 _MasteryColorMid;
        fixed4 _MasteryColorHigh;
        fixed4 _FresnelColor;
        half _FresnelPower;
        half _FresnelIntensity;
        float4 _ScrollParams;
        half _ParallaxDepth;
        fixed4 _VeinColor;
        half _VeinIntensity;
        half _VeinSharpness;
        half _SparkleIntensity;
        half _ReactiveLevel;

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 objViewDir = ObjSpaceViewDir(v.vertex);

            if (_UseWeaponSpace > 0.5)
            {
                o.localPos = mul(_AttachmentToWeaponMatrix, float4(v.vertex.xyz, 1.0)).xyz;
                o.localNormal = normalize(mul((float3x3)_AttachmentToWeaponMatrix, v.normal));
                o.localViewDir = normalize(mul((float3x3)_AttachmentToWeaponMatrix, objViewDir));
            }
            else
            {
                o.localPos = v.vertex.xyz;
                o.localNormal = normalize(v.normal);
                o.localViewDir = normalize(objViewDir);
            }
        }

        float3 ComputeTriplanarWeights(float3 normal)
        {
            float3 w = pow(abs(normal), 4.0);
            return w / max(w.x + w.y + w.z, 0.0001);
        }

        fixed4 SampleTriplanar(sampler2D tex, float3 pos, float3 triW, float2 scale, float2 offset)
        {
            float2 uvX = pos.zy * scale + offset;
            float2 uvY = pos.xz * scale + offset;
            float2 uvZ = pos.xy * scale + offset;
            fixed4 cX = tex2D(tex, uvX);
            fixed4 cY = tex2D(tex, uvY);
            fixed4 cZ = tex2D(tex, uvZ);
            return cX * triW.x + cY * triW.y + cZ * triW.z;
        }

        fixed4 SampleLayerTex(sampler2D tex, float2 uv, float3 pos, float3 triW, float2 layerTiling)
        {
            fixed4 result;
            if (_ProjectionMode > 0.5)
            {
                result = tex2D(tex, uv * layerTiling * _GlobalTextureScale);
            }
            else
            {
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                result = SampleTriplanar(tex, pos, triW, scale, float2(0.0, 0.0));
            }
            return result;
        }

        void ComputeLayerWeights(float2 uv, out float w1, out float w2, out float w3, out float stockW)
        {
            if (_UseZoneMask > 0.5)
            {
                fixed4 m = tex2D(_ZoneMaskTex, uv);
                w1 = m.r;
                w2 = m.g;
                w3 = m.b;
                float sum = w1 + w2 + w3;
                if (sum > 1.0)
                {
                    float invSum = 1.0 / sum;
                    w1 *= invSum;
                    w2 *= invSum;
                    w3 *= invSum;
                    sum = 1.0;
                }
                stockW = saturate(1.0 - sum * m.a);
                if (m.a < 0.01 && sum > 0.01)
                    stockW = saturate(1.0 - sum);
            }
            else
            {
                w1 = (_FallbackLayer < 1.5) ? 1.0 : 0.0;
                w2 = (_FallbackLayer >= 1.5 && _FallbackLayer < 2.5) ? 1.0 : 0.0;
                w3 = (_FallbackLayer >= 2.5) ? 1.0 : 0.0;
                stockW = 0.0;
            }
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 origTex = tex2D(_MainTex, IN.uv_MainTex);
            float3 origNormal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);

            float origLum = dot(origTex.rgb, float3(0.299, 0.587, 0.114));
            float detailAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), _OriginalDetailStrength);

            float3 localNormal = normalize(IN.localNormal);
            float3 localView = normalize(IN.localViewDir);
            float3 triW = ComputeTriplanarWeights(localNormal);

            float w1, w2, w3, stockW;
            ComputeLayerWeights(IN.uv_MainTex, w1, w2, w3, stockW);

            fixed3 col1 = _Layer1Color.rgb * ((_Layer1UseTex > 0.5) ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos, triW, _Layer1Tiling.xy).rgb : fixed3(1, 1, 1));
            fixed3 col2 = _Layer2Color.rgb * ((_Layer2UseTex > 0.5) ? SampleLayerTex(_Layer2Tex, IN.uv_MainTex, IN.localPos, triW, _Layer2Tiling.xy).rgb : fixed3(1, 1, 1));
            fixed3 col3 = _Layer3Color.rgb * ((_Layer3UseTex > 0.5) ? SampleLayerTex(_Layer3Tex, IN.uv_MainTex, IN.localPos, triW, _Layer3Tiling.xy).rgb : fixed3(1, 1, 1));

            float paintSum = max(w1 + w2 + w3, 0.0001);
            fixed3 paintAlbedo = (col1 * w1 + col2 * w2 + col3 * w3) / paintSum;
            float paintMetallic = (_Layer1Metallic * w1 + _Layer2Metallic * w2 + _Layer3Metallic * w3) / paintSum;
            float paintSmooth = (_Layer1Smoothness * w1 + _Layer2Smoothness * w2 + _Layer3Smoothness * w3) / paintSum;
            fixed3 paintEmission = (_Layer1Emission.rgb * _Layer1EmissionIntensity * w1
                                  + _Layer2Emission.rgb * _Layer2EmissionIntensity * w2
                                  + _Layer3Emission.rgb * _Layer3EmissionIntensity * w3) / paintSum;

            float masteryMask = saturate(w1 * _MasteryTargetMask.x + w2 * _MasteryTargetMask.y + w3 * _MasteryTargetMask.z);
            float reactiveBoost = 1.0 + _ReactiveLevel * 0.65;
            float ndotv = saturate(dot(localNormal, localView));
            float fresnel = pow(1.0 - ndotv, _FresnelPower) * _FresnelIntensity;

            if (_MasteryMode > 0.5 && masteryMask > 0.001)
            {
                float t = _Time.y;
                float2 baseScale = float2(1.0, 1.0) * _TriplanarScale * _GlobalTextureScale * 0.65;
                float3 viewOffset = localView * _ParallaxDepth;

                if (_MasteryMode < 1.5)
                {
                    // Mode 1: BO6 Dark Matter v2 - deep cosmic void, warped plasma rivers, dual-parallax starfield, blazing Fresnel rim
                    float3 parallaxPosA = IN.localPos - viewOffset;
                    float3 parallaxPosB = IN.localPos - viewOffset * 1.9;
                    float3 starPosFar = IN.localPos - viewOffset * 2.5;

                    fixed4 nA = SampleTriplanar(_NoiseTex, parallaxPosA, triW, baseScale, _ScrollParams.xy * t);
                    float2 domainWarp = (nA.rg - 0.5) * 0.30;
                    fixed4 nB = SampleTriplanar(_NoiseTex, parallaxPosB, triW, baseScale * 1.35, _ScrollParams.zw * t + domainWarp);
                    fixed4 nPlasma = SampleTriplanar(_NoiseTex, parallaxPosA, triW, baseScale * 1.15, _ScrollParams.zw * (t * 0.75) + (nA.rg - 0.5) * 0.25);

                    fixed4 starsNear = SampleTriplanar(_VeinTex, parallaxPosA, triW, baseScale * 1.4, _ScrollParams.xy * (t * 0.12));
                    fixed4 starsFar = SampleTriplanar(_VeinTex, starPosFar, triW, baseScale * 2.2, _ScrollParams.zw * (t * 0.08));

                    float nebula = pow(saturate(nA.r * 0.52 + nB.g * 0.48), 1.65);
                    fixed3 cosmicCol = lerp(_MasteryColorDeep.rgb, _MasteryColorMid.rgb, smoothstep(0.10, 0.52, nebula));
                    cosmicCol = lerp(cosmicCol, _MasteryColorHigh.rgb, smoothstep(0.50, 0.90, nebula));

                    float pulse = 0.5 + 0.5 * sin(t * 1.15 + nA.r * 5.0);
                    fixed3 shiftedAccent = lerp(_VeinColor.rgb, _MasteryColorHigh.rgb, pulse);
                    shiftedAccent = lerp(shiftedAccent, _FresnelColor.rgb, 0.12 * (1.0 - pulse));

                    float plasmaOuter = pow(saturate(nPlasma.b), max(_VeinSharpness * 0.70, 0.8));
                    float plasmaCore = pow(saturate(nPlasma.b), _VeinSharpness * 1.45);
                    float stars = saturate(starsNear.b * 1.1 + starsFar.b * 0.75) * (0.45 + 0.55 * ndotv);
                    float rimEnergy = fresnel * (0.65 + 0.70 * nB.r);

                    cosmicCol += _FresnelColor.rgb * (rimEnergy * 0.22);

                    fixed3 dmGlow = shiftedAccent * (plasmaOuter * _VeinIntensity * reactiveBoost)
                                  + lerp(_MasteryColorHigh.rgb, _FresnelColor.rgb, 0.18) * (plasmaCore * _VeinIntensity * 0.95 * reactiveBoost)
                                  + _MasteryColorMid.rgb * (smoothstep(0.28, 0.85, nebula) * 0.45 * reactiveBoost)
                                  + _FresnelColor.rgb * (rimEnergy * 0.40)
                                  + lerp(fixed3(1.0, 0.92, 1.0), _FresnelColor.rgb, 0.25) * (stars * _SparkleIntensity * 1.4);

                    dmGlow *= lerp(0.65, 1.0, detailAO);

                    paintAlbedo = lerp(paintAlbedo, cosmicCol, masteryMask);
                    paintEmission = lerp(paintEmission, dmGlow, masteryMask);
                    paintMetallic = lerp(paintMetallic, 0.45, masteryMask);
                    paintSmooth = lerp(paintSmooth, max(paintSmooth, 0.84), masteryMask);
                }
                else if (_MasteryMode < 2.5)
                {
                    // Mode 2: Polyatomic faceted crystal + glowing edges
                    fixed4 vSample = SampleTriplanar(_VeinTex, IN.localPos - viewOffset * 0.4, triW, baseScale * 1.6, float2(0.0, 0.0));
                    fixed4 nPulse = SampleTriplanar(_NoiseTex, IN.localPos, triW, baseScale * 0.8, _ScrollParams.xy * (t * 0.35));

                    float facet = vSample.g;
                    fixed3 facetCol = lerp(_MasteryColorDeep.rgb, _MasteryColorMid.rgb, facet);
                    facetCol = lerp(facetCol, _MasteryColorHigh.rgb, saturate(facet * 0.7 + nPulse.r * 0.3));
                    facetCol += _FresnelColor.rgb * (fresnel * 0.6);

                    float edgeGlow = pow(saturate(vSample.r), _VeinSharpness * 0.85);
                    fixed3 polyGlow = _VeinColor.rgb * (edgeGlow * _VeinIntensity * 0.65 * reactiveBoost)
                                    + _FresnelColor.rgb * (fresnel * 0.25);

                    paintAlbedo = lerp(paintAlbedo, facetCol, masteryMask);
                    paintEmission = lerp(paintEmission, polyGlow, masteryMask);
                    paintMetallic = lerp(paintMetallic, 0.82, masteryMask);
                    paintSmooth = lerp(paintSmooth, 0.86, masteryMask);
                }
                else
                {
                    // Mode 3: Mastery Metal (Gold / Platinum / Engraved sheen)
                    fixed4 grain = SampleTriplanar(_NoiseTex, IN.localPos, triW, baseScale * 2.2, float2(0.0, 0.0));
                    fixed3 metalTint = paintAlbedo * lerp(0.86, 1.14, grain.r) + _FresnelColor.rgb * (fresnel * 0.22);

                    paintAlbedo = lerp(paintAlbedo, metalTint, masteryMask);
                    paintMetallic = lerp(paintMetallic, max(paintMetallic, 0.94), masteryMask);
                    paintSmooth = lerp(paintSmooth, clamp(paintSmooth + (grain.b - 0.5) * 0.14, 0.55, 0.96), masteryMask);
                }
            }

            fixed3 finalPaintedAlbedo = paintAlbedo * detailAO;
            float preservedGloss = paintSmooth * (0.45 + origTex.a * 0.85);
            float finalPaintedSmooth = lerp(paintSmooth, saturate(preservedGloss), _OriginalGlossStrength);

            o.Albedo = lerp(finalPaintedAlbedo, origTex.rgb, stockW);
            o.Normal = origNormal;
            o.Metallic = lerp(paintMetallic, 0.25, stockW);
            o.Smoothness = lerp(finalPaintedSmooth, origTex.a, stockW);
            o.Emission = min(lerp(paintEmission, fixed3(0, 0, 0), stockW), fixed3(3.2, 3.2, 3.2));
            o.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Standard"
}
