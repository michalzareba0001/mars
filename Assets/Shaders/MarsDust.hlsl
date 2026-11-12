#ifndef MARS_DUST_INCLUDED
#define MARS_DUST_INCLUDED

// Marsjański pył na powierzchniach (budynki, pojazdy, skafandry, skały).
// Ustawienia są globalne (ustawia je skrypt MarsDust.cs) – wspólne dla wszystkich materiałów,
// dzięki temu SRP Batcher dalej działa, a cała baza „brudzi się” spójnie.

TEXTURE2D(_MarsDustNoise);
SAMPLER(sampler_MarsDustNoise);
half4 _MarsDustColor;      // kolor pyłu (linear)
float4 _MarsDustParams;    // x = wysokość pasa pyłu przy ziemi (m), y = siła pyłu przy ziemi,
                           // z = siła pyłu na górnych powierzchniach, w = siła ciemnych zacieków
float4 _MarsDustParams2;   // x = skala szumu (1/m), y = ogólna siła (0 = wyłączony pył)

void ApplyMarsDust(float3 positionWS, half3 normalWS, inout SurfaceData s)
{
    half strength = _MarsDustParams2.y;
    if (strength <= 0.0h) return;

    // Wysokość nad podstawą obiektu (środek modelu stoi na gruncie).
    float baseY = UNITY_MATRIX_M._m13;
    float h = max(0.0, positionWS.y - baseY);
    float scale = _MarsDustParams2.x;

    half nTop = SAMPLE_TEXTURE2D(_MarsDustNoise, sampler_MarsDustNoise, positionWS.xz * scale).r;
    half nSide = SAMPLE_TEXTURE2D(_MarsDustNoise, sampler_MarsDustNoise, float2(positionWS.x + positionWS.z, positionWS.y * 0.7) * scale * 1.6).r;
    half streak = SAMPLE_TEXTURE2D(_MarsDustNoise, sampler_MarsDustNoise, float2((positionWS.x - positionWS.z) * 2.2, positionWS.y * 0.12) * scale).g;

    half up = saturate(normalWS.y);
    half bottom = saturate(1.0h - h / max(0.01, _MarsDustParams.x));
    bottom *= bottom;

    // Pył: pas przy ziemi (nierówny) + górne powierzchnie (dachy, półki).
    half dust = bottom * _MarsDustParams.y * (0.45h + 1.1h * nSide);
    dust += up * up * up * _MarsDustParams.z * (0.35h + 1.3h * nTop);
    dust = saturate(dust * strength);

    // Ciemniejsze zacieki na pionowych ścianach.
    half grime = (1.0h - up) * _MarsDustParams.w * saturate(streak * 1.8h - 0.6h) * strength;
    s.albedo *= 1.0h - grime * 0.35h;

    s.albedo = lerp(s.albedo, _MarsDustColor.rgb, dust);
    s.metallic = lerp(s.metallic, 0.0h, dust);
    s.smoothness = lerp(s.smoothness, 0.12h, dust);
    s.normalTS = normalize(lerp(s.normalTS, half3(0.0h, 0.0h, 1.0h), dust * 0.6h));
}

// Kopia LitPassFragment z URP (LitForwardPass.hlsl) z dodanym pyłem po odczycie materiału.
void MarsDustyLitFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);
    ApplyMarsDust(input.positionWS, normalize(input.normalWS.xyz), surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
