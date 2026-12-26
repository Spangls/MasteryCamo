Shader "MasteryCamo/DarkMatterBO6"
{
    Properties
    {
        [Header(Original EFT Maps)]
        _MainTex ("Original MainTex", 2D) = "white" {}
        _BumpMap ("Original NormalMap", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 1.0
        _OriginalDetailStrength ("Original Detail Strength", Range(0, 1)) = 0.52
        _OriginalGlossStrength ("Original Gloss Strength", Range(0, 1)) = 0.28

        [Header(Layer Masking)]
        _ZoneMaskTex ("Zone Mask (RGB=L1,L2,L3)", 2D) = "black" {}
        _UseZoneMask ("Use Zone Mask", Float) = 0
        _FallbackLayer ("Fallback Layer (0=Stock 1=L1 2=L2 3=L3)", Float) = 1
        _ProjectionMode ("Projection Mode (0=Triplanar 1=UV)", Float) = 0
        _UseWeaponSpace ("Use Weapon Root Space", Float) = 1
        _TriplanarScale ("Triplanar Scale", Float) = 3.85
        _GlobalTextureScale ("User Texture Scale", Float) = 1.0
        _GlobalTextureRotation ("Global Rotation 90deg Steps (0-3)", Float) = 0
        _GlobalTextureOffset ("Global Texture Offset (XY)", Vector) = (0, 0, 0, 0)

        [Header(Layer 1)]
        _Layer1Color ("Layer 1 Color", Color) = (1, 1, 1, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Tex", Float) = 0
        _Layer1TexStrength ("Layer 1 Texture Strength", Range(0, 1)) = 1
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1, 1, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.12
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.88
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2)]
        _Layer2Color ("Layer 2 Color", Color) = (0.114, 0.125, 0.145, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Tex", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1.5, 1.5, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.24
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.84
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3)]
        _Layer3Color ("Layer 3 Color", Color) = (0.094, 0.106, 0.133, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Tex", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.82
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.68
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery Shared)]
        _WeaponLengthAxis ("Weapon Length Axis", Vector) = (0, 0, 2.5, 0)
        _TriplanarWrapOffsets ("Auto Arch Wrap Params (XYZ=cx,cz,R)", Vector) = (0, 0, 0, 0)
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 1, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.02, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.34, 0.30, 0.90, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.83, 0.81, 1.0, 1)
        _FresnelColor ("Fresnel Color", Color) = (0.48, 0.44, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.4
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 0.28
        _ScrollParams ("Scroll Speeds", Vector) = (0.045, 0.008, -0.02, 0.015)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.055
        _VeinColor ("Vein Glow Color", Color) = (0.90, 0.88, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 1.0
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 3.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 1.0
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.44
        _InRaid ("In Raid Calibration", Range(0, 1)) = 0
        _PreviewLift ("Editor Preview Lift", Range(0, 1)) = 0
        [HideInInspector] _MasteryStencilType ("Stencil Type (0=Static, 1=Characters, 2=Hands)", Float) = 2

        [Header(Dark Matter BO6)]
        _VeilTex ("L1 Milky Smoke Veil", 2D) = "black" {}
        _VeilStrength ("L1 Smoke Veil Opacity", Range(0, 2.0)) = 0.75
        _VeilContrast ("L1 Smoke Veil Brightness/Darkness", Range(0, 2.0)) = 0.85
        _VeilScale ("L1 Smoke Veil Scale", Range(0.1, 5.0)) = 0.82
        _VeilSpeedX ("L1 Smoke Veil Speed X", Float) = 0.135
        _VeilSpeedY ("L1 Smoke Veil Speed Y", Float) = -0.022
        _FlowSpeedX ("L1 Flow Speed X", Float) = 0.145
        _FlowSpeedY ("L1 Flow Speed Y", Float) = 0.054
        _WarpStrength ("L1 Warp Strength", Range(0, 0.5)) = 0.055
        _WarpScale ("L1 Warp Scale", Range(0.2, 5.0)) = 1.8
        _L1ReliefStrength ("L1 Obsidian Relief Strength", Range(0, 1.5)) = 0.76
        _L1ReliefSpeed ("L1 Highlight Drift Speed", Range(0, 3.0)) = 0.5
        _RefractStrength ("L1 Glass Refraction", Range(0, 0.4)) = 0.075
        _ValleyDepth ("L1 Relief Valley Darkening", Range(0, 1.0)) = 0.35
        _ChasmStrength ("L1 Black Chasm Strength", Range(0, 1.5)) = 0.85
        _ChasmThreshold ("L1 Black Chasm Threshold", Range(0.1, 0.9)) = 0.76
        _ChasmScale ("L1 Black Chasm Scale", Range(0.3, 4.0)) = 2.8
        _ChasmSpeed ("L1 Black Chasm Speed", Float) = 0.095
        _EmissionStrength ("L1 Nebula Emission", Range(0, 2.5)) = 0.78
        _SaturationBoost ("L1 Saturation", Range(0.5, 2.0)) = 1.12
        _ContrastGain ("L1 Contrast Gain", Range(0.5, 2.0)) = 1.06
        _StarIntensity ("L1 Stardust Intensity", Range(0, 2.5)) = 0.25
        _EmberIntensity ("L1 Reactive Ember Intensity", Range(0, 2.5)) = 1.15
        _EmberDensity ("L1 Reactive Ember Density", Range(0, 2.5)) = 1.0
        _EmberScale ("L1 Reactive Ember Scale", Range(0.4, 2.5)) = 1.0
        _EmberSpeed ("L1 Reactive Ember Speed", Range(0, 3.0)) = 1.15
        _L2WaveSpeed ("L2 Relief Wave Speed", Range(0, 3.0)) = 1.0
        _L2BumpStrength ("L2 Relief Bump Strength", Range(0, 1.5)) = 0.94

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

        sampler2D _VeilTex;
        float _VeilStrength;
        float _VeilContrast;
        float _VeilScale;
        float _VeilSpeedX;
        float _VeilSpeedY;
        float _FlowSpeedX;
        float _FlowSpeedY;
        float _WarpStrength;
        float _WarpScale;
        float _L1ReliefStrength;
        float _L1ReliefSpeed;
        float _RefractStrength;
        float _ValleyDepth;
        float _ChasmStrength;
        float _ChasmThreshold;
        float _ChasmScale;
        float _ChasmSpeed;
        float _EmissionStrength;
        float _SaturationBoost;
        float _ContrastGain;
        float _StarIntensity;
        float _EmberIntensity;
        float _EmberDensity;
        float _EmberScale;
        float _EmberSpeed;
        float _L2WaveSpeed;
        float _L2BumpStrength;

        // Exact 1:1 port of Dark Matter L2 elastic obsidian relief waves along inverted-U arch.
        void SampleObsidianRelief(
            sampler2D tex,
            float3 pos,
            float3 localN,
            float scale,
            float time,
            out float heightOut,
            out float3 gradLocalOut,
            out float aoOut)
        {
            float2 sc = float2(scale * 3.6, scale * 3.6);
            float archV = ComputeArchV(pos);
            float3 tArch = ComputeArchTangent(pos);
            float wY = smoothstep(0.68, 0.92, abs(localN.y));
            float2 uvU = RotateUV90CW(float2(archV, pos.y) * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
            float2 uvY = RotateUV90CW(pos.xz * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

            float2 wU = float2(
                sin(uvU.y * 5.4 + uvU.x * 2.2 - time * 0.85) * 0.009 + sin((uvU.x - uvU.y) * 3.6 + time * 0.52 + 1.9) * 0.0045,
                cos(uvU.x * 4.8 - uvU.y * 2.5 + time * 0.68 + 1.1) * 0.009 - sin((uvU.x + uvU.y) * 3.1 - time * 0.46 + 0.6) * 0.0045);
            float2 wYDisp = float2(
                sin(uvY.y * 5.4 + uvY.x * 2.2 - time * 0.85) * 0.009 + sin((uvY.x - uvY.y) * 3.6 + time * 0.52 + 1.9) * 0.0045,
                cos(uvY.x * 4.8 - uvY.y * 2.5 + time * 0.68 + 1.1) * 0.009 - sin((uvY.x + uvY.y) * 3.1 - time * 0.46 + 0.6) * 0.0045);

            fixed4 sU = tex2D(tex, uvU + wU);
            fixed4 sY = tex2D(tex, uvY + wYDisp);

            heightOut = lerp(sU.r, sY.r, wY);
            aoOut = lerp(sU.a, sY.a, wY);

            float2 gU = RotateGrad90CCW(float2(sU.g * 2.0 - 1.0, -(sU.b * 2.0 - 1.0)), _GlobalTextureRotation) + wU * 1.6;
            float2 gY = RotateGrad90CCW(float2(sY.g * 2.0 - 1.0, -(sY.b * 2.0 - 1.0)), _GlobalTextureRotation) + wYDisp * 1.6;

            float3 gradU = tArch * gU.x + float3(0.0, gU.y, 0.0);
            float3 gradY = float3(gY.x, 0.0, gY.y);
            gradLocalOut = lerp(gradU, gradY, wY);
        }

        // Independent 3rd C1 highlight/relief layer: gentle up-right drift + decoupled C2-cadence elastic waves.
        void SampleC1DriftingRelief(
            sampler2D tex,
            float3 pos,
            float3 localN,
            float scale,
            float driftTime,
            float waveTime,
            out float heightOut,
            out float3 gradLocalOut,
            out float aoOut)
        {
            float2 sc = float2(scale * 3.6, scale * 3.6);
            float archV = ComputeArchV(pos);
            float3 tArch = ComputeArchTangent(pos);
            float wY = smoothstep(0.68, 0.92, abs(localN.y));
            float2 uvU = RotateUV90CW(float2(archV, pos.y) * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
            float2 uvY = RotateUV90CW(pos.xz * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

            float2 drift = float2(-0.014, -0.005) * driftTime;
            float2 waveU = float2(
                sin(uvU.y * 5.4 + uvU.x * 2.2 - waveTime * 0.85) * 0.012 + sin((uvU.x - uvU.y) * 3.6 + waveTime * 0.52 + 1.9) * 0.006,
                cos(uvU.x * 4.8 - uvU.y * 2.5 + waveTime * 0.68 + 1.1) * 0.012 - sin((uvU.x + uvU.y) * 3.1 - waveTime * 0.46 + 0.6) * 0.006);
            float2 waveY = float2(
                sin(uvY.y * 5.4 + uvY.x * 2.2 - waveTime * 0.85) * 0.012 + sin((uvY.x - uvY.y) * 3.6 + waveTime * 0.52 + 1.9) * 0.006,
                cos(uvY.x * 4.8 - uvY.y * 2.5 + waveTime * 0.68 + 1.1) * 0.012 - sin((uvY.x + uvY.y) * 3.1 - waveTime * 0.46 + 0.6) * 0.006);

            fixed4 sU = tex2D(tex, uvU + drift + waveU);
            fixed4 sY = tex2D(tex, uvY + drift + waveY);

            heightOut = lerp(sU.r, sY.r, wY);
            aoOut = lerp(sU.a, sY.a, wY);

            float2 gU = RotateGrad90CCW(float2(sU.g * 2.0 - 1.0, -(sU.b * 2.0 - 1.0)), _GlobalTextureRotation) + waveU * 2.2;
            float2 gY = RotateGrad90CCW(float2(sY.g * 2.0 - 1.0, -(sY.b * 2.0 - 1.0)), _GlobalTextureRotation) + waveY * 2.2;

            float3 gradU = tArch * gU.x + float3(0.0, gU.y, 0.0);
            float3 gradY = float3(gY.x, 0.0, gY.y);
            gradLocalOut = lerp(gradU, gradY, wY);
        }

        fixed4 SampleBO6NebulaArch(sampler2D tex, float2 uv, float2 archPos, float2 yPos, float wY, float2 scale, float2 offset)
        {
            fixed4 res = fixed4(0.0, 0.0, 0.0, 1.0);
            if (_ProjectionMode > 0.5)
            {
                res = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * scale + _GlobalTextureOffset.xy + offset);
            }
            else
            {
                float2 uvU = RotateUV90CW(archPos * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
                float2 uvY = RotateUV90CW(yPos * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
                res = lerp(tex2D(tex, uvU), tex2D(tex, uvY), wY);
            }
            return res;
        }

        fixed3 EvalBO6Stars(float2 uv, float gridScale, float prob, float time, float seed)
        {
            float2 seedOff = float2(seed * 17.31, seed * 9.73);
            float2 s = uv * gridScale + seedOff;
            float2 baseCell = floor(s - 0.5);
            float2 local = s - baseCell;

            fixed3 colOut = fixed3(0.0, 0.0, 0.0);
            fixed3 cWhite = fixed3(1.0, 1.0, 1.0);
            fixed3 cIce = fixed3(0.84, 0.88, 1.0);
            fixed3 cLilac = fixed3(0.92, 0.84, 1.0);

            [unroll]
            for (int oy = 0; oy <= 1; oy++)
            {
                [unroll]
                for (int ox = 0; ox <= 1; ox++)
                {
                    float2 cell = baseCell + float2((float)ox, (float)oy);
                    float2 h12 = Hash22(cell + float2(seed * 13.7, seed * 29.3));
                    float2 h34 = Hash22(cell + float2(41.9 + seed * 5.3, 19.1 + seed * 37.1));
                    float active = smoothstep(1.0 - prob - 0.03, 1.0 - prob + 0.01, h34.x);

                    if (active > 0.001)
                    {
                        float2 p = float2((float)ox, (float)oy) + 0.16 + h12 * 0.68 - local;
                        float d = length(p);
                        float r = lerp(0.055, 0.115, h34.y * h34.y);
                        float core = 1.0 - smoothstep(r * 0.25, r + 0.035, d);
                        float tw = 0.72 + 0.28 * sin(time * lerp(1.2, 3.4, h12.x) + h12.y * 6.2831853);
                        float lum = lerp(0.75, 1.65, h34.y) * tw * active;
                        fixed3 tint = (h12.x < 0.60) ? cWhite : ((h12.x < 0.85) ? cIce : cLilac);
                        colOut = max(colOut, tint * (core * core * lum));
                    }
                }
            }
            return colOut;
        }

        void EvalBO6Embers(
            float2 uv,
            float gridScale,
            float density,
            float sizeScale,
            float stretchScale,
            float flowAng,
            float time,
            float seed,
            out float coreOut,
            out float bodyOut,
            out float rimOut)
        {
            float2 s = uv * gridScale + float2(seed * 13.37, seed * 7.19);
            float2 iuv = floor(s);
            float2 fuv = frac(s);

            coreOut = 0.0;
            bodyOut = 0.0;
            rimOut = 0.0;

            float thresh = 1.0 - saturate(density);

            [unroll]
            for (int oy = -1; oy <= 1; oy++)
            {
                [unroll]
                for (int ox = -1; ox <= 1; ox++)
                {
                    float2 cell = iuv + float2((float)ox, (float)oy);
                    float2 h12 = Hash22(cell + float2(seed * 17.1, seed * 31.7));
                    float2 h34 = Hash22(cell + float2(11.7 + seed * 5.3, 29.3 + seed * 19.1));
                    float active = smoothstep(thresh - 0.04, thresh + 0.02, h34.x);

                    if (active > 0.001)
                    {
                        float2 h56 = Hash22(cell + float2(47.3 + seed * 11.9, 13.1 + seed * 23.7));
                        float2 jitter = float2(
                            sin(time * (0.9 + h56.x * 0.8) + h12.x * 6.2831853),
                            cos(time * (0.8 + h56.y * 0.7) + h12.y * 6.2831853)) * 0.045;
                        float2 p = float2((float)ox, (float)oy) + 0.16 + h12 * 0.68 + jitter - fuv;

                        if (length(p) < 1.15)
                        {
                            float cellStretch = lerp(1.0, stretchScale, lerp(0.45, 1.0, h56.x));
                            float ang = flowAng + (h34.y - 0.5) * 0.55;
                            float sa, ca;
                            sincos(ang, sa, ca);
                            float sqrtS = sqrt(max(1.0, cellStretch));
                            float2 rp = float2((p.x * ca + p.y * sa) / sqrtS, (-p.x * sa + p.y * ca) * sqrtS);

                            // Slight chunky faceted irregularity so flakes look organic rather than sterile ellipses.
                            float theta = atan2(rp.y, rp.x);
                            float facet = 1.0 + 0.14 * cos(theta * (3.0 + floor(h56.y * 2.0)) + h12.x * 6.2831853);
                            float rBase = max(0.035, lerp(0.110, 0.195, h56.y) * sizeScale);
                            float dNorm = length(rp) / (rBase * facet);

                            float tw = 0.74 + 0.26 * sin(time * lerp(1.8, 4.4, h56.x) + h12.y * 19.3);
                            float amp = active * tw * lerp(0.78, 1.22, h34.y);

                            float rRim = (1.0 - smoothstep(0.68, 1.24, dNorm)) * amp;
                            float rBody = (1.0 - smoothstep(0.48, 0.90, dNorm)) * amp;
                            float rCore = (1.0 - smoothstep(0.28, 0.66, dNorm)) * amp;

                            rimOut = max(rimOut, rRim);
                            bodyOut = max(bodyOut, rBody);
                            coreOut = max(coreOut, rCore);
                        }
                    }
                }
            }
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);

            float l1Mask = saturate(s.w1 * _MasteryTargetMask.x + s.w3 * _MasteryTargetMask.z);
            float l2Mask = saturate(s.w2 * _MasteryTargetMask.y);

            float t = _Time.y;
            float3 localN = s.localNormal;
            float3 localV = s.localView;

            // Shared local tangent basis for procedural obsidian normal perturbation.
            float3 Traw = IN.localTangent.xyz - localN * dot(IN.localTangent.xyz, localN);
            float tLenSq = dot(Traw, Traw);
            float3 fallbackAxis = (abs(localN.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
            float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, localN));
            float3 B = cross(localN, T) * IN.localTangent.w;

            float chasmMaskFinal = 0.0;
            float previewLift = saturate(_PreviewLift);
            float envBrightScale = lerp(lerp(0.80, 0.78, _InRaid), 1.04, previewLift);

            if (l1Mask > 0.001)
            {
                s.texAlpha = lerp(s.texAlpha, 1.0, l1Mask);

                float reactT = saturate(_ReactiveLevel * 0.5);
                float2 baseScale = (_ProjectionMode > 0.5)
                    ? (_Layer1Tiling.xy * _GlobalTextureScale)
                    : (_Layer1Tiling.xy * _TriplanarScale * _GlobalTextureScale);
                float2 nebScale = baseScale * 0.62;
                float2 veilScale = baseScale * max(_VeilScale, 0.05);

                // Safe 2D tangent-space inverted-U arch coordinates (no singularity near arch center).
                float sy = (localN.y >= 0.0) ? 1.0 : -1.0;
                float2 surfArchPos = float2(IN.localPos.y, ComputeArchV(IN.localPos));
                float3 surfTArch = ComputeArchTangent(IN.localPos);
                float2 surfYPos = float2(sy * IN.localPos.x, IN.localPos.z);
                float surfWY = smoothstep(0.68, 0.92, abs(localN.y));

                float2 archParallax = float2(localV.y, dot(localV, surfTArch)) * _ParallaxDepth;
                float2 yParallax = float2(sy * localV.x, localV.z) * _ParallaxDepth;

                // 1. Independent 3rd highlight/relief layer drifting up-right with wave compression on C1.
                float l1H = 0.5;
                float3 l1Grad = float3(0.0, 0.0, 0.0);
                float l1AO = 1.0;
                if (_Layer2UseTex > 0.5)
                {
                    float l1ReliefScale = clamp(_GlobalTextureScale * _Layer2Tiling.x * 0.88, 0.35, 3.0);
                    SampleC1DriftingRelief(_Layer2Tex, IN.localPos, localN, l1ReliefScale, t * _L1ReliefSpeed, t * _L2WaveSpeed, l1H, l1Grad, l1AO);
                }

                float2 refractGrad = lerp(float2(l1Grad.y, dot(l1Grad, surfTArch)), float2(sy * l1Grad.x, l1Grad.z), surfWY);
                float2 refractVec = refractGrad * _RefractStrength;
                // Counter-flow: glow drifts left-to-right + up, milky heat veil uses independent velocity.
                float2 flowA = float2(-_FlowSpeedX, -_FlowSpeedY) * t;
                float2 flowB = float2(_VeilSpeedX, _VeilSpeedY) * t;

                // 2. Opposing organic curl/domain warp fields from seamless noise texture.
                float2 warpScale = max(baseScale * _WarpScale * 0.28, 0.05);
                fixed4 nWarpA = SampleBO6NebulaArch(_NoiseTex, IN.uv_MainTex, surfArchPos, surfYPos, surfWY, warpScale, flowA * 0.45 + float2(0.17, 0.53));
                fixed4 nWarpB = SampleBO6NebulaArch(_NoiseTex, IN.uv_MainTex, surfArchPos, surfYPos, surfWY, warpScale * 1.35, flowB * 0.55 + float2(0.61, 0.23));
                float2 warpA = (nWarpA.rg - 0.5) * _WarpStrength + float2(-(nWarpB.g - 0.5), (nWarpB.r - 0.5)) * (_WarpStrength * 0.55);
                float2 warpB = (nWarpB.rg - 0.5) * _WarpStrength - float2(-(nWarpA.g - 0.5), (nWarpA.r - 0.5)) * (_WarpStrength * 0.55);

                // 3. Authentic BO6 pair: deep cosmic glow + screen-blended lavender-tinted milky smoke veil.
                float2 nebArchA = surfArchPos - archParallax * 0.55;
                float2 nebYA = surfYPos - yParallax * 0.55;
                float2 nebArchB = surfArchPos - archParallax * 1.35;
                float2 nebYB = surfYPos - yParallax * 1.35;

                fixed3 nebCol = _Layer1Color.rgb * fixed3(0.36, 0.30, 0.90);
                if (_Layer1UseTex > 0.5)
                {
                    fixed3 cGlow = SampleBO6NebulaArch(_Layer1Tex, IN.uv_MainTex, nebArchA, nebYA, surfWY, nebScale, flowA + warpA + refractVec * 0.80).rgb;
                    fixed3 cHeat = SampleBO6NebulaArch(_VeilTex, IN.uv_MainTex, nebArchB, nebYB, surfWY, veilScale, flowB + warpB + refractVec * 1.15).rgb;
                    float heatVal = saturate(dot(cHeat, float3(0.299, 0.587, 0.114)));
                    float heatSmooth = smoothstep(0.05, 0.70, heatVal);
                    float heatDark = 1.0 - smoothstep(0.04, 0.36, heatVal);
                    float heatMod = lerp(1.0, lerp(0.46, 1.52, heatSmooth), saturate(_VeilContrast));
                    float extraContrast = max(0.0, _VeilContrast - 1.0);
                    heatMod = max(0.22, heatMod + (heatSmooth - 0.5) * extraContrast * 0.65);
                    fixed3 litGlow = cGlow * heatMod;
                    litGlow = lerp(litGlow, litGlow * fixed3(0.32, 0.38, 0.92), heatDark * saturate(_VeilContrast) * 0.68);
                    float veilMask = smoothstep(0.16, 0.72, heatVal);
                    float veilAlpha = saturate(veilMask * _VeilStrength * 0.62);
                    fixed3 veilTint = lerp(fixed3(0.48, 0.42, 0.96), fixed3(0.84, 0.78, 1.0), smoothstep(0.38, 0.78, heatVal));
                    fixed3 combined = lerp(litGlow, veilTint, veilAlpha) + veilTint * (veilMask * veilMask * _VeilStrength * 0.14);
                    nebCol = _Layer1Color.rgb * combined;
                }

                float luma = dot(nebCol, float3(0.299, 0.587, 0.114));
                nebCol = max(fixed3(0.0, 0.0, 0.0), lerp(fixed3(luma, luma, luma), nebCol, _SaturationBoost)) * _ContrastGain;

                float valleyShade = lerp(1.0, lerp(0.54, 1.16, smoothstep(0.10, 0.82, l1H)) * lerp(0.76, 1.0, l1AO), saturate(_ValleyDepth));
                nebCol *= valleyShade;

                // Soft highlight shoulder applied to nebula before pinpoint stars and embers so they stay crisp.
                float peak = max(nebCol.r, max(nebCol.g, nebCol.b));
                if (peak > 0.72)
                {
                    float targetPeak = 0.72 + (peak - 0.72) / (1.0 + (peak - 0.72) * 2.2);
                    nebCol *= (targetPeak / peak);
                }

                // 4. Persistent glossy black obsidian chasms morphing via opposing drift across all reactivity levels.
                float2 chasmScale = max(baseScale * _ChasmScale * 0.26, 0.05);
                float c1 = saturate((SampleBO6NebulaArch(_NoiseTex, IN.uv_MainTex, surfArchPos, surfYPos, surfWY, chasmScale, flowA * 0.40 + float2(0.11, 0.37)).r - 0.5) * 1.85 + 0.5);
                float c2 = saturate((SampleBO6NebulaArch(_NoiseTex, IN.uv_MainTex, surfArchPos, surfYPos, surfWY, chasmScale * 1.85, float2(_FlowSpeedX * 0.35, _ChasmSpeed * 0.55) * t + float2(0.63, 0.21)).g - 0.5) * 1.85 + 0.5);
                float rawChasm = c1 * 0.52 + c2 * 0.24 + (1.0 - l1H) * 0.24;
                float chasmMask = smoothstep(_ChasmThreshold, _ChasmThreshold + 0.16, rawChasm) * saturate(_ChasmStrength);
                chasmMaskFinal = chasmMask;

                // 5. Crisp stardust drifting in opposing depth planes with the colliding clouds.
                float2 starArch = surfArchPos - archParallax * 1.35;
                float2 starY = surfYPos - yParallax * 1.35;
                float2 starUV = (_ProjectionMode > 0.5)
                    ? (RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * baseScale + _GlobalTextureOffset.xy)
                    : lerp(RotateUV90CW(starArch * baseScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy,
                           RotateUV90CW(starY * baseScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy,
                           surfWY);
                fixed3 starEmit = fixed3(0.0, 0.0, 0.0);
                if (_StarIntensity > 0.001)
                {
                    fixed3 stars = EvalBO6Stars(starUV + flowA * 0.85 + warpA * 0.45 + refractVec * 0.45, 20.0, 0.20, t, 3.1)
                                 + EvalBO6Stars(starUV + flowB * 0.65 + warpB * 0.45 + refractVec * 0.45 + float2(0.37, 0.61), 36.0, 0.22, t, 7.7) * 0.78;
                    starEmit = stars * (_StarIntensity * lerp(1.0, 0.52, chasmMask));
                }

                // 6. Reactive chunky cream-white / amber-gold / fiery-rim flakes (rendered over chasms without double occlusion).
                float eRim = 0.0;
                float eBody = 0.0;
                float eCore = 0.0;
                fixed3 rimCol = fixed3(0.910, 0.133, 0.063);   // #E82210
                fixed3 bodyCol = fixed3(1.000, 0.557, 0.169);  // #FF8E2B
                fixed3 coreCol = fixed3(1.000, 0.957, 0.847);  // #FFF4D8
                if (_EmberIntensity > 0.001 && _EmberDensity > 0.001)
                {
                    float flowAngA = atan2(-_FlowSpeedY, -_FlowSpeedX);
                    float flowAngB = atan2(_FlowSpeedY * 0.45, -_FlowSpeedX * 0.85);
                    float emberDens = _EmberDensity;
                    float emberScale = clamp(_EmberScale, 0.4, 2.5);
                    float eD1 = lerp(0.035, 0.56, pow(reactT, 1.25)) * emberDens;
                    float eD2 = lerp(0.0, 0.46, smoothstep(0.08, 1.0, reactT)) * emberDens;
                    float eSize = lerp(0.66, 1.32, reactT) * emberScale;
                    float eStretch = lerp(1.15, 2.05, reactT);
                    float eIntScale = lerp(0.65, 1.0, reactT) * _EmberIntensity;

                    float2 emberBaseUV = (_ProjectionMode > 0.5)
                        ? (RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * baseScale + _GlobalTextureOffset.xy)
                        : lerp(RotateUV90CW((surfArchPos - archParallax * 0.45) * baseScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy,
                               RotateUV90CW((surfYPos - yParallax * 0.45) * baseScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy,
                               surfWY);
                    float2 emberFlow1 = flowA * (1.15 * _EmberSpeed) + warpA * 0.65;
                    float2 emberFlow2 = (float2(-_FlowSpeedX * 0.85, _FlowSpeedY * 0.45) * t) * _EmberSpeed + warpB * 0.55;

                    float ec1, eb1, er1, ec2, eb2, er2;
                    EvalBO6Embers(emberBaseUV + emberFlow1, 22.0, eD1, eSize, eStretch, flowAngA, t, 5.3, ec1, eb1, er1);
                    EvalBO6Embers(emberBaseUV + emberFlow2 + float2(0.47, 0.29), 36.0, eD2, eSize * 0.88, eStretch * 0.92, flowAngB, t, 9.1, ec2, eb2, er2);

                    eRim = saturate(max(er1, er2) * eIntScale);
                    eBody = saturate(max(eb1, eb2) * eIntScale);
                    eCore = saturate(max(ec1, ec2) * eIntScale);
                }

                float foldCrest1 = smoothstep(0.18, 0.78, l1H);
                float aoShade1 = lerp(0.65, 1.0, l1AO);
                fixed3 chasmAlbedo = fixed3(0.068, 0.072, 0.092) * lerp(0.65, 1.42, foldCrest1) * aoShade1;
                float nebVis = 1.0 - chasmMask * 0.97;
                float eChasmVis = lerp(1.0, 0.78, chasmMask);

                fixed3 baseVisible = nebCol * nebVis;
                baseVisible = lerp(baseVisible, rimCol, eRim * 0.88 * eChasmVis);
                baseVisible = lerp(baseVisible, bodyCol, eBody * 0.94 * eChasmVis);
                baseVisible = lerp(baseVisible, coreCol, eCore * 0.98 * eChasmVis);
                fixed3 emberHotEmit = (coreCol * (eCore * 0.36) + bodyCol * (eBody * 0.12)) * eChasmVis;

                fixed3 l1Albedo = lerp(chasmAlbedo, nebCol * 0.14 + fixed3(0.025, 0.022, 0.042), nebVis);
                fixed3 l1Emit = baseVisible * (_EmissionStrength * envBrightScale * lerp(0.62, 1.0, s.detailAO))
                              + (starEmit + emberHotEmit) * envBrightScale
                              + chasmAlbedo * (chasmMask * 0.16 * previewLift);

                float2 l1Bump = clamp(float2(-dot(l1Grad, T), -dot(l1Grad, B)) * lerp(_L1ReliefStrength, 1.05, chasmMask), float2(-0.90, -0.90), float2(0.90, 0.90));
                float l1Rim = pow(1.0 - s.ndotv, max(_FresnelPower, 1.0)) * _FresnelIntensity;
                float ridgeSpec = pow(foldCrest1, 2.8);
                fixed3 purpleSpec = lerp(fixed3(0.04, 0.04, 0.08), fixed3(0.76, 0.78, 0.86), ridgeSpec) + _FresnelColor.rgb * (l1Rim * 0.28);
                fixed3 obsidianSpec = lerp(fixed3(0.14, 0.15, 0.19), fixed3(0.66, 0.68, 0.76), pow(foldCrest1, 1.65)) + fixed3(0.06, 0.05, 0.13) * l1Rim;
                fixed3 l1Spec = lerp(purpleSpec, obsidianSpec, chasmMask) * aoShade1 * lerp(0.76, 1.0, s.detailAO);

                float l1Smooth = lerp(0.78, 0.96, foldCrest1) * lerp(0.88, 1.0, l1AO);
                float l1Metal = lerp(0.14, 0.28, chasmMask);

                s.paintAlbedo = lerp(s.paintAlbedo, l1Albedo, l1Mask);
                s.paintEmission = lerp(s.paintEmission, l1Emit, l1Mask);
                s.paintMetallic = lerp(s.paintMetallic, l1Metal, l1Mask);
                s.paintSmooth = lerp(s.paintSmooth, l1Smooth, l1Mask);
                s.customSpecWeight = max(s.customSpecWeight, l1Mask);
                s.customMetalMask = max(s.customMetalMask, l1Mask * lerp(0.24, 0.82, max(chasmMask * 0.88, pow(foldCrest1, 2.6) * 0.85)));
                s.customSpecColor = lerp(s.customSpecColor, l1Spec, l1Mask);
                s.procBumpTS = lerp(s.procBumpTS, l1Bump, l1Mask);
                s.procBumpWeight = max(s.procBumpWeight, l1Mask);
            }

            if (l2Mask > 0.001)
            {
                s.texAlpha = lerp(s.texAlpha, 1.0, l2Mask);
                float l2Scale = clamp(_GlobalTextureScale * _Layer2Tiling.x, 0.35, 3.0);

                float hVal = 0.5;
                float3 gradLocal = float3(0.0, 0.0, 0.0);
                float l2AO = 1.0;
                if (_Layer2UseTex > 0.5)
                {
                    SampleObsidianRelief(_Layer2Tex, IN.localPos, localN, l2Scale, t * _L2WaveSpeed, hVal, gradLocal, l2AO);
                }

                float2 l2Bump = clamp(float2(-dot(gradLocal, T), -dot(gradLocal, B)) * _L2BumpStrength, float2(-0.88, -0.88), float2(0.88, 0.88));
                float foldCrest = smoothstep(0.18, 0.78, hVal);
                float aoShade = lerp(0.70, 1.0, l2AO);
                fixed3 l2Base = max(_Layer2Color.rgb, fixed3(0.114, 0.124, 0.145));
                fixed3 l2Albedo = l2Base * lerp(0.78, 1.34, foldCrest) * aoShade;
                float l2Smooth = lerp(0.76, 0.91, foldCrest) * lerp(0.88, 1.0, l2AO);
                float l2Metal = lerp(0.18, 0.32, foldCrest);
                float l2Rim = pow(1.0 - s.ndotv, 3.6);
                fixed3 l2Spec = (lerp(fixed3(0.16, 0.17, 0.21), fixed3(0.44, 0.46, 0.52), foldCrest) + fixed3(0.045, 0.030, 0.095) * l2Rim) * aoShade * lerp(0.78, 1.0, s.detailAO);
                fixed3 l2PreviewFill = l2Albedo * (0.24 * previewLift);

                s.paintAlbedo = lerp(s.paintAlbedo, l2Albedo, l2Mask);
                s.paintEmission = lerp(s.paintEmission, l2PreviewFill, l2Mask);
                s.paintMetallic = lerp(s.paintMetallic, l2Metal, l2Mask);
                s.paintSmooth = lerp(s.paintSmooth, l2Smooth, l2Mask);
                s.customSpecWeight = max(s.customSpecWeight, l2Mask);
                s.customMetalMask = max(s.customMetalMask, l2Mask * l2Metal);
                s.customSpecColor = lerp(s.customSpecColor, l2Spec, l2Mask);
                s.procBumpTS = lerp(s.procBumpTS, l2Bump, l2Mask);
                s.procBumpWeight = max(s.procBumpWeight, l2Mask);
            }

            s.extraGlossOverride = max(l2Mask, l1Mask * 0.72) * 0.85;
            s.normalKeepTarget = 0.75;
            s.normalKeepBlend = max(l2Mask, l1Mask * 0.85);
            s.studioEnvScale = lerp(1.0, lerp(1.18, 1.34, max(l2Mask, l1Mask * chasmMaskFinal)), max(l1Mask, l2Mask));
            s.studioEnvDamp = 1.0;
            s.raidReflectorMin = max(l2Mask * 0.90, l1Mask * lerp(0.42, 0.88, chasmMaskFinal));

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
