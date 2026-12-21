using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 試遊データ(どこで詰まり、どこでやめたか)を、遊んだ人のブラウザ/PC の中だけに記録する。
    /// ステージごとに: 始めた回数・クリア回数・一番速いクリアタイム・遊んだ合計時間・やり直し・開いたヒントの段数・落ちた回数。
    /// 送る方法は1つだけ: ポーズや全クリア画面の「感想を送る」で、アンケート(Google フォーム)に要約を入れた状態で開く。
    /// 自動では送らない(名前など個人の情報は記録しない)。
    ///
    /// アンケートを使うには FormUrl と FormEntry を入れる(README「試遊データとアンケート」)。空のままならボタンは出ない。
    /// エディタでは メニュー 十個十色 > 試遊ログを見る / 試遊ログを消す。
    /// </summary>
    public static class PlayLog
    {
        // Google フォームの「事前入力したURLを取得」で作った URL の、? より前と、要約を入れる項目の entry.番号
        // 例: FormUrl = "https://docs.google.com/forms/d/e/XXXX/viewform", FormEntry = "entry.123456789"
        public const string FormUrl = "";
        public const string FormEntry = "";
        public static bool HasForm => !string.IsNullOrEmpty(FormUrl) && !string.IsNullOrEmpty(FormEntry);

        const string Key = "jikko_playlog";
        const int Version = 1;

        [Serializable]
        class StageLog
        {
            public int index;
            public int starts, clears, retries, hints, falls;
            public float best = -1f, time;
        }

        [Serializable]
        class Data
        {
            public int version = Version;
            public List<StageLog> stages = new List<StageLog>();
        }

        static Data data;
        static float unsaved;

        static Data D
        {
            get
            {
                if (data != null) return data;
                try { data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "")); }
                catch { data = null; }
                if (data == null || data.version != Version) data = new Data();
                return data;
            }
        }

        static StageLog S(int index)
        {
            foreach (var s in D.stages) if (s.index == index) return s;
            var n = new StageLog { index = index };
            D.stages.Add(n);
            D.stages.Sort((a, b) => a.index.CompareTo(b.index));
            return n;
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            unsaved = 0f;
        }

        // ---------------------------------------------------------------- 記録(GameManager から呼ぶ)
        public static void Started(int i) { S(i).starts++; Save(); }
        public static void Retried(int i) { S(i).retries++; Save(); }
        public static void Fell(int i) { S(i).falls++; Save(); }

        /// <summary>開いたヒントの段数(そのステージで一番多く開いた段数を残す)。</summary>
        public static void Hint(int i, int level)
        {
            var s = S(i);
            if (level > s.hints) { s.hints = level; Save(); }
        }

        public static void Cleared(int i, float seconds)
        {
            var s = S(i);
            s.clears++;
            if (s.best < 0f || seconds < s.best) s.best = seconds;
            Save();
        }

        /// <summary>遊んでいる間、毎フレーム。保存は 10 秒ごと(毎フレーム書かない)。</summary>
        public static void AddTime(int i, float dt)
        {
            S(i).time += dt;
            unsaved += dt;
            if (unsaved >= 10f) Save();
        }

        // ---------------------------------------------------------------- 要約とアンケート
        /// <summary>
        /// 例: "v1 | ルビー 1: 開始2 クリア1 最速42秒 合計95秒 やり直し1 ヒント0 落下0 / ..."
        /// 遊んでいないステージは書かない。
        /// </summary>
        public static string Summary(Func<int, string> nameOf)
        {
            var sb = new StringBuilder($"v{Version}");
            foreach (var s in D.stages)
            {
                if (s.starts == 0 && s.time < 1f) continue;
                sb.Append(" | ").Append(nameOf != null ? nameOf(s.index) : $"#{s.index + 1}").Append(": ");
                sb.Append($"開始{s.starts} クリア{s.clears} ");
                sb.Append(s.best >= 0f ? $"最速{s.best:0}秒 " : "未クリア ");
                sb.Append($"合計{s.time:0}秒 やり直し{s.retries} ヒント{s.hints} 落下{s.falls}");
            }
            return sb.ToString();
        }

        /// <summary>アンケートを、要約を入れた状態で開く(フォームが設定されていなければ何もしない)。</summary>
        public static void OpenForm(Func<int, string> nameOf)
        {
            if (!HasForm) return;
            Save();
            PlayerPrefs.Save();
            string url = FormUrl + "?usp=pp_url&" + FormEntry + "=" + Uri.EscapeDataString(Summary(nameOf));
            Application.OpenURL(url);
        }

        public static void Clear()
        {
            data = new Data();
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
