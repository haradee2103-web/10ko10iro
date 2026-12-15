using System.Collections.Generic;
using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// ギミック(氷・木・金属・ひびの床・鉄格子・スイッチ・装置)のマテリアルを、Blender で作ったテクスチャ
    /// (Tools/Blender/make_gimmick_textures.py → Assets/Textures/Gimmick)と JikkoToiro/Gimmick シェーダーにする。
    /// マテリアルのアセット(Assets/Materials/Stage)を書き換えるだけなので、シーンの物はそのまま新しい見た目になる。
    /// ステージを作り直して色(_BaseColor)が上書きされても、_AuthoredColor との比で色を決めるので見た目は保たれる。
    /// </summary>
    public static class GimmickLook
    {
        const string TexDir = "Assets/Textures/Gimmick";
        const string MatDir = "Assets/Materials/Stage";

        class Look
        {
            public string set;
            public float tiling = 0.5f;
            public bool faceUV;
            public Color tint = Color.white;
            public float metallic = 1f, smoothness = 1f, occlusion = 1f;
            public float maskTint, emissionMasked;
            public float edgeWidth = 0.04f, edgeWear = 0.3f, edgeRound = 0.6f;
            public float refraction, cutoff, bump = 1f;
            public bool doubleSided;
        }

        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            // 氷の壁・氷づけの殻(ルビーで溶ける): 半透明で後ろを屈折させる
            { "Ice", new Look { set = "Ice", tiling = 0.3f, edgeWidth = 0.06f, edgeWear = 0.55f, edgeRound = 0.5f, refraction = 0.035f, metallic = 0f } },
            // 滑る氷の床(サファイア): 不透明
            { "IceFloor", new Look { set = "Ice", tiling = 0.25f, tint = new Color(0.92f, 0.97f, 1.04f), edgeWidth = 0.04f, edgeWear = 0.4f, metallic = 0f } },
            // 木の壁・橋・ふた・シーソー(ルビーで燃える)
            { "Wood", new Look { set = "Wood", tiling = 0.5f, edgeWidth = 0.035f, edgeWear = 0.35f, edgeRound = 0.55f } },
            // 鉄の箱・台車・台
            { "Metal", new Look { set = "Metal", tiling = 1f, edgeWidth = 0.03f, edgeWear = 0.6f, edgeRound = 0.7f } },
            // 扉: 暗い鉄板
            { "Door", new Look { set = "Metal", tiling = 0.75f, tint = new Color(0.5f, 0.5f, 0.53f), emissionMasked = 1f, edgeWidth = 0.05f, edgeWear = 0.45f, edgeRound = 0.6f } },
            // ひびの床(ガーネットで割れる)
            { "CrackedFloor", new Look { set = "CrackedStone", tiling = 0.6f, edgeWidth = 0.04f, edgeWear = 0.25f, metallic = 0f, bump = 1.2f } },
            // 鉄格子: すき間を抜く・両面
            { "Grate", new Look { set = "Grate", tiling = 2f, cutoff = 0.5f, doubleSided = true, edgeWidth = 0f } },
            // スイッチ: 面ごとにルーンの円盤。光る所に色(赤→緑)と発光
            { "PressurePlate", new Look { set = "Plate", faceUV = true, maskTint = 1f, emissionMasked = 1f, edgeWidth = 0.03f, edgeWear = 0.3f, metallic = 0f } },
            // 装置: 発電機・受電器・レーザーの出口・センサー。導線だけが光る
            { "Generator", new Look { set = "Device", tiling = 1f, tint = new Color(1.05f, 0.98f, 0.82f), maskTint = 0.5f, emissionMasked = 1f, edgeWidth = 0.03f, edgeWear = 0.5f } },
            { "Receiver", new Look { set = "Device", tiling = 1f, tint = new Color(0.88f, 0.93f, 1.08f), maskTint = 0.5f, emissionMasked = 1f, edgeWidth = 0.03f, edgeWear = 0.5f } },
            { "LaserEmitter", new Look { set = "Device", tiling = 1.5f, tint = new Color(1.15f, 0.8f, 0.75f), maskTint = 0.5f, emissionMasked = 1f, edgeWidth = 0.025f, edgeWear = 0.5f } },
            { "LaserSensor", new Look { set = "Device", tiling = 1.5f, maskTint = 0.5f, emissionMasked = 1f, edgeWidth = 0.025f, edgeWear = 0.5f } },
        };

        [MenuItem("十個十色/ギミックの見た目を Blender のテクスチャにする")]
        public static void Apply()
        {
            var shader = Shader.Find("JikkoToiro/Gimmick");
            if (shader == null) { Debug.LogError("[GimmickLook] シェーダー JikkoToiro/Gimmick が見つからない"); return; }
            int done = 0;
            foreach (var kv in Looks)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{kv.Key}.mat");
                if (m == null) { Debug.LogWarning($"[GimmickLook] {kv.Key}.mat が無い"); continue; }
                var l = kv.Value;
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{l.set}_Albedo.png");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{l.set}_Normal.png");
                var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{l.set}_Mask.png");
                if (albedo == null || normal == null || mask == null) { Debug.LogWarning($"[GimmickLook] {l.set} のテクスチャが足りない"); continue; }

                // 今の色・発光・半透明の設定を引き継ぐ
                Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                Color emi = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                bool transparent = m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
                bool wasGimmick = m.shader == shader;
                Color authored = wasGimmick && m.HasProperty("_AuthoredColor") ? m.GetColor("_AuthoredColor") : baseCol;

                m.shader = shader;
                m.SetColor("_BaseColor", baseCol);
                m.SetColor("_AuthoredColor", authored);
                m.SetColor("_TexTint", l.tint);
                m.SetTexture("_BaseMap", albedo);
                m.SetTexture("_BumpMap", normal);
                m.SetTexture("_MaskMap", mask);
                m.SetFloat("_BumpScale", l.bump);
                m.SetFloat("_Tiling", l.tiling);
                m.SetFloat("_FaceUV", l.faceUV ? 1f : 0f);
                m.SetFloat("_Metallic", l.metallic);
                m.SetFloat("_Smoothness", l.smoothness);
                m.SetFloat("_OcclusionStrength", l.occlusion);
                m.SetFloat("_MaskTint", l.maskTint);
                m.SetFloat("_EmissionMasked", l.emissionMasked);
                m.SetFloat("_EdgeWidth", l.edgeWidth);
                m.SetFloat("_EdgeWear", l.edgeWear);
                m.SetFloat("_EdgeRound", l.edgeRound);
                m.SetFloat("_Refraction", l.refraction);
                m.SetFloat("_Cutoff", l.cutoff);
                m.SetFloat("_Cull", l.doubleSided ? 0f : 2f);
                Mat.SetEmission(m, emi);
                Mat.SetTransparent(m, transparent);
                if (l.cutoff > 0f && !transparent) m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                EditorUtility.SetDirty(m);
                done++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[GimmickLook] {done} 個のマテリアルを Blender のテクスチャにしました");
        }
    }

    /// <summary>Assets/Textures/Gimmick のテクスチャの読み込み設定(法線マップ・マスクは色変換なし)。</summary>
    class GimmickTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Textures/Gimmick/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            if (assetPath.EndsWith("_Normal.png"))
            {
                ti.textureType = TextureImporterType.NormalMap;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = assetPath.EndsWith("_Albedo.png");
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
            }
        }
    }
}
