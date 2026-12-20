// 十個十色 ビームのシェーダー (URP / LineRenderer 用、加算で光らせる)
// LineRenderer の textureMode = Stretch で、uv.x = 根元 0 → 先 1、uv.y = 太さの方向 0〜1。
// - 外側: 宝石の色の柔らかい光(中心ほど明るい)
// - 芯: 白く細い線
// - 模様: 2 本のらせんの筋が先へ流れ、ノイズで明るさがゆらぐ
// - 根元は少しぼかして、ワンドの宝石から自然に出て見せる
// _BaseColor の a で全体を消していく(PlayerController が撃った後に下げる)。
// 実行時に Resources.Load で読むので、Assets/Resources に置く(ビルドにも必ず入る)。
Shader "JikkoToiro/Beam"
{
    Properties
    {
        _BaseColor ("色(a = 残りの明るさ)", Color) = (1, 1, 1, 1)
        _CoreColor ("芯の色", Color) = (1, 1, 1, 1)
        _Length ("ビームの長さ(m)。模様の細かさを長さに合わせる", Float) = 10
        _Intensity ("明るさ", Range(0, 4)) = 1.6
        _FlowSpeed ("模様が流れる速さ", Range(0, 60)) = 26
        _StrandScale ("らせんの細かさ(本/m)", Range(0, 30)) = 2.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                float _Length;
                half _Intensity;
                half _FlowSpeed;
                half _StrandScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float x = i.uv.x * _Length;                 // 根元からの距離(m)
                float across = i.uv.y * 2.0 - 1.0;          // -1〜1(太さの方向)
                float d = abs(across);

                // 宝石の色: 暗い宝石(オニキス等)でも見えるよう、明るさをそろえる
                half3 c = _BaseColor.rgb;
                half peak = max(c.r, max(c.g, c.b));
                half3 hue = c / max(peak, 0.18h);

                // 外側の光(中心ほど明るい)と、白い芯
                half glow = pow(saturate(1.0 - d), 1.8);
                half core = smoothstep(0.22, 0.0, d);

                // らせんの筋 2 本(根元から先へ流れる)
                float a = across * 1.5708;                  // 太さの方向を角度として使う
                float s1 = sin(x * _StrandScale * 6.2832 - t * _FlowSpeed + a * 2.0);
                float s2 = sin(x * _StrandScale * 4.4 - t * _FlowSpeed * 0.8 - a * 2.0 + 1.7);
                half strands = pow(saturate(max(s1, s2)), 6.0) * saturate(1.0 - d * 0.8);

                // 流れるノイズ(明るさのゆらぎ)
                half n = Noise(float2(x * 2.5 - t * _FlowSpeed * 0.35, across * 2.0 + 7.0));
                half n2 = Noise(float2(x * 7.0 - t * _FlowSpeed * 0.6, across * 4.0));
                half flick = 0.65 + 0.35 * n + 0.2 * n2;

                // 根元はぼかす(ワンドの宝石から出る)・先は着弾点で少し明るく
                half root = smoothstep(0.0, 0.05, i.uv.x);
                half tip = 1.0 + 0.6 * smoothstep(0.93, 1.0, i.uv.x);

                half3 col = hue * (glow * flick * 1.35 + strands * 1.1) + _CoreColor.rgb * core * (0.5 + 0.3 * n2);
                col *= _Intensity * root * tip * _BaseColor.a * i.color.a;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
