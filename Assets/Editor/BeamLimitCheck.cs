using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>再生中の確認用: 今のステージで、色の付いていない塗れる物を1つ、プレイヤーが塗ったことにして塗る。</summary>
    public static class BeamLimitCheck
    {
        [MenuItem("十個十色/再生中: ビーム残の確認(1つ塗る)")]
        static void PaintOne()
        {
            var gm = GameManager.Instance;
            if (!Application.isPlaying || gm == null) return;
            if (gm.Current.paintLimit != 0 && gm.BeamsLeft <= 0) { Debug.Log("[BeamLimitCheck] ビームが残っていないので塗れない(正しい動き)"); return; }
            var p = Paintable.All.FirstOrDefault(x => x != null && x.gameObject.activeInHierarchy && x.canPaint && x.gem == Gem.None);
            if (p == null) { Debug.Log("[BeamLimitCheck] 塗れる物が無い"); return; }
            p.SetGem(gm.PaintGem);
            p.byPlayer = true;
            Debug.Log($"[BeamLimitCheck] {p.name} を塗った。残り {gm.BeamsLeft}");
        }

        [MenuItem("十個十色/再生中: ビーム残の確認(1つ塗る)", true)]
        static bool Valid() => Application.isPlaying;
    }
}
