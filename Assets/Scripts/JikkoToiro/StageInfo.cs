using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// シーンに配置したステージのルートに付ける情報。子オブジェクトがステージの中身。
    /// 再生中はこのオブジェクト自体は非表示の「原本」になり、遊ぶたびに複製して使う(Rでやり直すと原本の状態に戻る)。
    /// </summary>
    public class StageInfo : MonoBehaviour
    {
        [Tooltip("ステージ番号(0始まり)。この順にステージ選択に並ぶ")]
        public int index;
        public Gem paintGem = Gem.Ruby;
        public string title = "";
        [TextArea(2, 5)] public string hint = "";

        [Header("スタート地点(このオブジェクトから見たローカル座標)")]
        public Vector3 spawn = new Vector3(0f, 0.05f, 1f);
        public float spawnYaw;

        [Tooltip("その色の中での番号(β版の10ステージは 1、追加ステージは 4〜7)")]
        public int number = 1;

        [Header("ルール")]
        public bool dark;
        public bool allowBleach = true;
        [Tooltip("同時に塗れる数(0 = 制限なし)")]
        public int paintLimit;
        [Tooltip("Q キーで持ち替えられる2つめの色(None = なし)")]
        public Gem extraGem = Gem.None;

        public StageDef ToDef() => new StageDef
        {
            paintGem = paintGem,
            title = title,
            hint = hint,
            spawn = spawn,
            spawnYaw = spawnYaw,
            dark = dark,
            allowBleach = allowBleach,
            number = number,
            paintLimit = paintLimit,
            extraGem = extraGem,
        };

        public void CopyFrom(StageDef d)
        {
            paintGem = d.paintGem;
            title = d.title;
            hint = d.hint;
            spawn = d.spawn;
            spawnYaw = d.spawnYaw;
            dark = d.dark;
            allowBleach = d.allowBleach;
            number = d.number;
            paintLimit = d.paintLimit;
            extraGem = d.extraGem;
        }

        void OnDrawGizmos()
        {
            // スタート地点を表示
            Vector3 p = transform.TransformPoint(spawn);
            Gizmos.color = GemData.ColorOf(paintGem);
            Gizmos.DrawWireCube(p + Vector3.up * 0.9f, new Vector3(0.7f, 1.8f, 0.7f));
            Vector3 fwd = Quaternion.Euler(0f, spawnYaw + transform.eulerAngles.y, 0f) * Vector3.forward;
            Gizmos.DrawLine(p + Vector3.up * 1.6f, p + Vector3.up * 1.6f + fwd * 1.5f);
        }
    }
}
