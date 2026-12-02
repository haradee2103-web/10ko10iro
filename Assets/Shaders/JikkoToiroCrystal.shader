// 十個十色 水晶シェーダー (URP 17 / Unity 6, Forward+ 対応)
// ビームを当てられる物(Paintable)の見た目。透明なクリスタルガラス: 後ろの景色を屈折させて透かし(URP の Opaque Texture)、
// 表面は鏡のようになめらかに映り込み、丸めた辺が光る。無色のときは澄んだガラス、塗るとその宝石の色のガラスになる。
// URP/Lit と同じ名前の項目(_BaseColor / _EmissionColor / _Smoothness / _SrcBlend / _DstBlend / _ZWrite)を使うので、
// Paintable や Mat の色・発光・半透明(幻影)の切り替えはそのまま効く。
// ※ 景色を透かすので、URP アセットの「Opaque Texture」をオンにしておくこと(Assets/Settings/PC_RPAsset)。
Shader "JikkoToiro/Crystal"
{
    Properties
    {
        _BaseColor ("色", Color) = (0.8, 0.8, 0.8, 1)
        [HDR] _EmissionColor ("発光", Color) = (0, 0, 0, 1)
        _Smoothness ("なめらかさ(未使用・互換用)", Range(0, 1)) = 0.5
        _CrystalSmoothness ("ガラスのなめらかさ", Range(0, 1)) = 0.97
        _Clarity ("透明度(後ろの景色の見え方)", Range(0, 1)) = 0.9
        _ClearTint ("無色のときのガラスの色", Color) = (0.93, 0.97, 1, 1)
        _GemTint ("塗った色の濃さ", Range(0, 1)) = 0.8
        _Refraction ("屈折の強さ", Range(0, 0.15)) = 0.045
        _Dispersion ("虹色のにじみ(分散)", Range(0, 0.3)) = 0.08
        _Magnify ("厚みのゆがみ(中心へ寄せる)", Range(-0.5, 0.5)) = 0.18
        _EdgeWidth ("面取りの幅(m。元の Cube のとき)", Range(0.005, 0.3)) = 0.07
        _EdgeStrength ("辺の光", Range(0, 4)) = 2.2
        _SparkleStrength ("きらめき", Range(0, 4)) = 0.6
        [Toggle] _Box ("元の箱の形(辺の面取りを描く。水晶モデルでは切る)", Float) = 0
        _FacetGlow ("丸めた辺・カット面の光(水晶モデル)", Range(0, 2)) = 1
        [Toggle] _Locked ("塗れない(鉄の帯)", Float) = 0

        // URP/Lit との互換用(Mat.SetTransparent が書き換える)
        [HideInInspector] _Surface ("__surface", Float) = 0
        [HideInInspector] _Blend ("__blend", Float) = 0
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _SrcBlendAlpha ("__srca", Float) = 1
        [HideInInspector] _DstBlendAlpha ("__dsta", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1
    }

    SubShader
    {
        // 後ろの景色(不透明な物を描き終えた画面)を透かすので、不透明な物の後・ほかの半透明の前に描く
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Smoothness;
            half _CrystalSmoothness;
            half _Clarity;
            half4 _ClearTint;
            half _GemTint;
            half _Refraction;
            half _Dispersion;
            half _Magnify;
            half _EdgeWidth;
            half _EdgeStrength;
            half _SparkleStrength;
            half _Box;
            half _FacetGlow;
            half _Locked;
            half _Surface;
            half _Blend;
            half _SrcBlend;
            half _DstBlend;
            half _SrcBlendAlpha;
            half _DstBlendAlpha;
            half _ZWrite;
        CBUFFER_END
        ENDHLSL

        // ---------------------------------------------------------------- 表示
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float3 normalOS   : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 p = input.positionOS;
                float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                half3 baseCol = _BaseColor.rgb;
                half sat = saturate((max(baseCol.r, max(baseCol.g, baseCol.b)) - min(baseCol.r, min(baseCol.g, baseCol.b))) * 2.0);
                half ndv = saturate(dot(n, v));
                half fresnel = 0.04h + 0.96h * pow(1.0h - ndv, 5.0h); // ガラス(屈折率 1.5)の映り込みの強さ

                // ---- 面取り(箱の辺): 辺までの距離をメートルで測り、辺の近くを光らせて法線も少し外へ倒す
                half edge = 0.0h;
                if (_Box > 0.5h)
                {
                    float3 d = (0.5 - abs(p)) * scale;
                    float mn = min(d.x, min(d.y, d.z)), mx = max(d.x, max(d.y, d.z));
                    float mid = d.x + d.y + d.z - mn - mx;
                    edge = 1.0h - smoothstep(0.0, _EdgeWidth, mid);
                    float3 outward = normalize(TransformObjectToWorldDir(sign(p) * step(d, mid + 1e-4)));
                    n = normalize(lerp(n, outward, edge * 0.5));
                }
                else
                {
                    // ---- 水晶モデル: 軸から傾いた面(丸めた辺・オーブのカット面)ほど光らせる。
                    // 物体空間の法線で測るので、縦横比の違うスケールで引き伸ばされても同じ所が光る
                    float3 an = abs(normalize(input.normalOS));
                    half tilt = 1.0h - max(an.x, max(an.y, an.z));
                    edge = saturate(sqrt(tilt / 0.3h)) * _FacetGlow;
                }
                float3 q = p * scale;

                // ---- 照明(URP 標準の PBR で、影・松明・反射プローブまで受ける)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                // ---- 表面: ほぼ黒の鏡面(URP 標準の PBR)。光源のハイライト・松明・反射プローブの映り込みを受ける
                SurfaceData surf = (SurfaceData)0;
                surf.albedo = baseCol * lerp(0.015h, 0.08h, sat);
                surf.metallic = 0.0h;
                surf.specular = half3(0, 0, 0);
                surf.smoothness = _CrystalSmoothness;
                surf.occlusion = 1.0h;
                surf.emission = _EmissionColor.rgb;
                surf.alpha = _BaseColor.a;
                surf.normalTS = half3(0, 0, 1);
                half4 col = UniversalFragmentPBR(inputData, surf);

                // ---- 透過: 後ろの景色を、面の向きに応じてずらして(屈折)取ってくる。
                // 辺の近く・斜めから見た所ほど厚く見えるので大きくずらす。赤・緑・青を少しずつずらして虹色ににじませる
                float3 nV = TransformWorldToViewDir(n, true);
                float bend = _Refraction * (0.35 + edge * 1.6 + (1.0 - ndv) * 1.2);
                float2 suv = inputData.normalizedScreenSpaceUV;
                float2 off = -nV.xy * bend;
                // 中身の詰まったガラスは、正面から見ても後ろの景色が中心へ寄って(ゆがんで)見える
                float4 centerCS = TransformObjectToHClip(float3(0, 0, 0));
                float2 centerUV = ComputeScreenPos(centerCS).xy / max(centerCS.w, 1e-4);
                // (ゆがみは厚みに比例するので、薄い板ほど弱く: いちばん薄い辺 ÷ いちばん長い辺)
                float thin = min(scale.x, min(scale.y, scale.z)) / max(max(scale.x, max(scale.y, scale.z)), 1e-4);
                off += (centerUV - suv) * _Magnify * thin;
                half3 behind;
                behind.r = SampleSceneColor(saturate(suv + off * (1.0 - _Dispersion))).r;
                behind.g = SampleSceneColor(saturate(suv + off)).g;
                behind.b = SampleSceneColor(saturate(suv + off * (1.0 + _Dispersion))).b;
                // 無色は澄んだ薄い青白、塗るとその宝石の色のガラスになる(色の付いたガラス越しに見える)
                // 宝石の色は明るさをそろえて(ガーネットのような暗い色も)はっきり色が付くようにする。
                // オニキスのような黒い宝石は、色ではなく暗いガラスにする
                half peak = max(baseCol.r, max(baseCol.g, baseCol.b));
                half3 hue = baseCol / max(peak, 0.05h);
                half dark = saturate(1.0h - peak * 2.5h);
                half3 tint = lerp(_ClearTint.rgb, lerp(_ClearTint.rgb, hue, _GemTint), sat);
                half clarity = _Clarity * (1.0h - 0.35h * sat) * (1.0h - 0.85h * dark);
                half3 ambient = inputData.bakedGI + 0.12h;
                col.rgb += behind * tint * (1.0h - fresnel) * clarity;
                // 色付きのガラスは中が色で光る(後ろが暗くても、暗い部屋でも色が分かるように)
                col.rgb += hue * baseCol * (ambient + 0.15h) * sat * 0.6h;

                // ---- 辺と縁: 丸めた辺に光が集まって明るく光る。縁はうっすら白く
                half3 glintCol = lerp(half3(1, 1, 1), baseCol, 0.3h * sat);
                col.rgb += glintCol * edge * (ambient + 0.25h) * _EdgeStrength * (0.5h + fresnel);
                col.rgb += glintCol * pow(1.0h - ndv, 3.0h) * (ambient + 0.1h) * 0.35h;
                // ---- きらめき: 区画ごとに小さな光の点を1つ置き、タイミングをずらして瞬かせる(控えめ)
                float3 cq = q * 4.0;
                float3 cell = floor(cq);
                float3 spot = float3(Hash13(cell), Hash13(cell + 17.1), Hash13(cell + 41.7)) * 0.7 + 0.15;
                float dist = length(frac(cq) - spot);
                half star = 1.0h - smoothstep(0.0, 0.06, dist);
                half tw = smoothstep(0.92, 1.0, frac(Hash13(cell + 3.3) * 7.31 + _Time.y * 0.3));
                col.rgb += glintCol * star * tw * _SparkleStrength * 3.0h;

                // ---- 塗れない物: 鉄の帯を2本巻いて、光を抑える
                if (_Locked > 0.5h)
                {
                    float bandDist = abs(abs(p.y) - 0.28) * scale.y;
                    half band = 1.0h - smoothstep(0.05, 0.065, bandDist);
                    half3 iron = half3(0.12h, 0.11h, 0.10h) * (ambient + 0.2h) + fresnel * 0.1h;
                    col.rgb = lerp(col.rgb * 0.55h, iron, band);
                }

                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                col.a = _BaseColor.a;
                return col;
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 影を落とす
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                return o;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 深度(深度テクスチャ用)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            half DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 深度＋法線(SSAO 用)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings DNVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 DNFrag(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0.0); }
            ENDHLSL
        }
    }

    FallBack Off
}
