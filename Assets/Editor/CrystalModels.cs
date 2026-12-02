using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 塗れる物(Paintable)の形を、Blender で作った水晶モデル(Assets/Models/Crystal)にするメニュー。
    /// 差し替えるのは MeshFilter のメッシュだけ(当たり判定・スケール・位置・Rigidbody・仕掛けの設定はそのまま)。
    /// 再生中は CrystalLook が同じ差し替えをするので、これはシーン上の見た目を合わせるためのもの。
    /// メニュー: 十個十色 > 塗れる物を水晶モデルにする / 塗れる物を元の形に戻す
    /// </summary>
    public static class CrystalModels
    {
        const string SetPath = "Assets/Resources/" + CrystalMeshSet.ResourcePath + ".asset";

        [MenuItem("十個十色/塗れる物を水晶モデルにする (Main.unity)")]
        static void ToCrystalMenu()
        {
            if (!OpenMain()) return;
            ToCrystal(SceneManager.GetActiveScene());
        }

        [MenuItem("十個十色/塗れる物を元の形に戻す (Main.unity)")]
        static void ToPrimitiveMenu()
        {
            if (!OpenMain()) return;
            ToPrimitive(SceneManager.GetActiveScene());
        }

        /// <summary>バッチモード用: Main.unity を開いて水晶モデルにし、保存する。</summary>
        public static void ToCrystalBatch()
        {
            var scene = EditorSceneManager.OpenScene(StageBaker.ScenePath, OpenSceneMode.Single);
            ToCrystal(scene);
        }

        static bool OpenMain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("十個十色", "再生を止めてから実行してください。", "OK");
                return false;
            }
            var active = SceneManager.GetActiveScene();
            if (active.path == StageBaker.ScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(StageBaker.ScenePath, OpenSceneMode.Single);
            return true;
        }

        static void ToCrystal(Scene scene)
        {
            var set = EnsureSet();
            if (set == null) return;
            int blocks = 0, orbs = 0;
            foreach (var p in Paintables(scene))
            {
                var mf = p.GetComponent<MeshFilter>();
                if (mf == null) continue;
                Undo.RecordObject(mf, "塗れる物を水晶モデルにする");
                bool sphere = mf.sharedMesh != null && mf.sharedMesh.name == "Sphere";
                if (!CrystalLook.SwapMesh(mf, set)) continue;
                if (sphere) orbs++; else blocks++;
                EditorUtility.SetDirty(mf);
            }
            SetPaintBox(0f);
            Save(scene);
            Debug.Log($"[十個十色] 塗れる物を水晶モデルにしました(ブロック {blocks} 個・オーブ {orbs} 個)。{scene.path} を保存しました");
        }

        static void ToPrimitive(Scene scene)
        {
            var set = EnsureSet();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            if (sphere == null) sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            int n = 0;
            foreach (var p in Paintables(scene))
            {
                var mf = p.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || set == null || !set.IsCrystal(mf.sharedMesh)) continue;
                Undo.RecordObject(mf, "塗れる物を元の形に戻す");
                mf.sharedMesh = mf.sharedMesh == set.orb ? sphere : cube;
                EditorUtility.SetDirty(mf);
                n++;
            }
            SetPaintBox(1f);
            Save(scene);
            Debug.Log($"[十個十色] 塗れる物 {n} 個を元の Cube / Sphere に戻しました。{scene.path} を保存しました");
        }

        static System.Collections.Generic.IEnumerable<Paintable> Paintables(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Paintable>(true));

        static void Save(Scene scene)
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// 塗れる物のマテリアル(Paint_○○)の「元の箱の辺を光らせる」処理を切り替え、
        /// 景色を透かす水晶として不透明な物の後に描く順にする。
        /// </summary>
        static void SetPaintBox(float v)
        {
            foreach (var guid in AssetDatabase.FindAssets("Paint_ t:Material", new[] { Paintable.PaletteDir }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || !m.HasProperty("_Box")) continue;
                m.SetFloat("_Box", v);
                CrystalLook.UseGlassQueue(m);
                EditorUtility.SetDirty(m);
            }
        }

        /// <summary>Resources/CrystalMeshes.asset を作る(または FBX の中のメッシュで更新する)。</summary>
        public static CrystalMeshSet EnsureSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<CrystalMeshSet>(SetPath);
            bool created = false;
            if (set == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                set = ScriptableObject.CreateInstance<CrystalMeshSet>();
                created = true;
            }
            var blocks = CrystalMeshSet.BlockNames.Select(LoadMesh).ToArray();
            var orb = LoadMesh(CrystalMeshSet.OrbName);
            if (blocks.Any(b => b == null) || orb == null)
            {
                Debug.LogError($"[十個十色] 水晶モデルが {CrystalMeshSet.ModelDir} に見つかりません。Tools/Blender/make_crystals.py で作ってください");
                return null;
            }
            set.blocks = blocks;
            set.orb = orb;
            if (created) AssetDatabase.CreateAsset(set, SetPath);
            EditorUtility.SetDirty(set);
            return set;
        }

        static Mesh LoadMesh(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{CrystalMeshSet.ModelDir}/{name}.fbx").OfType<Mesh>().FirstOrDefault();
    }

    /// <summary>水晶モデルの FBX の読み込み設定(マテリアル・アニメーションは読まず、法線は FBX のまま=面ごとに平ら)。</summary>
    class CrystalModelImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(CrystalMeshSet.ModelDir + "/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = false;
            mi.addCollider = false;
        }
    }
}
