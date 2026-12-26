Shader "MasteryCamo/PlatinumRelief"
{
    Properties
    {
        [Header(Original EFT Maps)]
        _MainTex ("Original MainTex", 2D) = "white" {}
        _BumpMap ("Original NormalMap", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 1.0
        _OriginalDetailStrength ("Original Detail Strength", Range(0, 1)) = 0.55
        _OriginalGlossStrength ("Original Gloss Strength", Range(0, 1)) = 0.65

        [Header(Layer Masking)]
        _ZoneMaskTex ("Zone Mask (RGB=L1,L2,L3)", 2D) = "black" {}
        _UseZoneMask ("Use Zone Mask", Float) = 0
        _FallbackLayer ("Fallback Layer (0=Stock 1=L1 2=L2 3=L3)", Float) = 1
        _ProjectionMode ("Projection Mode (0=Triplanar 1=UV)", Float) = 0
        _UseWeaponSpace ("Use Weapon Root Space", Float) = 1
        _TriplanarScale ("Triplanar Scale", Float) = 4.0
        _GlobalTextureScale ("User Texture Scale", Float) = 1.0
        _GlobalTextureRotation ("Global Rotation 90deg Steps (0-3)", Float) = 0
        _GlobalTextureOffset ("Global Texture Offset (XY)", Vector) = (0, 0, 0, 0)

        [Header(Layer 1)]
        _Layer1Color ("Layer 1 Color", Color) = (0.12, 0.14, 0.18, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Tex", Float) = 0
        _Layer1TexStrength ("Layer 1 Texture Strength", Range(0, 1)) = 1
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1, 1, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.6
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.8
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2)]
        _Layer2Color ("Layer 2 Color", Color) = (0.08, 0.08, 0.10, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Tex", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1, 1, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.25
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.65
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3)]
        _Layer3Color ("Layer 3 Color", Color) = (0.18, 0.20, 0.24, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Tex", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.85
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.78
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery Shared)]
        _WeaponLengthAxis ("Weapon Length Axis", Vector) = (0, 0, 2.5, 0)
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 0, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.04, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.12, 0.45, 0.90, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.55, 0.90, 1.0, 1)
        _FresnelColor ("Fresnel Color", Color) = (0.20, 0.90, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.6
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 0.8
        _ScrollParams ("Scroll Speeds", Vector) = (0.05, 0.03, -0.04, 0.06)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.04
        _VeinColor ("Vein Glow Color", Color) = (0.6, 0.9, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 1.0
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.5
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.4
        _InRaid ("In Raid Calibration", Range(0, 1)) = 0
        _PreviewLift ("Editor Preview Lift", Range(0, 1)) = 0
        [HideInInspector] _MasteryStencilType ("Stencil Type (0=Static, 1=Characters, 2=Hands)", Float) = 2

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
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        LOD 300

        Stencil
        {
            Ref [_MasteryStencilType]
            WriteMask 3
            Comp Always
            Pass Replace
        }

        CGPROGRAM
        #pragma surface surf StandardSpecular vertex:vert nolightmap nodynlightmap nometa nofog
        #pragma skip_variants POINT_COOKIE DIRECTIONAL_COOKIE LIGHTMAP_ON DIRLIGHTMAP_COMBINED DYNAMICLIGHTMAP_ON FOG_LINEAR FOG_EXP FOG_EXP2
        #pragma target 4.0
        #include "MasteryCamoCommon.cginc"

        void SampleReliefMap(
            sampler2D tex,
            float2 uv,
            float3 pos,
            float3 localNormal,
            float2 layerTiling,
            out float patternMask,
            out float3 gradLocal,
            out float2 gradUV,
            out float microHeight)
        {
            if (_ProjectionMode > 0.5)
            {
                float2 uvR = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy;
                fixed4 s = tex2D(tex, uvR);
                patternMask = s.r;
                microHeight = s.a;
                // PNG v increases downward while Unity uv.y increases upward, so negate B gradient.
                float2 g = float2(s.g * 2.0 - 1.0, -(s.b * 2.0 - 1.0));
                gradUV = RotateGrad90CCW(g, _GlobalTextureRotation);
                gradLocal = float3(0.0, 0.0, 0.0);
            }
            else
            {
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float archV = ComputeArchV(pos);
                float3 tArch = ComputeArchTangent(pos);
                float2 uvU = RotateUV90CW(float2(archV, pos.y) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float wY = smoothstep(0.68, 0.92, abs(localNormal.y));

                fixed4 sU = tex2D(tex, uvU);
                fixed4 sY = tex2D(tex, uvY);

                patternMask = lerp(sU.r, sY.r, wY);
                microHeight = lerp(sU.a, sY.a, wY);

                float2 gU = RotateGrad90CCW(float2(sU.g * 2.0 - 1.0, -(sU.b * 2.0 - 1.0)), _GlobalTextureRotation);
                float2 gY = RotateGrad90CCW(float2(sY.g * 2.0 - 1.0, -(sY.b * 2.0 - 1.0)), _GlobalTextureRotation);

                float3 gradU = tArch * gU.x + float3(0.0, gU.y, 0.0);
                float3 gradY = float3(gY.x, 0.0, gY.y);
                gradLocal = lerp(gradU, gradY, wY);
                gradUV = float2(0.0, 0.0);
            }
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);

            float mode7L1Mask = 0.0;
            float mode7L2Mask = 0.0;
            float mode7Patina = 0.0;
            float mode7PatternMask = 0.0;
            float mode7EdgeGroove = 0.0;
            fixed3 mode7DarkAlbedo = fixed3(0.0, 0.0, 0.0);

            if (s.masteryMask > 0.001)
            {
                float useL1Tex = step(s.w2, s.w1);
                float hasTex = (useL1Tex > 0.5) ? step(0.5, _Layer1UseTex) : step(0.5, _Layer2UseTex);
                float rawMask = 0.5;
                float3 gradLocal = float3(0.0, 0.0, 0.0);
                float2 gradUV = float2(0.0, 0.0);
                float microHeight = 0.5;

                if (hasTex > 0.5)
                {
                    if (useL1Tex > 0.5)
                        SampleReliefMap(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer1Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
                    else
                        SampleReliefMap(_Layer2Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer2Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
                }

                s.texAlpha = lerp(s.texAlpha, 1.0, s.masteryMask);

                float3 N = s.localNormal;
                float3 Traw = IN.localTangent.xyz - N * dot(IN.localTangent.xyz, N);
                float tLenSq = dot(Traw, Traw);
                float3 fallbackAxis = (abs(N.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, N));
                float3 B = cross(N, T) * IN.localTangent.w;

                float2 bumpTS = (_ProjectionMode > 0.5)
                    ? float2(-gradUV.x, -gradUV.y)
                    : float2(-dot(gradLocal, T), -dot(gradLocal, B));

                float metalBranch = smoothstep(0.45, 0.55, s.paintMetallic);

                float patina = (rawMask - 0.5) * 2.0;
                float3 baseRefl = normalize(WorldReflectionVector(IN, s.origNormal));
                float skyWash = smoothstep(-0.08, 0.58, baseRefl.y);
                float keyHit = pow(saturate(dot(baseRefl, normalize(float3(0.45, 0.72, 0.52)))), 3.0);
                float grazeWash = pow(1.0 - s.ndotv, 2.2);
                float brightWash = saturate(skyWash * 0.52 + keyHit * 0.72 + grazeWash * 0.38);

                fixed3 platBase = _Layer1Color.rgb;
                float patinaStrength = lerp(0.09, 0.20, _InRaid);
                float washSuppress = lerp(0.78, 0.45, _InRaid);
                fixed3 metalSpecCol = platBase * (1.0 + patina * patinaStrength * (1.0 - brightWash * washSuppress));
                metalSpecCol = lerp(metalSpecCol, _FresnelColor.rgb, saturate(s.fresnel * 0.25));
                metalSpecCol *= lerp(1.0, 0.85, _InRaid);
                float previewMetalSmooth = clamp(s.paintSmooth + patina * 0.035, 0.72, 0.90);
                float raidMetalSmooth = clamp(s.paintSmooth * 0.91 + patina * 0.06, 0.68, 0.82);
                float metalSmooth = lerp(previewMetalSmooth, raidMetalSmooth, _InRaid);

                float patternMask = smoothstep(0.14, 0.86, rawMask);
                float edgeGroove = 4.0 * patternMask * (1.0 - patternMask);

                fixed3 valleyDarkAlbedo = _MasteryColorDeep.rgb * lerp(0.94, 1.02, microHeight) * lerp(1.0, 1.55, _InRaid);
                fixed3 ribbonDarkAlbedo = _MasteryColorMid.rgb * lerp(1.0, 1.25, _InRaid);
                fixed3 darkAlbedo = lerp(valleyDarkAlbedo, ribbonDarkAlbedo, patternMask) * (1.0 - edgeGroove * 0.16);

                float valleySmooth = lerp(0.24, 0.34, microHeight);
                float ribbonSmooth = lerp(s.paintSmooth, max(s.paintSmooth, 0.78), _InRaid);
                float darkSmooth = lerp(valleySmooth, ribbonSmooth, patternMask);

                fixed3 valleyDarkSpec = unity_ColorSpaceDielectricSpec.rgb * lerp(lerp(0.14, 0.22, microHeight), lerp(0.24, 0.38, microHeight), _InRaid);
                fixed3 ribbonDarkSpec = lerp(unity_ColorSpaceDielectricSpec.rgb * lerp(0.68, 1.05, _InRaid), _MasteryColorHigh.rgb, saturate(s.paintMetallic));
                fixed3 darkSpecCol = lerp(valleyDarkSpec, ribbonDarkSpec, patternMask) * (1.0 - edgeGroove * 0.14);

                fixed3 mode7Albedo = lerp(darkAlbedo, metalSpecCol, metalBranch);
                float mode7Smooth = lerp(darkSmooth, metalSmooth, metalBranch);
                float mode7Metal = lerp(0.0, s.paintMetallic, metalBranch);
                fixed3 mode7Spec = lerp(darkSpecCol, metalSpecCol * lerp(s.detailAO, s.raidCavityAO, _InRaid * 0.75), metalBranch);
                float mode7CustomMetal = lerp(0.0, s.paintMetallic, metalBranch);
                float2 mode7Bump = bumpTS * lerp(lerp(0.68, 0.82, _InRaid), lerp(0.14, 0.26, _InRaid), metalBranch);

                s.paintAlbedo = lerp(s.paintAlbedo, mode7Albedo, s.masteryMask);
                s.paintMetallic = lerp(s.paintMetallic, mode7Metal, s.masteryMask);
                s.paintSmooth = lerp(s.paintSmooth, mode7Smooth, s.masteryMask);
                s.customSpecWeight = s.masteryMask;
                s.customMetalMask = s.masteryMask * mode7CustomMetal;
                s.customSpecColor = mode7Spec;
                s.procBumpTS = mode7Bump;
                s.procBumpWeight = s.masteryMask;

                mode7L1Mask = s.masteryMask * metalBranch;
                mode7L2Mask = s.masteryMask * (1.0 - metalBranch);
                mode7Patina = patina;
                mode7PatternMask = patternMask;
                mode7EdgeGroove = edgeGroove;
                mode7DarkAlbedo = darkAlbedo;
            }

            float effPaint = saturate((1.0 - s.stockW) * s.texAlpha);
            float finalMetalEst = lerp(0.25, s.paintMetallic, effPaint);
            s.detailAORaidLift = mode7L2Mask * _InRaid;
            s.normalKeepTarget = 1.0;
            s.normalKeepBlend = mode7L1Mask * _InRaid * 0.75;
            s.raidEnvLumaScale = 1.0 + mode7Patina * 0.24 * mode7L1Mask;

            float l2RaidWeight = mode7L2Mask * effPaint * _InRaid * s.raidEnvBright;
            if (l2RaidWeight > 0.001)
            {
                float3 finalNorm = ComputeFinalMasteryNormal(s, finalMetalEst, effPaint);
                float3 wNorm = normalize(WorldNormalVector(IN, finalNorm));
                float upFactor = saturate(wNorm.y * 0.5 + 0.5);
                float shAmt = min(s.raidEnvBright, 0.65);
                half3 shFill = s.raidSkyHue * (shAmt * lerp(0.35, 0.85, upFactor));
                half3 shSky = s.raidSkyHue * shAmt;
                float grazingL2 = pow(1.0 - s.ndotv, 2.6);
                fixed3 l2AmbientLift = mode7DarkAlbedo * shFill * 0.40
                                     + shSky * (mode7PatternMask * (0.012 + 0.042 * grazingL2) + mode7EdgeGroove * 0.006) * (1.0 - mode7EdgeGroove * 0.25);
                s.extraPreStickerEmission = l2AmbientLift * (mode7L2Mask * effPaint * _InRaid);
            }

            FinalizeMasterySurface(IN, s, o);

            float finalMetalSat = saturate(finalMetalEst);
            float mode7L1Weight = mode7L1Mask * effPaint;
            float generalRaidOcc = lerp(1.0, s.detailAO, 0.55) * lerp(1.0, lerp(0.62, 0.36, s.daySkyFactor), saturate((finalMetalSat - 0.70) * 3.3));
            float mode7L1OccMin = lerp(0.45, 0.24, s.daySkyFactor);
            float mode7L1OccMax = lerp(0.68, 0.44, s.daySkyFactor);
            float mode7L1RaidOcc = clamp(lerp(mode7L1OccMin, mode7L1OccMax, s.raidCavityAO) * (1.0 + mode7Patina * lerp(0.16, 0.24, s.daySkyFactor)), 0.20, 0.78);
            float raidOcc = lerp(generalRaidOcc, mode7L1RaidOcc, mode7L1Weight);
            raidOcc = lerp(raidOcc, 1.0, mode7L2Mask * effPaint);
            o.Occlusion = lerp(1.0, raidOcc, _InRaid);
        }
        ENDCG
    }

    FallBack "Standard"
}
