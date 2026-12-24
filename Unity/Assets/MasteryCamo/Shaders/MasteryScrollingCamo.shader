Shader "MasteryCamo/ScrollingTexture"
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
        _TriplanarWrapOffsets ("Auto Arch Wrap Params (XYZ=cx,cz,R)", Vector) = (0, 0, 0, 0)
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

        [Header(Scrolling Texture)]
        _ScrollSpeedX ("Scroll Speed X (tiles/sec)", Float) = 0.19
        _ScrollSpeedY ("Scroll Speed Y (tiles/sec)", Float) = 0.11
        _ScrollAngle ("Pattern Tilt Angle (deg)", Float) = 0.0
        _SelfLitStrength ("Self-Lit Emission Strength", Range(0, 2)) = 0.26
        _SaturationBoost ("Color Saturation", Range(0.5, 1.8)) = 1.08
        _BrightnessGain ("Albedo Brightness", Range(0.5, 1.8)) = 1.04
        _TopEdgeOffset ("Manual Top Seam Shift (m)", Range(-0.15, 0.15)) = 0.0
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

        float _ScrollSpeedX;
        float _ScrollSpeedY;
        float _ScrollAngle;
        half _SelfLitStrength;
        half _SaturationBoost;
        half _BrightnessGain;
        float _TopEdgeOffset;

        float2 RotateUVAngle(float2 uv, float deg)
        {
            if (abs(deg) <= 0.001)
                return uv;

            float rad = deg * 0.01745329252;
            float s = sin(rad);
            float c = cos(rad);
            return float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c);
        }

        fixed4 SampleScrollingLayerTex(sampler2D tex, float2 uv, float3 pos, float3 localNormal, float3 triW, float2 layerTiling, float2 scrollOffset)
        {
            fixed4 result = fixed4(1.0, 1.0, 1.0, 1.0);
            if (_ProjectionMode > 0.5)
            {
                float2 baseUv = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale;
                result = tex2D(tex, RotateUVAngle(baseUv, _ScrollAngle) + _GlobalTextureOffset.xy + scrollOffset);
            }
            else
            {
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float archR = (_TriplanarWrapOffsets.z > 0.001) ? _TriplanarWrapOffsets.z : 0.032;
                float dx = pos.x - _TriplanarWrapOffsets.x;
                float dz = pos.z - _TriplanarWrapOffsets.y;
                float archV = (dz >= 0.0)
                    ? (archR * atan2(dx, max(dz, 1e-5)))
                    : ((dx < 0.0) ? (-archR * 1.5707963 + dz) : (archR * 1.5707963 - dz));
                float2 baseU = float2(pos.y, archV + _TopEdgeOffset) * scale;
                float2 uvU = RotateUVAngle(RotateUV90CW(baseU, _GlobalTextureRotation), _ScrollAngle) + _GlobalTextureOffset.xy + scrollOffset;

                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 baseY = float2(sy * pos.x, pos.z) * scale;
                float2 uvY = RotateUVAngle(RotateUV90CW(baseY, _GlobalTextureRotation), _ScrollAngle) + _GlobalTextureOffset.xy + scrollOffset;

                float wY = smoothstep(0.68, 0.92, abs(localNormal.y));
                result = lerp(tex2D(tex, uvU), tex2D(tex, uvY), wY);
            }
            return result;
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);

            if (s.masteryMask > 0.001 && _Layer1UseTex > 0.5)
            {
                float2 scrollOff = -frac(float2(_ScrollSpeedX, _ScrollSpeedY) * _Time.y);
                fixed4 scSample = SampleScrollingLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, s.triW, _Layer1Tiling.xy, scrollOff);
                fixed3 rawCol = _Layer1Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), scSample.rgb, _Layer1TexStrength);

                float luma = dot(rawCol, float3(0.299, 0.587, 0.114));
                fixed3 satCol = max(fixed3(0.0, 0.0, 0.0), lerp(fixed3(luma, luma, luma), rawCol, _SaturationBoost));
                fixed3 finalCol = saturate(satCol * _BrightnessGain);

                s.paintAlbedo = lerp(s.paintAlbedo, finalCol, s.masteryMask);

                float emitScale = max(_SelfLitStrength, 0.0) * lerp(0.55, 1.0, saturate(_PreviewLift));
                fixed3 selfLit = finalCol * (emitScale * lerp(0.55, 1.0, s.detailAO));
                s.paintEmission = lerp(s.paintEmission, s.paintEmission + selfLit, s.masteryMask);
            }

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
