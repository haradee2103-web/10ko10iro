using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// ゲーム内の案内: 目標の一行表示・ゴールの光の柱と方向の矢印・H キーで開く段階ヒント・詰まった時の案内。
    /// </summary>
    public partial class GameManager
    {
        const string FinalObjective = "ゴールへ進もう";
        const float CheckShowTime = 1.4f;   // 達成した目標に ✓ を付けて見せる秒数
        const float StuckTime = 90f;        // この秒数ヒントを開けずにいたら案内する
        const int StuckRetries = 3;         // この回数やり直したら案内する

        readonly List<StageObjective> objectives = new List<StageObjective>();
        int objectiveIndex;
        float objectiveDoneAt = -1f;        // 今の目標を達成した時刻(負 = まだ)

        readonly List<string> hints = new List<string>();
        int hintLevel;                      // 開けたヒントの段数(やり直しでは閉じない)
        int guideStage = -1;                // 前回案内したステージ(別のステージに行ったらリセット)
        float stageTime;
        int retries;
        bool stuckToastShown;

        Transform goal;
        Texture2D arrowTex;
        GUIStyle hintStyle, objectiveStyle;

        /// <summary>ステージを読み込んだ直後に呼ぶ。info は遊ぶ用に複製したステージの StageInfo(無ければ null)。</summary>
        void BeginGuide(StageInfo info)
        {
            if (guideStage != stageIndex)
            {
                guideStage = stageIndex;
                hintLevel = 0;
                stageTime = 0f;
                retries = 0;
                stuckToastShown = false;
            }

            // 目標(複製側の仕掛けを指すよう、複製した StageInfo から読む)
            objectives.Clear();
            var src = info != null ? info.objectives : Current.objectives;
            if (src != null)
                foreach (var o in src)
                    if (o != null && o.target != null && !string.IsNullOrEmpty(o.text)) objectives.Add(o);
            objectiveIndex = 0;
            objectiveDoneAt = -1f;

            // ヒント(空の段は飛ばす。追加ステージは今の hint だけの1段)
            hints.Clear();
            foreach (var s in new[] { Current.hint1, Current.hint2, Current.hint })
                if (!string.IsNullOrEmpty(s)) hints.Add(s);
            hintLevel = Mathf.Min(hintLevel, hints.Count);

            // ゴールの光の柱
            var g = stageRoot.GetComponentInChildren<Goal>();
            goal = g != null ? g.transform : null;
            if (goal != null) GoalBeacon.Create(stageRoot, goal, GemData.ColorOf(Current.paintGem));
        }

        /// <summary>やり直し(R キー・ポーズのボタン)。</summary>
        void RetryStage()
        {
            retries++;
            StartStage(stageIndex);
        }

        /// <summary>H キー: ヒントを1段開く。</summary>
        void OpenHint()
        {
            if (hints.Count == 0) return;
            if (hintLevel >= hints.Count)
            {
                Toast("ヒントはこれで全部です");
                return;
            }
            hintLevel++;
            Juice.UiClick();
        }

        /// <summary>遊んでいる間、毎フレーム呼ぶ。目標の達成と、詰まった時の案内。</summary>
        void TickGuide()
        {
            stageTime += Time.deltaTime;
            if (!stuckToastShown && hintLevel == 0 && hints.Count > 0 && (stageTime >= StuckTime || retries >= StuckRetries))
            {
                stuckToastShown = true;
                Toast("H でヒントが見られます");
                toastTimer = 4f;
            }

            if (objectiveIndex >= objectives.Count) return;
            if (objectiveDoneAt < 0f)
            {
                if (IsAchieved(objectives[objectiveIndex]))
                {
                    objectiveDoneAt = Time.time;
                    Juice.UiClick();
                }
            }
            else if (Time.time - objectiveDoneAt >= CheckShowTime)
            {
                objectiveIndex++;
                objectiveDoneAt = -1f;
            }
        }

        bool IsAchieved(StageObjective o)
        {
            var t = o.target;
            if (t == null) return true; // 溶けて消えた等
            switch (o.check)
            {
                case ObjectiveCheck.Reach:
                    return PlayerReached(t, o.radius);
                case ObjectiveCheck.Cleared:
                {
                    var p = t.GetComponent<Paintable>();
                    return p == null || p.gem == Gem.None;
                }
            }

            // Auto: 仕掛けの種類から決める
            var door = t.GetComponent<Door>();
            // IsOpen は扉自身の Update の後でしか真にならない(holdTime 0 の時)ので、条件そのものも見る
            if (door != null) return door.IsOpen || door.Condition;
            foreach (var mb in t.GetComponents<MonoBehaviour>())
                if (mb is IActivator a) return a.IsActive;
            if (t.GetComponent<Meltable>() != null)
            {
                foreach (var c in t.GetComponents<Collider>())
                    if (c.enabled) return false;
                return true;
            }
            return PlayerReached(t, o.radius);
        }

        /// <summary>プレイヤーが対象の上(または radius 以内)に来たか。</summary>
        bool PlayerReached(GameObject t, float radius)
        {
            Bounds b = WorldBounds(t);
            Vector3 p = player.transform.position;
            return p.x >= b.min.x - radius && p.x <= b.max.x + radius &&
                   p.z >= b.min.z - radius && p.z <= b.max.z + radius &&
                   p.y >= b.min.y - 0.5f && p.y <= b.max.y + 1.5f + radius;
        }

        /// <summary>
        /// 見た目の形から求めた範囲(飾りで見た目を消した床や、すり抜け中の物でも測れるよう、メッシュと Transform から計算する)。
        /// </summary>
        static Bounds WorldBounds(GameObject t)
        {
            var mf = t.GetComponent<MeshFilter>();
            Bounds local;
            if (mf != null && mf.sharedMesh != null) local = mf.sharedMesh.bounds;
            else if (t.GetComponent<BoxCollider>() is BoxCollider bc) local = new Bounds(bc.center, bc.size);
            else return new Bounds(t.transform.position, Vector3.one);

            var m = t.transform.localToWorldMatrix;
            var wb = new Bounds(m.MultiplyPoint3x4(local.min), Vector3.zero);
            for (int i = 1; i < 8; i++)
            {
                Vector3 c = new Vector3(
                    (i & 1) != 0 ? local.max.x : local.min.x,
                    (i & 2) != 0 ? local.max.y : local.min.y,
                    (i & 4) != 0 ? local.max.z : local.min.z);
                wb.Encapsulate(m.MultiplyPoint3x4(c));
            }
            return wb;
        }

        // ---------------------------------------------------------------- 描画
        /// <summary>左上: ステージ名と今の目標。その下に開けたヒント。</summary>
        void DrawGuidePanel()
        {
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(small) { wordWrap = true, richText = true };
                objectiveStyle = new GUIStyle(small) { fontSize = 19, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            }

            GUI.Box(new Rect(12, 12, 560, 94), GUIContent.none, box);
            Swatch(new Rect(22, 22, 14, 40), GemData.ColorOf(Current.paintGem));
            // β版のステージは題名が「ルビー【燃焼】」、追加ステージは中身の題名なので、色と番号を前に付ける
            string heading = Current.number <= 1 ? Current.title : $"{GemData.NameOf(Current.paintGem)} {Current.number}　{Current.title}";
            GUI.Label(new Rect(44, 18, 520, 34), heading, mid);

            // 今の目標(達成したら ✓ を付けて少し見せてから次へ)
            bool done = objectiveIndex < objectives.Count && objectiveDoneAt >= 0f;
            string text = objectiveIndex < objectives.Count ? objectives[objectiveIndex].text : FinalObjective;
            var oc = GUI.color;
            if (done)
            {
                float k = Mathf.Clamp01((Time.time - objectiveDoneAt) / 0.25f);
                GUI.color = Color.Lerp(Color.white, new Color(0.45f, 1f, 0.55f), k);
                GUI.Label(new Rect(22, 64, 540, 30), "✓ " + text, objectiveStyle);
            }
            else
            {
                GUI.color = new Color(1f, 0.92f, 0.6f);
                GUI.Label(new Rect(22, 64, 540, 30), "目標: " + text, objectiveStyle);
            }
            GUI.color = oc;

            // 開けたヒント
            if (hintLevel <= 0) return;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < hintLevel; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(hints.Count > 1 ? $"{i + 1}. " : "").Append(hints[i]);
            }
            string body = sb.ToString();
            float bh = hintStyle.CalcHeight(new GUIContent(body), 536f);
            string head = $"ヒント {hintLevel}/{hints.Count}" + (hintLevel < hints.Count ? "　(H で次のヒント)" : "");
            GUI.Box(new Rect(12, 112, 560, bh + 44), GUIContent.none, box);
            GUI.Label(new Rect(22, 116, 540, 26), $"<color=#ffd966>{head}</color>", hintStyle);
            GUI.Label(new Rect(22, 142, 536, bh + 4), body, hintStyle);
        }

        /// <summary>ゴールが画面の外や背後にある時、画面の端にゴールの方向を指す矢印を出す。</summary>
        void DrawGoalArrow(float w, float h)
        {
            if (goal == null || player.cam == null) return;
            Vector3 sp = player.cam.WorldToScreenPoint(goal.position);
            // 矢印を置ける範囲(下は操作説明の箱にかからないよう広めに空ける)
            const float margin = 56f, bottom = 150f;
            bool behind = sp.z < 0f;
            float gy = h - sp.y; // GUI 座標(下が +)
            if (!behind && sp.x > margin && sp.x < w - margin && gy > margin && gy < h - margin) return;

            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            Vector2 d = new Vector2(sp.x, sp.y) - c;
            if (behind) d = -d; // 背後の物は画面上で反転して映るので戻す
            d.y = -d.y;         // 画面座標(上が +)→ GUI 座標(下が +)
            if (d.sqrMagnitude < 1f) d = Vector2.up; // 真後ろ: 下向き
            d.Normalize();
            float sx = (c.x - margin) / Mathf.Max(0.0001f, Mathf.Abs(d.x));
            float sy = (d.y > 0f ? h - bottom - c.y : c.y - margin) / Mathf.Max(0.0001f, Mathf.Abs(d.y));
            Vector2 pos = c + d * Mathf.Min(sx, sy);

            if (arrowTex == null) arrowTex = MakeArrowTex();
            Color gc = GemData.ColorOf(Current.paintGem);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            var oldM = GUI.matrix;
            var oldC = GUI.color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, pos);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(pos.x - 22, pos.y - 20, 44, 44), arrowTex);
            GUI.color = new Color(gc.r, gc.g, gc.b, pulse);
            GUI.DrawTexture(new Rect(pos.x - 22, pos.y - 22, 44, 44), arrowTex);
            GUI.matrix = oldM;
            GUI.color = oldC;

            float dist = Vector3.Distance(player.transform.position, goal.position);
            // 距離の文字は矢印の内側に(横向きの時は文字幅ぶん多めに離す)
            Vector2 lp = pos - d * (Mathf.Abs(d.x) * 86f + Mathf.Abs(d.y) * 40f);
            GUI.Label(new Rect(lp.x - 60, lp.y - 13, 120, 26), $"ゴール {dist:0}m", center);
        }

        /// <summary>右向きの三角形(矢印)の画像を作る。</summary>
        static Texture2D MakeArrowTex()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // 左端から右の先端へ細くなる三角形(少しぼかして縁をなめらかに)
                    float fx = (x + 0.5f) / n, fy = Mathf.Abs((y + 0.5f) / n - 0.5f) * 2f;
                    float edge = (1f - fx) * 0.9f - fy;
                    float a = Mathf.Clamp01(edge * n * 0.5f) * (fx > 0.12f ? 1f : Mathf.Clamp01((fx - 0.08f) * n * 0.5f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
