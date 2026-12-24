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
        _GlobalTextureRotation ("User Texture Rotation (0-3 x 90 CW)", Float) = 0
        _GlobalTextureOffset ("User Texture Offset (XY)", Vector) = (0, 0, 0, 0)

        [Header(Layer 1 Primary)]
        _Layer1Color ("Layer 1 Color", Color) = (0.35, 0.12, 0.65, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Texture", Float) = 0
        _Layer1TexStrength ("Layer 1 Texture Strength", Range(0, 1)) = 1.0
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1, 1, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.45
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.65
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2 Secondary)]
        _Layer2Color ("Layer 2 Color", Color) = (0.16, 0.16, 0.20, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Texture", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1.0
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1, 1, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.65
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.55
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3 Accent)]
        _Layer3Color ("Layer 3 Color", Color) = (0.15, 0.85, 0.98, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Texture", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1.0
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.85
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.82
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery FX)]
        _MasteryMode ("0=Standard 1=DarkMatter 2=Polyatomic 3=MasteryMetal 4=Timascus 5=HarmonicBreach 6=GlossMatte 7=PlatinumRelief 8=DarkMatterBO6", Float) = 0
        _WeaponLengthAxis ("Weapon Length Axis (XYZ/HalfLen, W=Center/HalfLen)", Vector) = (0, 0, 2.5, 0)
        _TriplanarWrapOffsets ("Auto Arch Wrap Params (XYZ=cx,cz,R)", Vector) = (0, 0, 0, 0)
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
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0
        _InRaid ("Active Raid Lighting Calibration (0=Preview/Hideout 1=Raid)", Range(0, 1)) = 0
        _PreviewLift ("Preview/Hideout Brightness Calibration (0=Menu/Raid 1=Editor)", Range(0, 1)) = 0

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
        _StickerDir0 ("Sticker 0 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir1 ("Sticker 1 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir2 ("Sticker 2 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir3 ("Sticker 3 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir4 ("Sticker 4 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir5 ("Sticker 5 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir6 ("Sticker 6 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
        _StickerDir7 ("Sticker 7 Dir (XYZ) + Signed Opacity (W, <0=Mirror)", Vector) = (1, 0, 0, 0.92)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        LOD 300

        CGPROGRAM
        #pragma surface surf StandardSpecular vertex:vert nolightmap nodynlightmap nometa nofog
        #pragma skip_variants POINT_COOKIE DIRECTIONAL_COOKIE LIGHTMAP_ON DIRLIGHTMAP_COMBINED DYNAMICLIGHTMAP_ON FOG_LINEAR FOG_EXP FOG_EXP2
        #pragma target 4.0
        #include "UnityCG.cginc"
        #include "UnityStandardUtils.cginc"

        struct Input
        {
            float2 uv_MainTex;
            float3 localPos;
            float3 localNormal;
            float4 localTangent;
            float3 localViewDir;
            float3 worldNormal;
            float3 worldRefl;
            INTERNAL_DATA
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
        half _GlobalTextureRotation;
        float4 _GlobalTextureOffset;

        float4x4 _AttachmentToWeaponMatrix;

        fixed4 _Layer1Color;
        sampler2D _Layer1Tex;
        half _Layer1UseTex;
        half _Layer1TexStrength;
        float4 _Layer1Tiling;
        half _Layer1Metallic;
        half _Layer1Smoothness;
        fixed4 _Layer1Emission;
        half _Layer1EmissionIntensity;

        fixed4 _Layer2Color;
        sampler2D _Layer2Tex;
        half _Layer2UseTex;
        half _Layer2TexStrength;
        float4 _Layer2Tiling;
        half _Layer2Metallic;
        half _Layer2Smoothness;
        fixed4 _Layer2Emission;
        half _Layer2EmissionIntensity;

        fixed4 _Layer3Color;
        sampler2D _Layer3Tex;
        half _Layer3UseTex;
        half _Layer3TexStrength;
        float4 _Layer3Tiling;
        half _Layer3Metallic;
        half _Layer3Smoothness;
        fixed4 _Layer3Emission;
        half _Layer3EmissionIntensity;

        half _MasteryMode;
        float4 _WeaponLengthAxis;
        float4 _TriplanarWrapOffsets;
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
        half _ReactiveLevel;
        half _StudioReflection;
        half _InRaid;
        half _PreviewLift;
        float4 _MasteryRaidSky;
        float4 _MasteryRaidSunDir;

        half _StickerCount;
        UNITY_DECLARE_TEX2D(_StickerTex0);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex1);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex2);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex3);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex4);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex5);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex6);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_StickerTex7);
        float4x4 _StickerMatrix0;
        float4x4 _StickerMatrix1;
        float4x4 _StickerMatrix2;
        float4x4 _StickerMatrix3;
        float4x4 _StickerMatrix4;
        float4x4 _StickerMatrix5;
        float4x4 _StickerMatrix6;
        float4x4 _StickerMatrix7;
        float4 _StickerDir0;
        float4 _StickerDir1;
        float4 _StickerDir2;
        float4 _StickerDir3;
        float4 _StickerDir4;
        float4 _StickerDir5;
        float4 _StickerDir6;
        float4 _StickerDir7;

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 objViewDir = ObjSpaceViewDir(v.vertex);

            if (_UseWeaponSpace > 0.5)
            {
                o.localPos = mul(_AttachmentToWeaponMatrix, float4(v.vertex.xyz, 1.0)).xyz;
                o.localNormal = normalize(mul((float3x3)_AttachmentToWeaponMatrix, v.normal));
                float3 rawTan = mul((float3x3)_AttachmentToWeaponMatrix, v.tangent.xyz);
                float tanLenSq = dot(rawTan, rawTan);
                float3 safeTan = (tanLenSq > 1e-6) ? (rawTan * rsqrt(tanLenSq)) : float3(1.0, 0.0, 0.0);
                o.localTangent = float4(safeTan, v.tangent.w >= 0.0 ? 1.0 : -1.0);
                o.localViewDir = normalize(mul((float3x3)_AttachmentToWeaponMatrix, objViewDir));
            }
            else
            {
                o.localPos = v.vertex.xyz;
                o.localNormal = normalize(v.normal);
                float tanLenSq = dot(v.tangent.xyz, v.tangent.xyz);
                float3 safeTan = (tanLenSq > 1e-6) ? (v.tangent.xyz * rsqrt(tanLenSq)) : float3(1.0, 0.0, 0.0);
                o.localTangent = float4(safeTan, v.tangent.w >= 0.0 ? 1.0 : -1.0);
                o.localViewDir = normalize(objViewDir);
            }
        }

        float3 ComputeTriplanarWeights(float3 normal)
        {
            float3 w = pow(abs(normal), 4.0);
            return w / max(w.x + w.y + w.z, 0.0001);
        }

        float2 RotateUV90CW(float2 uv, half steps)
        {
            if (steps > 2.5)
                return float2(uv.y, -uv.x);
            if (steps > 1.5)
                return float2(-uv.x, -uv.y);
            if (steps > 0.5)
                return float2(-uv.y, uv.x);
            return uv;
        }

        float2 RotateGrad90CCW(float2 g, half steps)
        {
            if (steps > 2.5)
                return float2(-g.y, g.x);
            if (steps > 1.5)
                return float2(-g.x, -g.y);
            if (steps > 0.5)
                return float2(g.y, -g.x);
            return g;
        }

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
                float archR = (_TriplanarWrapOffsets.z > 0.001) ? _TriplanarWrapOffsets.z : 0.032;
                float dx = pos.x - _TriplanarWrapOffsets.x;
                float dz = pos.z - _TriplanarWrapOffsets.y;
                float archV = (dz >= 0.0)
                    ? (archR * atan2(dx, max(dz, 1e-5)))
                    : ((dx < 0.0) ? (-archR * 1.5707963 + dz) : (archR * 1.5707963 - dz));
                float3 tArch = (dz >= 0.0)
                    ? (float3(dz, 0.0, -dx) * rsqrt(max(dx * dx + dz * dz, 1e-8)))
                    : ((dx < 0.0) ? float3(0.0, 0.0, 1.0) : float3(0.0, 0.0, -1.0));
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

        fixed4 SampleTriplanar(sampler2D tex, float3 pos, float3 triW, float2 scale, float2 offset)
        {
            float2 uvX = RotateUV90CW(pos.zy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
            float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
            float2 uvZ = RotateUV90CW(pos.xy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
            fixed4 cX = tex2D(tex, uvX);
            fixed4 cY = tex2D(tex, uvY);
            fixed4 cZ = tex2D(tex, uvZ);
            return cX * triW.x + cY * triW.y + cZ * triW.z;
        }

        fixed4 SampleArchWrap(sampler2D tex, float3 pos, float3 localNormal, float2 scale, float2 offset)
        {
            float archR = (_TriplanarWrapOffsets.z > 0.001) ? _TriplanarWrapOffsets.z : 0.032;
            float dx = pos.x - _TriplanarWrapOffsets.x;
            float dz = pos.z - _TriplanarWrapOffsets.y;
            float archV = (dz >= 0.0)
                ? (archR * atan2(dx, max(dz, 1e-5)))
                : ((dx < 0.0) ? (-archR * 1.5707963 + dz) : (archR * 1.5707963 - dz));
            float2 uvU = RotateUV90CW(float2(archV, pos.y) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
            float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
            float wY = smoothstep(0.68, 0.92, abs(localNormal.y));
            return lerp(tex2D(tex, uvU), tex2D(tex, uvY), wY);
        }

        fixed4 SampleLayerTex(sampler2D tex, float2 uv, float3 pos, float3 localNormal, float2 layerTiling)
        {
            fixed4 result;
            if (_ProjectionMode > 0.5)
            {
                result = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy);
            }
            else
            {
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                result = SampleArchWrap(tex, pos, localNormal, scale, float2(0.0, 0.0));
            }
            return result;
        }

        float2 Hash22(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.xx + p3.yz) * p3.zy);
        }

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

            // Scale drift proportionally with doubled nebFreq so physical cloud speed matches ~0.24 setting.
            float3 drift = float3(-0.72, 0.42, 0.55) * (time * speed * 0.42);
            float3 q = pos * nebFreq * float3(0.88, 1.50, 1.12) + drift + fluidWarp3D;

            // Low-freq independent fields reused for both soft domain warp and decoupled 45/35/20 hue zones.
            float w1 = NebulaNoise3D(q * 0.62 + float3(1.7, 3.1, 0.9) + drift * 0.50);
            float w2 = NebulaNoise3D(q * 0.76 + float3(6.3, 1.9, 4.7) - drift * 0.38);
            float3 warp = float3(w1 - 0.5, w2 - 0.5, (w1 - w2) * 0.65) * 1.05;
            float3 qw = q + warp;

            // 3-octave FBM: broad clouds + medium variety + fine fibrous wisps.
            float o1 = NebulaNoise3D(qw);
            float o2 = NebulaNoise3D(qw * 2.15 + float3(11.3, 4.7, 7.1) + drift * 0.30);
            float o3 = NebulaNoise3D(qw * 4.45 + float3(3.9, 17.2, 13.4) - drift * 0.35);
            float fbmBroad = o1 * 0.50 + o2 * 0.34 + o3 * 0.16;
            float fineFibers = pow(saturate(1.0 - abs((o2 * 0.60 + o3 * 0.40) * 2.0 - 1.0)), 2.2) * smoothstep(0.28, 0.72, o1);
            float rawCloud = saturate(fbmBroad * 0.84 + fineFibers * 0.30);

            // ~40-60% coverage at density=1.0 while keeping dark gaps clean; density slider shifts threshold smoothly.
            float dClamped = clamp(densityParam, 0.0, 2.0);
            float dBias = (dClamped - 1.0) * 0.24;
            float lo = clamp(0.32 - dBias, 0.05, 0.72);
            float hi = clamp(0.80 - dBias * 0.65, lo + 0.24, 0.97);
            float cloudMask = smoothstep(lo, hi, rawCloud);
            float wispyEdge = pow(saturate(1.0 - abs(fbmBroad * 2.0 - 1.02)), 2.4) * smoothstep(0.24, 0.68, o3) * smoothstep(lo - 0.10, lo + 0.22, rawCloud);
            nebDensityOut = saturate(cloudMask * 0.85 + wispyEdge * 0.35) * saturate(dClamped * 4.0);

            // Independent smooth hue transitions (~55% Blue, ~30% Lavender, ~15% Rose), keeping BO6 blue dominance.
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
            // Sharp triplanar weights keep baked creases crisp on curved scopes/grips without 45-deg ghosting.
            float3 tw = pow(abs(localN), 6.0);
            tw /= max(tw.x + tw.y + tw.z, 1e-5);

            float2 sc = float2(scale * 5.2, scale * 5.2);
            float2 uvX = RotateUV90CW(pos.zy * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
            float2 uvY = RotateUV90CW(pos.xz * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
            float2 uvZ = RotateUV90CW(pos.xy * sc, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

            // Dual-phase multi-directional curl flow advection: folds slowly roll, flatten, and re-form organically.
            float ph0 = frac(time * 0.085);
            float ph1 = frac(time * 0.085 + 0.5);
            float phBlend = smoothstep(0.0, 1.0, abs(2.0 * ph0 - 1.0));
            // Variance compensation keeps crease depth & sharpness constant across mid-cycle crossfades.
            float phaseComp = rsqrt(max(0.50, 1.0 - 2.0 * phBlend * (1.0 - phBlend) * 0.88));
            float p0 = ph0 - 0.5;
            float p1 = ph1 - 0.5;

            float2 fX = float2(sin(uvX.y * 6.2831853 + 0.7) * 0.18 + cos(uvX.x * 3.14159) * 0.09,
                               cos(uvX.x * 6.2831853 - 1.1) * 0.18 - sin(uvX.y * 3.14159) * 0.09);
            float2 fY = float2(sin(uvY.y * 6.2831853 + 0.7) * 0.18 + cos(uvY.x * 3.14159) * 0.09,
                               cos(uvY.x * 6.2831853 - 1.1) * 0.18 - sin(uvY.y * 3.14159) * 0.09);
            float2 fZ = float2(sin(uvZ.y * 6.2831853 + 0.7) * 0.18 + cos(uvZ.x * 3.14159) * 0.09,
                               cos(uvZ.x * 6.2831853 - 1.1) * 0.18 - sin(uvZ.y * 3.14159) * 0.09);

            float2 phShift = float2(0.37, 0.61);
            fixed4 sX = lerp(tex2D(tex, uvX - fX * p0), tex2D(tex, uvX + phShift - fX * p1), phBlend);
            fixed4 sY = lerp(tex2D(tex, uvY - fY * p0), tex2D(tex, uvY + phShift - fY * p1), phBlend);
            fixed4 sZ = lerp(tex2D(tex, uvZ - fZ * p0), tex2D(tex, uvZ + phShift - fZ * p1), phBlend);

            float rawH = sX.r * tw.x + sY.r * tw.y + sZ.r * tw.z;
            heightOut = saturate(0.5 + (rawH - 0.5) * phaseComp);
            aoOut = sX.a * tw.x + sY.a * tw.y + sZ.a * tw.z;

            // PNG v increases downward while Unity uv.y increases upward, matching SampleReliefMap convention.
            float2 gX = RotateGrad90CCW(float2(sX.g * 2.0 - 1.0, -(sX.b * 2.0 - 1.0)), _GlobalTextureRotation);
            float2 gY = RotateGrad90CCW(float2(sY.g * 2.0 - 1.0, -(sY.b * 2.0 - 1.0)), _GlobalTextureRotation);
            float2 gZ = RotateGrad90CCW(float2(sZ.g * 2.0 - 1.0, -(sZ.b * 2.0 - 1.0)), _GlobalTextureRotation);

            gradLocalOut = (float3(0.0, gX.y, gX.x) * tw.x
                          + float3(gY.x, 0.0, gY.y) * tw.y
                          + float3(gZ.x, gZ.y, 0.0) * tw.z) * phaseComp;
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

                    // Stable individual reactivity threshold with smooth fade-in (no layout regeneration).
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
                            // Shape class: 35% compact angular, 50% elongated (2:1-3:1 at R=2), 15% slim streak (3:1-4:1 at R=2)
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

                            // Elongated strokes align smoothly along instantaneous flow; compact flakes rotate slowly.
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

                            // 70% small (0.5-0.9), 25% medium (0.9-1.3), 5% large (1.3-1.8)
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

                            // Individual smooth twinkling (0.8-2.5s period, 30-60% amplitude) + rare facet glint flashes.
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

                            // Dual-tier halo echoing particle elongation softly, clamped safely inside 3x3 cells.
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

        fixed4 SampleDMFluid(sampler2D tex, float2 uv, float3 pos, float3 triW, float2 scale, float2 offset)
        {
            fixed4 res;
            if (_ProjectionMode > 0.5)
                res = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * scale + _GlobalTextureOffset.xy + offset);
            else
                res = SampleTriplanar(tex, pos, triW, scale, offset);
            return res;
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
                w1 = (_FallbackLayer >= 0.5 && _FallbackLayer < 1.5) ? 1.0 : 0.0;
                w2 = (_FallbackLayer >= 1.5 && _FallbackLayer < 2.5) ? 1.0 : 0.0;
                w3 = (_FallbackLayer >= 2.5) ? 1.0 : 0.0;
                stockW = (_FallbackLayer < 0.5) ? 1.0 : 0.0;
            }
        }

        float2 ComputeStickerUV(float3 proj, float3 localNormal, float4 dirOpacity)
        {
            float dirLenSq = dot(dirOpacity.xyz, dirOpacity.xyz);
            float3 safeDir = (dirLenSq > 0.0001) ? (dirOpacity.xyz * rsqrt(dirLenSq)) : float3(1.0, 0.0, 0.0);
            float ndotd = dot(localNormal, safeDir);
            float mirror = step(dirOpacity.w, -0.0001);
            float flipU = mirror * step(ndotd, 0.0);
            return float2(lerp(proj.x, 1.0 - proj.x, flipU), proj.y);
        }

        void ApplyProjectedSticker(
            fixed4 stickerSample,
            float2 uv,
            float3 proj,
            float3 localNormal,
            float4 dirOpacity,
            float detailAO,
            inout fixed3 albedo,
            inout fixed3 emission,
            inout float metallic,
            inout float smoothness,
            inout float customSpecWeight)
        {
            float inBounds = step(0.002, uv.x) * step(uv.x, 0.998) * step(0.002, uv.y) * step(uv.y, 0.998);
            float dirLenSq = dot(dirOpacity.xyz, dirOpacity.xyz);
            float3 safeDir = (dirLenSq > 0.0001) ? (dirOpacity.xyz * rsqrt(dirLenSq)) : float3(1.0, 0.0, 0.0);
            float ndotd = dot(localNormal, safeDir);
            float mirror = step(dirOpacity.w, -0.0001);
            float opacity = saturate(abs(dirOpacity.w));
            float effectiveDot = lerp(ndotd, abs(ndotd), mirror);
            float facing = smoothstep(0.08, 0.38, effectiveDot);
            float depthMask = 1.0 - smoothstep(0.80, 1.0, abs(proj.z));
            float alpha = saturate(stickerSample.a * opacity * inBounds * facing * depthMask);

            fixed3 stickerCol = stickerSample.rgb * lerp(0.65, 1.0, detailAO);
            albedo = lerp(albedo, stickerCol, alpha);
            emission = lerp(emission, fixed3(0.0, 0.0, 0.0), alpha);
            metallic = lerp(metallic, 0.04, alpha);
            smoothness = lerp(smoothness, 0.58, alpha);
            customSpecWeight *= (1.0 - alpha);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            fixed4 origTex = tex2D(_MainTex, IN.uv_MainTex);
            float3 origNormal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);

            // Compute screen-space derivatives outside varying branches for d3d11 safety.
            float2 uvDdx = ddx(IN.uv_MainTex);
            float2 uvDdy = ddy(IN.uv_MainTex);

            float origLum = dot(origTex.rgb, float3(0.299, 0.587, 0.114));
            float detailAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), _OriginalDetailStrength);

            float raidEnvBright = saturate(_MasteryRaidSky.a);
            float daySkyFactor = saturate(_MasteryRaidSunDir.w) * _InRaid;
            half3 raidSkyHue = lerp(half3(1.0, 1.0, 1.0), clamp(_MasteryRaidSky.rgb, half3(0.78, 0.78, 0.78), half3(1.18, 1.18, 1.18)), 0.35);
            float raidCavityAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), lerp(0.58, 0.76, daySkyFactor));

            float3 localNormal = normalize(IN.localNormal);
            float3 localView = normalize(IN.localViewDir);
            float3 starPosSurf = IN.localPos - localView * (_ParallaxDepth * max(_StarParamsA.w, 0.0));
            float3 spDdx = ddx(starPosSurf);
            float3 spDdy = ddy(starPosSurf);
            float3 triW = ComputeTriplanarWeights(localNormal);

            float w1, w2, w3, stockW;
            ComputeLayerWeights(IN.uv_MainTex, w1, w2, w3, stockW);

            fixed4 sample1 = (_Layer1UseTex > 0.5) ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos, localNormal, _Layer1Tiling.xy) : fixed4(1, 1, 1, 1);
            fixed4 sample2 = (_Layer2UseTex > 0.5) ? SampleLayerTex(_Layer2Tex, IN.uv_MainTex, IN.localPos, localNormal, _Layer2Tiling.xy) : fixed4(1, 1, 1, 1);
            fixed4 sample3 = (_Layer3UseTex > 0.5) ? SampleLayerTex(_Layer3Tex, IN.uv_MainTex, IN.localPos, localNormal, _Layer3Tiling.xy) : fixed4(1, 1, 1, 1);

            fixed3 col1 = _Layer1Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample1.rgb, _Layer1TexStrength);
            fixed3 col2 = _Layer2Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample2.rgb, _Layer2TexStrength);
            fixed3 col3 = _Layer3Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample3.rgb, _Layer3TexStrength);

            float paintSum = max(w1 + w2 + w3, 0.0001);
            float a1 = lerp(1.0, sample1.a, _Layer1TexStrength);
            float a2 = lerp(1.0, sample2.a, _Layer2TexStrength);
            float a3 = lerp(1.0, sample3.a, _Layer3TexStrength);
            float texAlpha = (a1 * w1 + a2 * w2 + a3 * w3) / paintSum;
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
            float mode3MetalSignal = 0.0;
            float customSpecWeight = 0.0;
            float customMetalMask = 0.0;
            fixed3 customSpecColor = fixed3(0.0, 0.0, 0.0);
            float2 procBumpTS = float2(0.0, 0.0);
            float procBumpWeight = 0.0;
            float mode7L1Mask = 0.0;
            float mode7L2Mask = 0.0;
            float mode7Patina = 0.0;
            float mode7PatternMask = 0.0;
            float mode7EdgeGroove = 0.0;
            fixed3 mode7DarkAlbedo = fixed3(0.0, 0.0, 0.0);
            float mode8L1Mask = 0.0;
            float mode8L2Mask = 0.0;

            if (_MasteryMode > 0.5 && masteryMask > 0.001)
            {
                float t = _Time.y;
                float2 baseScale = float2(1.0, 1.0) * _TriplanarScale * _GlobalTextureScale * 0.65;
                float3 viewOffset = localView * _ParallaxDepth;

                if (_MasteryMode < 1.5)
                {
                    // Mode 1: BO6 Dark Matter v3 - surface-anchored veins + deep multi-depth cosmic nebula and starfield
                    float3 surfacePos = IN.localPos - viewOffset * 0.12;
                    float3 parallaxPosA = IN.localPos - viewOffset * 1.15;
                    float3 parallaxPosB = IN.localPos - viewOffset * 2.0;
                    float3 starPosFar = IN.localPos - viewOffset * 2.8;

                    fixed4 nA = SampleTriplanar(_NoiseTex, parallaxPosA, triW, baseScale, _ScrollParams.xy * t);
                    float2 domainWarp = (nA.rg - 0.5) * 0.30;
                    fixed4 nB = SampleTriplanar(_NoiseTex, parallaxPosB, triW, baseScale * 1.35, _ScrollParams.zw * t + domainWarp);
                    fixed4 nPlasma = SampleTriplanar(_NoiseTex, surfacePos, triW, baseScale * 1.15, _ScrollParams.zw * (t * 0.75) + (nA.rg - 0.5) * 0.25);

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
                    // Mode 2: Polyatomic faceted crystal + recessed internal crystal refraction + glowing edges
                    fixed4 vSample = SampleTriplanar(_VeinTex, IN.localPos, triW, baseScale * 1.6, float2(0.0, 0.0));
                    fixed4 vInner = SampleTriplanar(_VeinTex, IN.localPos - viewOffset * 1.8, triW, baseScale * 1.35, float2(0.0, 0.0));
                    fixed4 nPulse = SampleTriplanar(_NoiseTex, IN.localPos - viewOffset * 0.8, triW, baseScale * 0.8, _ScrollParams.xy * (t * 0.35));

                    float facet = lerp(vSample.g, vInner.g, 0.62);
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
                else if (_MasteryMode < 3.5)
                {
                    // Mode 3: Clean Metallic / Anodized Sheen (never hijacks sliders or bleaches Albedo)
                    float rim = pow(1.0 - ndotv, max(_FresnelPower, 1.0)) * saturate(_FresnelIntensity * 0.35);
                    float baseMetal = saturate(paintMetallic);
                    float baseSmooth = saturate(paintSmooth);
                    float sheenScale = lerp(0.25, 1.0, baseSmooth);

                    fixed3 baseDielectric = unity_ColorSpaceDielectricSpec.rgb * lerp(0.10, 1.0, baseSmooth * baseSmooth);
                    fixed3 baseSpec = lerp(baseDielectric, paintAlbedo, baseMetal);
                    fixed3 sheenSpec = lerp(baseSpec, lerp(baseSpec, _FresnelColor.rgb * max(baseSpec, fixed3(0.08, 0.08, 0.08)), 0.65), saturate(rim * sheenScale));

                    customSpecWeight = masteryMask;
                    customSpecColor = sheenSpec;
                    customMetalMask = masteryMask * baseMetal;
                    mode3MetalSignal = masteryMask * step(0.5, baseMetal);
                }
                else if (_MasteryMode < 4.5)
                {
                    // Mode 4: Timascus / Damascus Parallax Metal
                    fixed3 midSample = (_Layer1UseTex > 0.5)
                        ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos - viewOffset * 0.65, localNormal, _Layer1Tiling.xy).rgb
                        : paintAlbedo;
                    fixed3 deepSample = (_Layer1UseTex > 0.5)
                        ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos - viewOffset * 1.45, localNormal, _Layer1Tiling.xy).rgb
                        : paintAlbedo;
                    fixed4 deepNoise = SampleTriplanar(_NoiseTex, IN.localPos - viewOffset * 1.7, triW, baseScale * 1.8, float2(0.0, 0.0));

                    float redMask = saturate((paintAlbedo.r - paintAlbedo.b) * 2.4);
                    float lum = dot(paintAlbedo, float3(0.299, 0.587, 0.114));
                    float grooveMask = 1.0 - smoothstep(0.06, 0.22, lum);
                    float irid = saturate(pow(1.0 - ndotv, 1.35) * 0.80 + (deepNoise.r - 0.5) * 0.45);

                    fixed3 underTint = lerp(_MasteryColorDeep.rgb, _MasteryColorMid.rgb, irid);
                    fixed3 underLayer = lerp(midSample, deepSample, 0.55) * lerp(fixed3(1.0, 1.0, 1.0), underTint * 2.2, 0.55);
                    underLayer += _MasteryColorHigh.rgb * (saturate(deepNoise.g * 0.9) * (1.0 - ndotv) * 0.30);

                    float surfacePin = saturate(redMask * 0.85 + grooveMask * 0.80 + 0.32);
                    fixed3 timascusCol = lerp(underLayer, paintAlbedo, surfacePin) + _FresnelColor.rgb * (fresnel * 0.28);

                    paintAlbedo = lerp(paintAlbedo, timascusCol, masteryMask);
                    paintMetallic = lerp(paintMetallic, max(paintMetallic, 0.94), masteryMask);
                    paintSmooth = lerp(paintSmooth, clamp(paintSmooth - grooveMask * 0.22 + redMask * 0.06 + (deepNoise.b - 0.5) * 0.10, 0.50, 0.96), masteryMask);
                }
                else if (_MasteryMode < 5.5)
                {
                    // Mode 5: Harmonic Breach - interlocking tech mosaic data map (or procedural fallback), crisp pure-white borders, glossy converging wave
                    float3 triSharp = pow(abs(localNormal), 10.0);
                    triSharp /= max(triSharp.x + triSharp.y + triSharp.z, 0.0001);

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
                            float2 uvX = RotateUV90CW(IN.localPos.zy * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                            float2 uvY = RotateUV90CW(IN.localPos.xz * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                            float2 uvZ = RotateUV90CW(IN.localPos.xy * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                            fixed4 segX = tex2D(_Layer1Tex, uvX);
                            fixed4 segY = tex2D(_Layer1Tex, uvY);
                            fixed4 segZ = tex2D(_Layer1Tex, uvZ);

                            borderMask = segX.b * triSharp.x + segY.b * triSharp.y + segZ.b * triSharp.z;
                            fixed4 domSeg = (triSharp.x >= triSharp.y && triSharp.x >= triSharp.z) ? segX : ((triSharp.y >= triSharp.z) ? segY : segZ);
                            domHash = domSeg.rg;
                            bevelShade = domSeg.a;
                        }

                        // Data map alpha holds bevel shading, not opacity.
                        texAlpha = lerp(texAlpha, 1.0, masteryMask);
                    }
                    else
                    {
                        float2 pScale = float2(1.0, 1.0) * _TriplanarScale * _GlobalTextureScale * 2.2;
                        float2 uvX = RotateUV90CW(IN.localPos.zy * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                        float2 uvY = RotateUV90CW(IN.localPos.xz * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                        float2 uvZ = RotateUV90CW(IN.localPos.xy * pScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                        float bX, bY, bZ, bvX, bvY, bvZ;
                        float2 hX, hY, hZ;
                        EvalParallelogramCell(uvX, bX, bvX, hX);
                        EvalParallelogramCell(uvY, bY, bvY, hY);
                        EvalParallelogramCell(uvZ, bZ, bvZ, hZ);

                        borderMask = bX * triSharp.x + bY * triSharp.y + bZ * triSharp.z;
                        bevelShade = bvX * triSharp.x + bvY * triSharp.y + bvZ * triSharp.z;
                        domHash = (triSharp.x >= triSharp.y && triSharp.x >= triSharp.z) ? hX : ((triSharp.y >= triSharp.z) ? hY : hZ);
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
                    redTile += _FresnelColor.rgb * (fresnel * (0.10 + 0.16 * active));

                    fixed3 faceCol = lerp(darkFace, redTile, active);
                    fixed3 borderCol = _VeinColor.rgb * lerp(0.75, 1.15, bevelShade);
                    fixed3 breachAlbedo = lerp(faceCol, borderCol, borderMask);

                    fixed3 faceEmit = (active * 0.10 + leadFlash * 0.34) * reactiveBoost * lerp(_MasteryColorMid.rgb, _MasteryColorHigh.rgb, 0.40) * (1.0 - borderMask * 0.90);
                    fixed3 borderEmit = borderMask * lerp(fixed3(0.025, 0.027, 0.032), fixed3(0.06, 0.022, 0.025), active) * lerp(1.0, 0.55, _InRaid);
                    fixed3 breachEmit = faceEmit + borderEmit;

                    paintAlbedo = lerp(paintAlbedo, breachAlbedo, masteryMask);
                    paintEmission = lerp(paintEmission, breachEmit, masteryMask);
                    paintMetallic = lerp(paintMetallic, lerp(0.94, 0.90, borderMask), masteryMask);
                    paintSmooth = lerp(paintSmooth, lerp(lerp(0.88, 0.95, bevelShade), 0.84, borderMask), masteryMask);
                }
                else if (_MasteryMode < 6.5)
                {
                    // Mode 6: Gloss/Matte Etched Mask (color-space invariant on 0..1 black/white masks)
                    // 0 = matte Deep base; 1 = etched pattern (Mid albedo + High chrome/gloss specular controlled by layer Metallic & Smoothness).
                    float peakCh = max(paintAlbedo.r, max(paintAlbedo.g, paintAlbedo.b));
                    float patternMask = smoothstep(0.20, 0.80, peakCh);

                    float edgeGroove = 4.0 * patternMask * (1.0 - patternMask);
                    float patSmooth = saturate(paintSmooth);
                    float patMetal = saturate(paintMetallic);

                    fixed3 matteCol = _MasteryColorDeep.rgb;
                    fixed3 patCol = _MasteryColorMid.rgb;
                    fixed3 etchedAlbedo = lerp(matteCol, patCol, patternMask) * (1.0 - edgeGroove * 0.40);

                    fixed3 patDielectric = unity_ColorSpaceDielectricSpec.rgb * lerp(0.10, 1.0, patSmooth * patSmooth);
                    fixed3 patChrome = max(_MasteryColorHigh.rgb, unity_ColorSpaceDielectricSpec.rgb);
                    fixed3 patSpec = lerp(patDielectric, patChrome, patMetal) * (1.0 - edgeGroove * 0.30);

                    paintAlbedo = lerp(paintAlbedo, etchedAlbedo, masteryMask);
                    paintMetallic = lerp(paintMetallic, 0.0, masteryMask);
                    paintSmooth = lerp(paintSmooth, lerp(0.14, patSmooth, patternMask), masteryMask);
                    customSpecWeight = masteryMask * patternMask;
                    customMetalMask = masteryMask * patternMask * patMetal;
                    customSpecColor = patSpec;
                }
                else if (_MasteryMode < 7.5)
                {
                    // Mode 7: Platinum Relief (L1 = clean forged platinum with light-responsive patina; L2 = jet-black gloss contours + charcoal pebbled valleys)
                    float useL1Tex = step(w2, w1);
                    float hasTex = (useL1Tex > 0.5) ? step(0.5, _Layer1UseTex) : step(0.5, _Layer2UseTex);
                    float rawMask = 0.5;
                    float3 gradLocal = float3(0.0, 0.0, 0.0);
                    float2 gradUV = float2(0.0, 0.0);
                    float microHeight = 0.5;

                    if (hasTex > 0.5)
                    {
                        if (useL1Tex > 0.5)
                            SampleReliefMap(_Layer1Tex, IN.uv_MainTex, IN.localPos, localNormal, _Layer1Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
                        else
                            SampleReliefMap(_Layer2Tex, IN.uv_MainTex, IN.localPos, localNormal, _Layer2Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
                    }

                    // Data map alpha holds micro-relief height, not transparency; keep paint opaque where Mode 7 applies.
                    texAlpha = lerp(texAlpha, 1.0, masteryMask);

                    float3 N = localNormal;
                    float3 Traw = IN.localTangent.xyz - N * dot(IN.localTangent.xyz, N);
                    float tLenSq = dot(Traw, Traw);
                    float3 fallbackAxis = (abs(N.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                    float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, N));
                    float3 B = cross(N, T) * IN.localTangent.w;

                    float2 bumpTS = (_ProjectionMode > 0.5)
                        ? float2(-gradUV.x, -gradUV.y)
                        : float2(-dot(gradLocal, T), -dot(gradLocal, B));

                    float metalBranch = smoothstep(0.45, 0.55, paintMetallic);

                    // Branch A: Metallic Platinum (L1, no stripes) - subtle forged patina in shadow/oblique views, gleaming platinum in bright light
                    float patina = (rawMask - 0.5) * 2.0;
                    float3 baseRefl = normalize(WorldReflectionVector(IN, origNormal));
                    float skyWash = smoothstep(-0.08, 0.58, baseRefl.y);
                    float keyHit = pow(saturate(dot(baseRefl, normalize(float3(0.45, 0.72, 0.52)))), 3.0);
                    float grazeWash = pow(1.0 - ndotv, 2.2);
                    float brightWash = saturate(skyWash * 0.52 + keyHit * 0.72 + grazeWash * 0.38);

                    fixed3 platBase = _Layer1Color.rgb;
                    float patinaStrength = lerp(0.09, 0.20, _InRaid);
                    float washSuppress = lerp(0.78, 0.45, _InRaid);
                    fixed3 metalSpecCol = platBase * (1.0 + patina * patinaStrength * (1.0 - brightWash * washSuppress));
                    metalSpecCol = lerp(metalSpecCol, _FresnelColor.rgb, saturate(fresnel * 0.25));
                    // Slightly calibrate specular peak in raid while keeping full metallic response and sharp light highlights.
                    metalSpecCol *= lerp(1.0, 0.85, _InRaid);
                    float previewMetalSmooth = clamp(paintSmooth + patina * 0.035, 0.72, 0.90);
                    float raidMetalSmooth = clamp(paintSmooth * 0.91 + patina * 0.06, 0.68, 0.82);
                    float metalSmooth = lerp(previewMetalSmooth, raidMetalSmooth, _InRaid);

                    // Branch B: All-Black Relief Polymer (L2) - slightly lighter charcoal pebbled valleys vs deeper jet-black dielectric gloss contours
                    float patternMask = smoothstep(0.14, 0.86, rawMask);
                    float edgeGroove = 4.0 * patternMask * (1.0 - patternMask);

                    fixed3 valleyDarkAlbedo = _MasteryColorDeep.rgb * lerp(0.94, 1.02, microHeight) * lerp(1.0, 1.55, _InRaid);
                    fixed3 ribbonDarkAlbedo = _MasteryColorMid.rgb * lerp(1.0, 1.25, _InRaid);
                    fixed3 darkAlbedo = lerp(valleyDarkAlbedo, ribbonDarkAlbedo, patternMask) * (1.0 - edgeGroove * 0.16);

                    float valleySmooth = lerp(0.24, 0.34, microHeight);
                    float ribbonSmooth = lerp(paintSmooth, max(paintSmooth, 0.78), _InRaid);
                    float darkSmooth = lerp(valleySmooth, ribbonSmooth, patternMask);

                    fixed3 valleyDarkSpec = unity_ColorSpaceDielectricSpec.rgb * lerp(lerp(0.14, 0.22, microHeight), lerp(0.24, 0.38, microHeight), _InRaid);
                    fixed3 ribbonDarkSpec = lerp(unity_ColorSpaceDielectricSpec.rgb * lerp(0.68, 1.05, _InRaid), _MasteryColorHigh.rgb, saturate(paintMetallic));
                    fixed3 darkSpecCol = lerp(valleyDarkSpec, ribbonDarkSpec, patternMask) * (1.0 - edgeGroove * 0.14);

                    fixed3 mode7Albedo = lerp(darkAlbedo, metalSpecCol, metalBranch);
                    float mode7Smooth = lerp(darkSmooth, metalSmooth, metalBranch);
                    float mode7Metal = lerp(0.0, paintMetallic, metalBranch);
                    fixed3 mode7Spec = lerp(darkSpecCol, metalSpecCol * lerp(detailAO, raidCavityAO, _InRaid * 0.75), metalBranch);
                    float mode7CustomMetal = lerp(0.0, paintMetallic, metalBranch);
                    float2 mode7Bump = bumpTS * lerp(lerp(0.68, 0.82, _InRaid), lerp(0.14, 0.26, _InRaid), metalBranch);

                    paintAlbedo = lerp(paintAlbedo, mode7Albedo, masteryMask);
                    paintMetallic = lerp(paintMetallic, mode7Metal, masteryMask);
                    paintSmooth = lerp(paintSmooth, mode7Smooth, masteryMask);
                    customSpecWeight = masteryMask;
                    customMetalMask = masteryMask * mode7CustomMetal;
                    customSpecColor = mode7Spec;
                    procBumpTS = mode7Bump;
                    procBumpWeight = masteryMask;

                    mode7L1Mask = masteryMask * metalBranch;
                    mode7L2Mask = masteryMask * (1.0 - metalBranch);
                    mode7Patina = patina;
                    mode7PatternMask = patternMask;
                    mode7EdgeGroove = edgeGroove;
                    mode7DarkAlbedo = darkAlbedo;
                }
                else
                {
                    // Mode 8: BO6 Dark Matter (L1/L3 = cosmic plasma + nebula + stars + reactive embers; L2 = morphing liquid-obsidian).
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
                    float3 pPos = IN.localPos - viewOffset * 0.55;
                    float3 pPosDeep = IN.localPos - viewOffset * 1.45;

                    float2 sA = _ScrollParams.xy * t;
                    float2 sB = _ScrollParams.zw * t;
                    float2 fluidScale = dmScale * 0.46;
                    float2 sAFluid = sA * 0.12;
                    float2 sBFluid = sB * 0.15;

                    // Sample fluid map alpha holds chromaField, not transparency.
                    texAlpha = lerp(texAlpha, 1.0, dmL1Mask);

                    fixed4 b1, b2, fA0, fA1, fB;
                    float2 hillGrad = float2(0.0, 0.0);
                    float2 hillCurl = float2(0.0, 0.0);
                    float phBlend = 1.0;

                    if (_Layer1UseTex > 0.5)
                    {
                        // Two counter-drifting heightfield gradient samples => traveling, morphing hills & valleys
                        b1 = SampleDMFluid(_Layer1Tex, IN.uv_MainTex, pPos, triW, fluidScale * 0.62, float2(0.015, -0.011) * dmT);
                        b2 = SampleDMFluid(_Layer1Tex, IN.uv_MainTex, pPos, triW, fluidScale * 1.18, float2(0.37, 0.61) + float2(-0.013, 0.015) * dmT);

                        hillGrad = (b1.gb - 0.5) * 1.15 + (b2.gb - 0.5) * 0.85;
                        hillCurl = float2(-hillGrad.y, hillGrad.x);

                        // Gentle lens warp: smooth silky plasma waves without bubbly marble pinch.
                        float2 lensWarp = hillGrad * 0.058 + hillCurl * 0.044;

                        // Dual-phase multi-directional curl vortex advection (Valve/Treyarch technique, zero wrap reset pop)
                        float flowSpeed = 0.095;
                        float ph0 = frac(dmT * flowSpeed);
                        float ph1 = frac(dmT * flowSpeed + 0.5);
                        phBlend = smoothstep(0.0, 1.0, abs(2.0 * ph0 - 1.0));

                        // Pure multi-directional local vortices (no uniform conveyor belt bias).
                        float2 flowDir = hillCurl * 0.34 + hillGrad * 0.18;
                        float2 offA0 = lensWarp - flowDir * (ph0 - 0.5) + sAFluid;
                        float2 offA1 = lensWarp - flowDir * (ph1 - 0.5) + sAFluid;

                        fA0 = SampleDMFluid(_Layer1Tex, IN.uv_MainTex, pPos, triW, fluidScale, offA0);
                        fA1 = SampleDMFluid(_Layer1Tex, IN.uv_MainTex, pPos, triW, fluidScale, offA1);
                        fB = SampleDMFluid(_Layer1Tex, IN.uv_MainTex, pPosDeep, triW, fluidScale * 0.68, float2(0.27, 0.53) - lensWarp * 0.70 + hillCurl * (0.045 * sin(dmT * 0.45)) + sBFluid);
                    }
                    else
                    {
                        b1 = SampleTriplanar(_NoiseTex, pPos, triW, fluidScale, sAFluid);
                        b2 = b1;
                        hillGrad = (b1.rg - 0.5) * 0.35;
                        hillCurl = float2(-hillGrad.y, hillGrad.x);
                        fA0 = SampleTriplanar(_NoiseTex, pPos, triW, fluidScale, sAFluid + hillGrad);
                        fA1 = fA0;
                        fB = SampleTriplanar(_NoiseTex, pPosDeep, triW, fluidScale * 0.68, sBFluid - hillGrad);
                    }

                    // Phase-invariant variance compensation keeps dark voids and contrast steady across ph0/ph1 crossfades.
                    float phaseComp = rsqrt(max(0.46, 1.0 - 2.0 * phBlend * (1.0 - phBlend) * 0.85));
                    float dA = lerp(fA0.r, fA1.r, phBlend);
                    dA = saturate(0.5 + (dA - 0.5) * phaseComp);
                    float cA = lerp(fA0.a, fA1.a, phBlend);

                    // Broad velvety cloud density balancing upper swirls with lower parallax bed.
                    float rawLiquid = saturate(0.5 + (dA * 0.56 + fB.r * 0.44 - 0.5) * 1.02);
                    float shaped = pow(rawLiquid, 1.28);

                    float darkDetailMask = smoothstep(0.03, 0.24, shaped);
                    float pocketMask = smoothstep(0.14, 0.46, shaped);
                    float bodyMask = smoothstep(0.36, 0.82, shaped);
                    float crestMask = smoothstep(0.72, 0.95, shaped);

                    // BO6 electric ultramarine ocean (~60-65%) + deep midnight voids + vivid neon-magenta wisps (~20-25%).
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

                    // Soft glowing silk filaments (electric ultramarine to neon magenta, or custom palette ramp).
                    float veinField = saturate(dA * 0.68 + fB.r * 0.34);
                    float energyVein = pow(smoothstep(0.80, 0.98, veinField), 1.45) * smoothstep(0.58, 0.88, shaped);
                    dmCol += veinCol * (energyVein * 0.30);

                    // Slight contrast/saturation lift at higher reactivity while preserving cool cosmic base.
                    float lumLift = lerp(0.88, 1.0 + reactT * 0.16, pocketMask);
                    dmCol *= lumLift;

                    float dmRim = pow(1.0 - ndotv, max(_FresnelPower, 1.0)) * _FresnelIntensity;
                    dmCol += lerp(ultraBright, neonMagenta, magentaZone) * (dmRim * 0.28);

                    // Dominant-axis planar UV keeps pinpoint stars & embers razor crisp without triplanar ghosting
                    float3 absN = abs(localNormal);
                    float2 dmUV;
                    if (_ProjectionMode > 0.5)
                        dmUV = RotateUV90CW(IN.uv_MainTex, _GlobalTextureRotation) * dmScale + _GlobalTextureOffset.xy;
                    else if (absN.x >= absN.y && absN.x >= absN.z)
                        dmUV = RotateUV90CW(pPos.zy * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    else if (absN.y >= absN.z)
                        dmUV = RotateUV90CW(pPos.xz * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    else
                        dmUV = RotateUV90CW(pPos.xy * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                    // Dynamic luminance-preserving color tint mask (no self-emission / no additive glow, deformed by main fluid flow)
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
                        float3 nebWarp3D = float3(0.0, nebFluidWarp.y, nebFluidWarp.x) * triW.x
                                         + float3(nebFluidWarp.x, 0.0, nebFluidWarp.y) * triW.y
                                         + float3(nebFluidWarp.x, nebFluidWarp.y, 0.0) * triW.z;

                        fixed3 nebCol;
                        float nebDensity;
                        EvalDarkMatterNebula(nebPos, nebWarp3D, nebFreq, nebSpeed, nebDensParam, t, nebCol, nebDensity);

                        if (nebDensity > 0.001)
                        {
                            // Pure chroma-preserving color tint matched by channel value (zero gray/cyan washout).
                            float dmVal = max(dmCol.r, max(dmCol.g, dmCol.b));
                            float nebVal = max(0.08, max(nebCol.r, max(nebCol.g, nebCol.b)));
                            fixed3 nebNorm = nebCol / nebVal;
                            float blueBoost = lerp(1.0, 1.12, saturate(nebNorm.b - nebNorm.r));
                            fixed3 matchedTint = nebNorm * (dmVal * blueBoost);

                            float tintMix = saturate(nebDensity * nebTintStrength) * lerp(0.85, 0.50, saturate(energyVein));
                            dmCol = lerp(dmCol, matchedTint, tintMix);
                        }
                    }

                    // Subtle 3D top/side/bottom volume shading + original wear AO breaks the flat self-lit sticker look.
                    float3 wNormDM = normalize(WorldNormalVector(IN, origNormal));
                    float surf3D = lerp(0.84, 1.10, saturate(wNormDM.y * 0.5 + 0.5));
                    dmCol *= surf3D * lerp(0.62, 1.0, detailAO);

                    // Hue-preserving highlight shoulder keeps Menu/Raid HDR vivid electric neon without white blowout.
                    float dmPeakPre = max(dmCol.r, max(dmCol.g, dmCol.b));
                    if (dmPeakPre > 0.68)
                    {
                        float targetPeak = 0.68 + (dmPeakPre - 0.68) / (1.0 + (dmPeakPre - 0.68) * 2.8);
                        dmCol *= (targetPeak / dmPeakPre);
                    }

                    // Value-only _PreviewLift preserves exact R:G:B saturation (no pastel washout) and runs before stars.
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

                    // Cosmic starfield advected with liquid matter flow & hill/valley lens distortion (zero reactivity)
                    float starIntensity = max(_StarParamsA.x, 0.0);
                    float starDensity = max(_StarParamsA.y, 0.0);
                    if (starIntensity > 0.001 && starDensity > 0.001)
                    {
                        float starSize = clamp(_StarParamsA.z, 0.4, 2.5);
                        float starOccStr = max(_StarParamsB.x, 0.0);
                        float starTwinkle = max(_StarParamsB.y, 0.0);
                        float starDrift = max(_StarParamsB.z, 0.0);

                        float3 starPos = starPosSurf;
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
                            float3 stW = pow(abs(localNormal), 8.0);
                            stW /= max(stW.x + stW.y + stW.z, 0.0001);

                            if (stW.x > 0.01)
                            {
                                float2 sUVx = RotateUV90CW(starPos.zy * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + starDriftOff;
                                float2 ddxX = RotateUV90CW(spDdx.zy * dmScale, _GlobalTextureRotation);
                                float2 ddyX = RotateUV90CW(spDdy.zy * dmScale, _GlobalTextureRotation);
                                float pxX = ComputeStarPxFootprint(ddxX, ddyX);
                                fixed3 cX, hX;
                                float aX;
                                EvalDarkMatterStarsPlane(sUVx, pxX, starDensity, starSize, starTwinkle, t, cX, aX, hX);
                                float wX = smoothstep(0.02, 0.30, stW.x);
                                stCoreCol = max(stCoreCol, cX * wX);
                                stCoreAlpha = max(stCoreAlpha, aX * wX);
                                stHaloCol = min(fixed3(0.50, 0.52, 0.60), stHaloCol + hX * stW.x);
                            }
                            if (stW.y > 0.01)
                            {
                                float2 sUVy = RotateUV90CW(starPos.xz * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + starDriftOff;
                                float2 ddxY = RotateUV90CW(spDdx.xz * dmScale, _GlobalTextureRotation);
                                float2 ddyY = RotateUV90CW(spDdy.xz * dmScale, _GlobalTextureRotation);
                                float pxY = ComputeStarPxFootprint(ddxY, ddyY);
                                fixed3 cY, hY;
                                float aY;
                                EvalDarkMatterStarsPlane(sUVy, pxY, starDensity, starSize, starTwinkle, t, cY, aY, hY);
                                float wY = smoothstep(0.02, 0.30, stW.y);
                                stCoreCol = max(stCoreCol, cY * wY);
                                stCoreAlpha = max(stCoreAlpha, aY * wY);
                                stHaloCol = min(fixed3(0.50, 0.52, 0.60), stHaloCol + hY * stW.y);
                            }
                            if (stW.z > 0.01)
                            {
                                float2 sUVz = RotateUV90CW(starPos.xy * dmScale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + starDriftOff;
                                float2 ddxZ = RotateUV90CW(spDdx.xy * dmScale, _GlobalTextureRotation);
                                float2 ddyZ = RotateUV90CW(spDdy.xy * dmScale, _GlobalTextureRotation);
                                float pxZ = ComputeStarPxFootprint(ddxZ, ddyZ);
                                fixed3 cZ, hZ;
                                float aZ;
                                EvalDarkMatterStarsPlane(sUVz, pxZ, starDensity, starSize, starTwinkle, t, cZ, aZ, hZ);
                                float wZ = smoothstep(0.02, 0.30, stW.z);
                                stCoreCol = max(stCoreCol, cZ * wZ);
                                stCoreAlpha = max(stCoreAlpha, aZ * wZ);
                                stHaloCol = min(fixed3(0.50, 0.52, 0.60), stHaloCol + hZ * stW.z);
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

                    // Suspended reactive metallic glitters + dual-tier red/magenta halos (decoupled from Stars & _VeinColor)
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

                        // Flow-following spatial clustering (reuses existing hillGrad, b1.r, b2.a)
                        float flowMag = saturate(length(hillGrad) * 1.15);
                        float streamBand = 1.0 - abs(b1.r * 2.0 - 1.0);
                        float streamMask = saturate(flowMag * 0.55 + streamBand * 0.45 + (b2.a - 0.5) * 0.25);
                        float clusterRaw = lerp(0.18, 1.48, smoothstep(0.24, 0.76, streamMask));
                        float clusterW = lerp(1.0, clusterRaw, smoothstep(0.0, 0.75, reactT));

                        // Instantaneous local flow direction (NOT multiplied by time)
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

                        // Soft asymptotic halo accumulation prevents white blowout while merging dense clusters.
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
                        // Mode 8 L2: BO6 glossy sharp-creased obsidian/vinyl baked relief map with elastic UV morph.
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
                }
            }

            float effectiveDetailAO = lerp(detailAO, max(detailAO, 0.88), mode7L2Mask * _InRaid);
            fixed3 finalPaintedAlbedo = paintAlbedo * effectiveDetailAO;
            float preservedGloss = paintSmooth * (0.45 + origTex.a * 0.85);
            float metallicGlossOverride = saturate((paintMetallic - 0.75) * 4.0) * masteryMask;
            float effectiveGlossKeep = _OriginalGlossStrength * lerp(1.0, 0.10, max(metallicGlossOverride, mode8L2Mask * 0.85));
            float finalPaintedSmooth = lerp(paintSmooth, saturate(preservedGloss), effectiveGlossKeep);

            float effectivePaintWeight = saturate((1.0 - stockW) * texAlpha);
            fixed3 finalAlbedo = lerp(origTex.rgb, finalPaintedAlbedo, effectivePaintWeight);
            float finalMetallic = lerp(0.25, paintMetallic, effectivePaintWeight);
            float finalSmoothness = lerp(origTex.a, finalPaintedSmooth, effectivePaintWeight);
            fixed3 finalEmission = min(paintEmission * effectivePaintWeight, fixed3(3.2, 3.2, 3.2));

            float highMetalKeep = max(mode3MetalSignal, saturate((finalMetallic - 0.80) * 5.0) * effectivePaintWeight);
            float normalKeep = lerp(1.0, lerp(0.55, 1.0, _OriginalDetailStrength), highMetalKeep);
            normalKeep = lerp(normalKeep, 1.0, mode7L1Mask * _InRaid * 0.75);
            normalKeep = lerp(normalKeep, 0.78, mode8L2Mask);
            o.Normal = normalize(float3(origNormal.xy * normalKeep + procBumpTS * procBumpWeight * effectivePaintWeight, max(origNormal.z, 0.001)));

            float preSmoothSat = saturate(finalSmoothness);
            float preMetalSat = saturate(finalMetallic);
            float preMatteAtten = lerp(0.10, 1.0, preSmoothSat * preSmoothSat);
            fixed3 preDielectricSpec = unity_ColorSpaceDielectricSpec.rgb * preMatteAtten;
            fixed3 preBaseSpec = lerp(preDielectricSpec, finalAlbedo, preMetalSat);
            fixed3 preSpecColor = lerp(preBaseSpec, customSpecColor, customSpecWeight * effectivePaintWeight);

            float mode8EnvDamp = lerp(1.0, 0.46, mode8L1Mask);
            float mode8L2EnvBoost = lerp(1.0, 1.32, mode8L2Mask);
            float envStrength = saturate(_StudioReflection * 0.22 * mode8L2EnvBoost) * (1.0 - _InRaid) * mode8EnvDamp;
            if (envStrength > 0.001)
            {
                float3 envRefl = normalize(WorldReflectionVector(IN, o.Normal));
                float skyT = smoothstep(-0.15, 0.65, envRefl.y);
                float horizonBand = exp(-abs(envRefl.y) * 5.0);
                fixed3 groundCol = fixed3(0.08, 0.09, 0.10);
                fixed3 horizonCol = fixed3(0.55, 0.58, 0.63);
                fixed3 zenithCol = fixed3(0.38, 0.46, 0.58);
                fixed3 envSharp = lerp(groundCol, zenithCol, skyT) + horizonCol * (horizonBand * 0.40);

                float softKey = pow(saturate(dot(envRefl, normalize(float3(0.45, 0.72, 0.52)))), 5.0) * 0.40;
                float softFill = pow(saturate(dot(envRefl, normalize(float3(-0.65, 0.48, -0.58)))), 6.0) * 0.24;
                envSharp += fixed3(0.95, 0.93, 0.90) * softKey + fixed3(0.75, 0.85, 1.0) * softFill;

                // Rough/satin metals integrate over a wide lobe instead of going pitch black (0.9/0.2 = bead-blasted metal).
                fixed3 envBlur = fixed3(0.32, 0.34, 0.38) + fixed3(0.10, 0.10, 0.11) * (envRefl.y * 0.5 + 0.5);
                fixed3 envSample = lerp(envBlur, envSharp, preSmoothSat * preSmoothSat);

                float isReflector = max(preMetalSat, customMetalMask * effectivePaintWeight);
                float grazing = pow(1.0 - ndotv, 4.0);
                float mode5Metal = step(4.5, _MasteryMode) * step(_MasteryMode, 5.5) * masteryMask * step(0.80, preMetalSat);
                fixed3 envSpecColor = max(preSpecColor, fixed3(0.16, 0.17, 0.20) * mode5Metal);
                fixed3 envSpecWeight = lerp(envSpecColor * (0.06 + 0.94 * grazing), envSpecColor, isReflector);
                float roughDamp = lerp(0.55, 1.0, preSmoothSat);

                fixed3 rawEnv = (envSample * envSpecWeight * roughDamp) * envStrength;
                // Soft shoulder compression keeps 0.9/0.9 metals rich & saturated without blowing out to white.
                fixed3 compressedEnv = rawEnv / (fixed3(1.0, 1.0, 1.0) + rawEnv * 1.60);
                finalEmission = min(finalEmission + compressedEnv, fixed3(3.2, 3.2, 3.2));
            }

            float raidEnvWeight = saturate(_StudioReflection * 0.95) * _InRaid;
            float raidReflector = smoothstep(0.35, 0.75, max(preMetalSat, customMetalMask * effectivePaintWeight));
            raidReflector = max(raidReflector, mode8L2Mask * 0.90);
            if (raidEnvWeight * raidReflector * raidEnvBright > 0.001)
            {
                float3 envRefl = normalize(WorldReflectionVector(IN, o.Normal));
                float3 sunDir = (dot(_MasteryRaidSunDir.xyz, _MasteryRaidSunDir.xyz) > 0.01)
                    ? normalize(_MasteryRaidSunDir.xyz)
                    : normalize(float3(0.42, 0.68, 0.58));
                float3 fillDir = normalize(float3(-sunDir.x, 0.45, -sunDir.z));

                float skyT = smoothstep(-0.22, 0.55, envRefl.y);
                float horizonBand = exp(-abs(envRefl.y - 0.05) * 6.5);
                float upperBand = exp(-abs(envRefl.y - 0.38) * 4.5);
                float keyLobe = pow(saturate(dot(envRefl, sunDir)), 8.0) * 0.85;
                float fillLobe = pow(saturate(dot(envRefl, fillDir)), 6.0) * 0.35;
                float grazeEdge = pow(1.0 - ndotv, 2.8) * 0.38;

                float sharpLuma = lerp(0.06, 0.52, skyT) + horizonBand * 0.48 + upperBand * 0.22 + keyLobe + fillLobe + grazeEdge;
                float blurLuma = lerp(0.18, 0.48, envRefl.y * 0.5 + 0.5) + grazeEdge * 0.40;
                float envLuma = lerp(blurLuma, sharpLuma, preSmoothSat * preSmoothSat);
                envLuma *= (1.0 + mode7Patina * 0.24 * mode7L1Mask);

                float roughDamp = lerp(0.50, 1.0, preSmoothSat);
                fixed3 rawRaidEnv = (raidSkyHue * envLuma) * preSpecColor * (roughDamp * raidEnvBright * raidEnvWeight * raidReflector);
                fixed3 compRaidEnv = rawRaidEnv / (fixed3(1.0, 1.0, 1.0) + rawRaidEnv * 0.90);
                finalEmission = min(finalEmission + compRaidEnv, fixed3(3.2, 3.2, 3.2));
            }

            float l2RaidWeight = mode7L2Mask * effectivePaintWeight * _InRaid * raidEnvBright;
            if (l2RaidWeight > 0.001)
            {
                float3 wNorm = normalize(WorldNormalVector(IN, o.Normal));
                float upFactor = saturate(wNorm.y * 0.5 + 0.5);
                float shAmt = min(raidEnvBright, 0.65);
                half3 shFill = raidSkyHue * (shAmt * lerp(0.35, 0.85, upFactor));
                half3 shSky = raidSkyHue * shAmt;
                float grazingL2 = pow(1.0 - ndotv, 2.6);
                fixed3 l2AmbientLift = mode7DarkAlbedo * shFill * 0.40
                                     + shSky * (mode7PatternMask * (0.012 + 0.042 * grazingL2) + mode7EdgeGroove * 0.006) * (1.0 - mode7EdgeGroove * 0.25);
                finalEmission = min(finalEmission + l2AmbientLift * (mode7L2Mask * effectivePaintWeight * _InRaid), fixed3(3.2, 3.2, 3.2));
            }

            if (_StickerCount > 0.5)
            {
                float3 p0 = mul(_StickerMatrix0, float4(IN.localPos, 1.0)).xyz;
                float2 uv0 = ComputeStickerUV(p0, localNormal, _StickerDir0);
                fixed4 st0 = UNITY_SAMPLE_TEX2D(_StickerTex0, uv0);
                ApplyProjectedSticker(st0, uv0, p0, localNormal, _StickerDir0, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 1.5)
            {
                float3 p1 = mul(_StickerMatrix1, float4(IN.localPos, 1.0)).xyz;
                float2 uv1 = ComputeStickerUV(p1, localNormal, _StickerDir1);
                fixed4 st1 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex1, _StickerTex0, uv1);
                ApplyProjectedSticker(st1, uv1, p1, localNormal, _StickerDir1, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 2.5)
            {
                float3 p2 = mul(_StickerMatrix2, float4(IN.localPos, 1.0)).xyz;
                float2 uv2 = ComputeStickerUV(p2, localNormal, _StickerDir2);
                fixed4 st2 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex2, _StickerTex0, uv2);
                ApplyProjectedSticker(st2, uv2, p2, localNormal, _StickerDir2, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 3.5)
            {
                float3 p3 = mul(_StickerMatrix3, float4(IN.localPos, 1.0)).xyz;
                float2 uv3 = ComputeStickerUV(p3, localNormal, _StickerDir3);
                fixed4 st3 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex3, _StickerTex0, uv3);
                ApplyProjectedSticker(st3, uv3, p3, localNormal, _StickerDir3, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 4.5)
            {
                float3 p4 = mul(_StickerMatrix4, float4(IN.localPos, 1.0)).xyz;
                float2 uv4 = ComputeStickerUV(p4, localNormal, _StickerDir4);
                fixed4 st4 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex4, _StickerTex0, uv4);
                ApplyProjectedSticker(st4, uv4, p4, localNormal, _StickerDir4, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 5.5)
            {
                float3 p5 = mul(_StickerMatrix5, float4(IN.localPos, 1.0)).xyz;
                float2 uv5 = ComputeStickerUV(p5, localNormal, _StickerDir5);
                fixed4 st5 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex5, _StickerTex0, uv5);
                ApplyProjectedSticker(st5, uv5, p5, localNormal, _StickerDir5, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 6.5)
            {
                float3 p6 = mul(_StickerMatrix6, float4(IN.localPos, 1.0)).xyz;
                float2 uv6 = ComputeStickerUV(p6, localNormal, _StickerDir6);
                fixed4 st6 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex6, _StickerTex0, uv6);
                ApplyProjectedSticker(st6, uv6, p6, localNormal, _StickerDir6, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }
            if (_StickerCount > 7.5)
            {
                float3 p7 = mul(_StickerMatrix7, float4(IN.localPos, 1.0)).xyz;
                float2 uv7 = ComputeStickerUV(p7, localNormal, _StickerDir7);
                fixed4 st7 = UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex7, _StickerTex0, uv7);
                ApplyProjectedSticker(st7, uv7, p7, localNormal, _StickerDir7, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
            }

            float smoothSat = saturate(finalSmoothness);
            float metalSat = saturate(finalMetallic);
            // Suppress broad chalky dielectric F0 on matte finishes so dark matte polymer/paint stays black under bright lights,
            // while glossy dielectrics keep crisp Fresnel highlights and metals remain physically accurate.
            float matteSpecAtten = lerp(0.10, 1.0, smoothSat * smoothSat);
            fixed3 dielectricSpec = unity_ColorSpaceDielectricSpec.rgb * matteSpecAtten;
            fixed3 baseSpecColor = lerp(dielectricSpec, finalAlbedo, metalSat);
            fixed3 specColor = lerp(baseSpecColor, customSpecColor, customSpecWeight * effectivePaintWeight);

            o.Albedo = finalAlbedo * (1.0 - metalSat);
            o.Specular = specColor;
            o.Smoothness = smoothSat;
            o.Emission = finalEmission;

            float mode7L1Weight = mode7L1Mask * effectivePaintWeight;
            float generalRaidOcc = lerp(1.0, detailAO, 0.55) * lerp(1.0, lerp(0.62, 0.36, daySkyFactor), saturate((metalSat - 0.70) * 3.3));
            float mode7L1OccMin = lerp(0.45, 0.24, daySkyFactor);
            float mode7L1OccMax = lerp(0.68, 0.44, daySkyFactor);
            float mode7L1RaidOcc = clamp(lerp(mode7L1OccMin, mode7L1OccMax, raidCavityAO) * (1.0 + mode7Patina * lerp(0.16, 0.24, daySkyFactor)), 0.20, 0.78);
            float raidOcc = lerp(generalRaidOcc, mode7L1RaidOcc, mode7L1Weight);
            raidOcc = lerp(raidOcc, 1.0, mode7L2Mask * effectivePaintWeight);
            o.Occlusion = lerp(1.0, raidOcc, _InRaid);

            o.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Standard"
}
