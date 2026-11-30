// 十個十色 幻影シェーダー (URP 17 / Unity 6)
// アメジスト【幻影】で実体が消えた物に重ねる、光る殻。
// フチの光・下から上へ流れる走査線・ゆらぎで「すり抜けられそう」に見せる。加算合成なので暗い部屋でも目立つ。
Shader "JikkoToiro/Phantom"
{
    Properties
    {
        [HDR] _Color ("色", Color) = (0.9, 0.5, 1.6, 1)
        _EdgeWidth ("フチの太さ", Range(0.005, 0.2)) = 0.05
        _EdgeStrength ("フチの明るさ", Range(0, 4)) = 1.6
        _RimPower ("輪郭の光の鋭さ", Range(0.5, 8)) = 2.5
        _RimStrength ("輪郭の光の強さ", Range(0, 2)) = 0.6
        _BandScale ("走査線の細かさ", Range(0.5, 12)) = 3
        _BandSpeed ("走査線の速さ", Range(0, 4)) = 0.8
        _BandStrength ("走査線の強さ", Range(0, 2)) = 0.45
        _Wobble ("ゆらぎの大きさ", Range(0, 0.1)) = 0.02
        _Push ("殻のふくらみ", Range(0, 0.1)) = 0.015
        _Alpha ("全体の濃さ", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Phantom"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _EdgeWidth;
                half _EdgeStrength;
                half _RimPower;
                half _RimStrength;
                half _BandScale;
                half _BandSpeed;
                half _BandStrength;
                half _Wobble;
                half _Push;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(input.normalOS);
                // 法線方向に少しふくらませ、時間で波打たせる
                float wave = sin(_Time.y * 3.1 + ws.y * 4.0 + ws.x * 1.7) * 0.5 + sin(_Time.y * 1.7 + ws.z * 3.3) * 0.5;
                ws += nws * (_Push + wave * _Wobble);
                o.positionWS = ws;
                o.normalWS = nws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = input.uv;
                return o;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                bool front = IS_FRONT_VFACE(face, true, false);
                float3 n = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 面のフチ(箱の辺)を光らせる
                float2 uv = input.uv;
                float edgeDist = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                half edge = 1.0h - smoothstep(0.0, _EdgeWidth, edgeDist);

                // 輪郭の光
                half rim = pow(1.0h - saturate(abs(dot(n, v))), _RimPower) * _RimStrength;

                // 下から上へ流れる走査線
                float bandPos = frac(input.positionWS.y * _BandScale - _Time.y * _BandSpeed);
                half band = smoothstep(0.0, 0.08, bandPos) * (1.0h - smoothstep(0.08, 0.3, bandPos)) * _BandStrength;

                // ちらつき
                half flicker = 0.85h + 0.15h * sin(_Time.y * 11.0 + input.positionWS.y * 2.0);

                half k = (edge * _EdgeStrength + rim + band + 0.06h) * flicker * _Alpha;
                if (!front) k *= 0.5h; // 内側の面は控えめ
                return half4(_Color.rgb * k, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
