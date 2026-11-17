// 十個十色 宝石シェーダー (URP 17 / Unity 6)
// 透け感・フチの反射(フレネル)・内側の色・キラッと光るきらめき・オパールの虹色を表現する。
Shader "JikkoToiro/Gem"
{
    Properties
    {
        _BaseColor ("色", Color) = (1, 0.1, 0.2, 1)
        _InnerColor ("内側の色", Color) = (0.5, 0.02, 0.08, 1)
        _Opacity ("不透明度", Range(0, 1)) = 0.55
        [Toggle] _Faceted ("カット面(角ばった反射)", Float) = 1
        _Smoothness ("なめらかさ", Range(0, 1)) = 0.95
        _FresnelPower ("フチの反射の鋭さ", Range(0.5, 8)) = 3
        _ReflectionStrength ("映り込みの強さ", Range(0, 2)) = 1
        _InnerStrength ("内側の明るさ", Range(0, 2)) = 0.8
        _SpecularStrength ("ハイライトの強さ", Range(0, 4)) = 1.5
        _SparkleStrength ("きらめきの強さ", Range(0, 8)) = 2
        _SparkleSpeed ("きらめきの速さ", Range(0, 4)) = 0.6
        _Iridescence ("虹色(オパール用)", Range(0, 1)) = 0
        [HDR] _EmissionColor ("発光", Color) = (0, 0, 0, 1)

        [HideInInspector] _SrcBlend ("__src", Float) = 5
        [HideInInspector] _DstBlend ("__dst", Float) = 10
        [HideInInspector] _ZWrite ("__zw", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _InnerColor;
            half _Opacity;
            half _Faceted;
            half _Smoothness;
            half _FresnelPower;
            half _ReflectionStrength;
            half _InnerStrength;
            half _SpecularStrength;
            half _SparkleStrength;
            half _SparkleSpeed;
            half _Iridescence;
            half4 _EmissionColor;
        CBUFFER_END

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
            float  fogFactor  : TEXCOORD2;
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
            o.fogFactor = ComputeFogFactor(pos.positionCS.z);
            return o;
        }

        half4 Shade(Varyings input, bool backFace)
        {
            UNITY_SETUP_INSTANCE_ID(input);

            float3 nSmooth = normalize(input.normalWS);
            // カット面: 面ごとに平らな法線を使い、角ばった反射にする
            float3 nFlat = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
            nFlat *= sign(dot(nFlat, nSmooth) + 1e-5);
            float3 n = normalize(lerp(nSmooth, nFlat, _Faceted));
            if (backFace) n = -n;

            float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
            Light light = GetMainLight();
            float3 l = light.direction;
            float3 h = normalize(l + v);

            half ndl = saturate(dot(n, l));
            half ndv = saturate(dot(n, v));
            half fresnel = pow(1.0h - ndv, _FresnelPower);
            half perceptualRoughness = 1.0h - _Smoothness;

            // 周りの映り込み(リフレクションプローブ/スカイボックス)
            half3 refl = GlossyEnvironmentReflection(reflect(-v, n), perceptualRoughness, 1.0h);
            // 内側で屈折した光の色
            half3 inner = GlossyEnvironmentReflection(refract(-v, n, 0.6), 0.4h, 1.0h);
            inner = (inner + 0.25h) * _InnerColor.rgb * _InnerStrength;

            half3 ambient = SampleSH(n);
            half3 diffuse = _BaseColor.rgb * (ambient * 0.6h + ndl * light.color * 0.5h);

            half specPow = exp2(_Smoothness * 10.0h + 1.0h);
            half3 spec = pow(saturate(dot(n, h)), specPow) * light.color * _SpecularStrength;

            // きらめき: 面ごとにタイミングをずらして点滅
            float facetId = Hash13(floor(n * 23.0 + 0.5));
            half twinkle = smoothstep(0.92, 1.0, frac(facetId * 7.13 + _Time.y * _SparkleSpeed));
            half sparkle = twinkle * pow(saturate(dot(reflect(-v, n), l)), 6.0) * _SparkleStrength;

            // オパールの虹色: 見る角度と時間で色相が変わる
            half t = ndv * 1.5h + _Time.y * 0.08h + facetId * 0.3h;
            half3 rainbow = 0.5h + 0.5h * cos(6.2832h * (t + half3(0.0h, 0.33h, 0.67h)));

            half3 col;
            if (backFace)
            {
                // 裏面は宝石の奥側: 色を濃くして奥行きを出す
                col = _InnerColor.rgb * (ambient * 0.5h + 0.3h) + inner * 0.6h + sparkle * _BaseColor.rgb;
            }
            else
            {
                col = diffuse + inner + refl * lerp(0.08h, 1.0h, fresnel) * _ReflectionStrength
                    + spec + sparkle * (light.color + _BaseColor.rgb) * 0.5h;
            }
            col = lerp(col, col * 0.5h + rainbow * (0.6h + fresnel), _Iridescence);
            col += _EmissionColor.rgb;
            col = MixFog(col, input.fogFactor);

            half alpha = backFace ? _Opacity * 0.6h : lerp(_Opacity, 1.0h, fresnel * 0.8h);
            alpha = saturate(alpha + sparkle * 0.3h);
            return half4(col, alpha);
        }
        ENDHLSL

        // 1パス目: 裏面(奥側)を先に描く
        Pass
        {
            Name "GemBack"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBack
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 FragBack(Varyings input) : SV_Target { return Shade(input, true); }
            ENDHLSL
        }

        // 2パス目: 表面
        Pass
        {
            Name "GemFront"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragFront
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 FragFront(Varyings input) : SV_Target { return Shade(input, false); }
            ENDHLSL
        }
    }

    // FallBack は付けない: Lit を指定すると Lit 側のパス(影・深度)が混ざり、
    // Unity 6 で「State comes from an incompatible keyword space」エラーが出るため
}
