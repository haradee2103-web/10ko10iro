using System;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>目標を達成したとみなす条件。</summary>
    public enum ObjectiveCheck
    {
        [Tooltip("仕掛けの種類から自動で決める(扉 = 開いた / スイッチ・受電器・センサー = ON / 溶ける壁 = 消えた / それ以外 = 近くに来た)")]
        Auto,
        [Tooltip("プレイヤーが対象の上か、radius 以内に来た")]
        Reach,
        [Tooltip("対象(塗れる物)の色が消えた")]
        Cleared,
    }

    /// <summary>
    /// ステージの目標1段ぶん。上から順に達成していき、どれにも当てはまらない最後は「ゴールへ進もう」になる。
    /// target はステージの中の物を指定する(遊ぶ時の複製でも、複製側の同じ物を指す)。
    /// </summary>
    [Serializable]
    public class StageObjective
    {
        [Tooltip("HUD に出す目標の文。答えは書かず、何を達成すればいいかだけにする")]
        public string text = "";
        [Tooltip("達成を判定する仕掛け(扉・スイッチ・受電器・溶ける壁・床など)")]
        public GameObject target;
        public ObjectiveCheck check = ObjectiveCheck.Auto;
        [Tooltip("Reach の時、対象のまわりこの距離まで来たら達成")]
        public float radius;

        public StageObjective() { }

        public StageObjective(string text, GameObject target, ObjectiveCheck check = ObjectiveCheck.Auto, float radius = 0f)
        {
            this.text = text;
            this.target = target;
            this.check = check;
            this.radius = radius;
        }

        public StageObjective(string text, Component target, ObjectiveCheck check = ObjectiveCheck.Auto, float radius = 0f)
            : this(text, target != null ? target.gameObject : null, check, radius) { }
    }
}
