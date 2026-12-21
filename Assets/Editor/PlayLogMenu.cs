using UnityEditor;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>試遊ログ(PlayLog)をエディタで見る・消す。自分で遊んだ分の確認用。</summary>
    public static class PlayLogMenu
    {
        [MenuItem("十個十色/試遊ログを見る")]
        static void Show() => Debug.Log("[試遊ログ] " + PlayLog.Summary(null));

        [MenuItem("十個十色/試遊ログを消す")]
        static void Clear()
        {
            if (!EditorUtility.DisplayDialog("試遊ログを消す", "このPCに記録された試遊ログを消します。", "消す", "やめる")) return;
            PlayLog.Clear();
            Debug.Log("[試遊ログ] 消しました");
        }
    }
}
