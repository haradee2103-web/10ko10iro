using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 再生中にステージを順に切り替えたり、クリア扱いにしたりするテスト用メニュー(十個十色 > 再生中: …)。
    /// ステージ選択画面を経由せずに全ステージを見て回れる。
    /// </summary>
    public static class PlayStageJump
    {
        const string Next = "十個十色/再生中: 次のステージ _F8";
        const string Prev = "十個十色/再生中: 前のステージ #F8";
        const string Clear = "十個十色/再生中: このステージをクリア扱いにする _F9";

        [MenuItem(Next)]
        static void GoNext() => Jump(+1);

        [MenuItem(Prev)]
        static void GoPrev() => Jump(-1);

        /// <summary>
        /// 結果画面の確認用。ゴールに着いたのと同じ扱いにする。
        /// クリア済みの印とベストタイムは、テスト前の状態に戻す(遊んだ記録を汚さないように)。
        /// </summary>
        [MenuItem(Clear)]
        static void ForceClear()
        {
            var gm = GameManager.Instance;
            string clearKey = $"jikko_clear_{gm.StageIndex}", bestKey = $"jikko_best_{gm.StageIndex}";
            bool hadClear = PlayerPrefs.HasKey(clearKey), hadBest = PlayerPrefs.HasKey(bestKey);
            int clear = PlayerPrefs.GetInt(clearKey, 0);
            float best = PlayerPrefs.GetFloat(bestKey, -1f);
            gm.OnGoal();
            if (hadClear) PlayerPrefs.SetInt(clearKey, clear); else PlayerPrefs.DeleteKey(clearKey);
            if (hadBest) PlayerPrefs.SetFloat(bestKey, best); else PlayerPrefs.DeleteKey(bestKey);
            PlayerPrefs.Save();
        }

        [MenuItem(Next, true)]
        [MenuItem(Prev, true)]
        [MenuItem(Clear, true)]
        static bool CanJump() => Application.isPlaying && GameManager.Instance != null;

        static void Jump(int d)
        {
            var gm = GameManager.Instance;
            int n = gm.StageCount;
            gm.StartStage(((gm.StageIndex + d) % n + n) % n);
        }
    }
}
