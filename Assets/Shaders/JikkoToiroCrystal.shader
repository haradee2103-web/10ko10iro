// 十個十色 水晶シェーダー (URP 17 / Unity 6, Forward+ 対応)
// ビームを当てられる物(Paintable)の見た目。無色のときは虹色がうっすら揺れる白い水晶、塗るとその宝石の色で満たされる。
// URP/Lit と同じ名前の項目(_BaseColor / _EmissionColor / _Smoothness / _SrcBlend / _DstBlend / _ZWrite)を使うので、
// Paintable や Mat の色・発光・半透明の切り替えはそのまま効く。
Shader "JikkoToiro/Crystal"
{
    Properties
    {
        _BaseColor ("色", Color) = (0.8, 0.8, 0.8, 1)
        [HDR] _EmissionColor ("発光", Color) = (0, 0, 0, 1)
        _Smoothness ("なめらかさ(未使用・互換用)", Range(0, 1)) = 0.5
        _CrystalSmoothness ("水晶のなめらかさ", Range(0, 1)) = 0.9
        _InnerStrength ("内側の色の強さ", Range(0, 3)) = 1.1
        _EdgeWidth ("面取りの幅(m)", Range(0.005, 0.3)) = 0.07
        _EdgeStrength ("面取りの光", Range(0, 3)) = 1.6
        _Iridescence ("無色のときの虹色", Range(0, 1)) = 0.5
        _SparkleStrength ("きらめき", Range(0, 4)) = 1.2
        [Toggle] _Box ("元の箱の形(辺の面取りを描く。水晶モデルでは切る)", Float) = 0
        _FacetGlow ("カット面の光(水晶モデルの斜めの面)", Range(0, 2)) = 1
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
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Smoothness;
            half _CrystalSmoothness;
            half _InnerStrength;
            half _EdgeWidth;
            half _EdgeStrength;
            half _Iridescence;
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

            // なめらかな3Dノイズ(水晶の中のくもり)
            float Noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash13(i), n100 = Hash13(i + float3(1,0,0)), n010 = Hash13(i + float3(0,1,0)), n110 = Hash13(i + float3(1,1,0));
                float n001 = Hash13(i + float3(0,0,1)), n101 = Hash13(i + float3(1,0,1)), n011 = Hash13(i + float3(0,1,1)), n111 = Hash13(i + float3(1,1,1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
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
                half fresnel = pow(1.0h - ndv, 4.0h);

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
                    // ---- 水晶モデル: 軸から傾いた面(辺の面取り・角の三角・カット面)ほど光らせる。
                    // 物体空間の法線で測るので、縦横比の違うスケールで引き伸ばされても同じ面が光る
                    float3 an = abs(normalize(input.normalOS));
                    half tilt = 1.0h - max(an.x, max(an.y, an.z));
                    // 浅いカット面(傾き 0.01〜0.05)もうっすら、辺の面取り・角(0.3 前後)ははっきり光る
                    edge = saturate(sqrt(tilt / 0.3h)) * _FacetGlow;
                }

                // ---- 水晶の中: 見る角度でずれる2層のくもり(奥行きがあるように見せる)
                float3 vOS = normalize(TransformWorldToObjectDir(-v));
                float3 q = p * scale;
                float layer1 = Noise3((q - vOS * 0.2) * 1.1 + _Time.y * 0.04);
                float layer2 = Noise3((q - vOS * 0.5) * 2.0 - _Time.y * 0.025);
                half cloud = saturate(0.3h + (layer1 * 0.6 + layer2 * 0.4 - 0.5) * 0.7);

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

                SurfaceData surf = (SurfaceData)0;
                surf.albedo = baseCol * lerp(0.22h, 0.38h, cloud);
                surf.metallic = 0.0h;
                surf.specular = half3(0, 0, 0);
                surf.smoothness = _CrystalSmoothness;
                surf.occlusion = 1.0h;
                surf.emission = _EmissionColor.rgb;
                surf.alpha = _BaseColor.a;
                surf.normalTS = half3(0, 0, 1);
                half4 col = UniversalFragmentPBR(inputData, surf);

                // ---- 水晶らしさ
                half3 ambient = inputData.bakedGI + 0.15h;
                // 内側で屈折した光(色で染まる)
                half3 inner = GlossyEnvironmentReflection(refract(-v, n, 0.65), 0.35h, 1.0h);
                col.rgb += (inner * 0.6h + ambient * 0.5h) * baseCol * (0.4h + cloud * 0.8h) * _InnerStrength;
                // 無色のときは虹色がうっすら揺れる(「色を入れられる器」に見せる)
                half hue = cloud * 1.7h + ndv * 0.8h + _Time.y * 0.07h;
                half3 rainbow = 0.5h + 0.5h * cos(6.2832h * (hue + half3(0.0h, 0.33h, 0.67h)));
                col.rgb += rainbow * ambient * (1.0h - sat) * _Iridescence * (0.15h + fresnel * 1.2h + cloud * 0.3h);
                // 面取りの光とフチの反射
                half3 glintCol = lerp(half3(1, 1, 1), baseCol, 0.35h);
                col.rgb += glintCol * edge * ambient * _EdgeStrength * (0.6h + fresnel);
                col.rgb += glintCol * fresnel * (ambient + 0.2h) * 0.7h;
                // きらめき: 区画ごとに小さな光の点を1つ置き、タイミングをずらして瞬かせる
                float3 cq = q * 4.0;
                float3 cell = floor(cq);
                float3 spot = float3(Hash13(cell), Hash13(cell + 17.1), Hash13(cell + 41.7)) * 0.7 + 0.15;
                float dist = length(frac(cq) - spot);
                half star = 1.0h - smoothstep(0.0, 0.07, dist);
                half tw = smoothstep(0.9, 1.0, frac(Hash13(cell + 3.3) * 7.31 + _Time.y * 0.3));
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
