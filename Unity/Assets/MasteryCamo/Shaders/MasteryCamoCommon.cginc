// MasteryCamo Shared Shader Include (Unity 2022.3.43f1, Built-in RP Deferred, Gamma Color Space)
// Provides weapon-space triplanar mapping, L1/L2/L3 compositing, EFT detail/gloss preservation,
// studio/raid reflections, and 8-slot projected stickers so custom camo shaders stay small and fast.
#ifndef MASTERY_CAMO_COMMON_INCLUDED
#define MASTERY_CAMO_COMMON_INCLUDED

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
float4 _WeaponLengthAxis;
float4 _TriplanarWrapOffsets;
float4 _MasteryTargetMask;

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

void MasteryVert(inout appdata_full v, out Input o)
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

void vert(inout appdata_full v, out Input o)
{
    MasteryVert(v, o);
}

float3 ComputeTriplanarWeights(float3 normal)
{
    float3 w = pow(abs(normal), 4.0);
    return w / max(w.x + w.y + w.z, 0.0001);
}

float2 RotateUV90CW(float2 uv, half steps)
{
    if (steps > 2.5) return float2(uv.y, -uv.x);
    if (steps > 1.5) return float2(-uv.x, -uv.y);
    if (steps > 0.5) return float2(-uv.y, uv.x);
    return uv;
}

float2 RotateGrad90CCW(float2 g, half steps)
{
    if (steps > 2.5) return float2(-g.y, g.x);
    if (steps > 1.5) return float2(-g.x, -g.y);
    if (steps > 0.5) return float2(g.y, -g.x);
    return g;
}

fixed4 SampleTriplanar(sampler2D tex, float3 pos, float3 triW, float2 scale, float2 offset)
{
    float2 uvX = RotateUV90CW(pos.zy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
    float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
    float2 uvZ = RotateUV90CW(pos.xy * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
    return tex2D(tex, uvX) * triW.x + tex2D(tex, uvY) * triW.y + tex2D(tex, uvZ) * triW.z;
}

float ComputeArchV(float3 pos)
{
    float archR = (_TriplanarWrapOffsets.z > 0.001) ? _TriplanarWrapOffsets.z : 0.032;
    float dx = pos.x - _TriplanarWrapOffsets.x;
    float dz = pos.z - _TriplanarWrapOffsets.y;
    return (dz >= 0.0)
        ? (archR * atan2(dx, max(dz, 1e-5)))
        : ((dx < 0.0) ? (-archR * 1.5707963 + dz) : (archR * 1.5707963 - dz));
}

float3 ComputeArchTangent(float3 pos)
{
    float dx = pos.x - _TriplanarWrapOffsets.x;
    float dz = pos.z - _TriplanarWrapOffsets.y;
    return (dz >= 0.0)
        ? (float3(dz, 0.0, -dx) * rsqrt(max(dx * dx + dz * dz, 1e-8)))
        : ((dx < 0.0) ? float3(0.0, 0.0, 1.0) : float3(0.0, 0.0, -1.0));
}

void ComputeArchStretchWeight(float3 pos, float3 localNormal, out float wStretch, out float wTop)
{
    float3 tArch = ComputeArchTangent(pos);
    wStretch = smoothstep(0.55, 0.85, abs(dot(localNormal, tArch)));
    float rZ = abs(localNormal.z) / max(abs(localNormal.x) + abs(localNormal.z), 1e-4);
    wTop = smoothstep(0.30, 0.45, rZ);
}

float2 RotateUVCW(float2 uv, float deg)
{
    if (abs(deg) < 0.001) return uv;
    float r = deg * 0.01745329252;
    float c = cos(r);
    float s = sin(r);
    return float2(uv.x * c + uv.y * s, -uv.x * s + uv.y * c);
}

void EvalArchZUpUV(
    float3 pos,
    float3 localNormal,
    float2 scale,
    float angleDegCW,
    float2 uvOffset,
    float archVOffset,
    out float2 uvU,
    out float2 uvY,
    out float wY)
{
    float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
    float archV = ComputeArchV(pos) + archVOffset;
    uvU = RotateUVCW(RotateUV90CW(float2(pos.y, archV) * scale, _GlobalTextureRotation), angleDegCW) + _GlobalTextureOffset.xy + uvOffset;
    uvY = RotateUVCW(RotateUV90CW(float2(sy * pos.x, pos.z) * scale, _GlobalTextureRotation), angleDegCW) + _GlobalTextureOffset.xy + uvOffset;
    wY = smoothstep(0.68, 0.92, abs(localNormal.y));
}

fixed4 SampleArchTexZUp(
    sampler2D tex,
    float2 uv,
    float3 pos,
    float3 localNormal,
    float2 layerTiling,
    float2 uvOffset,
    float angleDegCW,
    float archVOffset)
{
    fixed4 result = fixed4(1.0, 1.0, 1.0, 1.0);
    if (_ProjectionMode > 0.5)
    {
        float2 baseUv = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale;
        result = tex2D(tex, RotateUVCW(baseUv, angleDegCW) + _GlobalTextureOffset.xy + uvOffset);
    }
    else
    {
        float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
        float2 uvU = float2(0.0, 0.0);
        float2 uvY = float2(0.0, 0.0);
        float wY = 0.0;
        EvalArchZUpUV(pos, localNormal, scale, angleDegCW, uvOffset, archVOffset, uvU, uvY, wY);
        fixed4 cArch = tex2D(tex, uvU);
        float wStretch, wTop;
        ComputeArchStretchWeight(pos, localNormal, wStretch, wTop);
        if (wStretch > 0.001)
        {
            float sx = (localNormal.x < 0.0) ? 1.0 : -1.0;
            float sz = (localNormal.z >= 0.0) ? 1.0 : -1.0;
            float2 uvX = RotateUVCW(RotateUV90CW(float2(pos.y, sx * pos.z) * scale, _GlobalTextureRotation), angleDegCW) + _GlobalTextureOffset.xy + uvOffset;
            float2 uvZ = RotateUVCW(RotateUV90CW(float2(pos.y, sz * pos.x) * scale, _GlobalTextureRotation), angleDegCW) + _GlobalTextureOffset.xy + uvOffset;
            fixed4 cFlat = lerp(tex2D(tex, uvX), tex2D(tex, uvZ), wTop);
            cArch = lerp(cArch, cFlat, wStretch);
        }
        result = lerp(cArch, tex2D(tex, uvY), wY);
    }
    return result;
}

fixed4 SampleArchWrap(sampler2D tex, float3 pos, float3 localNormal, float2 scale, float2 offset)
{
    float archV = ComputeArchV(pos);
    float2 uvU = RotateUV90CW(float2(archV, pos.y) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
    float2 uvY = RotateUV90CW(pos.xz * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
    float wY = smoothstep(0.68, 0.92, abs(localNormal.y));
    fixed4 cArch = tex2D(tex, uvU);
    float wStretch, wTop;
    ComputeArchStretchWeight(pos, localNormal, wStretch, wTop);
    if (wStretch > 0.001)
    {
        float sx = (localNormal.x < 0.0) ? 1.0 : -1.0;
        float sz = (localNormal.z >= 0.0) ? 1.0 : -1.0;
        float2 uvX = RotateUV90CW(float2(sx * pos.z, pos.y) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
        float2 uvZ = RotateUV90CW(float2(sz * pos.x, pos.y) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy + offset;
        fixed4 cFlat = lerp(tex2D(tex, uvX), tex2D(tex, uvZ), wTop);
        cArch = lerp(cArch, cFlat, wStretch);
    }
    return lerp(cArch, tex2D(tex, uvY), wY);
}

fixed4 SampleLayerTex(sampler2D tex, float2 uv, float3 pos, float3 localNormal, float2 layerTiling)
{
    fixed4 result = fixed4(1.0, 1.0, 1.0, 1.0);
    if (_ProjectionMode > 0.5)
        result = tex2D(tex, RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy);
    else
        result = SampleArchWrap(tex, pos, localNormal, layerTiling * _TriplanarScale * _GlobalTextureScale, float2(0.0, 0.0));
    return result;
}

float2 Hash22(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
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

void ApplyAllProjectedStickers(
    float3 localPos,
    float3 localNormal,
    float detailAO,
    inout fixed3 finalAlbedo,
    inout fixed3 finalEmission,
    inout float finalMetallic,
    inout float finalSmoothness,
    inout float customSpecWeight)
{
    if (_StickerCount > 0.5)
    {
        float3 p0 = mul(_StickerMatrix0, float4(localPos, 1.0)).xyz;
        float2 uv0 = ComputeStickerUV(p0, localNormal, _StickerDir0);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D(_StickerTex0, uv0), uv0, p0, localNormal, _StickerDir0, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 1.5)
    {
        float3 p1 = mul(_StickerMatrix1, float4(localPos, 1.0)).xyz;
        float2 uv1 = ComputeStickerUV(p1, localNormal, _StickerDir1);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex1, _StickerTex0, uv1), uv1, p1, localNormal, _StickerDir1, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 2.5)
    {
        float3 p2 = mul(_StickerMatrix2, float4(localPos, 1.0)).xyz;
        float2 uv2 = ComputeStickerUV(p2, localNormal, _StickerDir2);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex2, _StickerTex0, uv2), uv2, p2, localNormal, _StickerDir2, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 3.5)
    {
        float3 p3 = mul(_StickerMatrix3, float4(localPos, 1.0)).xyz;
        float2 uv3 = ComputeStickerUV(p3, localNormal, _StickerDir3);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex3, _StickerTex0, uv3), uv3, p3, localNormal, _StickerDir3, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 4.5)
    {
        float3 p4 = mul(_StickerMatrix4, float4(localPos, 1.0)).xyz;
        float2 uv4 = ComputeStickerUV(p4, localNormal, _StickerDir4);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex4, _StickerTex0, uv4), uv4, p4, localNormal, _StickerDir4, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 5.5)
    {
        float3 p5 = mul(_StickerMatrix5, float4(localPos, 1.0)).xyz;
        float2 uv5 = ComputeStickerUV(p5, localNormal, _StickerDir5);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex5, _StickerTex0, uv5), uv5, p5, localNormal, _StickerDir5, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 6.5)
    {
        float3 p6 = mul(_StickerMatrix6, float4(localPos, 1.0)).xyz;
        float2 uv6 = ComputeStickerUV(p6, localNormal, _StickerDir6);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex6, _StickerTex0, uv6), uv6, p6, localNormal, _StickerDir6, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
    if (_StickerCount > 7.5)
    {
        float3 p7 = mul(_StickerMatrix7, float4(localPos, 1.0)).xyz;
        float2 uv7 = ComputeStickerUV(p7, localNormal, _StickerDir7);
        ApplyProjectedSticker(UNITY_SAMPLE_TEX2D_SAMPLER(_StickerTex7, _StickerTex0, uv7), uv7, p7, localNormal, _StickerDir7, detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, customSpecWeight);
    }
}

struct MasteryBaseState
{
    fixed4 origTex;
    float3 origNormal;
    float detailAO;
    float raidEnvBright;
    float daySkyFactor;
    half3 raidSkyHue;
    float raidCavityAO;
    float3 localNormal;
    float3 localView;
    float3 triW;
    float w1;
    float w2;
    float w3;
    float stockW;
    float texAlpha;
    float masteryMask;
    float ndotv;
    float fresnel;
    fixed3 paintAlbedo;
    fixed3 paintEmission;
    float paintMetallic;
    float paintSmooth;
    float customSpecWeight;
    float customMetalMask;
    fixed3 customSpecColor;
    float2 procBumpTS;
    float procBumpWeight;
    float detailAORaidLift;
    float extraGlossOverride;
    float highMetalSignal;
    float normalKeepTarget;
    float normalKeepBlend;
    float studioEnvScale;
    float studioEnvDamp;
    float studioEnvMinMetalFloor;
    float raidReflectorMin;
    float raidEnvLumaScale;
    fixed3 extraPreStickerEmission;
};

MasteryBaseState InitMasteryBase(Input IN)
{
    MasteryBaseState s = (MasteryBaseState)0;
    s.customSpecWeight = 0.0;
    s.customMetalMask = 0.0;
    s.customSpecColor = fixed3(0.0, 0.0, 0.0);
    s.procBumpTS = float2(0.0, 0.0);
    s.procBumpWeight = 0.0;
    s.detailAORaidLift = 0.0;
    s.extraGlossOverride = 0.0;
    s.highMetalSignal = 0.0;
    s.normalKeepTarget = 1.0;
    s.normalKeepBlend = 0.0;
    s.studioEnvScale = 1.0;
    s.studioEnvDamp = 1.0;
    s.studioEnvMinMetalFloor = 0.0;
    s.raidReflectorMin = 0.0;
    s.raidEnvLumaScale = 1.0;
    s.extraPreStickerEmission = fixed3(0.0, 0.0, 0.0);

    s.origTex = tex2D(_MainTex, IN.uv_MainTex);
    s.origNormal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);

    float origLum = dot(s.origTex.rgb, float3(0.299, 0.587, 0.114));
    s.detailAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), _OriginalDetailStrength);

    s.raidEnvBright = saturate(_MasteryRaidSky.a);
    s.daySkyFactor = saturate(_MasteryRaidSunDir.w) * _InRaid;
    s.raidSkyHue = lerp(half3(1.0, 1.0, 1.0), clamp(_MasteryRaidSky.rgb, half3(0.78, 0.78, 0.78), half3(1.18, 1.18, 1.18)), 0.35);
    s.raidCavityAO = lerp(1.0, saturate(pow(max(origLum, 0.001), 0.45) * 1.15), lerp(0.58, 0.76, s.daySkyFactor));

    s.localNormal = normalize(IN.localNormal);
    s.localView = normalize(IN.localViewDir);
    s.triW = ComputeTriplanarWeights(s.localNormal);

    ComputeLayerWeights(IN.uv_MainTex, s.w1, s.w2, s.w3, s.stockW);

    fixed4 sample1 = (_Layer1UseTex > 0.5) ? SampleLayerTex(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer1Tiling.xy) : fixed4(1, 1, 1, 1);
    fixed4 sample2 = (_Layer2UseTex > 0.5) ? SampleLayerTex(_Layer2Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer2Tiling.xy) : fixed4(1, 1, 1, 1);
    fixed4 sample3 = (_Layer3UseTex > 0.5) ? SampleLayerTex(_Layer3Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer3Tiling.xy) : fixed4(1, 1, 1, 1);

    fixed3 col1 = _Layer1Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample1.rgb, _Layer1TexStrength);
    fixed3 col2 = _Layer2Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample2.rgb, _Layer2TexStrength);
    fixed3 col3 = _Layer3Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), sample3.rgb, _Layer3TexStrength);

    float paintSum = max(s.w1 + s.w2 + s.w3, 0.0001);
    float a1 = lerp(1.0, sample1.a, _Layer1TexStrength);
    float a2 = lerp(1.0, sample2.a, _Layer2TexStrength);
    float a3 = lerp(1.0, sample3.a, _Layer3TexStrength);
    s.texAlpha = (a1 * s.w1 + a2 * s.w2 + a3 * s.w3) / paintSum;
    s.paintAlbedo = (col1 * s.w1 + col2 * s.w2 + col3 * s.w3) / paintSum;
    s.paintMetallic = (_Layer1Metallic * s.w1 + _Layer2Metallic * s.w2 + _Layer3Metallic * s.w3) / paintSum;
    s.paintSmooth = (_Layer1Smoothness * s.w1 + _Layer2Smoothness * s.w2 + _Layer3Smoothness * s.w3) / paintSum;
    s.paintEmission = (_Layer1Emission.rgb * _Layer1EmissionIntensity * s.w1
                     + _Layer2Emission.rgb * _Layer2EmissionIntensity * s.w2
                     + _Layer3Emission.rgb * _Layer3EmissionIntensity * s.w3) / paintSum;

    s.masteryMask = saturate(s.w1 * _MasteryTargetMask.x + s.w2 * _MasteryTargetMask.y + s.w3 * _MasteryTargetMask.z);
    s.ndotv = saturate(dot(s.localNormal, s.localView));
    s.fresnel = pow(1.0 - s.ndotv, max(_FresnelPower, 0.5)) * _FresnelIntensity;
    return s;
}

float3 ComputeFinalMasteryNormal(MasteryBaseState s, float finalMetallic, float effectivePaintWeight)
{
    float highMetalKeep = max(s.highMetalSignal, saturate((finalMetallic - 0.80) * 5.0) * effectivePaintWeight);
    float normalKeep = lerp(1.0, lerp(0.55, 1.0, _OriginalDetailStrength), highMetalKeep);
    normalKeep = lerp(normalKeep, s.normalKeepTarget, s.normalKeepBlend);
    return normalize(float3(s.origNormal.xy * normalKeep + s.procBumpTS * s.procBumpWeight * effectivePaintWeight, max(s.origNormal.z, 0.001)));
}

void FinalizeMasterySurface(Input IN, MasteryBaseState s, inout SurfaceOutputStandardSpecular o)
{
    float effectiveDetailAO = lerp(s.detailAO, max(s.detailAO, 0.88), s.detailAORaidLift);
    fixed3 finalPaintedAlbedo = s.paintAlbedo * effectiveDetailAO;
    float preservedGloss = s.paintSmooth * (0.45 + s.origTex.a * 0.85);
    float metallicGlossOverride = saturate((s.paintMetallic - 0.75) * 4.0) * s.masteryMask;
    float effectiveGlossKeep = _OriginalGlossStrength * lerp(1.0, 0.10, max(metallicGlossOverride, s.extraGlossOverride));
    float finalPaintedSmooth = lerp(s.paintSmooth, saturate(preservedGloss), effectiveGlossKeep);

    float effectivePaintWeight = saturate((1.0 - s.stockW) * s.texAlpha);
    fixed3 finalAlbedo = lerp(s.origTex.rgb, finalPaintedAlbedo, effectivePaintWeight);
    float finalMetallic = lerp(0.25, s.paintMetallic, effectivePaintWeight);
    float finalSmoothness = lerp(s.origTex.a, finalPaintedSmooth, effectivePaintWeight);
    fixed3 finalEmission = min(s.paintEmission * effectivePaintWeight, fixed3(3.2, 3.2, 3.2));

    o.Normal = ComputeFinalMasteryNormal(s, finalMetallic, effectivePaintWeight);

    float preSmoothSat = saturate(finalSmoothness);
    float preMetalSat = saturate(finalMetallic);
    float preMatteAtten = lerp(0.10, 1.0, preSmoothSat * preSmoothSat);
    fixed3 preBaseSpec = lerp(unity_ColorSpaceDielectricSpec.rgb * preMatteAtten, finalAlbedo, preMetalSat);
    fixed3 preSpecColor = lerp(preBaseSpec, s.customSpecColor, s.customSpecWeight * effectivePaintWeight);

    float envStrength = saturate(_StudioReflection * 0.22 * s.studioEnvScale) * (1.0 - _InRaid) * s.studioEnvDamp;
    if (envStrength > 0.001)
    {
        float3 envRefl = normalize(WorldReflectionVector(IN, o.Normal));
        float skyT = smoothstep(-0.15, 0.65, envRefl.y);
        float horizonBand = exp(-abs(envRefl.y) * 5.0);
        fixed3 envSharp = lerp(fixed3(0.08, 0.09, 0.10), fixed3(0.38, 0.46, 0.58), skyT) + fixed3(0.55, 0.58, 0.63) * (horizonBand * 0.40);
        float softKey = pow(saturate(dot(envRefl, normalize(float3(0.45, 0.72, 0.52)))), 5.0) * 0.40;
        float softFill = pow(saturate(dot(envRefl, normalize(float3(-0.65, 0.48, -0.58)))), 6.0) * 0.24;
        envSharp += fixed3(0.95, 0.93, 0.90) * softKey + fixed3(0.75, 0.85, 1.0) * softFill;
        fixed3 envBlur = fixed3(0.32, 0.34, 0.38) + fixed3(0.10, 0.10, 0.11) * (envRefl.y * 0.5 + 0.5);
        fixed3 envSample = lerp(envBlur, envSharp, preSmoothSat * preSmoothSat);
        float isReflector = max(preMetalSat, s.customMetalMask * effectivePaintWeight);
        float grazing = pow(1.0 - s.ndotv, 4.0);
        fixed3 envSpecColor = max(preSpecColor, fixed3(0.16, 0.17, 0.20) * (s.studioEnvMinMetalFloor * step(0.80, preMetalSat)));
        fixed3 envSpecWeight = lerp(envSpecColor * (0.06 + 0.94 * grazing), envSpecColor, isReflector);
        fixed3 rawEnv = (envSample * envSpecWeight * lerp(0.55, 1.0, preSmoothSat)) * envStrength;
        finalEmission = min(finalEmission + rawEnv / (fixed3(1.0, 1.0, 1.0) + rawEnv * 1.60), fixed3(3.2, 3.2, 3.2));
    }

    float raidEnvWeight = saturate(_StudioReflection * 0.95) * _InRaid;
    float raidReflector = max(smoothstep(0.35, 0.75, max(preMetalSat, s.customMetalMask * effectivePaintWeight)), s.raidReflectorMin);
    if (raidEnvWeight * raidReflector * s.raidEnvBright > 0.001)
    {
        float3 envRefl = normalize(WorldReflectionVector(IN, o.Normal));
        float3 sunDir = (dot(_MasteryRaidSunDir.xyz, _MasteryRaidSunDir.xyz) > 0.01) ? normalize(_MasteryRaidSunDir.xyz) : normalize(float3(0.42, 0.68, 0.58));
        float3 fillDir = normalize(float3(-sunDir.x, 0.45, -sunDir.z));
        float skyT = smoothstep(-0.22, 0.55, envRefl.y);
        float sharpLuma = lerp(0.06, 0.52, skyT) + exp(-abs(envRefl.y - 0.05) * 6.5) * 0.48 + exp(-abs(envRefl.y - 0.38) * 4.5) * 0.22 + pow(saturate(dot(envRefl, sunDir)), 8.0) * 0.85 + pow(saturate(dot(envRefl, fillDir)), 6.0) * 0.35 + pow(1.0 - s.ndotv, 2.8) * 0.38;
        float blurLuma = lerp(0.18, 0.48, envRefl.y * 0.5 + 0.5) + pow(1.0 - s.ndotv, 2.8) * 0.15;
        float envLuma = lerp(blurLuma, sharpLuma, preSmoothSat * preSmoothSat) * s.raidEnvLumaScale;
        fixed3 rawRaidEnv = (s.raidSkyHue * envLuma) * preSpecColor * (lerp(0.50, 1.0, preSmoothSat) * s.raidEnvBright * raidEnvWeight * raidReflector);
        finalEmission = min(finalEmission + rawRaidEnv / (fixed3(1.0, 1.0, 1.0) + rawRaidEnv * 0.90), fixed3(3.2, 3.2, 3.2));
    }

    finalEmission = min(finalEmission + s.extraPreStickerEmission, fixed3(3.2, 3.2, 3.2));

    ApplyAllProjectedStickers(IN.localPos, s.localNormal, s.detailAO, finalAlbedo, finalEmission, finalMetallic, finalSmoothness, s.customSpecWeight);

    float smoothSat = saturate(finalSmoothness);
    float metalSat = saturate(finalMetallic);
    float matteSpecAtten = lerp(0.10, 1.0, smoothSat * smoothSat);
    fixed3 baseSpecColor = lerp(unity_ColorSpaceDielectricSpec.rgb * matteSpecAtten, finalAlbedo, metalSat);
    o.Albedo = finalAlbedo * (1.0 - metalSat);
    o.Specular = lerp(baseSpecColor, s.customSpecColor, s.customSpecWeight * effectivePaintWeight);
    o.Smoothness = smoothSat;
    o.Emission = finalEmission;
    float generalRaidOcc = lerp(1.0, s.detailAO, 0.55) * lerp(1.0, lerp(0.62, 0.36, s.daySkyFactor), saturate((metalSat - 0.70) * 3.3));
    o.Occlusion = lerp(1.0, generalRaidOcc, _InRaid);
    o.Alpha = 1.0;
}

#endif // MASTERY_CAMO_COMMON_INCLUDED
