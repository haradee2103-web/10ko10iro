using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 塗れる物のマテリアル(Assets/Materials/Stage/Paint_○○.mat)を水晶シェーダーに切り替えるメニュー。
    /// 再生中は Paintable が自動で水晶にするので、これはシーン上での見た目(と、ビルドにシェーダーを含めるため)。
    /// メニュー: 十個十色 > 塗れる物を水晶の見た目にする / 塗れる物の見た目を元に戻す
    /// </summary>
    public static class CrystalConverter
    {
        [MenuItem("十個十色/塗れる物を水晶の見た目にする")]
        public static void Convert() => Switch(Shader.Find(CrystalLook.ShaderName), "水晶");

        [MenuItem("十個十色/塗れる物の見た目を元に戻す")]
        static void Revert() => Switch(Shader.Find("Universal Render Pipeline/Lit"), "URP/Lit");

        static void Switch(Shader shader, string label)
        {
            if (shader == null)
            {
                Debug.LogError($"[十個十色] シェーダーが見つかりません({label})");
                return;
            }
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("Paint_ t:Material", new[] { Paintable.PaletteDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!System.IO.Path.GetFileName(path).StartsWith("Paint_")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == shader) continue;
                int queue = m.renderQueue;
                m.shader = shader;
                m.renderQueue = queue;
                EditorUtility.SetDirty(m);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[十個十色] 塗れる物のマテリアル {n} 個を {label} にしました");
        }
    }
}
