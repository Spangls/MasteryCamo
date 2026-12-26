Shader "MasteryCamo/HarmonicBreach"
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

        void EvalParallelogramCell(float2 uv, out float borderMask, out float bevelShade, out float2 cellHash)
        {
            float2 q = float2(uv.x * 1.15 + uv.y * 0.62, uv.y * 1.55);
            float2 cid = floor(q);
            float2 f = frac(q);
            float edgeDist = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y));
            borderMask = 1.0 - smoothstep(0.035, 0.095, edgeDist);
            bevelShade = saturate(f.x * 0.60 + f.y * 0.40);
            cellHash = Hash22(cid);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);

            if (s.masteryMask > 0.001)
            {
                float t = _Time.y;
                float reactiveBoost = 1.0 + _ReactiveLevel * 0.65;
                float wY = smoothstep(0.68, 0.92, abs(s.localNormal.y));
                float archV = ComputeArchV(IN.localPos);

                float borderMask;
                float bevelShade;
                float2 domHash;

                if (_Layer1UseTex > 0.5)
                {
                    if (_ProjectionMode > 0.5)
                    {
                        float2 uvMap = RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * _Layer1Tiling.xy * _GlobalTextureScale + _GlobalTextureOffset.xy;
                        fixed4 segMap = tex2D(_Layer1Tex, uvMap);
                        borderMask = segMap.b;
                        bevelShade = segMap.a;
                        domHash = segMap.rg;
                    }
                    else
                    {
                        float2 pScale = _Layer1Tiling.xy * _TriplanarScale * _GlobalTextureScale;
                        float2 uvU = RotateUV90CW(float2(archV, IN.localPos.y) * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                        float2 uvY = RotateUV90CW(IN.localPos.xz * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                        fixed4 segU = tex2D(_Layer1Tex, uvU);
                        fixed4 segY = tex2D(_Layer1Tex, uvY);

                        borderMask = lerp(segU.b, segY.b, wY);
                        fixed4 domSeg = (wY < 0.5) ? segU : segY;
                        domHash = domSeg.rg;
                        bevelShade = domSeg.a;
                    }

                    s.texAlpha = lerp(s.texAlpha, 1.0, s.masteryMask);
                }
                else
                {
                    float2 pScale = float2(1.0, 1.0) * _TriplanarScale * _GlobalTextureScale * 2.2;
                    float2 uvU = RotateUV90CW(float2(archV, IN.localPos.y) * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    float2 uvY = RotateUV90CW(IN.localPos.xz * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                    float bU, bY, bvU, bvY;
                    float2 hU, hY;
                    EvalParallelogramCell(uvU, bU, bvU, hU);
                    EvalParallelogramCell(uvY, bY, bvY, hY);

                    borderMask = lerp(bU, bY, wY);
                    bevelShade = lerp(bvU, bvY, wY);
                    domHash = (wY < 0.5) ? hU : hY;
                }

                float normDist = saturate(abs(dot(IN.localPos, _WeaponLengthAxis.xyz) - _WeaponLengthAxis.w));
                float speed = abs(_ScrollParams.x);
                float cyc = frac(t * speed);
                float tileDist = saturate(normDist + (domHash.x - 0.5) * 0.28);

                float leadFront = lerp(1.18, -0.22, saturate(cyc / 0.56));
                float turnedOn = smoothstep(leadFront - 0.018, leadFront + 0.015, tileDist);
                float trailFront = lerp(1.22, -0.24, saturate((cyc - 0.38) / 0.60));
                float stillLit = 1.0 - smoothstep(trailFront - 0.025, trailFront + 0.018, tileDist);

                float active = saturate(turnedOn * stillLit);
                float leadFlash = smoothstep(0.12, 0.0, abs(tileDist - leadFront)) * stillLit;

                fixed3 darkFace = _MasteryColorDeep.rgb * lerp(0.65, 1.38, domHash.y) * lerp(0.86, 1.14, bevelShade);

                fixed3 crimsonDeep = _MasteryColorMid.rgb * 0.40;
                fixed3 redTile = lerp(crimsonDeep, _MasteryColorMid.rgb, smoothstep(0.06, 0.64, domHash.y));
                redTile = lerp(redTile, _MasteryColorHigh.rgb, smoothstep(0.50, 0.96, domHash.y * 0.78 + bevelShade * 0.32));
                redTile += _FresnelColor.rgb * (s.fresnel * (0.10 + 0.16 * active));

                fixed3 faceCol = lerp(darkFace, redTile, active);
                fixed3 borderCol = _VeinColor.rgb * lerp(0.75, 1.15, bevelShade);
                fixed3 breachAlbedo = lerp(faceCol, borderCol, borderMask);

                fixed3 faceEmit = (active * 0.10 + leadFlash * 0.34) * reactiveBoost * lerp(_MasteryColorMid.rgb, _MasteryColorHigh.rgb, 0.40) * (1.0 - borderMask * 0.90);
                fixed3 borderEmit = borderMask * lerp(fixed3(0.025, 0.027, 0.032), fixed3(0.06, 0.022, 0.025), active) * lerp(1.0, 0.55, _InRaid);
                fixed3 breachEmit = faceEmit + borderEmit;

                s.paintAlbedo = lerp(s.paintAlbedo, breachAlbedo, s.masteryMask);
                s.paintEmission = lerp(s.paintEmission, breachEmit, s.masteryMask);
                s.paintMetallic = lerp(s.paintMetallic, lerp(0.94, 0.90, borderMask), s.masteryMask);
                s.paintSmooth = lerp(s.paintSmooth, lerp(lerp(0.88, 0.95, bevelShade), 0.84, borderMask), s.masteryMask);
                s.studioEnvMinMetalFloor = s.masteryMask;
            }

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
