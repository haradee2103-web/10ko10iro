using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 一回限りの修正: Main.unity のオニキス3(穴を埋める)の向こう岸を 10cm 上げ、オニキス4(必要な物だけ寄せる)の鉄の箱を動かす。
    /// ほかのステージ・手で編集した部分には触れない。実行後に全ステージを飾り直して保存する。
    /// </summary>
    public static class OnyxStagePatch
    {
        [MenuItem("十個十色/(一回限り) オニキス3・4の配置を直す")]
        static void Run()
        {
            if (Application.isPlaying) { Debug.LogError("[OnyxStagePatch] 再生を止めてから実行してください"); return; }
            var stages = Object.FindObjectsByType<StageInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var hole = stages.FirstOrDefault(s => s.paintGem == Gem.Onyx && s.number == 5);
            var pick = stages.FirstOrDefault(s => s.paintGem == Gem.Onyx && s.number == 6);
            int changed = 0;

            if (hole != null)
            {
                foreach (Transform t in hole.transform)
                {
                    if (!t.name.StartsWith("Ledge")) continue;
                    Vector3 lp = t.localPosition;
                    if (Mathf.Abs(lp.z - 22.8f) > 0.05f || Mathf.Abs(t.localScale.x - 2.5f) > 0.05f) continue;
                    if (t.localScale.y > 2.05f) { Debug.Log("[OnyxStagePatch] 向こう岸は直し済み"); continue; }
                    Undo.RecordObject(t, "Onyx patch");
                    t.localPosition = lp + Vector3.up * 0.05f;
                    t.localScale = t.localScale + Vector3.up * 0.1f;
                    changed++;
                }
            }
            if (pick != null)
            {
                foreach (Transform t in pick.transform)
                {
                    if (!t.name.StartsWith("MetalCrate")) continue;
                    Undo.RecordObject(t, "Onyx patch");
                    t.localPosition = new Vector3(3f, -2f, 13f);
                    changed++;
                }
            }
            Debug.Log($"[OnyxStagePatch] {changed} 個を直しました");
            EditorSceneManager.MarkSceneDirty(hole != null ? hole.gameObject.scene : UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            DungeonDresser.DressBatch(); // 飾り(床タイル)を新しい高さに合わせて付け直し、保存する
            Debug.Log("[OnyxStagePatch] 飾り直して保存しました");
        }
    }
}
