Shader "MasteryCamo/DarkMatterCustom"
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
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 1, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.01, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.36, 0.06, 0.72, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.92, 0.18, 0.98, 1)
        _FresnelColor ("Fresnel Color", Color) = (0.12, 0.88, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.6
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 1.15
        _ScrollParams ("Scroll Speeds", Vector) = (0.06, 0.04, -0.04, 0.07)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.035
        _VeinColor ("Vein Glow Color", Color) = (0.78, 0.28, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 1.45
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.45
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.4
        _InRaid ("In Raid Calibration", Range(0, 1)) = 0
        _PreviewLift ("Editor Preview Lift", Range(0, 1)) = 0
        [HideInInspector] _MasteryStencilType ("Stencil Type (0=Static, 1=Characters, 2=Hands)", Float) = 2

        [Header(Dark Matter BO6)]
        _GlitterParamsA ("Glitter (Density, Size, Speed, Deform)", Vector) = (1.0, 1.0, 1.0, 0.25)
        _GlitterParamsB ("Glitter Twinkle (Intensity, Speed, 0, 0)", Vector) = (0.45, 1.0, 0.0, 0.0)
        _GlitterReactiveParams ("Glitter Reactive Max (Dens, Size, Bright, Stretch)", Vector) = (3.5, 1.3, 1.5, 1.8)
        _GlitterHaloParams ("Glitter Halos (RedStr, MagStr, RedRad, MagRad)", Vector) = (1.0, 0.6, 1.8, 3.2)
        _GlitterRedHaloColor ("Glitter Red Halo Color", Color) = (1.0, 0.094, 0.235, 1.0)
        _GlitterMagentaHaloColor ("Glitter Magenta Halo Color", Color) = (1.0, 0.0, 0.431, 1.0)
        _StarParamsA ("DM Stars (Intensity, Density, Size, Parallax)", Vector) = (1.0, 1.0, 1.0, 1.5)
        _StarParamsB ("DM Stars Extra (Occlusion, Twinkle, DriftSpeed, 0)", Vector) = (1.0, 1.0, 0.0, 0.0)
        _NebulaParams ("DM Nebula (TintStrength, Scale, Speed, Parallax)", Vector) = (0.60, 1.0, 0.24, 1.10)
        _NebulaDensity ("DM Nebula Density", Range(0, 2)) = 1.0
        _NebulaColorA ("DM Nebula Blue", Color) = (0.153, 0.231, 1.000, 1.0)
        _NebulaColorB ("DM Nebula Lavender", Color) = (0.475, 0.333, 1.000, 1.0)
        _NebulaColorC ("DM Nebula Rose", Color) = (0.929, 0.259, 0.769, 1.0)
        _Mode8CustomPalette ("Mode 8 Custom Palette (0=DarkMatter 1=Preset)", Float) = 0
        _GlitterCoreColor ("Glitter Core Color", Color) = (1.0, 0.816, 0.267, 1.0)
        _GlitterBodyColor ("Glitter Body Color", Color) = (1.0, 0.455, 0.0, 1.0)
        _L2EmberColor ("L2 Crevice Ember Color", Color) = (1.0, 0.290, 0.031, 1.0)
        _L2EmberStrength ("L2 Crevice Ember Strength", Range(0, 3)) = 0.0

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

        float4 _GlitterParamsA;
        float4 _GlitterParamsB;
        float4 _GlitterReactiveParams;
        float4 _GlitterHaloParams;
        fixed4 _GlitterRedHaloColor;
        fixed4 _GlitterMagentaHaloColor;
        float4 _StarParamsA;
        float4 _StarParamsB;
        float4 _NebulaParams;
        half _NebulaDensity;
        fixed4 _NebulaColorA;
        fixed4 _NebulaColorB;
        fixed4 _NebulaColorC;
        half _Mode8CustomPalette;
        fixed4 _GlitterCoreColor;
        fixed4 _GlitterBodyColor;
        fixed4 _L2EmberColor;
        half _L2EmberStrength;

        float StarClusterNoise2D(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3.0 - 2.0 * f);
            float a = Hash22(i + float2(0.0, 0.0)).x;
            float b = Hash22(i + float2(1.0, 0.0)).x;
            float c = Hash22(i + float2(0.0, 1.0)).x;
            float d = Hash22(i + float2(1.0, 1.0)).x;
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        float ComputeStarPxFootprint(float2 dx, float2 dy)
        {
            float lx = length(dx);
            float ly = length(dy);
            float pxMax = max(lx, ly);
            float pxMin = min(lx, ly);
            return min(pxMax, max(pxMin * 2.5, 1e-5));
        }

        void EvalDarkMatterStarsSubgrid(
            float2 uv,
            float pxUV,
            float gridScale,
            float baseProb,
            float sizeScale,
            float twinkleScale,
            float time,
            float seed,
            out fixed3 coreColOut,
            out float coreAlphaOut,
            out fixed3 haloColOut)
        {
            coreColOut = fixed3(0.0, 0.0, 0.0);
            coreAlphaOut = 0.0;
            haloColOut = fixed3(0.0, 0.0, 0.0);

            float2 seedOff = float2(seed * 17.31, seed * 9.73);
            float2 s = uv * gridScale + seedOff;
            float2 baseCell = floor(s - 0.5);
            float2 local = s - baseCell;

            float pxCell = max(pxUV * gridScale, 1e-5);
            float rMin = min(0.14, pxCell * 0.72);

            fixed3 cWhite = fixed3(1.000, 1.000, 1.000);
            fixed3 cCool  = fixed3(0.894, 0.929, 1.000);
            fixed3 cBlue  = fixed3(0.722, 0.835, 1.000);
            fixed3 cLilac = fixed3(0.898, 0.808, 1.000);

            [unroll]
            for (int oy = 0; oy <= 1; oy++)
            {
                [unroll]
                for (int ox = 0; ox <= 1; ox++)
                {
                    float2 cell = baseCell + float2((float)ox, (float)oy);
                    float2 h12 = Hash22(cell + float2(seed * 13.7, seed * 29.3));
                    float2 h34 = Hash22(cell + float2(41.9 + seed * 5.3, 19.1 + seed * 37.1));

                    float2 cellUV = (cell + 0.5 - seedOff) / gridScale;
                    float clusterMod = lerp(0.55, 1.55, StarClusterNoise2D(cellUV * 3.8 + float2(5.1, 2.7)));
                    float spawnP = saturate(baseProb * clusterMod);
                    float thresh = 1.0 - spawnP;
                    float active = smoothstep(thresh - 0.03, thresh + 0.01, h34.x);

                    if (active > 0.001)
                    {
                        float2 p = float2((float)ox, (float)oy) + 0.16 + h12 * 0.68 - local;
                        float d = length(p);

                        if (d < 0.65)
                        {
                            float2 h56 = Hash22(cell + float2(73.1 + seed * 11.3, 53.7 + seed * 23.9));
                            float2 h78 = Hash22(cell + float2(97.3 + seed * 3.7, 61.9 + seed * 17.9));

                            float cat = h34.y;
                            float relSize, relBright, twAmp, twPeriod, haloMult, haloRadMult;
                            if (cat < 0.80)
                            {
                                float u = cat / 0.80;
                                relSize = lerp(0.50, 1.00, u);
                                relBright = lerp(0.55, 0.90, h56.x);
                                twAmp = lerp(0.05, 0.12, h78.x);
                                twPeriod = lerp(2.0, 5.0, h56.y);
                                haloMult = 0.0;
                                haloRadMult = 1.0;
                            }
                            else if (cat < 0.98)
                            {
                                float u = (cat - 0.80) / 0.18;
                                relSize = lerp(1.00, 1.60, u);
                                relBright = lerp(0.90, 1.30, h56.x);
                                twAmp = lerp(0.10, 0.20, h78.x);
                                twPeriod = lerp(2.0, 6.0, h56.y);
                                haloMult = lerp(0.10, 0.15, u);
                                haloRadMult = lerp(1.5, 2.0, h56.x);
                            }
                            else
                            {
                                float u = (cat - 0.98) / 0.02;
                                relSize = lerp(1.60, 2.40, u);
                                relBright = lerp(1.30, 1.75, h56.x);
                                twAmp = lerp(0.15, 0.25, h78.x);
                                twPeriod = lerp(3.0, 7.0, h56.y);
                                haloMult = lerp(0.14, 0.20, u);
                                haloRadMult = lerp(2.0, 2.5, h56.x);
                            }

                            float r = min(0.26, 0.00215 * relSize * sizeScale * gridScale);
                            float rEff = max(r, rMin);
                            float subpx = saturate(r / max(rEff, 1e-5));
                            float energyComp = lerp(0.72, 1.0, subpx) * smoothstep(0.05, 0.22, r / pxCell);

                            float freq = 1.0 / twPeriod;
                            float phase = (h56.y + h12.x) * 6.2831853;
                            float twinkle = max(0.35, 1.0 + sin(time * freq * 6.2831853 + phase) * (twAmp * twinkleScale));

                            fixed3 sCol;
                            if (h78.y < 0.65)
                                sCol = lerp(cWhite, cCool, smoothstep(0.50, 0.65, h78.y) * 0.35);
                            else if (h78.y < 0.85)
                                sCol = lerp(cCool, cWhite, ((h78.y - 0.65) / 0.20) * 0.25);
                            else if (h78.y < 0.95)
                                sCol = lerp(cBlue, cCool, ((h78.y - 0.85) / 0.10) * 0.35);
                            else
                                sCol = lerp(cLilac, cCool, ((h78.y - 0.95) / 0.05) * 0.30);

                            float aaWidth = max(pxCell * 0.85, rEff * 0.42);
                            float innerR = rEff * 0.40;
                            float coreOuter = min(0.64, rEff + aaWidth);
                            float coreMask = 1.0 - smoothstep(innerR, coreOuter, d);
                            coreMask = pow(saturate(coreMask), 1.15) * energyComp * active;
                            float starLum = relBright * twinkle;
                            float contribAlpha = saturate(coreMask * starLum);
                            coreColOut = max(coreColOut, sCol * (coreMask * starLum));
                            coreAlphaOut = max(coreAlphaOut, contribAlpha);

                            if (haloMult > 0.001)
                            {
                                float hRad = min(0.58, max(r * haloRadMult, rEff * 1.45));
                                float haloOuter = min(0.64, hRad + aaWidth);
                                float hFall = 1.0 - smoothstep(innerR, haloOuter, d);
                                float haloMask = hFall * hFall * hFall * haloMult * energyComp * active * starLum;
                                fixed3 hCol = lerp(sCol, cCool, 0.5);
                                haloColOut = min(fixed3(0.45, 0.48, 0.55), haloColOut + hCol * haloMask);
                            }
                        }
                    }
                }
            }
        }

        void EvalDarkMatterStarsPlane(
            float2 uv,
            float pxUV,
            float density,
            float sizeScale,
            float twinkleScale,
            float time,
            out fixed3 coreColOut,
            out float coreAlphaOut,
            out fixed3 haloColOut)
        {
            float baseProb = 0.26 * density;
            fixed3 cA, cB, hA, hB;
            float aA, aB;

            EvalDarkMatterStarsSubgrid(uv, pxUV, 26.0, baseProb, sizeScale, twinkleScale, time, 1.3, cA, aA, hA);
            float2 uvB = float2(uv.x * 0.7986 - uv.y * 0.6018, uv.x * 0.6018 + uv.y * 0.7986) + float2(0.37, 0.61);
            EvalDarkMatterStarsSubgrid(uvB, pxUV, 34.0, baseProb, sizeScale, twinkleScale, time, 5.7, cB, aB, hB);

            coreColOut = max(cA, cB);
            coreAlphaOut = max(aA, aB);
            haloColOut = min(fixed3(0.50, 0.52, 0.60), hA + hB);
        }

        float Hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float NebulaNoise3D(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            float3 u = f * f * (3.0 - 2.0 * f);

            float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
            float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
            float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
            float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
            float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
            float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
            float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
            float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

            float nx00 = lerp(n000, n100, u.x);
            float nx10 = lerp(n010, n110, u.x);
            float nx01 = lerp(n001, n101, u.x);
            float nx11 = lerp(n011, n111, u.x);
            float raw = lerp(lerp(nx00, nx10, u.y), lerp(nx01, nx11, u.y), u.z);
            return smoothstep(0.18, 0.82, raw);
        }

        void EvalDarkMatterNebula(
            float3 pos,
            float3 fluidWarp3D,
            float nebFreq,
            float speed,
            float densityParam,
            float time,
            out fixed3 nebColOut,
            out float nebDensityOut)
        {
            nebColOut = fixed3(0.0, 0.0, 0.0);
            nebDensityOut = 0.0;

            float3 drift = float3(-0.72, 0.42, 0.55) * (time * speed * 0.42);
            float3 q = pos * nebFreq * float3(0.88, 1.50, 1.12) + drift + fluidWarp3D;

            float w1 = NebulaNoise3D(q * 0.62 + float3(1.7, 3.1, 0.9) + drift * 0.50);
            float w2 = NebulaNoise3D(q * 0.76 + float3(6.3, 1.9, 4.7) - drift * 0.38);
            float3 warp = float3(w1 - 0.5, w2 - 0.5, (w1 - w2) * 0.65) * 1.05;
            float3 qw = q + warp;

            float o1 = NebulaNoise3D(qw);
            float o2 = NebulaNoise3D(qw * 2.15 + float3(11.3, 4.7, 7.1) + drift * 0.30);
            float o3 = NebulaNoise3D(qw * 4.45 + float3(3.9, 17.2, 13.4) - drift * 0.35);
            float fbmBroad = o1 * 0.50 + o2 * 0.34 + o3 * 0.16;
            float fineFibers = pow(saturate(1.0 - abs((o2 * 0.60 + o3 * 0.40) * 2.0 - 1.0)), 2.2) * smoothstep(0.28, 0.72, o1);
            float rawCloud = saturate(fbmBroad * 0.84 + fineFibers * 0.30);

            float dClamped = clamp(densityParam, 0.0, 2.0);
            float dBias = (dClamped - 1.0) * 0.24;
            float lo = clamp(0.32 - dBias, 0.05, 0.72);
            float hi = clamp(0.80 - dBias * 0.65, lo + 0.24, 0.97);
            float cloudMask = smoothstep(lo, hi, rawCloud);
            float wispyEdge = pow(saturate(1.0 - abs(fbmBroad * 2.0 - 1.02)), 2.4) * smoothstep(0.24, 0.68, o3) * smoothstep(lo - 0.10, lo + 0.22, rawCloud);
            nebDensityOut = saturate(cloudMask * 0.85 + wispyEdge * 0.35) * saturate(dClamped * 4.0);

            float hueField = smoothstep(0.14, 0.86, saturate(w1 * 0.62 + w2 * 0.38));
            float tLav = smoothstep(0.40, 0.70, hueField);
            float tRose = smoothstep(0.78, 0.96, hueField);
            fixed3 col = lerp(_NebulaColorA.rgb, _NebulaColorB.rgb, tLav);
            nebColOut = lerp(col, _NebulaColorC.rgb, tRose);
        }

        void SampleDarkMatterL2Relief(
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

            // Elastic breathing waves: folds gently crawl, ripple, and pull back without crossfade or cycle reset.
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

        void EvalDarkMatterGlitter(
            float2 uv,
            float gridScale,
            float density,
            float time,
            float seed,
            float radiusBase,
            float sizeScale,
            float brightMult,
            float stretchMult,
            float flowAng,
            float twinkleInt,
            float twinkleSpeed,
            float fluidTurbidity,
            float redHaloRad,
            float magHaloRad,
            float haloRadMult,
            float halosEnabled,
            out float bodyOut,
            out float coreOut,
            out float glintOut,
            out float innerGlowOut,
            out float outerGlowOut,
            out float hueOut,
            out float depthOut)
        {
            float2 s = uv * gridScale + float2(seed * 13.37, seed * 7.19);
            float2 iuv = floor(s);
            float2 fuv = frac(s);

            bodyOut = 0.0;
            coreOut = 0.0;
            glintOut = 0.0;
            innerGlowOut = 0.0;
            outerGlowOut = 0.0;
            hueOut = 0.5;
            depthOut = 0.5;

            float thresh = 1.0 - density;
            float stretchT = saturate((stretchMult - 1.0) / 0.8);
            float twinkleScale = min(2.0, twinkleInt / 0.45);
            float glintScale = min(1.5, twinkleInt / 0.45);

            [unroll]
            for (int oy = -1; oy <= 1; oy++)
            {
                [unroll]
                for (int ox = -1; ox <= 1; ox++)
                {
                    float2 cell = iuv + float2((float)ox, (float)oy);
                    float2 h12 = Hash22(cell + float2(seed * 17.1, seed * 31.7));
                    float2 h34 = Hash22(cell + float2(11.7 + seed * 5.3, 29.3 + seed * 19.1));

                    float active = smoothstep(thresh - 0.045, thresh + 0.025, h34.x);
                    if (active > 0.001)
                    {
                        float2 h56 = Hash22(cell + float2(47.3 + seed * 11.9, 13.1 + seed * 23.7));
                        float2 h78 = Hash22(cell + float2(71.9 + seed * 7.3, 53.7 + seed * 3.1));

                        float2 floatOff = float2(
                            sin(time * (0.45 + h56.x * 0.45) + h12.x * 6.283185),
                            cos(time * (0.40 + h56.y * 0.45) + h12.y * 6.283185)) * 0.036;
                        float2 p = float2((float)ox, (float)oy) + 0.16 + h12 * 0.68 + floatOff - fuv;

                        if (length(p) < 1.25)
                        {
                            float baseAspect = lerp(0.95, 1.22, h56.x);
                            float targetMaxStretch;
                            if (h78.x < 0.35)
                                targetMaxStretch = lerp(1.0, 1.25, h78.x / 0.35);
                            else if (h78.x < 0.85)
                                targetMaxStretch = lerp(1.85, 2.95, (h78.x - 0.35) / 0.50);
                            else
                                targetMaxStretch = lerp(2.95, 4.05, (h78.x - 0.85) / 0.15);

                            float pStretch = min(4.2, lerp(baseAspect, targetMaxStretch * (stretchMult / 1.8), max(0.0, stretchT)));
                            if (h78.x < 0.35)
                                pStretch = lerp(1.0, pStretch, 0.45);
                            pStretch = max(1.0, pStretch);

                            float flowAlign = saturate((pStretch - 1.2) / 1.0);
                            float spinAng = h34.y * 6.283185 + time * (h78.x - 0.5) * 1.10;
                            float alignedAng = flowAng + (h56.x - 0.5) * 0.35;
                            float ang = lerp(spinAng, alignedAng, flowAlign);

                            float sa, ca;
                            sincos(ang, sa, ca);
                            float sqrtS = sqrt(pStretch);
                            float lx = p.x * ca + p.y * sa;
                            float ly = -p.x * sa + p.y * ca;
                            float2 rp = float2(lx / sqrtS, ly * sqrtS);
                            float d = length(rp);

                            float sizeMult;
                            if (h56.y < 0.70)
                                sizeMult = lerp(0.50, 0.90, h56.y / 0.70);
                            else if (h56.y < 0.95)
                                sizeMult = lerp(0.90, 1.30, (h56.y - 0.70) / 0.25);
                            else
                                sizeMult = lerp(1.30, 1.80, (h56.y - 0.95) / 0.05);

                            float rBase = max(0.012, radiusBase * sizeMult * sizeScale);
                            float dNorm = d / rBase;

                            float theta = atan2(rp.y, rp.x);
                            float sides = 3.0 + floor(h78.y * 3.0);
                            float facetAmp = lerp(0.13, 0.03, flowAlign);
                            float facetMod = 1.0 + facetAmp * cos(theta * sides + h78.x * 6.283185);
                            float dBodyNorm = dNorm / max(0.75, facetMod);

                            float omega = lerp(2.51, 7.85, h78.x) * twinkleSpeed;
                            float baseWave = 0.5 + 0.5 * sin(time * omega + h12.x * 21.7 + h56.x * 11.3);
                            float amp = lerp(0.30, 0.60, h78.y) * twinkleScale;
                            float isDeepFader = step(0.72, h56.x);
                            float minB = lerp(max(0.18, 1.0 - amp), max(0.04, 0.40 - amp * 0.6), isDeepFader);
                            float twink = lerp(minB, 1.0, baseWave);

                            float glintWave = saturate(0.5 + 0.5 * sin(time * (omega * 0.43 + 0.6) + h78.y * 19.3 + h12.y * 13.7));
                            float glintFlash = pow(glintWave, 14.0) * step(0.30, h56.y) * glintScale;

                            float zDepth = saturate(h34.y * 0.85 + 0.18 * sin(time * 0.68 + h12.y * 6.283185));
                            float depthVis = lerp(1.0, 0.28, zDepth * fluidTurbidity);

                            float baseBright = lerp(0.62, 1.15, h78.y) * brightMult;
                            float pBright = active * (baseBright * twink + glintFlash * 0.85) * depthVis;

                            float rawBody = 1.0 - smoothstep(0.45, 1.02, dBodyNorm);
                            float bodyM = rawBody * pBright;
                            float coreM = (1.0 - smoothstep(0.0, 0.55, dBodyNorm)) * pBright;
                            float glintM = (1.0 - smoothstep(0.05, 0.48, dBodyNorm)) * active * depthVis * (glintFlash * 0.95 + baseBright * twink * 0.28);

                            if (bodyM > bodyOut)
                            {
                                bodyOut = bodyM;
                                hueOut = h56.x;
                                depthOut = zDepth;
                            }
                            coreOut = max(coreOut, coreM);
                            glintOut = max(glintOut, glintM);

                            if (halosEnabled > 0.5)
                            {
                                float hStretch = lerp(1.0, pStretch, 0.45);
                                float hs = sqrt(hStretch);
                                float dh = length(float2(lx / hs, ly * hs));

                                float rInnerCell = min(rBase * redHaloRad * haloRadMult, 1.06);
                                float rOuterCell = min(rBase * magHaloRad * haloRadMult, 1.13);
                                float dInnerNorm = dh / max(0.01, rInnerCell);
                                float dOuterNorm = dh / max(0.01, rOuterCell);

                                float bodySuppress = 1.0 - saturate(rawBody * 0.85);
                                float iGlow = (1.0 - smoothstep(0.22, 1.0, dInnerNorm)) * bodySuppress * pBright;
                                float oGlow = (1.0 - smoothstep(0.28, 1.0, dOuterNorm)) * bodySuppress * pBright;
                                innerGlowOut += iGlow * iGlow;
                                outerGlowOut += oGlow * oGlow;
                            }
                        }
                    }
                }
            }
        }

        fixed4 SampleDMFluidArch(sampler2D tex, float2 uv, float2 archPos, float2 yPos, float wY, float2 scale, float2 offset)
        {
            fixed4 res;
            if (_ProjectionMode > 0.5)
                res = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * scale + _GlobalTextureOffset.xy + offset);
            else
            {
                float2 uvU = RotateUV90CW(archPos * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
                float2 uvY = RotateUV90CW(yPos * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
                res = lerp(tex2D(tex, uvU), tex2D(tex, uvY), wY);
            }
            return res;
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            float2 uvDdx = ddx(IN.uv_MainTex);
            float2 uvDdy = ddy(IN.uv_MainTex);

            MasteryBaseState s = InitMasteryBase(IN);

            float2 surfArchPos = float2(ComputeArchV(IN.localPos), IN.localPos.y);
            float3 surfTArch = ComputeArchTangent(IN.localPos);
            float surfWY = smoothstep(0.68, 0.92, abs(s.localNormal.y));
            float2 archParallax = float2(dot(s.localView, surfTArch), s.localView.y) * _ParallaxDepth;
            float2 yParallax = s.localView.xz * _ParallaxDepth;

            float starParMult = max(_StarParamsA.w, 0.0);
            float2 starArchPos = surfArchPos - archParallax * starParMult;
            float2 starYPos = IN.localPos.xz - yParallax * starParMult;
            float2 stArchDdx = ddx(starArchPos);
            float2 stArchDdy = ddy(starArchPos);
            float2 stYDdx = ddx(starYPos);
            float2 stYDdy = ddy(starYPos);

            float mode8L1Mask = 0.0;
            float mode8L2Mask = 0.0;

            if (s.masteryMask > 0.001)
            {
                float t = _Time.y;
                float3 localNormal = s.localNormal;
                float3 localView = s.localView;
                float3 origNormal = s.origNormal;
                float3 triW = s.triW;
                float w1 = s.w1;
                float w2 = s.w2;
                float w3 = s.w3;
                float ndotv = s.ndotv;
                float detailAO = s.detailAO;
                float texAlpha = s.texAlpha;
                fixed3 paintAlbedo = s.paintAlbedo;
                fixed3 paintEmission = s.paintEmission;
                float paintMetallic = s.paintMetallic;
                float paintSmooth = s.paintSmooth;
                float customSpecWeight = s.customSpecWeight;
                float customMetalMask = s.customMetalMask;
                fixed3 customSpecColor = s.customSpecColor;
                float2 procBumpTS = s.procBumpTS;
                float procBumpWeight = s.procBumpWeight;
                float3 viewOffset = localView * _ParallaxDepth;

                float dmL1Mask = saturate(w1 * _MasteryTargetMask.x + w3 * _MasteryTargetMask.z);
                float dmL2Mask = saturate(w2 * _MasteryTargetMask.y);
                mode8L1Mask = dmL1Mask;
                mode8L2Mask = dmL2Mask;
                float dmSpeedScale = clamp(length(_ScrollParams.xy) / 0.06, 0.0, 4.0);
                float dmT = t * dmSpeedScale;

                if (dmL1Mask > 0.001)
                {
                    float reactT = saturate(_ReactiveLevel * 0.5);
                    float2 dmScale = (_ProjectionMode > 0.5) ? _Layer1Tiling.xy * _GlobalTextureScale : _Layer1Tiling.xy * _TriplanarScale * _GlobalTextureScale;
                    float2 pArch = surfArchPos - archParallax * 0.55;
                    float2 pY = IN.localPos.xz - yParallax * 0.55;
                    float2 pArchDeep = surfArchPos - archParallax * 1.45;
                    float2 pYDeep = IN.localPos.xz - yParallax * 1.45;

                    float2 sA = _ScrollParams.xy * t;
                    float2 sB = _ScrollParams.zw * t;
                    float2 fluidScale = dmScale * 0.46;
                    float2 sAFluid = sA * 0.12;
                    float2 sBFluid = sB * 0.15;

                    texAlpha = lerp(texAlpha, 1.0, dmL1Mask);

                    fixed4 b1, b2, fA0, fA1, fB;
                    float2 hillGrad = float2(0.0, 0.0);
                    float2 hillCurl = float2(0.0, 0.0);
                    float phBlend = 1.0;

                    if (_Layer1UseTex > 0.5)
                    {
                        b1 = SampleDMFluidArch(_Layer1Tex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale * 0.62, float2(0.015, -0.011) * dmT);
                        b2 = SampleDMFluidArch(_Layer1Tex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale * 1.18, float2(0.37, 0.61) + float2(-0.013, 0.015) * dmT);

                        hillGrad = (b1.gb - 0.5) * 1.15 + (b2.gb - 0.5) * 0.85;
                        hillCurl = float2(-hillGrad.y, hillGrad.x);

                        float2 lensWarp = hillGrad * 0.058 + hillCurl * 0.044;

                        float flowSpeed = 0.095;
                        float ph0 = frac(dmT * flowSpeed);
                        float ph1 = frac(dmT * flowSpeed + 0.5);
                        phBlend = smoothstep(0.0, 1.0, abs(2.0 * ph0 - 1.0));

                        float2 flowDir = hillCurl * 0.34 + hillGrad * 0.18;
                        float2 offA0 = lensWarp - flowDir * (ph0 - 0.5) + sAFluid;
                        float2 offA1 = lensWarp - flowDir * (ph1 - 0.5) + sAFluid;

                        fA0 = SampleDMFluidArch(_Layer1Tex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale, offA0);
                        fA1 = SampleDMFluidArch(_Layer1Tex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale, offA1);
                        fB = SampleDMFluidArch(_Layer1Tex, IN.uv_MainTex, pArchDeep, pYDeep, surfWY, fluidScale * 0.68, float2(0.27, 0.53) - lensWarp * 0.70 + hillCurl * (0.045 * sin(dmT * 0.45)) + sBFluid);
                    }
                    else
                    {
                        b1 = SampleDMFluidArch(_NoiseTex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale, sAFluid);
                        b2 = b1;
                        hillGrad = (b1.rg - 0.5) * 0.35;
                        hillCurl = float2(-hillGrad.y, hillGrad.x);
                        fA0 = SampleDMFluidArch(_NoiseTex, IN.uv_MainTex, pArch, pY, surfWY, fluidScale, sAFluid + hillGrad);
                        fA1 = fA0;
                        fB = SampleDMFluidArch(_NoiseTex, IN.uv_MainTex, pArchDeep, pYDeep, surfWY, fluidScale * 0.68, sBFluid - hillGrad);
                    }

                    float phaseComp = rsqrt(max(0.46, 1.0 - 2.0 * phBlend * (1.0 - phBlend) * 0.85));
                    float dA = lerp(fA0.r, fA1.r, phBlend);
                    dA = saturate(0.5 + (dA - 0.5) * phaseComp);
                    float cA = lerp(fA0.a, fA1.a, phBlend);

                    float rawLiquid = saturate(0.5 + (dA * 0.56 + fB.r * 0.44 - 0.5) * 1.02);
                    float shaped = pow(rawLiquid, 1.28);

                    float darkDetailMask = smoothstep(0.03, 0.24, shaped);
                    float pocketMask = smoothstep(0.14, 0.46, shaped);
                    float bodyMask = smoothstep(0.36, 0.82, shaped);
                    float crestMask = smoothstep(0.72, 0.95, shaped);

                    float chroma = saturate(cA * 0.72 + fB.a * 0.28);
                    float violetZone = smoothstep(0.28, 0.66, chroma);
                    float magentaZone = smoothstep(0.58, 0.92, chroma);
                    fixed3 ultraDeep;
                    fixed3 ultraBright;
                    fixed3 violetMid;
                    fixed3 neonMagenta;
                    fixed3 deepDetail;
                    fixed3 veinCol;
                    if (_Mode8CustomPalette > 0.5)
                    {
                        ultraDeep = _MasteryColorMid.rgb * 0.72;
                        ultraBright = _FresnelColor.rgb;
                        violetMid = lerp(_MasteryColorMid.rgb, _MasteryColorHigh.rgb, 0.58);
                        neonMagenta = lerp(_MasteryColorHigh.rgb, _VeinColor.rgb, 0.65);
                        deepDetail = lerp(_MasteryColorDeep.rgb, _MasteryColorDeep.rgb + _MasteryColorMid.rgb * 0.24, saturate(fB.r * 0.78 + rawLiquid * 0.30));
                        veinCol = lerp(_MasteryColorHigh.rgb, _VeinColor.rgb, 0.55 + magentaZone * 0.45);
                    }
                    else
                    {
                        fixed3 blueCol = _FresnelColor.rgb;
                        ultraDeep = lerp(fixed3(0.06, 0.06, 0.48), fixed3(blueCol.r * 0.16, blueCol.g * 0.22, max(blueCol.b, 0.90)) * 0.62, 0.28);
                        ultraBright = lerp(fixed3(0.19, 0.24, 1.00), fixed3(blueCol.r * 0.34, blueCol.g * 0.48, max(blueCol.b, 1.00)), 0.25);
                        violetMid = lerp(_MasteryColorMid.rgb, fixed3(0.36, 0.12, 0.96), 0.45);
                        neonMagenta = lerp(_MasteryColorHigh.rgb, fixed3(0.92, 0.14, 0.94), 0.60);
                        deepDetail = lerp(_MasteryColorDeep.rgb, _MasteryColorDeep.rgb + fixed3(0.03, 0.03, 0.22) + _MasteryColorMid.rgb * 0.14, saturate(fB.r * 0.78 + rawLiquid * 0.30));
                        veinCol = lerp(ultraBright * 1.05, neonMagenta * 1.08, magentaZone);
                    }

                    fixed3 fluidDarkEdge = lerp(_MasteryColorDeep.rgb, lerp(ultraDeep, violetMid, violetZone), 0.56);
                    fixed3 fluidMid = lerp(ultraDeep * 1.18, violetMid, violetZone);
                    fixed3 fluidHigh = lerp(ultraBright, lerp(violetMid * 1.18, neonMagenta, magentaZone), violetZone);
                    fixed3 crestCol = lerp(ultraBright * 1.08, neonMagenta * 1.10, magentaZone);

                    fixed3 dmCol = lerp(deepDetail, fluidDarkEdge, darkDetailMask);
                    dmCol = lerp(dmCol, fluidMid, pocketMask);
                    dmCol = lerp(dmCol, fluidHigh, bodyMask * lerp(0.84, 0.92, magentaZone));
                    dmCol = lerp(dmCol, crestCol, crestMask * lerp(0.36, 0.52, magentaZone));

                    float veinField = saturate(dA * 0.68 + fB.r * 0.34);
                    float energyVein = pow(smoothstep(0.80, 0.98, veinField), 1.45) * smoothstep(0.58, 0.88, shaped);
                    dmCol += veinCol * (energyVein * 0.30);

                    float lumLift = lerp(0.88, 1.0 + reactT * 0.16, pocketMask);
                    dmCol *= lumLift;

                    float dmRim = pow(1.0 - ndotv, max(_FresnelPower, 1.0)) * _FresnelIntensity;
                    dmCol += lerp(ultraBright, neonMagenta, magentaZone) * (dmRim * 0.28);

                    float2 dmUV;
                    if (_ProjectionMode > 0.5)
                        dmUV = RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * dmScale + _GlobalTextureOffset.xy;
                    else if (abs(localNormal.y) > 0.80)
                        dmUV = RotateUV90CW(pY * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    else
                        dmUV = RotateUV90CW(pArch * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                    float nebTintStrength = saturate(_NebulaParams.x);
                    float nebDensParam = max(_NebulaDensity, 0.0);
                    if (nebTintStrength > 0.001 && nebDensParam > 0.001)
                    {
                        float nebScale = clamp(_NebulaParams.y, 0.25, 3.0);
                        float nebSpeed = max(_NebulaParams.z, 0.0);
                        float nebParallax = max(_NebulaParams.w, 0.0);
                        float3 nebPos = IN.localPos - viewOffset * nebParallax;
                        float nebFreq = max(dmScale.x, dmScale.y) * 1.85 * nebScale;

                        float2 nebFluidWarp = RotateGrad90CCW(hillGrad * 0.18 + hillCurl * 0.13, _GlobalTextureRotation);
                        float3 nebWarp3D = lerp(surfTArch * nebFluidWarp.x + float3(0.0, nebFluidWarp.y, 0.0), float3(nebFluidWarp.x, 0.0, nebFluidWarp.y), surfWY);

                        fixed3 nebCol;
                        float nebDensity;
                        EvalDarkMatterNebula(nebPos, nebWarp3D, nebFreq, nebSpeed, nebDensParam, t, nebCol, nebDensity);

                        if (nebDensity > 0.001)
                        {
                            float dmVal = max(dmCol.r, max(dmCol.g, dmCol.b));
                            float nebVal = max(0.08, max(nebCol.r, max(nebCol.g, nebCol.b)));
                            fixed3 nebNorm = nebCol / nebVal;
                            float blueBoost = lerp(1.0, 1.12, saturate(nebNorm.b - nebNorm.r));
                            fixed3 matchedTint = nebNorm * (dmVal * blueBoost);

                            float tintMix = saturate(nebDensity * nebTintStrength) * lerp(0.85, 0.50, saturate(energyVein));
                            dmCol = lerp(dmCol, matchedTint, tintMix);
                        }
                    }

                    float3 wNormDM = normalize(WorldNormalVector(IN, origNormal));
                    float surf3D = lerp(0.84, 1.10, saturate(wNormDM.y * 0.5 + 0.5));
                    dmCol *= surf3D * lerp(0.62, 1.0, detailAO);

                    float dmPeakPre = max(dmCol.r, max(dmCol.g, dmCol.b));
                    if (dmPeakPre > 0.68)
                    {
                        float targetPeak = 0.68 + (dmPeakPre - 0.68) / (1.0 + (dmPeakPre - 0.68) * 2.8);
                        dmCol *= (targetPeak / dmPeakPre);
                    }

                    float previewLift = saturate(_PreviewLift);
                    if (previewLift > 0.001)
                    {
                        float dmV = max(dmCol.r, max(dmCol.g, dmCol.b));
                        if (dmV > 0.001)
                        {
                            float dmVLifted = pow(dmV, lerp(1.0, 0.68, previewLift));
                            dmCol *= (dmVLifted / dmV);
                        }
                    }

                    float starIntensity = max(_StarParamsA.x, 0.0);
                    float starDensity = max(_StarParamsA.y, 0.0);
                    if (starIntensity > 0.001 && starDensity > 0.001)
                    {
                        float starSize = clamp(_StarParamsA.z, 0.4, 2.5);
                        float starOccStr = max(_StarParamsB.x, 0.0);
                        float starTwinkle = max(_StarParamsB.y, 0.0);
                        float starDrift = max(_StarParamsB.z, 0.0);

                        float2 starFluidOff = sA * 0.22 + hillGrad * 0.095 + hillCurl * 0.085 + float2(sin(dmT * 0.55 + hillGrad.y * 4.0), cos(dmT * 0.48 - hillGrad.x * 4.0)) * 0.025;
                        float2 starDriftOff = float2(-0.62, 0.785) * (t * starDrift * 0.01) + starFluidOff;

                        fixed3 stCoreCol = fixed3(0.0, 0.0, 0.0);
                        float stCoreAlpha = 0.0;
                        fixed3 stHaloCol = fixed3(0.0, 0.0, 0.0);

                        if (_ProjectionMode > 0.5)
                        {
                            float2 sUV = RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * dmScale + _GlobalTextureOffset.xy + starDriftOff;
                            float2 ddxS = RotateUV90CW(uvDdx, _GlobalTextureRotation) * dmScale;
                            float2 ddyS = RotateUV90CW(uvDdy, _GlobalTextureRotation) * dmScale;
                            float pxS = ComputeStarPxFootprint(ddxS, ddyS);
                            EvalDarkMatterStarsPlane(sUV, pxS, starDensity, starSize, starTwinkle, t, stCoreCol, stCoreAlpha, stHaloCol);
                        }
                        else
                        {
                            float wU = 1.0 - surfWY;

                            if (wU > 0.01)
                            {
                                float2 sUVu = RotateUV90CW(starArchPos * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + starDriftOff;
                                float2 ddxU = RotateUV90CW(stArchDdx * dmScale, _GlobalTextureRotation);
                                float2 ddyU = RotateUV90CW(stArchDdy * dmScale, _GlobalTextureRotation);
                                float pxU = ComputeStarPxFootprint(ddxU, ddyU);
                                fixed3 cU, hU;
                                float aU;
                                EvalDarkMatterStarsPlane(sUVu, pxU, starDensity, starSize, starTwinkle, t, cU, aU, hU);
                                stCoreCol = max(stCoreCol, cU * wU);
                                stCoreAlpha = max(stCoreAlpha, aU * wU);
                                stHaloCol = min(fixed3(0.50, 0.52, 0.60), stHaloCol + hU * wU);
                            }
                            if (surfWY > 0.01)
                            {
                                float2 sUVy = RotateUV90CW(starYPos * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + starDriftOff;
                                float2 ddxY = RotateUV90CW(stYDdx * dmScale, _GlobalTextureRotation);
                                float2 ddyY = RotateUV90CW(stYDdy * dmScale, _GlobalTextureRotation);
                                float pxY = ComputeStarPxFootprint(ddxY, ddyY);
                                fixed3 cY, hY;
                                float aY;
                                EvalDarkMatterStarsPlane(sUVy, pxY, starDensity, starSize, starTwinkle, t, cY, aY, hY);
                                stCoreCol = max(stCoreCol, cY * surfWY);
                                stCoreAlpha = max(stCoreAlpha, aY * surfWY);
                                stHaloCol = min(fixed3(0.50, 0.52, 0.60), stHaloCol + hY * surfWY);
                            }
                        }

                        float matterDensity = saturate(shaped * 0.90 + energyVein * 0.60);
                        float matterOcclusion = smoothstep(0.14, 0.88, matterDensity);
                        float veinOcclusion = saturate(energyVein * 1.25);
                        float combinedOcc = saturate(max(matterOcclusion * 0.82, veinOcclusion * 0.94));
                        float starVisibility = lerp(1.0, 1.0 - combinedOcc, saturate(starOccStr)) * lerp(0.65, 1.0, detailAO);

                        fixed3 starVisCol = stCoreCol * (starVisibility * starIntensity * 0.85);
                        fixed3 starVisHalo = stHaloCol * (starVisibility * starIntensity * 0.72);
                        if (_Mode8CustomPalette > 0.5)
                        {
                            starVisCol *= fixed3(1.0, 0.94, 0.80);
                            starVisHalo *= fixed3(1.0, 0.86, 0.62);
                        }
                        fixed3 headroom = saturate(1.18 - dmCol * 0.52);
                        dmCol += starVisCol * headroom + starVisHalo * (headroom * 0.65);
                    }

                    float gDensity = max(_GlitterParamsA.x, 0.0);
                    float gSize = clamp(_GlitterParamsA.y, 0.2, 2.5);
                    float gSpeed = max(_GlitterParamsA.z, 0.0);
                    float gDeform = max(_GlitterParamsA.w, 0.0);
                    float gTwinkInt = max(_GlitterParamsB.x, 0.0);
                    float gTwinkSpd = max(_GlitterParamsB.y, 0.0);

                    if (_SparkleIntensity > 0.001 && gDensity > 0.001)
                    {
                        float rCurve = pow(reactT, 1.65);
                        float densMult = lerp(1.0, max(_GlitterReactiveParams.x, 1.0), rCurve);
                        float sizeMultR = lerp(1.0, max(_GlitterReactiveParams.y, 0.5), reactT * reactT) * gSize;
                        float brightMultR = lerp(1.0, max(_GlitterReactiveParams.z, 0.0), rCurve);
                        float stretchMultR = lerp(1.0, max(_GlitterReactiveParams.w, 0.5), rCurve);

                        float redHaloParam = max(_GlitterHaloParams.x, 0.0);
                        float magHaloParam = max(_GlitterHaloParams.y, 0.0);
                        float redHaloRad = max(_GlitterHaloParams.z, 1.0);
                        float magHaloRad = max(_GlitterHaloParams.w, 1.0);
                        float halosOn = (redHaloParam > 0.001 || magHaloParam > 0.001) ? 1.0 : 0.0;

                        float flowMag = saturate(length(hillGrad) * 1.15);
                        float streamBand = 1.0 - abs(b1.r * 2.0 - 1.0);
                        float streamMask = saturate(flowMag * 0.55 + streamBand * 0.45 + (b2.a - 0.5) * 0.25);
                        float clusterRaw = lerp(0.18, 1.48, smoothstep(0.24, 0.76, streamMask));
                        float clusterW = lerp(1.0, clusterRaw, smoothstep(0.0, 0.75, reactT));

                        float2 localVel = _ScrollParams.xy + float2(0.06, 0.03) + hillGrad * 0.18 + hillCurl * 0.14;
                        float flowAng = atan2(localVel.y, localVel.x);

                        float gTurb = smoothstep(0.22, 0.85, dA * 0.75 + fB.r * 0.25);
                        float bD1 = lerp(0.036, 0.27, rCurve);
                        float bD2 = lerp(0.010, 0.24, rCurve);
                        float bD3 = lerp(0.000, 0.21, smoothstep(0.12, 1.0, reactT));
                        float gDens1 = saturate(bD1 * densMult * clusterW * gDensity);
                        float gDens2 = saturate(bD2 * densMult * clusterW * gDensity);
                        float gDens3 = saturate(bD3 * densMult * clusterW * gDensity);

                        float2 gDef = (hillGrad * 0.055 + hillCurl * 0.050) * gDeform;
                        float2 gFlowBase = (sA * 0.55 + float2(-0.012, 0.020) * dmT) * gSpeed;

                        float redHaloStr = lerp(0.05, 1.00, rCurve) * redHaloParam;
                        float magHaloStr = pow(reactT, 1.95) * magHaloParam;
                        float haloRadMult = lerp(0.50, 1.00, pow(reactT, 0.78));

                        float gb1, gc1, gg1, gi1, go1, ghu1, gdp1;
                        float gb2, gc2, gg2, gi2, go2, ghu2, gdp2;
                        float gb3, gc3, gg3, gi3, go3, ghu3, gdp3;
                        EvalDarkMatterGlitter(dmUV + gDef + gFlowBase * 0.85, 56.0, gDens1, t, 4.3, 0.155, sizeMultR, brightMultR, stretchMultR, flowAng, gTwinkInt, gTwinkSpd, gTurb, redHaloRad, magHaloRad, haloRadMult, halosOn, gb1, gc1, gg1, gi1, go1, ghu1, gdp1);
                        EvalDarkMatterGlitter(dmUV + float2(0.41, 0.23) + gDef * 1.10 + gFlowBase * 1.04, 39.0, gDens2, t, 6.7, 0.145, sizeMultR, brightMultR, stretchMultR, flowAng, gTwinkInt, gTwinkSpd, gTurb, redHaloRad, magHaloRad, haloRadMult, halosOn, gb2, gc2, gg2, gi2, go2, ghu2, gdp2);
                        EvalDarkMatterGlitter(dmUV + float2(0.73, 0.61) + gDef * 1.25 + gFlowBase * 1.22, 24.0, gDens3, t, 9.2, 0.125, sizeMultR, brightMultR, stretchMultR, flowAng, gTwinkInt, gTwinkSpd, gTurb, redHaloRad, magHaloRad, haloRadMult, halosOn, gb3, gc3, gg3, gi3, go3, ghu3, gdp3);

                        if (halosOn > 0.5)
                        {
                            float rawInner = (gi1 * 0.75 + gi2 * 0.90 + gi3 * 1.05) * redHaloStr * _SparkleIntensity;
                            float rawOuter = (go1 * 0.65 + go2 * 0.85 + go3 * 1.00) * magHaloStr * _SparkleIntensity;
                            float innerMix = 1.0 - exp(-rawInner * 0.85);
                            float outerMix = 1.0 - exp(-rawOuter * 0.78);

                            dmCol = lerp(dmCol, _GlitterMagentaHaloColor.rgb, outerMix * 0.50);
                            dmCol += _GlitterMagentaHaloColor.rgb * (outerMix * 0.16);
                            dmCol = lerp(dmCol, _GlitterRedHaloColor.rgb, innerMix * 0.60);
                            dmCol += _GlitterRedHaloColor.rgb * (innerMix * 0.22);
                        }

                        fixed3 coreCol = _GlitterCoreColor.rgb;
                        fixed3 bodyCol = _GlitterBodyColor.rgb;
                        fixed3 amberGold = lerp(bodyCol, coreCol, 0.62);
                        fixed3 glintCol = lerp(coreCol, fixed3(1.0, 1.0, 1.0), 0.70);

                        float totalBody = saturate((gb1 * 1.15 + gb2 * 1.22 + gb3 * 1.28) * _SparkleIntensity);
                        float totalCore = saturate(max(gc1, max(gc2, gc3)) * _SparkleIntensity);
                        float totalGlint = saturate(max(gg1, max(gg2, gg3)) * _SparkleIntensity);

                        float wSum = max(0.001, gb1 + gb2 + gb3);
                        float avgHue = saturate((gb1 * ghu1 + gb2 * ghu2 + gb3 * ghu3) / wSum);
                        float avgDepth = saturate((gb1 * gdp1 + gb2 * gdp2 + gb3 * gdp3) / wSum);

                        fixed3 metalBody = lerp(bodyCol, amberGold, avgHue);
                        metalBody = lerp(metalBody, bodyCol * 0.85, avgDepth * gTurb * 0.42);

                        dmCol = lerp(dmCol, metalBody, totalBody);
                        dmCol = lerp(dmCol, coreCol, saturate(totalCore * 0.88));
                        dmCol = lerp(dmCol, glintCol, saturate(totalGlint * 0.85));
                    }

                    float emitScale = lerp(lerp(0.84, 0.82, _InRaid), 1.24, previewLift) * max(_VeinIntensity, 0.1);
                    paintAlbedo = lerp(paintAlbedo, dmCol * 0.09, dmL1Mask);
                    paintEmission = lerp(paintEmission, dmCol * emitScale, dmL1Mask);
                    paintMetallic = lerp(paintMetallic, 0.08, dmL1Mask);
                    paintSmooth = lerp(paintSmooth, 0.84, dmL1Mask);
                    customSpecWeight = dmL1Mask;
                    float coatEdge = pow(1.0 - ndotv, 3.0);
                    if (_Mode8CustomPalette > 0.5)
                        customSpecColor = lerp(_MasteryColorDeep.rgb * 0.8 + fixed3(0.075, 0.038, 0.022), _FresnelColor.rgb * 0.22 + saturate(dmCol) * 0.10, coatEdge);
                    else
                        customSpecColor = lerp(fixed3(0.055, 0.045, 0.105), fixed3(0.16, 0.13, 0.28) + saturate(dmCol) * 0.10, coatEdge);
                }

                if (dmL2Mask > 0.001)
                {
                    texAlpha = lerp(texAlpha, 1.0, dmL2Mask);
                    float l2Scale = clamp(_GlobalTextureScale * _Layer2Tiling.x, 0.35, 3.0);

                    float hVal = 0.5;
                    float3 gradLocal = float3(0.0, 0.0, 0.0);
                    float l2AO = 1.0;
                    if (_Layer2UseTex > 0.5)
                    {
                        SampleDarkMatterL2Relief(_Layer2Tex, IN.localPos, localNormal, l2Scale, dmT, hVal, gradLocal, l2AO);
                    }

                    float3 N = localNormal;
                    float3 Traw = IN.localTangent.xyz - N * dot(IN.localTangent.xyz, N);
                    float tLenSq = dot(Traw, Traw);
                    float3 fallbackAxis = (abs(N.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                    float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, N));
                    float3 B = cross(N, T) * IN.localTangent.w;

                    float2 l2Bump = clamp(float2(-dot(gradLocal, T), -dot(gradLocal, B)) * 0.94, float2(-0.88, -0.88), float2(0.88, 0.88));

                    float foldCrest = smoothstep(0.18, 0.78, hVal);
                    float aoShade = lerp(0.70, 1.0, l2AO);
                    fixed3 l2Base = (_Mode8CustomPalette > 0.5)
                        ? max(_Layer2Color.rgb, fixed3(0.08, 0.06, 0.055))
                        : max(_Layer2Color.rgb, fixed3(0.114, 0.124, 0.145));
                    fixed3 l2Albedo = l2Base * lerp(0.78, 1.34, foldCrest) * aoShade;
                    float l2Smooth = lerp(0.76, 0.91, foldCrest) * lerp(0.88, 1.0, l2AO);
                    float l2Metal = lerp(0.18, 0.32, foldCrest);
                    float l2Rim = pow(1.0 - ndotv, 3.6);
                    fixed3 l2Spec = (_Mode8CustomPalette > 0.5)
                        ? (lerp(fixed3(0.18, 0.15, 0.13), fixed3(0.46, 0.39, 0.34), foldCrest) + _L2EmberColor.rgb * (0.11 * l2Rim)) * aoShade * lerp(0.78, 1.0, detailAO)
                        : (lerp(fixed3(0.16, 0.17, 0.21), fixed3(0.44, 0.46, 0.52), foldCrest) + fixed3(0.045, 0.030, 0.095) * l2Rim) * aoShade * lerp(0.78, 1.0, detailAO);
                    fixed3 l2PreviewFill = l2Albedo * (0.24 * saturate(_PreviewLift));
                    fixed3 l2EmberEmit = fixed3(0.0, 0.0, 0.0);
                    if (_L2EmberStrength > 0.001)
                    {
                        float l2ReactT = saturate(_ReactiveLevel * 0.5);
                        float creviceAO = saturate((0.88 - l2AO) / 0.52);
                        float creviceLow = 1.0 - smoothstep(0.08, 0.42, hVal);
                        float creviceMask = pow(saturate(creviceAO * 0.65 + creviceLow * 0.55), 1.85);
                        float emberPulse = 0.86 + 0.14 * sin(_Time.y * 2.1 + hVal * 11.0 + IN.localPos.z * 9.0);
                        float emberReact = lerp(0.12, 1.45, pow(l2ReactT, 1.25));
                        float emberAmt = creviceMask * emberReact * emberPulse * _L2EmberStrength;
                        fixed3 deepEmber = _L2EmberColor.rgb * 0.72;
                        fixed3 hotEmber = lerp(_L2EmberColor.rgb, _VeinColor.rgb, saturate(creviceMask * 0.65 + l2ReactT * 0.35));
                        l2EmberEmit = lerp(deepEmber, hotEmber, saturate(creviceMask * 1.15)) * emberAmt;
                        l2EmberEmit *= lerp(lerp(0.88, 0.85, _InRaid), 1.18, saturate(_PreviewLift));
                    }

                    paintAlbedo = lerp(paintAlbedo, l2Albedo, dmL2Mask);
                    paintEmission = lerp(paintEmission, l2PreviewFill + l2EmberEmit, dmL2Mask);
                    paintMetallic = lerp(paintMetallic, l2Metal, dmL2Mask);
                    paintSmooth = lerp(paintSmooth, l2Smooth, dmL2Mask);
                    customSpecWeight = max(customSpecWeight, dmL2Mask);
                    customMetalMask = max(customMetalMask, dmL2Mask * l2Metal);
                    customSpecColor = lerp(customSpecColor, l2Spec, dmL2Mask);
                    procBumpTS = lerp(procBumpTS, l2Bump, dmL2Mask);
                    procBumpWeight = max(procBumpWeight, dmL2Mask);
                }

                s.texAlpha = texAlpha;
                s.paintAlbedo = paintAlbedo;
                s.paintEmission = paintEmission;
                s.paintMetallic = paintMetallic;
                s.paintSmooth = paintSmooth;
                s.customSpecWeight = customSpecWeight;
                s.customMetalMask = customMetalMask;
                s.customSpecColor = customSpecColor;
                s.procBumpTS = procBumpTS;
                s.procBumpWeight = procBumpWeight;
            }

            s.extraGlossOverride = mode8L2Mask * 0.85;
            s.normalKeepTarget = 0.78;
            s.normalKeepBlend = mode8L2Mask;
            s.studioEnvScale = lerp(1.0, 1.32, mode8L2Mask);
            s.studioEnvDamp = lerp(1.0, 0.46, mode8L1Mask);
            s.raidReflectorMin = mode8L2Mask * 0.90;

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
