using System.IO;
using JikkoToiro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JikkoToiroEditor
{
    /// <summary>
    /// Blenderで作った宝石FBXから、宝石マテリアルとプレハブを作るエディタ拡張。
    /// メニュー「十個十色 > 宝石マテリアルとプレハブを作成」で何度でも作り直せる。
    /// 初回はプロジェクトを開いたときに自動で作成する。
    /// </summary>
    [InitializeOnLoad]
    public static class GemAssetBuilder
    {
        const string ModelDir = "Assets/Models/Gems";
        const string MaterialDir = "Assets/Materials/Gems";
        const string PrefabDir = "Assets/Prefabs/Gems";
        const string ShaderName = "JikkoToiro/Gem";
        const float PrefabScale = 0.5f; // Blender上の半径1m → Unityで直径約1m

        struct Look
        {
            public float opacity;     // 1 = 不透明
            public bool faceted;      // カット面
            public float smoothness;
            public float sparkle;
            public float iridescence;
            public float inner;
            public float emission;    // GemData.EmissionOf に掛ける倍率
            public float innerDark;   // 内側の色をどれだけ暗くするか
        }

        static Look LookOf(Gem g)
        {
            switch (g)
            {
                case Gem.Diamond:  return new Look { opacity = 0.30f, faceted = true,  smoothness = 1.00f, sparkle = 5.0f, inner = 1.2f, emission = 0.05f, innerDark = 0.75f };
                case Gem.Onyx:     return new Look { opacity = 1.00f, faceted = false, smoothness = 0.95f, sparkle = 0.6f, inner = 0.2f, emission = 0.30f, innerDark = 0.40f };
                case Gem.Pearl:    return new Look { opacity = 1.00f, faceted = false, smoothness = 0.80f, sparkle = 0.3f, iridescence = 0.15f, inner = 0.4f, emission = 0.10f, innerDark = 0.85f };
                case Gem.Opal:     return new Look { opacity = 0.90f, faceted = false, smoothness = 0.90f, sparkle = 1.5f, iridescence = 0.70f, inner = 0.8f, emission = 0.15f, innerDark = 0.70f };
                case Gem.Amethyst: return new Look { opacity = 0.55f, faceted = true,  smoothness = 0.95f, sparkle = 2.0f, inner = 0.9f, emission = 0.15f, innerDark = 0.45f };
                case Gem.Garnet:   return new Look { opacity = 0.65f, faceted = true,  smoothness = 0.95f, sparkle = 2.0f, inner = 0.8f, emission = 0.30f, innerDark = 0.40f };
                default:           return new Look { opacity = 0.50f, faceted = true,  smoothness = 0.97f, sparkle = 2.5f, inner = 0.9f, emission = 0.15f, innerDark = 0.45f };
            }
        }

        static GemAssetBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (!AssetDatabase.IsValidFolder(PrefabDir)
                    && AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/Gem_Ruby.fbx") != null
                    && Shader.Find(ShaderName) != null)
                    Build();
            };
        }

        [MenuItem("十個十色/宝石マテリアルとプレハブを作成")]
        public static void Build()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[十個十色] シェーダー {ShaderName} が見つかりません。Assets/Shaders/JikkoToiroGem.shader を確認してください。");
                return;
            }
            EnsureFolder(MaterialDir);
            EnsureFolder(PrefabDir);

            int made = 0;
            foreach (Gem g in System.Enum.GetValues(typeof(Gem)))
            {
                if (g == Gem.None) continue;
                string name = g.ToString();
                string fbxPath = $"{ModelDir}/Gem_{name}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (model == null)
                {
                    Debug.LogWarning($"[十個十色] {fbxPath} が見つからないのでスキップしました。");
                    continue;
                }

                var mat = BuildMaterial(g, shader);
                BuildPrefab(g, model, mat);
                made++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[十個十色] 宝石 {made} 個分のマテリアルとプレハブを作成しました ({MaterialDir} / {PrefabDir})");
        }

        static Material BuildMaterial(Gem g, Shader shader)
        {
            string path = $"{MaterialDir}/Gem_{g}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;

            Look look = LookOf(g);
            Color c = GemData.ColorOf(g);
            mat.SetColor("_BaseColor", c);
            mat.SetColor("_InnerColor", Color.Lerp(c, Color.black, look.innerDark));
            mat.SetFloat("_Opacity", look.opacity);
            mat.SetFloat("_Faceted", look.faceted ? 1f : 0f);
            mat.SetFloat("_Smoothness", look.smoothness);
            mat.SetFloat("_SparkleStrength", look.sparkle);
            mat.SetFloat("_Iridescence", look.iridescence);
            mat.SetFloat("_InnerStrength", look.inner);
            mat.SetColor("_EmissionColor", GemData.EmissionOf(g) * look.emission);

            bool opaque = look.opacity >= 0.999f;
            mat.SetFloat("_SrcBlend", opaque ? (float)BlendMode.One : (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", opaque ? (float)BlendMode.Zero : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", opaque ? 1f : 0f);
            mat.SetOverrideTag("RenderType", opaque ? "Opaque" : "Transparent");
            mat.renderQueue = opaque ? (int)RenderQueue.Geometry : (int)RenderQueue.Transparent;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildPrefab(Gem g, GameObject model, Material mat)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = $"Gem_{g}";
            inst.transform.localScale = Vector3.one * PrefabScale;
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
            PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/Gem_{g}.prefab");
            Object.DestroyImmediate(inst);
        }

        [MenuItem("十個十色/宝石をシーンに並べて確認")]
        public static void Showcase()
        {
            var root = new GameObject("GemShowcase");
            Undo.RegisterCreatedObjectUndo(root, "宝石を並べる");
            int i = 0;
            foreach (Gem g in System.Enum.GetValues(typeof(Gem)))
            {
                if (g == Gem.None) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Gem_{g}.prefab");
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                go.transform.localPosition = new Vector3((i - 4.5f) * 1.5f, 1f, 0f);
                i++;
            }
            Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            if (i == 0) Debug.LogWarning("[十個十色] 宝石プレハブがありません。先に「宝石マテリアルとプレハブを作成」を実行してください。");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
