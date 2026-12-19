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
        _MasteryMode ("0=Standard 1=DarkMatter 2=Polyatomic 3=MasteryMetal 4=Timascus 5=HarmonicBreach 6=GlossMatte 7=PlatinumRelief", Float) = 0
        _WeaponLengthAxis ("Weapon Length Axis (XYZ/HalfLen, W=Center/HalfLen)", Vector) = (0, 0, 2.5, 0)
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
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0
        _InRaid ("Active Raid Lighting Calibration (0=Preview/Hideout 1=Raid)", Range(0, 1)) = 0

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
        #pragma surface surf StandardSpecular fullforwardshadows vertex:vert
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
        half _StudioReflection;
        half _InRaid;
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
            float3 triW,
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
                float2 uvX = RotateUV90CW(pos.zy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                float2 uvZ = RotateUV90CW(pos.xy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;

                fixed4 sX = tex2D(tex, uvX);
                fixed4 sY = tex2D(tex, uvY);
                fixed4 sZ = tex2D(tex, uvZ);

                patternMask = sX.r * triW.x + sY.r * triW.y + sZ.r * triW.z;
                microHeight = sX.a * triW.x + sY.a * triW.y + sZ.a * triW.z;

                float2 gX = RotateGrad90CCW(float2(sX.g * 2.0 - 1.0, -(sX.b * 2.0 - 1.0)), _GlobalTextureRotation);
                float2 gY = RotateGrad90CCW(float2(sY.g * 2.0 - 1.0, -(sY.b * 2.0 - 1.0)), _GlobalTextureRotation);
                float2 gZ = RotateGrad90CCW(float2(sZ.g * 2.0 - 1.0, -(sZ.b * 2.0 - 1.0)), _GlobalTextureRotation);

                gradLocal = float3(0.0, gX.y, gX.x) * triW.x
                          + float3(gY.x, 0.0, gY.y) * triW.y
                          + float3(gZ.x, gZ.y, 0.0) * triW.z;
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

        fixed4 SampleLayerTex(sampler2D tex, float2 uv, float3 pos, float3 triW, float2 layerTiling)
        {
            fixed4 result;
            if (_ProjectionMode > 0.5)
            {
                result = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy);
            }
            else
            {
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                result = SampleTriplanar(tex, pos, triW, scale, float2(0.0, 0.0));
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

            float origLum = dot(origTex.rgb, float3(0.299, 0.587, 0.114));
            float detailAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), _OriginalDetailStrength);

            float raidEnvBright = saturate(_MasteryRaidSky.a);
            float daySkyFactor = saturate(_MasteryRaidSunDir.w) * _InRaid;
            half3 raidSkyHue = lerp(half3(1.0, 1.0, 1.0), clamp(_MasteryRaidSky.rgb, half3(0.78, 0.78, 0.78), half3(1.18, 1.18, 1.18)), 0.35);
            float raidCavityAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), lerp(0.58, 0.76, daySkyFactor));

            float3 localNormal = normalize(IN.localNormal);
            float3 localView = normalize(IN.localViewDir);
            float3 triW = ComputeTriplanarWeights(localNormal);

            float w1, w2, w3, stockW;
            ComputeLayerWeights(IN.uv_MainTex, w1, w2, w3, stockW);

            fixed4 sample1 = (_Layer1UseTex > 0.5) ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos, triW, _Layer1Tiling.xy) : fixed4(1, 1, 1, 1);
            fixed4 sample2 = (_Layer2UseTex > 0.5) ? SampleLayerTex(_Layer2Tex, IN.uv_MainTex, IN.localPos, triW, _Layer2Tiling.xy) : fixed4(1, 1, 1, 1);
            fixed4 sample3 = (_Layer3UseTex > 0.5) ? SampleLayerTex(_Layer3Tex, IN.uv_MainTex, IN.localPos, triW, _Layer3Tiling.xy) : fixed4(1, 1, 1, 1);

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
                        ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos - viewOffset * 0.65, triW, _Layer1Tiling.xy).rgb
                        : paintAlbedo;
                    fixed3 deepSample = (_Layer1UseTex > 0.5)
                        ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos - viewOffset * 1.45, triW, _Layer1Tiling.xy).rgb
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
                    float speed = max(abs(_ScrollParams.x), 0.05);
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
                else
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
                            SampleReliefMap(_Layer1Tex, IN.uv_MainTex, IN.localPos, triW, _Layer1Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
                        else
                            SampleReliefMap(_Layer2Tex, IN.uv_MainTex, IN.localPos, triW, _Layer2Tiling.xy, rawMask, gradLocal, gradUV, microHeight);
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
            }

            float effectiveDetailAO = lerp(detailAO, max(detailAO, 0.88), mode7L2Mask * _InRaid);
            fixed3 finalPaintedAlbedo = paintAlbedo * effectiveDetailAO;
            float preservedGloss = paintSmooth * (0.45 + origTex.a * 0.85);
            float metallicGlossOverride = saturate((paintMetallic - 0.75) * 4.0) * masteryMask;
            float effectiveGlossKeep = _OriginalGlossStrength * lerp(1.0, 0.10, metallicGlossOverride);
            float finalPaintedSmooth = lerp(paintSmooth, saturate(preservedGloss), effectiveGlossKeep);

            float effectivePaintWeight = saturate((1.0 - stockW) * texAlpha);
            fixed3 finalAlbedo = lerp(origTex.rgb, finalPaintedAlbedo, effectivePaintWeight);
            float finalMetallic = lerp(0.25, paintMetallic, effectivePaintWeight);
            float finalSmoothness = lerp(origTex.a, finalPaintedSmooth, effectivePaintWeight);
            fixed3 finalEmission = min(paintEmission * effectivePaintWeight, fixed3(3.2, 3.2, 3.2));

            float highMetalKeep = max(mode3MetalSignal, saturate((finalMetallic - 0.80) * 5.0) * effectivePaintWeight);
            float normalKeep = lerp(1.0, lerp(0.55, 1.0, _OriginalDetailStrength), highMetalKeep);
            normalKeep = lerp(normalKeep, 1.0, mode7L1Mask * _InRaid * 0.75);
            o.Normal = normalize(float3(origNormal.xy * normalKeep + procBumpTS * procBumpWeight * effectivePaintWeight, max(origNormal.z, 0.001)));

            float preSmoothSat = saturate(finalSmoothness);
            float preMetalSat = saturate(finalMetallic);
            float preMatteAtten = lerp(0.10, 1.0, preSmoothSat * preSmoothSat);
            fixed3 preDielectricSpec = unity_ColorSpaceDielectricSpec.rgb * preMatteAtten;
            fixed3 preBaseSpec = lerp(preDielectricSpec, finalAlbedo, preMetalSat);
            fixed3 preSpecColor = lerp(preBaseSpec, customSpecColor, customSpecWeight * effectivePaintWeight);

            float envStrength = saturate(_StudioReflection * 0.22) * (1.0 - _InRaid);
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
