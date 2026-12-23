Shader "MasteryCamo/ReliefMetallic"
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
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.96
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.90
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2)]
        _Layer2Color ("Layer 2 Color", Color) = (0.08, 0.08, 0.10, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Tex", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1, 1, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.08
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.30
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3)]
        _Layer3Color ("Layer 3 Color", Color) = (0.18, 0.20, 0.24, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Tex", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.72
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.62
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
        _FresnelColor ("Fresnel Color", Color) = (1.0, 0.16, 0.24, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.2
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 0.35
        _ScrollParams ("Scroll Speeds", Vector) = (0.05, 0.03, -0.04, 0.06)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.04
        _VeinColor ("Vein Glow Color", Color) = (0.6, 0.9, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 1.0
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.5
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.68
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

        [Header(Relief Metallic)]
        _L1ReliefTex ("L1 Relief / Height (R)", 2D) = "white" {}
        _L1UseReliefTex ("L1 Use Relief Tex", Float) = 0
        _L1BumpStrength ("L1 Bump Strength", Range(0, 3)) = 0.85
        _L1ReliefClip ("L1 Relief Flat-Top Cutoff", Range(0.25, 1.0)) = 0.62
        _L1CreviceDepth ("L1 Crevice AO Depth", Range(0, 1)) = 0.62
        _L1ColorGain ("L1 Color Gain", Range(0.5, 2.0)) = 1.35
        _L1FresnelStrength ("L1 Fresnel Sheen", Range(0, 2)) = 0.35
        _L2ReliefTex ("L2 Relief / Accent Mask (R)", 2D) = "black" {}
        _L2UseReliefTex ("L2 Use Relief Tex", Float) = 0
        _L2BumpStrength ("L2 Bump Strength", Range(0, 3)) = 0.85
        _L2AccentThreshold ("L2 Accent Mask Threshold", Range(0.1, 0.9)) = 0.55
        _L2AccentMetallic ("L2 Accent Metallic", Range(0, 1)) = 0.90
        _L2AccentSmoothness ("L2 Accent Smoothness", Range(0, 1)) = 0.84
        _L2BaseBrightness ("L2 Matte Base Gain", Range(0.5, 2.5)) = 1.35
        _L2AccentGain ("L2 Accent Color Gain", Range(0.5, 2.5)) = 1.15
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

        sampler2D _L1ReliefTex;
        half _L1UseReliefTex;
        half _L1BumpStrength;
        half _L1ReliefClip;
        half _L1CreviceDepth;
        half _L1ColorGain;
        half _L1FresnelStrength;

        sampler2D _L2ReliefTex;
        half _L2UseReliefTex;
        half _L2BumpStrength;
        half _L2AccentThreshold;
        half _L2AccentMetallic;
        half _L2AccentSmoothness;
        half _L2BaseBrightness;
        half _L2AccentGain;

        fixed4 SampleZUpColor(sampler2D tex, float2 uv, float3 pos, float3 localNormal, float3 triW, float2 layerTiling)
        {
            fixed4 result = fixed4(1.0, 1.0, 1.0, 1.0);
            if (_ProjectionMode > 0.5)
            {
                float2 uvProj = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy;
                result = tex2D(tex, uvProj);
            }
            else
            {
                float sx = (localNormal.x >= 0.0) ? 1.0 : -1.0;
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float2 uvX = RotateUV90CW(float2(-sx * pos.y, pos.z) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvY = RotateUV90CW(float2(sy * pos.x, pos.z) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvZ = RotateUV90CW(float2(pos.y, pos.x) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                result = tex2D(tex, uvX) * triW.x + tex2D(tex, uvY) * triW.y + tex2D(tex, uvZ) * triW.z;
            }
            return result;
        }

        float SampleReliefShaped(sampler2D tex, float2 uv, float clipHi)
        {
            return smoothstep(0.02, max(clipHi, 0.15), tex2D(tex, uv).r);
        }

        void SampleZUpReliefGrad(
            sampler2D tex,
            float2 uv,
            float3 pos,
            float3 localNormal,
            float3 triW,
            float2 layerTiling,
            float clipHi,
            float eps,
            out float heightVal,
            out float3 gradLocal)
        {
            if (_ProjectionMode > 0.5)
            {
                float2 uvProj = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy;
                float hC = tex2D(tex, uvProj).r;
                float hU1 = SampleReliefShaped(tex, uvProj + float2(eps, 0.0), clipHi);
                float hU0 = SampleReliefShaped(tex, uvProj - float2(eps, 0.0), clipHi);
                float hV1 = SampleReliefShaped(tex, uvProj + float2(0.0, eps), clipHi);
                float hV0 = SampleReliefShaped(tex, uvProj - float2(0.0, eps), clipHi);
                float2 g = RotateGrad90CCW(float2(hU1 - hU0, hV1 - hV0), _GlobalTextureRotation) * 1.25;
                heightVal = hC;
                gradLocal = float3(g.x, g.y, 0.0);
            }
            else
            {
                float sx = (localNormal.x >= 0.0) ? 1.0 : -1.0;
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;

                float2 uvX = RotateUV90CW(float2(-sx * pos.y, pos.z) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvY = RotateUV90CW(float2(sy * pos.x, pos.z) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvZ = RotateUV90CW(float2(pos.y, pos.x) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                float hXC = tex2D(tex, uvX).r;
                float hXU1 = SampleReliefShaped(tex, uvX + float2(eps, 0.0), clipHi);
                float hXU0 = SampleReliefShaped(tex, uvX - float2(eps, 0.0), clipHi);
                float hXV1 = SampleReliefShaped(tex, uvX + float2(0.0, eps), clipHi);
                float hXV0 = SampleReliefShaped(tex, uvX - float2(0.0, eps), clipHi);
                float2 gX = RotateGrad90CCW(float2(hXU1 - hXU0, hXV1 - hXV0), _GlobalTextureRotation) * 1.25;

                float hYC = tex2D(tex, uvY).r;
                float hYU1 = SampleReliefShaped(tex, uvY + float2(eps, 0.0), clipHi);
                float hYU0 = SampleReliefShaped(tex, uvY - float2(eps, 0.0), clipHi);
                float hYV1 = SampleReliefShaped(tex, uvY + float2(0.0, eps), clipHi);
                float hYV0 = SampleReliefShaped(tex, uvY - float2(0.0, eps), clipHi);
                float2 gY = RotateGrad90CCW(float2(hYU1 - hYU0, hYV1 - hYV0), _GlobalTextureRotation) * 1.25;

                float hZC = tex2D(tex, uvZ).r;
                float hZU1 = SampleReliefShaped(tex, uvZ + float2(eps, 0.0), clipHi);
                float hZU0 = SampleReliefShaped(tex, uvZ - float2(eps, 0.0), clipHi);
                float hZV1 = SampleReliefShaped(tex, uvZ + float2(0.0, eps), clipHi);
                float hZV0 = SampleReliefShaped(tex, uvZ - float2(0.0, eps), clipHi);
                float2 gZ = RotateGrad90CCW(float2(hZU1 - hZU0, hZV1 - hZV0), _GlobalTextureRotation) * 1.25;

                heightVal = hXC * triW.x + hYC * triW.y + hZC * triW.z;
                float3 gradX = float3(0.0, -sx * gX.x, gX.y);
                float3 gradY = float3(sy * gY.x, 0.0, gY.y);
                float3 gradZ = float3(gZ.y, gZ.x, 0.0);
                gradLocal = gradX * triW.x + gradY * triW.y + gradZ * triW.z;
            }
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
            float3 gradAccum = float3(0.0, 0.0, 0.0);
            float bumpActiveWeight = 0.0;
            float editorOnlyLift = saturate((_PreviewLift - 0.85) * 6.67);

            if (nw1 > 0.001)
            {
                fixed4 l1Sample = (_Layer1UseTex > 0.5)
                    ? SampleZUpColor(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy)
                    : fixed4(1.0, 1.0, 1.0, 1.0);
                fixed3 l1Col = saturate(_Layer1Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), l1Sample.rgb, _Layer1TexStrength) * _L1ColorGain);
                float l1Met = _Layer1Metallic;
                float l1Smo = _Layer1Smoothness;

                if (_L1UseReliefTex > 0.5)
                {
                    float h1 = 0.5;
                    float3 g1 = float3(0.0, 0.0, 0.0);
                    SampleZUpReliefGrad(_L1ReliefTex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy, _L1ReliefClip, 0.0045, h1, g1);

                    float crevice = smoothstep(0.06, 0.48, h1);
                    l1Col *= lerp(1.0 - _L1CreviceDepth, 1.0, crevice);
                    float ridge = smoothstep(0.08, 0.45, h1);
                    l1Met *= lerp(0.88, 1.0, ridge);
                    l1Smo *= lerp(0.72, 1.0, ridge);
                    gradAccum += g1 * (_L1BumpStrength * nw1);
                    bumpActiveWeight += nw1;
                }

                float l1Fres = pow(1.0 - s.ndotv, max(_FresnelPower, 1.0)) * _L1FresnelStrength;
                fixed3 l1SpecCol = lerp(l1Col, _FresnelColor.rgb, saturate(l1Fres * 0.35)) * lerp(s.detailAO, s.raidCavityAO, _InRaid * 0.70);
                fixed3 l1Lift = l1Col * (0.06 * editorOnlyLift);
                fixed3 l1Emit = _Layer1Emission.rgb * _Layer1EmissionIntensity + l1Lift;

                accumAlbedo += l1Col * nw1;
                accumMetallic += l1Met * nw1;
                accumSmooth += l1Smo * nw1;
                accumEmission += l1Emit * nw1;
                accumSpecColor += l1SpecCol * nw1;
                accumSpecWeight += nw1;
                accumCustomMetal += l1Met * nw1;
            }

            if (nw2 > 0.001)
            {
                fixed4 l2Sample = (_Layer2UseTex > 0.5)
                    ? SampleZUpColor(_Layer2Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer2Tiling.xy)
                    : fixed4(1.0, 1.0, 1.0, 1.0);
                fixed3 rawL2 = _Layer2Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), l2Sample.rgb, _Layer2TexStrength);
                fixed3 l2Col = saturate(rawL2 * _L2BaseBrightness);
                float l2Met = _Layer2Metallic;
                float l2Smo = _Layer2Smoothness;

                if (_L2UseReliefTex > 0.5)
                {
                    float h2 = 0.0;
                    float3 g2 = float3(0.0, 0.0, 0.0);
                    SampleZUpReliefGrad(_L2ReliefTex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer2Tiling.xy, 1.0, 0.0035, h2, g2);

                    float accentMask = smoothstep(_L2AccentThreshold - 0.14, _L2AccentThreshold + 0.14, h2);
                    fixed3 matteCol = saturate(rawL2 * _L2BaseBrightness);
                    fixed3 accentCol = saturate(rawL2 * _L2AccentGain);
                    l2Col = lerp(matteCol, accentCol, accentMask);
                    l2Met = lerp(_Layer2Metallic, _L2AccentMetallic, accentMask);
                    l2Smo = lerp(_Layer2Smoothness, _L2AccentSmoothness, accentMask);

                    gradAccum -= g2 * (_L2BumpStrength * nw2);
                    bumpActiveWeight += nw2;
                }

                fixed3 l2Lift = l2Col * (0.06 * editorOnlyLift);
                fixed3 l2Emit = _Layer2Emission.rgb * _Layer2EmissionIntensity + l2Lift;

                accumAlbedo += l2Col * nw2;
                accumMetallic += l2Met * nw2;
                accumSmooth += l2Smo * nw2;
                accumEmission += l2Emit * nw2;
            }

            if (nw3 > 0.001)
            {
                fixed4 l3Sample = (_Layer3UseTex > 0.5)
                    ? SampleZUpColor(_Layer3Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer3Tiling.xy)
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

            if (bumpActiveWeight > 0.001)
            {
                float3 N = s.localNormal;
                float3 Traw = IN.localTangent.xyz - N * dot(IN.localTangent.xyz, N);
                float tLenSq = dot(Traw, Traw);
                float3 fallbackAxis = (abs(N.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, N));
                float3 B = cross(N, T) * IN.localTangent.w;

                s.procBumpTS = clamp(float2(-dot(gradAccum, T), -dot(gradAccum, B)), float2(-0.92, -0.92), float2(0.92, 0.92));
                s.procBumpWeight = saturate(bumpActiveWeight);
            }

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
