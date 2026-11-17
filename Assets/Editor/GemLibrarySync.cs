using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// Resources/GemLibrary.asset に宝石プレハブ(Assets/Prefabs/Gems)の参照を登録する。
    /// プロジェクトを開いた時・宝石プレハブが変わった時に自動で更新される。
    /// </summary>
    public class GemLibrarySync : AssetPostprocessor
    {
        const string AssetPath = "Assets/Resources/GemLibrary.asset";

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += Sync;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
                if (p.StartsWith(GemLibrary.PrefabDir)) { EditorApplication.delayCall += Sync; return; }
        }

        [MenuItem("十個十色/宝石ライブラリを更新")]
        public static void Sync()
        {
            if (!AssetDatabase.IsValidFolder(GemLibrary.PrefabDir)) return;

            var lib = AssetDatabase.LoadAssetAtPath<GemLibrary>(AssetPath);
            bool created = false;
            if (lib == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                lib = ScriptableObject.CreateInstance<GemLibrary>();
                created = true;
            }

            var count = System.Enum.GetValues(typeof(Gem)).Length;
            if (lib.prefabs == null || lib.prefabs.Length != count) lib.prefabs = new GameObject[count];
            bool changed = created;
            foreach (Gem g in System.Enum.GetValues(typeof(Gem)))
            {
                if (g == Gem.None) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GemLibrary.PrefabDir}/Gem_{g}.prefab");
                if (lib.prefabs[(int)g] != prefab) { lib.prefabs[(int)g] = prefab; changed = true; }
            }
            if (!changed) return;

            if (created) AssetDatabase.CreateAsset(lib, AssetPath);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
        }
    }
}
