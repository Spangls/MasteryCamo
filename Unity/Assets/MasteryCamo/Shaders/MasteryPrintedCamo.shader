Shader "MasteryCamo/Printed3D"
{
    Properties
    {
        [Header(Original EFT Maps)]
        _MainTex ("Original MainTex", 2D) = "white" {}
        _BumpMap ("Original NormalMap", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 1.0
        _OriginalDetailStrength ("Original Detail Strength", Range(0, 1)) = 0.48
        _OriginalGlossStrength ("Original Gloss Strength", Range(0, 1)) = 0.32

        [Header(Layer Masking)]
        _ZoneMaskTex ("Zone Mask (RGB=L1,L2,L3)", 2D) = "black" {}
        _UseZoneMask ("Use Zone Mask", Float) = 0
        _FallbackLayer ("Fallback Layer (0=Stock 1=L1 2=L2 3=L3)", Float) = 1
        _ProjectionMode ("Projection Mode (0=Triplanar 1=UV)", Float) = 0
        _UseWeaponSpace ("Use Weapon Root Space", Float) = 1
        _TriplanarScale ("Triplanar Scale", Float) = 4.8
        _GlobalTextureScale ("User Texture Scale", Float) = 1.0
        _GlobalTextureRotation ("Global Rotation 90deg Steps (0-3)", Float) = 0
        _GlobalTextureOffset ("Global Texture Offset (XY)", Vector) = (0, 0, 0, 0)

        [Header(Layer 1)]
        _Layer1Color ("Layer 1 Color", Color) = (0.86, 0.87, 0.89, 1)
        _Layer1Tex ("Layer 1 Texture", 2D) = "white" {}
        _Layer1UseTex ("Layer 1 Use Tex", Float) = 0
        _Layer1TexStrength ("Layer 1 Texture Strength", Range(0, 1)) = 1
        _Layer1Tiling ("Layer 1 Tiling", Vector) = (1.5, 1.5, 0, 0)
        _Layer1Metallic ("Layer 1 Metallic", Range(0, 1)) = 0.38
        _Layer1Smoothness ("Layer 1 Smoothness", Range(0, 1)) = 0.72
        _Layer1Emission ("Layer 1 Emission", Color) = (0, 0, 0, 1)
        _Layer1EmissionIntensity ("Layer 1 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 2)]
        _Layer2Color ("Layer 2 Color", Color) = (0.14, 0.15, 0.17, 1)
        _Layer2Tex ("Layer 2 Texture", 2D) = "white" {}
        _Layer2UseTex ("Layer 2 Use Tex", Float) = 0
        _Layer2TexStrength ("Layer 2 Texture Strength", Range(0, 1)) = 1
        _Layer2Tiling ("Layer 2 Tiling", Vector) = (1.5, 1.5, 0, 0)
        _Layer2Metallic ("Layer 2 Metallic", Range(0, 1)) = 0.08
        _Layer2Smoothness ("Layer 2 Smoothness", Range(0, 1)) = 0.74
        _Layer2Emission ("Layer 2 Emission", Color) = (0, 0, 0, 1)
        _Layer2EmissionIntensity ("Layer 2 Emission Intensity", Range(0, 4)) = 0

        [Header(Layer 3)]
        _Layer3Color ("Layer 3 Color", Color) = (0.83, 0.84, 0.86, 1)
        _Layer3Tex ("Layer 3 Texture", 2D) = "white" {}
        _Layer3UseTex ("Layer 3 Use Tex", Float) = 0
        _Layer3TexStrength ("Layer 3 Texture Strength", Range(0, 1)) = 1
        _Layer3Tiling ("Layer 3 Tiling", Vector) = (1, 1, 0, 0)
        _Layer3Metallic ("Layer 3 Metallic", Range(0, 1)) = 0.28
        _Layer3Smoothness ("Layer 3 Smoothness", Range(0, 1)) = 0.52
        _Layer3Emission ("Layer 3 Emission", Color) = (0, 0, 0, 1)
        _Layer3EmissionIntensity ("Layer 3 Emission Intensity", Range(0, 4)) = 0

        [Header(Mastery Shared)]
        _WeaponLengthAxis ("Weapon Length Axis", Vector) = (0, 0, 2.5, 0)
        _TriplanarWrapOffsets ("Auto Arch Wrap Params (XYZ=cx,cz,R)", Vector) = (0, 0, 0, 0)
        _MasteryTargetMask ("Mastery Layer Weights (XYZ=L1,L2,L3)", Vector) = (1, 1, 0, 0)
        _NoiseTex ("Seamless Nebula Noise", 2D) = "gray" {}
        _VeinTex ("Seamless Voronoi Veins", 2D) = "black" {}
        _MasteryColorDeep ("Mastery Deep Color", Color) = (0.04, 0.04, 0.12, 1)
        _MasteryColorMid ("Mastery Mid Color", Color) = (0.12, 0.45, 0.90, 1)
        _MasteryColorHigh ("Mastery High Color", Color) = (0.55, 0.90, 1.0, 1)
        _FresnelColor ("Fresnel Color", Color) = (1.0, 1.0, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.2
        _FresnelIntensity ("Fresnel Intensity", Range(0, 3)) = 0.0
        _ScrollParams ("Scroll Speeds", Vector) = (0, 0, 0, 0)
        _ParallaxDepth ("Parallax Depth", Range(0, 0.15)) = 0.0
        _VeinColor ("Vein Glow Color", Color) = (0.6, 0.9, 1.0, 1)
        _VeinIntensity ("Vein Intensity", Range(0, 4)) = 0.0
        _VeinSharpness ("Vein Sharpness", Range(1, 10)) = 4.0
        _SparkleIntensity ("Sparkle Intensity", Range(0, 2)) = 0.0
        _ReactiveLevel ("Killstreak Reactive Level", Range(0, 2)) = 0
        _StudioReflection ("Studio Softbox Reflection", Range(0, 2)) = 0.56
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

        [Header(Printed 3D)]
        _L1BumpStrength ("L1 Bump Strength", Range(0, 2.5)) = 1.05
        _L2BumpStrength ("L2 Bump Strength", Range(0, 2.5)) = 1.20
        _L1CreviceAO ("L1 Crevice AO Depth", Range(0, 1)) = 0.42
        _L2CreviceAO ("L2 Crevice AO Depth", Range(0, 1)) = 0.52
        _L1GlossMin ("L1 Groove Smoothness", Range(0, 1)) = 0.16
        _L2GlossMin ("L2 Groove Smoothness", Range(0, 1)) = 0.12
        _L1AlbedoGain ("L1 Albedo Gain", Range(0.5, 2.0)) = 1.48
        _L2AlbedoGain ("L2 Albedo Gain", Range(0.5, 2.5)) = 1.45
        _L1GrooveMetalRatio ("L1 Groove Metal Ratio", Range(0, 1)) = 0.30
        _L2SpecLift ("L2 Ridge Specular Lift", Range(0, 1.5)) = 0.45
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

        half _L1BumpStrength;
        half _L2BumpStrength;
        half _L1CreviceAO;
        half _L2CreviceAO;
        half _L1GlossMin;
        half _L2GlossMin;
        half _L1AlbedoGain;
        half _L2AlbedoGain;
        half _L1GrooveMetalRatio;
        half _L2SpecLift;

        // Packed RGBA map: R=grayscale albedo/AO, G=normal.x, B=normal.y (OpenGL/Unity +Y up), A=gloss mask.
        void SamplePrintedMapZUp(
            sampler2D tex,
            float2 uv,
            float3 pos,
            float3 localNormal,
            float2 layerTiling,
            out float albedoR,
            out float glossA,
            out float3 normDeltaLocal,
            out float2 normDeltaUV)
        {
            if (_ProjectionMode > 0.5)
            {
                float2 uvProj = RotateUV90CW(uv, _GlobalTextureRotation) * layerTiling * _GlobalTextureScale + _GlobalTextureOffset.xy;
                fixed4 p = tex2D(tex, uvProj);
                albedoR = p.r;
                glossA = p.a;
                normDeltaUV = RotateGrad90CCW(float2(p.g * 2.0 - 1.0, p.b * 2.0 - 1.0), _GlobalTextureRotation);
                normDeltaLocal = float3(0.0, 0.0, 0.0);
            }
            else
            {
                float sy = (localNormal.y >= 0.0) ? 1.0 : -1.0;
                float2 scale = layerTiling * _TriplanarScale * _GlobalTextureScale;
                float3 tArch = ComputeArchTangent(pos);
                float2 uvU, uvY;
                float wY;
                EvalArchZUpUV(pos, localNormal, scale, 0.0, float2(0.0, 0.0), 0.0, uvU, uvY, wY);

                fixed4 pU = tex2D(tex, uvU);
                fixed4 pY = tex2D(tex, uvY);

                float2 nU = RotateGrad90CCW(float2(pU.g * 2.0 - 1.0, pU.b * 2.0 - 1.0), _GlobalTextureRotation);
                float2 nY = RotateGrad90CCW(float2(pY.g * 2.0 - 1.0, pY.b * 2.0 - 1.0), _GlobalTextureRotation);

                float3 dU = float3(0.0, nU.x, 0.0) + tArch * nU.y;
                float3 dY = float3(sy * nY.x, 0.0, nY.y);

                float wStretch, wTop;
                ComputeArchStretchWeight(pos, localNormal, wStretch, wTop);
                if (wStretch > 0.001)
                {
                    float sx = (localNormal.x < 0.0) ? 1.0 : -1.0;
                    float sz = (localNormal.z >= 0.0) ? 1.0 : -1.0;
                    float2 uvX = RotateUV90CW(float2(pos.y, sx * pos.z) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    float2 uvZ = RotateUV90CW(float2(pos.y, sz * pos.x) * scale, _GlobalTextureRotation) + _GlobalTextureOffset.xy;
                    fixed4 pX = tex2D(tex, uvX);
                    fixed4 pZ = tex2D(tex, uvZ);
                    pU = lerp(pU, lerp(pX, pZ, wTop), wStretch);

                    float2 nX = RotateGrad90CCW(float2(pX.g * 2.0 - 1.0, pX.b * 2.0 - 1.0), _GlobalTextureRotation);
                    float2 nZ = RotateGrad90CCW(float2(pZ.g * 2.0 - 1.0, pZ.b * 2.0 - 1.0), _GlobalTextureRotation);
                    float3 dX = float3(0.0, nX.x, sx * nX.y);
                    float3 dZ = float3(sz * nZ.y, nZ.x, 0.0);
                    dU = lerp(dU, lerp(dX, dZ, wTop), wStretch);
                }

                albedoR = lerp(pU.r, pY.r, wY);
                glossA = lerp(pU.a, pY.a, wY);
                normDeltaLocal = lerp(dU, dY, wY);
                normDeltaUV = float2(0.0, 0.0);
            }
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            MasteryBaseState s = InitMasteryBase(IN);
            // Alpha channel stores gloss (0 in seams); keep paint fully opaque so stock albedo never bleeds through grooves.
            s.texAlpha = 1.0;

            float paintSum = max(s.w1 + s.w2 + s.w3, 0.0001);
            float nw1 = s.w1 / paintSum;
            float nw2 = s.w2 / paintSum;
            float nw3 = s.w3 / paintSum;

            fixed3 accumAlbedo = fixed3(0.0, 0.0, 0.0);
            fixed3 accumEmission = fixed3(0.0, 0.0, 0.0);
            fixed3 accumSpecColor = fixed3(0.0, 0.0, 0.0);
            float accumMetallic = 0.0;
            float accumSmooth = 0.0;
            float3 accumNormLocal = float3(0.0, 0.0, 0.0);
            float2 accumNormUV = float2(0.0, 0.0);
            float bumpActiveWeight = 0.0;
            float l2GlossMask = 0.0;
            fixed3 l2AlbedoSaved = fixed3(0.0, 0.0, 0.0);
            float editorOnlyLift = saturate((_PreviewLift - 0.85) * 6.67);

            if (nw1 > 0.001)
            {
                float albedo1 = 1.0;
                float gloss1 = 1.0;
                float3 nLocal1 = float3(0.0, 0.0, 0.0);
                float2 nUV1 = float2(0.0, 0.0);
                if (_Layer1UseTex > 0.5)
                    SamplePrintedMapZUp(_Layer1Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer1Tiling.xy, albedo1, gloss1, nLocal1, nUV1);

                float crevice1 = smoothstep(0.0, 0.35, gloss1);
                fixed3 l1Col = saturate(_Layer1Color.rgb * lerp(1.0, albedo1 * _L1AlbedoGain, _Layer1TexStrength)) * lerp(1.0 - _L1CreviceAO, 1.0, crevice1);
                float l1Smo = lerp(_L1GlossMin, _Layer1Smoothness, gloss1);
                float l1Met = _Layer1Metallic * lerp(_L1GrooveMetalRatio, 1.0, smoothstep(0.05, 0.55, gloss1));
                float atten1 = lerp(0.10, 1.0, l1Smo * l1Smo);
                fixed3 l1Spec = lerp(unity_ColorSpaceDielectricSpec.rgb * atten1, l1Col, l1Met);
                fixed3 l1Emit = _Layer1Emission.rgb * _Layer1EmissionIntensity + l1Col * (0.05 * editorOnlyLift);

                accumAlbedo += l1Col * nw1;
                accumMetallic += l1Met * nw1;
                accumSmooth += l1Smo * nw1;
                accumEmission += l1Emit * nw1;
                accumSpecColor += l1Spec * nw1;
                if (_Layer1UseTex > 0.5)
                {
                    accumNormLocal += nLocal1 * (_L1BumpStrength * nw1);
                    accumNormUV += nUV1 * (_L1BumpStrength * nw1);
                    bumpActiveWeight += nw1;
                }
            }

            if (nw2 > 0.001)
            {
                float albedo2 = 1.0;
                float gloss2 = 1.0;
                float3 nLocal2 = float3(0.0, 0.0, 0.0);
                float2 nUV2 = float2(0.0, 0.0);
                if (_Layer2UseTex > 0.5)
                    SamplePrintedMapZUp(_Layer2Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer2Tiling.xy, albedo2, gloss2, nLocal2, nUV2);

                float crevice2 = smoothstep(0.0, 0.35, gloss2);
                fixed3 l2Col = saturate(_Layer2Color.rgb * lerp(1.0, albedo2 * _L2AlbedoGain, _Layer2TexStrength)) * lerp(1.0 - _L2CreviceAO, 1.0, crevice2);
                float l2Smo = lerp(_L2GlossMin, _Layer2Smoothness, gloss2);
                float l2Met = _Layer2Metallic * lerp(0.25, 1.0, crevice2);
                float atten2 = lerp(0.10, 1.0, l2Smo * l2Smo);
                fixed3 l2Dielec = unity_ColorSpaceDielectricSpec.rgb * atten2 * (1.0 + _L2SpecLift * gloss2);
                fixed3 l2Spec = lerp(l2Dielec, l2Col, l2Met);
                fixed3 l2Emit = _Layer2Emission.rgb * _Layer2EmissionIntensity + l2Col * (0.05 * editorOnlyLift);

                accumAlbedo += l2Col * nw2;
                accumMetallic += l2Met * nw2;
                accumSmooth += l2Smo * nw2;
                accumEmission += l2Emit * nw2;
                accumSpecColor += l2Spec * nw2;
                l2GlossMask = gloss2 * nw2;
                l2AlbedoSaved = l2Col;
                if (_Layer2UseTex > 0.5)
                {
                    accumNormLocal += nLocal2 * (_L2BumpStrength * nw2);
                    accumNormUV += nUV2 * (_L2BumpStrength * nw2);
                    bumpActiveWeight += nw2;
                }
            }

            if (nw3 > 0.001)
            {
                fixed4 l3Sample = (_Layer3UseTex > 0.5)
                    ? SampleArchTexZUp(_Layer3Tex, IN.uv_MainTex, IN.localPos, s.localNormal, _Layer3Tiling.xy, float2(0.0, 0.0), 0.0, 0.0)
                    : fixed4(1.0, 1.0, 1.0, 1.0);
                fixed3 l3Col = _Layer3Color.rgb * lerp(fixed3(1.0, 1.0, 1.0), l3Sample.rgb, _Layer3TexStrength);
                float l3Met = _Layer3Metallic;
                float l3Smo = _Layer3Smoothness;
                float atten3 = lerp(0.10, 1.0, l3Smo * l3Smo);
                fixed3 l3Spec = lerp(unity_ColorSpaceDielectricSpec.rgb * atten3, l3Col, l3Met);
                fixed3 l3Emit = _Layer3Emission.rgb * _Layer3EmissionIntensity;

                accumAlbedo += l3Col * nw3;
                accumMetallic += l3Met * nw3;
                accumSmooth += l3Smo * nw3;
                accumEmission += l3Emit * nw3;
                accumSpecColor += l3Spec * nw3;
            }

            s.paintAlbedo = accumAlbedo;
            s.paintMetallic = accumMetallic;
            s.paintSmooth = accumSmooth;
            s.paintEmission = accumEmission;
            s.customSpecColor = accumSpecColor;
            s.customSpecWeight = 1.0;
            s.customMetalMask = saturate(accumMetallic);

            if (bumpActiveWeight > 0.001)
            {
                float3 N = s.localNormal;
                float3 Traw = IN.localTangent.xyz - N * dot(IN.localTangent.xyz, N);
                float tLenSq = dot(Traw, Traw);
                float3 fallbackAxis = (abs(N.y) < 0.9) ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                float3 T = (tLenSq > 1e-5) ? (Traw * rsqrt(tLenSq)) : normalize(cross(fallbackAxis, N));
                float3 B = cross(N, T) * IN.localTangent.w;

                // Positive dot: normDelta encodes surface normal offset directly, not a height gradient.
                float2 bumpTS = (_ProjectionMode > 0.5)
                    ? accumNormUV
                    : float2(dot(accumNormLocal, T), dot(accumNormLocal, B));
                s.procBumpTS = clamp(bumpTS, float2(-0.92, -0.92), float2(0.92, 0.92));
                s.procBumpWeight = saturate(bumpActiveWeight);
            }

            if (l2GlossMask * _InRaid * s.raidEnvBright > 0.001)
            {
                float shAmt = min(s.raidEnvBright, 0.65);
                half3 shSky = s.raidSkyHue * shAmt;
                float grazingL2 = pow(1.0 - s.ndotv, 2.6);
                fixed3 l2RidgeSheen = (l2AlbedoSaved * shSky * 0.18 + shSky * (0.008 + 0.024 * grazingL2)) * l2GlossMask;
                s.extraPreStickerEmission = l2RidgeSheen * (_InRaid * saturate(1.0 - s.stockW));
            }

            FinalizeMasterySurface(IN, s, o);
        }
        ENDCG
    }

    FallBack "Standard"
}
