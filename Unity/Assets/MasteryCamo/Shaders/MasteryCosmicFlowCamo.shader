Shader "MasteryCamo/CosmicFlow"
{
    Properties
    {
        [Header(Original EFT Maps)]
        _MainTex ("Original MainTex", 2D) = "white" {}
        _BumpMap ("Original NormalMap", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 1.0
        _OriginalDetailStrength ("Original Detail Strength", Range(0, 1)) = 0.42
        _OriginalGlossStrength ("Original Gloss Strength", Range(0, 1)) = 0.26

        [Header(Layer Masking)]
        _ZoneMaskTex ("Zone Mask (RGB=L1,L2,L3)", 2D) = "black" {}
        _UseZoneMask ("Use Zone Mask", Float) = 0
        _FallbackLayer ("Fallback Layer (0=Stock 1=L1 2=L2 3=L3)", Float) = 1
        _ProjectionMode ("Projection Mode (0=Triplanar 1=UV)", Float) = 0
        _UseWeaponSpace ("Use Weapon Root Space", Float) = 1
        _TriplanarScale ("Triplanar Scale", Float) = 2.0
        _GlobalTextureScale ("User Texture Scale", Float) = 1.0
        _GlobalTextureRotation ("Global Rotation 90deg Steps (0-3)", Float) = 0
        _GlobalTextureOffset ("Global Texture Offset (XY)", Vector) = (0, 0, 0, 0)

        [Header(Layer 1)]
        _Layer1Color ("Layer 1 Color", Color) = (1, 1, 1, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Tex", Float) = 0
        _Layer1TexStrength ("Layer 1 Texture Strength", Range(0, 1)) = 1
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1, 1, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.14
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.88
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2)]
        _Layer2Color ("Layer 2 Color", Color) = (1, 1, 1, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Tex", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (2.4, 2.4, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.16
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.62
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3)]
        _Layer3Color ("Layer 3 Color", Color) = (0.08, 0.09, 0.13, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Tex", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.80
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.72
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery Shared)]
        _WeaponLengthAxis ("Weapon Length Axis", Vector) = (0, 0, 2.5, 0)
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 1, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.04, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.12, 0.45, 0.90, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.55, 0.90, 1.0, 1)
        _FresnelColor ("Fresnel Color", Color) = (0.42, 0.22, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.2
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 0.30
        _ScrollParams ("Scroll Speeds", Vector) = (0.05, 0.03, -0.04, 0.06)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.04
        _VeinColor ("Vein Glow Color", Color) = (0.6, 0.9, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 1.0
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.5
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.62
        _InRaid ("In Raid Calibration", Range(0, 1)) = 0
        _PreviewLift ("Editor Preview Lift", Range(0, 1)) = 0

        [Header(Weapon Stickers)]
        _StickerCount ("Active Sticker Count (0-8)", Float) = 0
        _StickerTex0 ("Sticker 0", 2D) = "black" {}
        _StickerTex1 ("Sticker 1", 2D) = "black" {}
        _StickerTex2 ("Sticker 2", 2D) = "black" {}
        _StickerTex3 ("Sticker 3", 2D) = "black" {}
        _StickerTex4 ("Sticker 4", 2D) = "black" {}
        _StickerTex5 ("Sticker 5", 2D) = "black" {}
        _StickerTex6 ("Sticker 6", 2D) = "black" {}
        _StickerTex7 ("Sticker 7", 2D) = "black" {}
        _StickerDir0 ("Sticker 0 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir1 ("Sticker 1 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir2 ("Sticker 2 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir3 ("Sticker 3 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir4 ("Sticker 4 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir5 ("Sticker 5 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir6 ("Sticker 6 Dir", Vector) = (1, 0, 0, 0.92)
        _StickerDir7 ("Sticker 7 Dir", Vector) = (1, 0, 0, 0.92)

        [Header(Cosmic Flow)]
        _TexAngle ("L1 Texture Angle (Deg)", Range(-180, 180)) = 26.5
        _FlowSpeedX ("L1 Flow Speed X", Float) = 0.035
        _FlowSpeedY ("L1 Flow Speed Y", Float) = 0.0
        _WarpStrength ("L1 Organic Warp Strength", Range(0, 0.5)) = 0.08
        _WarpScale ("L1 Warp Wave Scale", Range(0.1, 5.0)) = 2.1
        _WarpSharpness ("L1 Warp Isolation", Range(0.5, 5.0)) = 1.85
        _WarpChaos ("Warp Chaos Spots Mix", Range(0, 2.5)) = 1.8
        _WarpSpeed ("L1 Warp Drift Speed", Float) = 0.0
        _DualLayerMix ("L1 Second Veil Blend", Range(0, 1)) = 0.0
        _BlackFloor ("L1 Black Space Floor", Range(0, 0.25)) = 0.03
        _L1StarIntensity ("L1 Void Starfield", Range(0, 2.5)) = 0.90
        _EmissionStrength ("L1 Nebula Glow", Range(0, 2.5)) = 0.60
        _SaturationBoost ("L1 Saturation", Range(0.5, 2.0)) = 1.06
        _ContrastGain ("L1 Contrast / Brightness", Range(0.5, 2.0)) = 1.08
        _L2FlowSpeedX ("L2 Flow Speed X", Float) = -0.036
        _L2FlowSpeedY ("L2 Flow Speed Y", Float) = 0.018
        _L2WarpStrength ("L2 Organic Warp Strength", Range(0, 0.5)) = 0.08
        _L2WarpScale ("L2 Warp Wave Scale", Range(0.1, 5.0)) = 2.1
        _L2WarpSharpness ("L2 Warp Isolation", Range(0.5, 5.0)) = 1.85
        _L2StarEmission ("L2 Star Glow", Range(0, 3.0)) = 0.45
        _L2TwinkleSpeed ("L2 Star Twinkle Speed", Range(0, 6.0)) = 1.1
        _L2BaseLift ("L2 Space Base Lift", Range(0, 0.35)) = 0.14
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        LOD 300

        CGPROGRAM
        #pragma surface surf StandardSpecular vertex:vert nolightmap nodynlightmap nometa nofog
        #pragma skip_variants POINT_COOKIE DIRECTIONAL_COOKIE LIGHTMAP_ON DIRLIGHTMAP_COMBINED DYNAMICLIGHTMAP_ON FOG_LINEAR FOG_EXP FOG_EXP2
        #pragma target 4.0
        #include "MasteryCamoCommon.cginc"

        float _TexAngle;
        float _FlowSpeedX;
        float _FlowSpeedY;
        half _WarpStrength;
        half _WarpScale;
        half _WarpSharpness;
        half _WarpChaos;
        float _WarpSpeed;
        half _DualLayerMix;
        half _BlackFloor;
        half _L1StarIntensity;
        half _EmissionStrength;
        half _SaturationBoost;
        half _ContrastGain;
        float _L2FlowSpeedX;
        float _L2FlowSpeedY;
        half _L2WarpStrength;
        half _L2WarpScale;
        half _L2WarpSharpness;
        half _L2StarEmission;
        half _L2TwinkleSpeed;
        half _L2BaseLift;

        float2 RotateUVAngle(float2 uv, float deg)
        {
            if (abs(deg) < 0.001) return uv;
            float r = deg * 0.0174532925;
            float c = cos(r);
            float s = sin(r);
            return float2(uv.x * c + uv.y * s, -uv.x * s + uv.y * c);
        }

        fixed4 SampleZUpFlow(
            sampler2D tex,
            float2 uv,
            float3 pos,
            float3 localNormal,
            float3 triW,
            float2 layerTiling,
            float2 uvOffset,
            float angleDeg)
        {
            fixed4 result = fixed4(0.0, 0.0, 0.0, 1.0);
            if (_ProjectionMode > 0.5)
            {
                float2 uvProj = RotateUVAngle(RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale, angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                result = tex2D(tex, uvProj);
            }
            else
            {
                float sx = (localNormal.x >= 0.0) ? 1.0 : -1.0;
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float2 uvX = RotateUVAngle(RotateUV90CW(float2(-sx * pos.y, pos.z) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                float2 uvY = RotateUVAngle(RotateUV90CW(float2(sy * pos.x, pos.z) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                float2 uvZ = RotateUVAngle(RotateUV90CW(float2(pos.y, pos.x) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                result = tex2D(tex, uvX) * triW.x + tex2D(tex, uvY) * triW.y + tex2D(tex, uvZ) * triW.z;
            }
            return result;
        }

        float2 SampleWarpField(
            float2 uv,
            float3 pos,
            float3 localNormal,
            float3 triW,
            float warpScale,
            float warpSharpness,
            float warpStrength,
            float2 warpOff)
        {
            const float2 aniso = float2(0.55, 1.45);
            const float c = 0.883;
            const float s = 0.469;
            const float cb = 0.616;
            const float sb = -0.788;
            float2 nRidge = float2(0.5, 0.5);
            float2 nBlob = float2(0.5, 0.5);
            if (_ProjectionMode > 0.5)
            {
                float2 baseUV = uv * warpScale + warpOff;
                float2 r = float2(baseUV.x * c - baseUV.y * s, baseUV.x * s + baseUV.y * c) * aniso;
                nRidge = tex2Dlod(_NoiseTex, float4(r, 0.0, 1.8)).rg;
                if (_WarpChaos > 0.001)
                {
                    float2 buv = uv * (warpScale * 1.35) + warpOff + float2(0.37, 0.61);
                    float2 b = float2(buv.x * cb - buv.y * sb, buv.x * sb + buv.y * cb);
                    nBlob = tex2Dlod(_NoiseTex, float4(b, 0.0, 1.5)).rg;
                }
            }
            else
            {
                float sx = (localNormal.x >= 0.0) ? 1.0 : -1.0;
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 baseX = float2(-sx * pos.y, pos.z);
                float2 baseY = float2(sy * pos.x, pos.z);
                float2 baseZ = float2(pos.y, pos.x);

                float2 uvX = baseX * warpScale + warpOff;
                float2 uvY = baseY * warpScale + warpOff;
                float2 uvZ = baseZ * warpScale + warpOff;
                float2 rX = float2(uvX.x * c - uvX.y * s, uvX.x * s + uvX.y * c) * aniso;
                float2 rY = float2(uvY.x * c - uvY.y * s, uvY.x * s + uvY.y * c) * aniso;
                float2 rZ = float2(uvZ.x * c - uvZ.y * s, uvZ.x * s + uvZ.y * c) * aniso;
                nRidge = tex2Dlod(_NoiseTex, float4(rX, 0.0, 1.8)).rg * triW.x
                       + tex2Dlod(_NoiseTex, float4(rY, 0.0, 1.8)).rg * triW.y
                       + tex2Dlod(_NoiseTex, float4(rZ, 0.0, 1.8)).rg * triW.z;

                if (_WarpChaos > 0.001)
                {
                    float bs = warpScale * 1.35;
                    float2 bOff = warpOff + float2(0.37, 0.61);
                    float2 buX = baseX * bs + bOff;
                    float2 buY = baseY * bs + bOff;
                    float2 buZ = baseZ * bs + bOff;
                    float2 bX = float2(buX.x * cb - buX.y * sb, buX.x * sb + buX.y * cb);
                    float2 bY = float2(buY.x * cb - buY.y * sb, buY.x * sb + buY.y * cb);
                    float2 bZ = float2(buZ.x * cb - buZ.y * sb, buZ.x * sb + buZ.y * cb);
                    nBlob = tex2Dlod(_NoiseTex, float4(bX, 0.0, 1.5)).rg * triW.x
                          + tex2Dlod(_NoiseTex, float4(bY, 0.0, 1.5)).rg * triW.y
                          + tex2Dlod(_NoiseTex, float4(bZ, 0.0, 1.5)).rg * triW.z;
                }
            }

            float2 rawD = (nRidge - 0.5) * 2.0;
            float mag = length(rawD);
            float ridgeW = pow(saturate(mag * 1.55), warpSharpness);
            float2 ridgeVec = (rawD / max(mag, 0.0001)) * ridgeW;

            float2 blobVec = float2(0.0, 0.0);
            if (_WarpChaos > 0.001)
            {
                float2 rawB = (nBlob - 0.5) * 2.0;
                float magB = length(rawB);
                float blobW = pow(saturate(magB * 1.45), warpSharpness * 1.25);
                blobVec = (rawB / max(magB, 0.0001)) * blobW;
            }

            return (ridgeVec * 0.65 + blobVec * (0.55 * _WarpChaos)) * warpStrength;
        }

        fixed3 EvalStarLayer(float2 uv, float gridScale, float density, float sizeSharp, float powerVal, float twinklePhase)
        {
            float2 gUV = frac(uv) * gridScale;
            float2 cell = floor(gUV);
            float2 f = frac(gUV);
            float2 rnd = Hash22(cell);
            float2 rnd2 = Hash22(cell + float2(17.3, 41.9));
            float active = step(1.0 - density, rnd.x);
            float2 starPos = 0.16 + rnd2 * 0.68;
            float dist = length(f - starPos);
            float core = pow(saturate(1.0 - dist * sizeSharp), powerVal);
            float tw = 0.88 + 0.12 * sin(twinklePhase + rnd.y * 6.28318 + rnd2.x * 11.0);
            fixed3 tint = lerp(fixed3(0.76, 0.88, 1.0), fixed3(1.0, 0.90, 0.78), rnd.y);
            tint = lerp(tint, fixed3(1.0, 1.0, 1.0), 0.55);
            return tint * (active * core * tw);
        }

        fixed3 SampleZUpFlowStars(
            float2 uv,
            float3 pos,
            float3 localNormal,
            float3 triW,
            float2 layerTiling,
            float2 uvOffset,
            float angleDeg)
        {
            fixed3 result = fixed3(0.0, 0.0, 0.0);
            float twPhase = _Time.y * 1.1;
            if (_ProjectionMode > 0.5)
            {
                float2 uvProj = RotateUVAngle(RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale, angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                result = EvalStarLayer(uvProj, 34.0, 0.14, 5.6, 2.5, twPhase) * 1.15
                       + EvalStarLayer(uvProj + float2(0.37, 0.53), 65.0, 0.16, 5.2, 2.4, twPhase * 1.3) * 0.75;
            }
            else
            {
                float sx = (localNormal.x >= 0.0) ? 1.0 : -1.0;
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float2 uvX = RotateUVAngle(RotateUV90CW(float2(-sx * pos.y, pos.z) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                float2 uvY = RotateUVAngle(RotateUV90CW(float2(sy * pos.x, pos.z) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                float2 uvZ = RotateUVAngle(RotateUV90CW(float2(pos.y, pos.x) * scale, _GlobalTextureRotation), angleDeg) + _GlobalTextureOffset.xy + uvOffset;
                fixed3 sX = EvalStarLayer(uvX, 34.0, 0.14, 5.6, 2.5, twPhase) * 1.15 + EvalStarLayer(uvX + float2(0.37, 0.53), 65.0, 0.16, 5.2, 2.4, twPhase * 1.3) * 0.75;
                fixed3 sY = EvalStarLayer(uvY, 34.0, 0.14, 5.6, 2.5, twPhase) * 1.15 + EvalStarLayer(uvY + float2(0.37, 0.53), 65.0, 0.16, 5.2, 2.4, twPhase * 1.3) * 0.75;
                fixed3 sZ = EvalStarLayer(uvZ, 34.0, 0.14, 5.6, 2.5, twPhase) * 1.15 + EvalStarLayer(uvZ + float2(0.37, 0.53), 65.0, 0.16, 5.2, 2.4, twPhase * 1.3) * 0.75;
                result = sX * triW.x + sY * triW.y + sZ * triW.z;
            }
            return result;
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);

            float paintSum = max(s.w1 + s.w2 + s.w3, 0.0001);
            float nw1 = s.w1 / paintSum;
            float nw2 = s.w2 / paintSum;
            float nw3 = s.w3 / paintSum;

            fixed3 accumAlbedo = fixed3(0.0, 0.0, 0.0);
            fixed3 accumEmission = fixed3(0.0, 0.0, 0.0);
            fixed3 accumSpecColor = fixed3(0.0, 0.0, 0.0);
            float accumSpecWeight = 0.0;
            float accumCustomMetal = 0.0;
            float accumMetallic = 0.0;
            float accumSmooth = 0.0;

            float previewLift = saturate(_PreviewLift);
            float envBrightScale = lerp(lerp(0.88, 0.82, _InRaid), 1.24, previewLift);

            if (nw1 > 0.001)
            {
                fixed3 neb = _Layer1Color.rgb * 0.25;
                float2 offA = -frac(float2(_FlowSpeedX, _FlowSpeedY) * _Time.y);
                if (_Layer1UseTex > 0.5)
                {
                    float2 warp = float2(0.0, 0.0);
                    if (_WarpStrength > 0.0005)
                    {
                        float2 warpOff = (abs(_WarpSpeed) > 0.0001) ? -frac(float2(_WarpSpeed, -_WarpSpeed * 0.7) * _Time.y) : float2(0.0, 0.0);
                        warp = SampleWarpField(IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _WarpScale, _WarpSharpness, _WarpStrength, warpOff)
                             * (_Layer1Tiling.xy * _TriplanarScale * 0.14);
                    }

                    offA += warp;
                    fixed3 cA = SampleZUpFlow(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy, offA, _TexAngle).rgb;

                    if (_DualLayerMix > 0.001)
                    {
                        float2 offB = -frac(float2(-_FlowSpeedX * 0.55, _FlowSpeedY * 1.35 + 0.018) * _Time.y) - warp * 0.7 + float2(0.37, 0.61);
                        fixed3 cB = SampleZUpFlow(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy * 1.28, offB, _TexAngle).rgb;
                        fixed3 dualMix = max(cA, cB * 0.88) * 0.72 + (cA + cB) * 0.24;
                        neb = _Layer1Color.rgb * lerp(cA, dualMix, _DualLayerMix);
                    }
                    else
                    {
                        neb = _Layer1Color.rgb * cA;
                    }
                }

                float nebMax = max(neb.r, max(neb.g, neb.b));
                float nebMin = min(neb.r, min(neb.g, neb.b));
                float starPin = smoothstep(0.28, 0.65, nebMax) * (1.0 - smoothstep(0.15, 0.45, nebMax - nebMin));
                float floorAmt = _BlackFloor * (1.0 - starPin * 0.85);
                neb = max(fixed3(0.0, 0.0, 0.0), (neb - floorAmt) / max(1.0 - floorAmt, 0.05));

                float luma = dot(neb, float3(0.299, 0.587, 0.114));
                fixed3 satCol = max(fixed3(0.0, 0.0, 0.0), lerp(fixed3(luma, luma, luma), neb, _SaturationBoost));
                neb = max(fixed3(0.0, 0.0, 0.0), satCol * _ContrastGain);

                fixed3 l1Stars = fixed3(0.0, 0.0, 0.0);
                if (_L1StarIntensity > 0.001)
                {
                    float voidKeep = lerp(1.0, 0.62, saturate(luma * 1.4));
                    l1Stars = SampleZUpFlowStars(IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy, offA, _TexAngle) * (_L1StarIntensity * voidKeep);
                }

                float peakCh = max(neb.r, max(neb.g, neb.b));
                float peakShimmer = 1.0 + 0.04 * smoothstep(0.55, 0.95, peakCh) * sin(_Time.y * 1.6 + dot(IN.localPos, float3(29.0, 47.0, 19.0)));
                fixed3 rawEmit = neb * (_EmissionStrength * peakShimmer) + l1Stars * 0.35;
                float pMax = max(rawEmit.r, max(rawEmit.g, rawEmit.b));
                fixed3 safeEmit = rawEmit / (1.0 + pMax * 0.52);
                fixed3 l1Emit = _Layer1Emission.rgb * _Layer1EmissionIntensity + safeEmit * (envBrightScale * lerp(0.60, 1.0, s.detailAO));

                float coatEdge = pow(1.0 - s.ndotv, max(_FresnelPower, 1.0));
                fixed3 l1Spec = lerp(fixed3(0.14, 0.15, 0.17), fixed3(0.36, 0.40, 0.46) + saturate(neb) * 0.16, coatEdge * saturate(_FresnelIntensity * 2.5));

                accumAlbedo += saturate(neb * 0.62 + l1Stars * 0.45 + fixed3(0.038, 0.042, 0.048)) * nw1;
                accumMetallic += _Layer1Metallic * nw1;
                accumSmooth += _Layer1Smoothness * nw1;
                accumEmission += l1Emit * nw1;
                accumSpecColor += l1Spec * nw1;
                accumSpecWeight += nw1;
                accumCustomMetal += 0.25 * nw1;
            }

            if (nw2 > 0.001)
            {
                fixed3 l2Raw = _Layer2Color.rgb * 0.04;
                if (_Layer2UseTex > 0.5)
                {
                    float2 l2Warp = float2(0.0, 0.0);
                    if (_L2WarpStrength > 0.0005)
                    {
                        float2 w2Off = (abs(_WarpSpeed) > 0.0001) ? -frac(float2(_WarpSpeed * 0.7, -_WarpSpeed * 0.5) * _Time.y) : float2(0.0, 0.0);
                        l2Warp = SampleWarpField(IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _L2WarpScale, _L2WarpSharpness, _L2WarpStrength, w2Off)
                               * (_Layer2Tiling.xy * _TriplanarScale * 0.14);
                    }
                    float2 l2Off = -frac(float2(_L2FlowSpeedX, _L2FlowSpeedY) * _Time.y) + l2Warp;
                    l2Raw = _Layer2Color.rgb * SampleZUpFlow(_Layer2Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer2Tiling.xy, l2Off, 0.0).rgb;
                }

                float lumMax = max(l2Raw.r, max(l2Raw.g, l2Raw.b));
                float starMask = smoothstep(0.16, 0.55, lumMax);
                float wavePhase = dot(IN.localPos, float3(14.0, -22.0, 18.0)) - _Time.y * _L2TwinkleSpeed;
                float waveGlow = 0.55 + 0.45 * sin(wavePhase);
                float starPhase = 0.65 + 0.35 * sin(_Time.y * (_L2TwinkleSpeed * 1.45) + dot(IN.localPos, float3(73.1, 119.7, 57.3)));
                float tw = lerp(0.84, 1.04, waveGlow * starPhase);

                fixed3 l2Albedo = saturate(l2Raw * 1.12 + fixed3(_L2BaseLift * 0.96, _L2BaseLift * 0.98, _L2BaseLift * 1.04));
                float l2EmitScale = lerp(lerp(0.75, 0.70, _InRaid), 1.00, previewLift);
                fixed3 l2RawEmit = l2Raw * (starMask * tw * _L2StarEmission * l2EmitScale);
                float l2Max = max(l2RawEmit.r, max(l2RawEmit.g, l2RawEmit.b));
                fixed3 l2SafeEmit = l2RawEmit / (1.0 + l2Max * 0.65);
                fixed3 l2Emit = _Layer2Emission.rgb * _Layer2EmissionIntensity + l2SafeEmit;

                accumAlbedo += l2Albedo * nw2;
                accumMetallic += _Layer2Metallic * nw2;
                accumSmooth += _Layer2Smoothness * nw2;
                accumEmission += l2Emit * nw2;
            }

            if (nw3 > 0.001)
            {
                fixed4 l3Sample = (_Layer3UseTex > 0.5)
                    ? SampleZUpFlow(_Layer3Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer3Tiling.xy, float2(0.0, 0.0), 0.0)
                    : fixed4(1.0, 1.0, 1.0, 1.0);
                fixed3 l3Col = _Layer3Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), l3Sample.rgb, _Layer3TexStrength);
                fixed3 l3Emit = _Layer3Emission.rgb * _Layer3EmissionIntensity;

                accumAlbedo += l3Col * nw3;
                accumMetallic += _Layer3Metallic * nw3;
                accumSmooth += _Layer3Smoothness * nw3;
                accumEmission += l3Emit * nw3;
            }

            s.paintAlbedo = accumAlbedo;
            s.paintMetallic = accumMetallic;
            s.paintSmooth = accumSmooth;
            s.paintEmission = accumEmission;

            if (accumSpecWeight > 0.001)
            {
                s.customSpecColor = accumSpecColor / accumSpecWeight;
                s.customSpecWeight = saturate(accumSpecWeight);
                s.customMetalMask = saturate(accumCustomMetal);
            }

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
