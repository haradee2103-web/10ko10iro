// 十個十色 ギミック用シェーダー (URP 17 / Unity 6, Forward+ 対応)
// 氷・木・金属・ひびの床・鉄格子・スイッチ・装置の見た目。Blender で作ったテクスチャ(Tools/Blender/make_gimmick_textures.py)を貼る。
// - 箱(Unity の Cube)をどれだけ引き伸ばしても模様が伸びないよう、面ごとに「物体の大きさ(m)」でテクスチャを貼る(_Tiling 枚 / m)。
//   _FaceUV をオンにすると、面ごとに 0〜1 で 1 枚だけ貼る(スイッチのルーンの円盤用)。
// - 箱の辺を細く面取りしたように光らせ、すり減って明るくする(_EdgeWidth / _EdgeWear)。
// - 氷は半透明で、後ろの景色を屈折させて透かす(_Refraction。URP の Opaque Texture を使う)。
// - 鉄格子はすき間を抜く(_Cutoff)。
// URP/Lit と同じ名前(_BaseColor / _EmissionColor / _Surface / _SrcBlend / _DstBlend / _ZWrite)を使うので、
// スクリプトの色・発光・半透明の切り替えはそのまま効く。_BaseColor は「作った時の色(_AuthoredColor)」との比で色を変える
// (同じなら Blender のテクスチャの色そのまま。スイッチが緑になったら、模様を保ったまま緑に寄る)。
Shader "JikkoToiro/Gimmick"
{
    Properties
    {
        _BaseColor ("色(スクリプトが変える)", Color) = (1, 1, 1, 1)
        _AuthoredColor ("作った時の色(この色のときテクスチャそのまま)", Color) = (1, 1, 1, 1)
        _TexTint ("テクスチャの色の掛け算", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BaseMap ("Albedo (A: 不透明さ)", 2D) = "white" {}
        [NoScaleOffset][Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("凹凸の強さ", Range(0, 2)) = 1
        [NoScaleOffset] _MaskMap ("Mask (R 金属 / G 影 / B 光る所 / A なめらかさ)", 2D) = "white" {}
        _Tiling ("1m あたりの枚数", Float) = 0.5
        [Toggle] _FaceUV ("面ごとに 1 枚だけ貼る", Float) = 0
        _Metallic ("金属の強さ", Range(0, 1)) = 1
        _Smoothness ("なめらかさの強さ", Range(0, 2)) = 1
        _OcclusionStrength ("くぼみの影", Range(0, 1)) = 1
        _MaskTint ("光る所に _BaseColor を付ける", Range(0, 1)) = 0
        _EmissionMasked ("発光を光る所だけにする", Range(0, 1)) = 0
        [HDR] _EmissionColor ("発光", Color) = (0, 0, 0, 1)
        _EdgeWidth ("面取りの幅(m)", Range(0, 0.2)) = 0.04
        _EdgeWear ("辺のすり減り(明るさ)", Range(0, 1)) = 0.3
        _EdgeRound ("辺の丸み(光り方)", Range(0, 1)) = 0.6
        _Refraction ("屈折(半透明の時)", Range(0, 0.1)) = 0
        _Cutoff ("抜き(0 で抜かない)", Range(0, 1)) = 0

        [HideInInspector] _Surface ("__surface", Float) = 0
        [HideInInspector] _Blend ("__blend", Float) = 0
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _SrcBlendAlpha ("__srca", Float) = 1
        [HideInInspector] _DstBlendAlpha ("__dsta", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1
        [HideInInspector] _Cull ("__cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _AuthoredColor;
            half4 _TexTint;
            half _BumpScale;
            float _Tiling;
            half _FaceUV;
            half _Metallic;
            half _Smoothness;
            half _OcclusionStrength;
            half _MaskTint;
            half _EmissionMasked;
            half4 _EmissionColor;
            half _EdgeWidth;
            half _EdgeWear;
            half _EdgeRound;
            half _Refraction;
            half _Cutoff;
            half _Surface;
            half _Blend;
            half _SrcBlend;
            half _DstBlend;
            half _SrcBlendAlpha;
            half _DstBlendAlpha;
            half _ZWrite;
            half _Cull;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

        // 物体の各軸の大きさ(m)
        float3 ObjectScale()
        {
            return float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
        }

        // 面ごとの UV と、その面の u / v 方向(物体空間)。箱の面は軸にそろっているので、法線のいちばん大きい軸で面を決める
        void FaceUV(float3 posOS, float3 nOS, out float2 uv, out float3 tOS, out float3 bOS)
        {
            float3 s = ObjectScale();
            float3 a = abs(nOS);
            float3 q = _FaceUV > 0.5 ? (posOS + 0.5) : (posOS + 0.5) * s * _Tiling;
            if (a.x >= a.y && a.x >= a.z)
            {
                float sg = nOS.x >= 0 ? -1.0 : 1.0;       // 外から見て左→右が u
                uv = float2(q.z * sg, q.y);
                tOS = float3(0, 0, sg); bOS = float3(0, 1, 0);
            }
            else if (a.y >= a.z)
            {
                uv = float2(q.x, q.z * (nOS.y >= 0 ? 1.0 : -1.0));
                tOS = float3(1, 0, 0); bOS = float3(0, 0, nOS.y >= 0 ? 1.0 : -1.0);
            }
            else
            {
                float sg = nOS.z >= 0 ? 1.0 : -1.0;
                uv = float2(q.x * sg, q.y);
                tOS = float3(sg, 0, 0); bOS = float3(0, 1, 0);
            }
            if (_FaceUV > 0.5) uv = frac(uv);
        }

        void ClipCutout(float3 posOS, float3 nOS)
        {
            if (_Cutoff > 0.0)
            {
                float2 uv; float3 t, b;
                FaceUV(posOS, nOS, uv, t, b);
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
            }
        }
        ENDHLSL

        // ---------------------------------------------------------------- 表示
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite [_ZWrite]
            Cull [_Cull]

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
                float3 positionOS : TEXCOORD1;
                float3 normalOS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 nOS = normalize(input.normalOS);
                if (!IS_FRONT_VFACE(face, true, false)) nOS = -nOS;   // 裏面(両面表示の時)
                float2 uv; float3 tOS, bOS;
                FaceUV(input.positionOS, nOS, uv, tOS, bOS);

                half4 albedoTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                if (_Cutoff > 0.0) clip(albedoTex.a - _Cutoff);

                // ---- 色: 作った時の色との比で変える。光る所(B)には _BaseColor を直接のせる
                half3 ratio = clamp(_BaseColor.rgb / max(_AuthoredColor.rgb, 0.02h), 0.0h, 4.0h);
                half3 albedo = albedoTex.rgb * _TexTint.rgb;
                albedo = lerp(albedo * ratio, albedo, _MaskTint);
                albedo = lerp(albedo, _BaseColor.rgb * (0.6h + 0.4h * albedoTex.rgb), mask.b * _MaskTint);
                half alpha = saturate(albedoTex.a * _BaseColor.a / max(_AuthoredColor.a, 0.02h));

                // ---- 面取り: 辺までの距離(m)で、辺の近くを明るく・法線を外へ倒す
                float3 s = ObjectScale();
                float3 p = input.positionOS;
                float3 d = (0.5 - abs(p)) * s;
                float mn = min(d.x, min(d.y, d.z)), mx = max(d.x, max(d.y, d.z));
                float mid = d.x + d.y + d.z - mn - mx;                 // 今の面の中で、いちばん近い辺までの距離
                // 箱の面の上だけ(球などには付けない): 箱の面ではどれか1つの座標がちょうど ±0.5
                bool onBox = max(abs(p.x), max(abs(p.y), abs(p.z))) > 0.499;
                half edge = (_EdgeWidth > 0.0 && onBox) ? 1.0h - smoothstep(0.0, _EdgeWidth, mid) : 0.0h;
                float3 outward = sign(p) * step(d, mid + 1e-4);          // 近い辺の側の面の向き

                // ---- 法線(物体空間の面の向き → 世界)
                float3 nW = TransformObjectToWorldNormal(nOS);
                float3 tW = TransformObjectToWorldDir(tOS);
                float3 bW = TransformObjectToWorldDir(bOS);
                float3 n = normalize(tW * nTS.x + bW * nTS.y + nW * nTS.z);
                if (edge > 0.001h)
                    n = normalize(lerp(n, TransformObjectToWorldDir(outward + nOS * 0.6), edge * _EdgeRound));
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));

                albedo = lerp(albedo, albedo * 1.35h + 0.06h, edge * _EdgeWear);
                alpha = saturate(alpha + edge * _EdgeWear * 0.5h);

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
                surf.albedo = albedo;
                surf.metallic = saturate(mask.r * _Metallic);
                surf.specular = half3(0, 0, 0);
                surf.smoothness = saturate(mask.a * _Smoothness + edge * _EdgeWear * 0.2h);
                surf.occlusion = lerp(1.0h, mask.g, _OcclusionStrength);
                surf.emission = _EmissionColor.rgb * lerp(1.0h, mask.b, _EmissionMasked);
                surf.alpha = alpha;
                surf.normalTS = half3(0, 0, 1);
                half4 col = UniversalFragmentPBR(inputData, surf);

                // ---- 半透明(氷): 後ろの景色を、表面の凹凸でずらして透かす。不透明に描いて(α=1)透けた分を自分で足す
                if (_Surface > 0.5 && _Refraction > 0.0)
                {
                    float3 nV = TransformWorldToViewDir(n, true);
                    float2 suv = inputData.normalizedScreenSpaceUV;
                    half ndv = saturate(dot(n, v));
                    float2 off = -nV.xy * _Refraction * (1.0 + (1.0 - ndv) * 1.5);
                    half3 behind = SampleSceneColor(saturate(suv + off));
                    half3 tintBehind = lerp(half3(1, 1, 1), albedo / max(max(albedo.r, max(albedo.g, albedo.b)), 0.05h), 0.45h);
                    col.rgb = col.rgb * alpha + behind * tintBehind * (1.0h - alpha);
                    col.a = 1.0h;
                }

                col.rgb = MixFog(col.rgb, inputData.fogCoord);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 normalOS : TEXCOORD1; };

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
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                return o;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                ClipCutout(input.positionOS, normalize(input.normalOS));
                return 0;
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 深度(深度テクスチャ用)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 normalOS : TEXCOORD1; };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                return o;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                ClipCutout(input.positionOS, normalize(input.normalOS));
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 深度＋法線(SSAO 用)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionOS : TEXCOORD1; float3 normalOS : TEXCOORD2; };

            Varyings DNVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                return o;
            }

            half4 DNFrag(Varyings input) : SV_Target
            {
                ClipCutout(input.positionOS, normalize(input.normalOS));
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
