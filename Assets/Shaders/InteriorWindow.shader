// Mars Colony: szyba, przez którą widać wnętrze budynku („interior mapping”).
// Za szybą jest wirtualny pokój W×H×D metrów. Dla każdego piksela liczymy, w którą ścianę/podłogę
// pokoju trafia promień od kamery, i czytamy ten punkt z renderu pokoju zrobionego w Blenderze
// (kamera w odległości C przed otworem pokoju, otwór wypełnia cały obraz).
// UV szyby = metry od jej środka (u w prawo patrząc z zewnątrz, v w górę) – ustawia je skrypt w Blenderze.
// Bez dodatkowej geometrii i bez przezroczystości – tanie, działa też w przeglądarce (WebGL).
Shader "MarsColony/Interior Window"
{
    Properties
    {
        [NoScaleOffset] _RoomTex("Wnętrze (render z Blendera)", 2D) = "black" {}
        _Room("Pokój: szerokość, wysokość, głębokość, odległość kamery (m)", Vector) = (3, 1.2, 3, 3)
        _WindowHeight("Środek okna względem środka pokoju (m)", Float) = 0
        _Brightness("Jasność wnętrza", Float) = 1
        _GlassColor("Odbicie nieba w szybie", Color) = (0.42, 0.38, 0.36, 1)
        _Reflection("Siła odbicia", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Room;
            float _WindowHeight;
            float _Brightness;
            half4 _GlassColor;
            half _Reflection;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "InteriorForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            TEXTURE2D(_RoomTex);
            SAMPLER(sampler_RoomTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(input.normalOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.uv = input.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                // Okna są pionowe: „w górę” szyby = pion świata rzutowany na jej płaszczyznę, „w prawo” (patrząc
                // z zewnątrz) = cross(N, B). Nie używamy tangentów z importu – odbicie osi X przy eksporcie z Blendera
                // odwraca ich znak.
                float3 B = normalize(float3(0, 1, 0) - N * N.y);
                float3 T = cross(N, B);
                float3 toCamera = GetWorldSpaceNormalizeViewDir(i.positionWS); // działa też przy kamerze ortograficznej
                float3 ray = -toCamera;

                // Promień w układzie pokoju: x w prawo, y w górę, z w głąb (normalna szyby patrzy na zewnątrz).
                float3 d = float3(dot(ray, T), dot(ray, B), max(-dot(ray, N), 1e-4));
                d.x = abs(d.x) < 1e-5 ? 1e-5 : d.x;
                d.y = abs(d.y) < 1e-5 ? 1e-5 : d.y;

                float W = _Room.x, H = _Room.y, D = _Room.z, C = _Room.w;
                float3 p0 = float3(clamp(i.uv.x, -0.5 * W, 0.5 * W), clamp(i.uv.y + _WindowHeight, -0.5 * H, 0.5 * H), 0);
                float3 wall = float3(sign(d.x) * 0.5 * W, sign(d.y) * 0.5 * H, D);
                float3 t = (wall - p0) / d;
                float hitT = min(t.x, min(t.y, t.z));
                float3 hit = p0 + hitT * d;

                // Rzut punktu na render pokoju (kamera perspektywiczna w odległości C przed otworem).
                float2 img = 0.5 + 0.5 * float2(hit.x / (0.5 * W), hit.y / (0.5 * H)) * (C / (hit.z + C));
                half3 room = SAMPLE_TEXTURE2D(_RoomTex, sampler_RoomTex, saturate(img)).rgb * _Brightness;

                // Szyba: trochę odbitego nieba, mocniej pod ostrym kątem.
                half fresnel = pow(1.0 - saturate(dot(toCamera, N)), 3.0);
                half3 color = lerp(room, _GlassColor.rgb, saturate(_Reflection * (0.35 + 0.65 * fresnel)));
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            NormalsVaryings NormalsVert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                NormalsVaryings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 NormalsFrag(NormalsVaryings i) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
