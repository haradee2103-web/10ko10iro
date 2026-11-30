using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 再生中にステージを順に切り替えるテスト用メニュー(十個十色 > 再生中: …)。
    /// ステージ選択画面を経由せずに全ステージを見て回れる。
    /// </summary>
    public static class PlayStageJump
    {
        const string Next = "十個十色/再生中: 次のステージ _F8";
        const string Prev = "十個十色/再生中: 前のステージ #F8";

        [MenuItem(Next)]
        static void GoNext() => Jump(+1);

        [MenuItem(Prev)]
        static void GoPrev() => Jump(-1);

        [MenuItem(Next, true)]
        [MenuItem(Prev, true)]
        static bool CanJump() => Application.isPlaying && GameManager.Instance != null;

        static void Jump(int d)
        {
            var gm = GameManager.Instance;
            int n = gm.StageCount;
            gm.StartStage(((gm.StageIndex + d) % n + n) % n);
        }
    }
}
