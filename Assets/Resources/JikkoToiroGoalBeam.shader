// 十個十色 ゴールの光の柱 (URP、加算)
// GoalBeacon がコードで作る筒(ふた無し、uv.y = 下 0 → 上 1、uv.x = 周り)に使う。
// - 正面から見た所ほど明るく、ふちは消える(光の柱に厚みがあるように見える)
// - 上へ流れる明るい帯と、ゆらぐ縦の筋
// - 根元はふわっと出て、上へいくほど薄れる
// 実行時に Resources.Load で読むので、Assets/Resources に置く(ビルドにも必ず入る)。
Shader "JikkoToiro/GoalBeam"
{
    Properties
    {
        _Color ("色(a = 明るさ)", Color) = (1, 1, 1, 1)
        _Height ("柱の高さ(m)。模様の細かさを合わせる", Float) = 6
        _Intensity ("明るさ", Range(0, 4)) = 1.2
        _Flow ("帯が昇る速さ", Range(0, 4)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "GoalBeam"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Height;
                half _Intensity;
                half _Flow;
            CBUFFER_END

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
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndv = saturate(abs(dot(n, v)));
                float body = pow(ndv, 2.5);                           // 正面ほど明るく、ふちは消える

                float y = i.uv.y * _Height;
                float t = _Time.y;
                float a = i.uv.x * 6.2831853;
                // ゆらぐ縦の筋
                float streak = 0.5 + 0.5 * sin(a * 5.0 + sin(y * 0.7 - t * 1.3) * 1.5);
                streak *= 0.5 + 0.5 * sin(a * 3.0 - y * 0.4 + t * 0.9);
                // 上へ昇る明るい帯
                float f = frac(y * 0.22 - t * _Flow);
                float band = smoothstep(0.0, 0.35, f) * smoothstep(1.0, 0.45, f);

                float fade = smoothstep(0.0, 0.06, i.uv.y) * (1.0 - smoothstep(0.35, 1.0, i.uv.y));
                float k = body * (0.5 + 0.3 * streak + 0.45 * band) * fade * _Intensity * _Color.a;
                return half4(_Color.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
