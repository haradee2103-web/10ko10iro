using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// ゲーム中の UI(IMGUI): HUD・ステージ開始カード・結果画面・ポーズメニュー・操作説明・設定画面。
    /// 画面の高さ 1080 を基準に描き、GUI.matrix で実際の解像度に拡大・縮小する(unityroom の小さい画面でも同じ見た目)。
    /// 見た目は「宝石」でそろえる: 角の丸い暗いパネル、宝石の形のアイコン、宝石の色の差し色。
    /// </summary>
    public partial class GameManager
    {
        const float RefHeight = 1080f;
        float uiScale = 1f;

        // ---------------------------------------------------------------- 画像とスタイル
        static Texture2D texSink, texRing, texPanel, texButton, texButtonHover, texButtonActive, texButtonOn, texKey, texGem, texGemHollow, texWhite;
        GUIStyle panelStyle, buttonStyle, buttonOnStyle, keyStyle, h1Style, h2Style, textStyle, textCenter, smallStyle, smallRight, valueStyle;

        void InitUiKit()
        {
            if (panelStyle != null) return;
            texWhite = Tex(Color.white);
            texPanel = MakeRound(48, 12, new Color(0.05f, 0.05f, 0.08f, 0.84f), new Color(1f, 1f, 1f, 0.16f), 2);
            texButton = MakeRound(48, 10, new Color(0.12f, 0.12f, 0.17f, 0.95f), new Color(1f, 1f, 1f, 0.20f), 2);
            texButtonHover = MakeRound(48, 10, new Color(0.22f, 0.22f, 0.31f, 0.97f), new Color(1f, 1f, 1f, 0.55f), 2);
            texButtonActive = MakeRound(48, 10, new Color(0.32f, 0.32f, 0.44f, 1f), new Color(1f, 1f, 1f, 0.8f), 2);
            texButtonOn = MakeRound(48, 10, new Color(0.30f, 0.26f, 0.12f, 0.97f), new Color(1f, 0.85f, 0.4f, 0.9f), 2);
            texKey = MakeRound(32, 7, new Color(1f, 1f, 1f, 0.10f), new Color(1f, 1f, 1f, 0.55f), 2);
            texGem = MakeGem(64, false);
            texRing = MakeRingTex(96, 3.5f);
            texSink = MakeRound(32, 8, Color.white, Color.white, 0);
            texGemHollow = MakeGem(64, true);

            panelStyle = new GUIStyle { border = new RectOffset(14, 14, 14, 14) };
            panelStyle.normal.background = texPanel;

            buttonStyle = new GUIStyle
            {
                border = new RectOffset(12, 12, 12, 12),
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                richText = true,
            };
            buttonStyle.normal.background = texButton;
            buttonStyle.hover.background = texButtonHover;
            buttonStyle.active.background = texButtonActive;
            buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = Color.white;
            buttonOnStyle = new GUIStyle(buttonStyle);
            buttonOnStyle.normal.background = texButtonOn;
            buttonOnStyle.normal.textColor = new Color(1f, 0.92f, 0.6f);

            keyStyle = new GUIStyle
            {
                border = new RectOffset(8, 8, 8, 8),
                padding = new RectOffset(9, 9, 3, 3),
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
            };
            keyStyle.normal.background = texKey;
            keyStyle.normal.textColor = Color.white;

            h1Style = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
            h2Style = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip, richText = true };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, richText = true };
            textCenter = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false, richText = true };
            smallRight = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleRight };
            valueStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight, richText = true };
            foreach (var st in new[] { h1Style, h2Style, textStyle, textCenter, smallStyle, smallRight, valueStyle })
                st.normal.textColor = Color.white;
        }

        /// <summary>角の丸い四角(縁取り付き)の画像。9スライスで伸ばして使う。</summary>
        static Texture2D MakeRound(int size, int radius, Color fill, Color border, int borderWidth)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    Color c = d > -borderWidth ? border : fill;
                    c.a *= a;
                    px[y * size + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>照準の輪(白い細い円)。GUI.color で塗る色に染める。</summary>
        static Texture2D MakeRingTex(int n, float thick)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            float r = n * 0.5f - thick - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Abs(new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude - r);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(thick * 0.5f + 0.5f - d));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>宝石の形のアイコン(縦長のひし形に、カット面の明暗を付けた白い画像)。GUI.color で宝石の色に染める。</summary>
        static Texture2D MakeGem(int n, bool hollow)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f; // fy: 上が +
                    float r = Mathf.Abs(fx) / 0.72f + Mathf.Abs(fy);
                    float a = Mathf.Clamp01((1f - r) * n * 0.35f);
                    if (a <= 0f) { px[y * n + x] = Color.clear; continue; }
                    float v;
                    if (hollow)
                    {
                        // 縁だけ(脱色ビーム = 色の無い宝石)
                        float inner = Mathf.Clamp01((r - 0.72f) * n * 0.35f);
                        v = 1f;
                        a *= inner;
                    }
                    else
                    {
                        // 上半分は明るく、左右で明暗を分け、中央に小さな面(テーブル)
                        bool table = Mathf.Abs(fx) / 0.72f + Mathf.Abs(fy - 0.15f) < 0.38f;
                        v = fy > 0f ? (fx < 0f ? 1.0f : 0.86f) : (fx < 0f ? 0.70f : 0.56f);
                        if (table) v = 1.0f;
                        float rim = Mathf.Clamp01((r - 0.86f) * 8f);
                        v = Mathf.Lerp(v, 0.45f, rim);
                    }
                    px[y * n + x] = new Color(v, v, v, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // ---------------------------------------------------------------- 部品
        void Panel(Rect r) => GUI.Box(r, GUIContent.none, panelStyle);

        static void Bar(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * prev.a);
            GUI.DrawTexture(r, texWhite);
            GUI.color = prev;
        }

        static void GemIcon(Rect r, Color c, bool hollow = false)
        {
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, prev.a);
            GUI.DrawTexture(r, hollow ? texGemHollow : texGem, ScaleMode.ScaleToFit);
            GUI.color = prev;
        }

        /// <summary>キーの形の札。描いた幅を返す。</summary>
        float KeyCap(float x, float y, string key, float height = 28f)
        {
            float wdt = Mathf.Max(height, keyStyle.CalcSize(new GUIContent(key)).x);
            GUI.Box(new Rect(x, y, wdt, height), key, keyStyle);
            return wdt;
        }

        /// <summary>キーの札と説明を横に並べる。並べ終わった右端の x を返す。</summary>
        float KeyHint(float x, float y, string key, string label, float height = 28f)
        {
            x += KeyCap(x, y, key, height) + 8f;
            float lw = smallStyle.CalcSize(new GUIContent(label)).x;
            GUI.Label(new Rect(x, y, lw + 4f, height), label, smallStyle);
            return x + lw + 18f;
        }

        bool UiButton(Rect r, string label, bool on = false)
        {
            if (!GUI.Button(r, label, on ? buttonOnStyle : buttonStyle)) return false;
            Juice.UiClick();
            return true;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static string FormatTime(float t) => t < 0f ? "--:--.-" : $"{Mathf.FloorToInt(t / 60f)}:{t % 60f:00.0}";

        /// <summary>GUI の今の座標系のまま、pivot を中心に拡大する(GUIUtility.ScaleAroundPivot は全体の拡大と合わせるとずれるため)。</summary>
        static void ScaleAround(Vector2 pivot, float s)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.identity, Vector3.one)
                                    * Matrix4x4.Scale(new Vector3(s, s, 1f))
                                    * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
        }

        static void RotateAround(Vector2 pivot, float deg)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, deg), Vector3.one)
                                    * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
        }

        string StageName(int i) => $"{GemData.NameOf(GemOf(i))} {DisplayNumberOf(i)}";
        /// <summary>見出しの題名。β版のステージは題名が「ルビー【燃焼】」なので「燃焼のきほん」にする。</summary>
        string StageTitle => Current.number <= 1 ? $"{GemData.PowerOf(Current.paintGem)}のきほん" : Current.title;

        /// <summary>ビーム残(あと何個塗れるか)。上限なしなら -1。</summary>
        public int BeamsLeft => Current.paintLimit == 0 ? -1 : Mathf.Max(0, Mathf.Max(0, Current.paintLimit) - Paintable.CountByPlayer());

        // ---------------------------------------------------------------- HUD
        // 配置(1080 基準): 端から 48px 離す(セーフエリアの内側)。余白は 8 / 16 / 32 の3種類
        const float Edge = 48f;

        void DrawHud(float w, float h)
        {
            DrawStagePanel();
            DrawTimeChip(w);
            DrawOpalPanel(w);

            // 照準: 輪 = 今塗れる色、輪の下の弧 = ビーム残、右 = 狙っている物とボタンの吹き出し
            DrawCrosshair(w / 2f, h / 2f);
            DrawAimRing(w / 2f, h / 2f);
            DrawLookPopup(w / 2f, h / 2f);

            DrawUtilPanel();
            DrawEscButton(w);
            DrawBeamKeys(w, h);
            DrawMoveKeys(h);
            DrawJumpKey(w, h);

            if (toastTimer > 0f && !string.IsNullOrEmpty(toast))
            {
                float a = Mathf.Clamp01(toastTimer / 0.3f);
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, a);
                var r = new Rect(w / 2f - 330f, h * 0.66f, 660f, 54f);
                Panel(r);
                Bar(new Rect(r.x + 10f, r.y + 12f, 4f, r.height - 24f), GemData.UiColorOf(PaintGem));
                GUI.Label(new Rect(r.x + 20f, r.y, r.width - 30f, r.height), toast, textCenter);
                GUI.color = prev;
            }

            DrawGoalArrow(w, h);
            DrawIntroCard(w, h);
        }

        /// <summary>左上(視線の入口): 小さくステージ名、大きく今の目標。その下に開けたヒント。</summary>
        void DrawStagePanel()
        {
            const float x = Edge, y = 40f, pw = 560f, ph = 84f;
            Gem g = Current.paintGem;
            Color uc = GemData.UiColorOf(g);
            Panel(new Rect(x, y, pw, ph));
            Bar(new Rect(x + 10f, y + 14f, 4f, ph - 28f), uc);
            string extra = Current.extraGem != Gem.None ? $"　＋ <color=#{Hex(GemData.UiColorOf(Current.extraGem))}>{GemData.NameOf(Current.extraGem)}</color>" : "";
            GUI.Label(new Rect(x + 24f, y + 8f, pw - 40f, 26f),
                $"<color=#{Hex(uc)}><b>{StageName(stageIndex)}</b></color>　<color=#bbbbbb>{StageTitle}</color>{extra}", smallStyle);

            // 今の目標(達成したら ✓ を付けて少し見せてから次へ)
            bool done = objectiveIndex < objectives.Count && objectiveDoneAt >= 0f;
            string text = objectiveIndex < objectives.Count ? objectives[objectiveIndex].text : FinalObjective;
            var big = new GUIStyle(textStyle) { fontSize = 22, wordWrap = false, clipping = TextClipping.Clip };
            if (done)
            {
                float k = Mathf.Clamp01((Time.time - objectiveDoneAt) / 0.25f);
                Color green = Color.Lerp(Color.white, new Color(0.45f, 1f, 0.55f), k);
                GUI.Label(new Rect(x + 24f, y + 38f, pw - 40f, 34f), $"<color=#{Hex(green)}>✓ {text}</color>", big);
            }
            else
            {
                GUI.Label(new Rect(x + 24f, y + 38f, pw - 40f, 34f), $"<color=#{Hex(uc)}>◆</color> {text}", big);
            }

            // 開けたヒント
            if (hintLevel <= 0) return;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < hintLevel; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(hints.Count > 1 ? $"{i + 1}. " : "").Append(hints[i]);
            }
            string body = sb.ToString();
            float bh = textStyle.CalcHeight(new GUIContent(body), pw - 36f);
            float hy = y + ph + 8f + UtilH + 8f; // 目標 → ヒント・やり直し → 開けたヒント
            Panel(new Rect(x, hy, pw, bh + 52f));
            string head = $"ヒント {hintLevel}/{hints.Count}" + (hintLevel < hints.Count ? "　(H で次のヒント)" : "");
            GUI.Label(new Rect(x + 18f, hy + 10f, pw - 36f, 26f), $"<color=#ffd966><b>{head}</b></color>", smallStyle);
            GUI.Label(new Rect(x + 18f, hy + 38f, pw - 36f, bh + 6f), body, textStyle);
        }

        /// <summary>右上: 経過時間とやり直し回数(小さく)。</summary>
        void DrawTimeChip(float w)
        {
            if (!GameSettings.ShowTimer) return;
            var r = new Rect(EscLeft(w) - 16f - 210f, 40f, 210f, 56f);
            Panel(r);
            GUI.Label(new Rect(r.x + 16f, r.y + 4f, 120f, 22f), "<color=#999999>TIME</color>", smallStyle);
            GUI.Label(new Rect(r.x + 14f, r.y + 20f, 130f, 32f), FormatTime(attemptTime), h2Style);
            GUI.Label(new Rect(r.x + 100f, r.y + 4f, 94f, 22f), "<color=#999999>やり直し</color>", smallRight);
            GUI.Label(new Rect(r.x + 100f, r.y + 20f, 94f, 32f), $"{retries}", valueStyle);
        }

        /// <summary>オパールの今と次(近くにオパールがある時だけ)。</summary>
        void DrawOpalPanel(float w)
        {
            Paintable opal = null;
            float best = 25f;
            foreach (var p in Paintable.All)
            {
                if (p.gem != Gem.Opal) continue;
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < best) { best = d; opal = p; }
            }
            if (opal == null) return;
            float oy = GameSettings.ShowTimer ? 104f : 40f;
            var r = new Rect(w - Edge - 340f, oy, 340f, 104f);
            Panel(r);
            GUI.Label(new Rect(r.x + 16f, r.y + 8f, 200f, 22f), "<color=#aaaaaa>オパール</color>", smallStyle);
            GemIcon(new Rect(r.x + 16f, r.y + 34f, 24f, 28f), GemData.ColorOf(opal.Effective));
            GUI.Label(new Rect(r.x + 48f, r.y + 34f, 280f, 28f), $"いま: <b>{GemData.Label(opal.Effective)}</b>", textStyle);
            GemIcon(new Rect(r.x + 16f, r.y + 68f, 20f, 24f), GemData.ColorOf(opal.OpalNextPhase));
            GUI.Label(new Rect(r.x + 48f, r.y + 66f, 280f, 28f),
                $"<color=#bbbbbb>つぎ: {GemData.Label(opal.OpalNextPhase)}　{opal.OpalPhaseRemaining:0.0}秒</color>", smallStyle);
            // 切り替わるまでの残り時間のゲージ
            float k = Mathf.Clamp01(opal.OpalPhaseRemaining / GemData.OpalPhaseSeconds);
            Bar(new Rect(r.x + 16f, r.y + r.height - 8f, (r.width - 32f) * k, 3f), GemData.UiColorOf(opal.OpalNextPhase));
        }

        // ---------------------------------------------------------------- 照準のまわり(塗る色・ビーム残・狙っている物)
        const float RingRadius = 26f, PipRadius = 48f;
        int lastBeams = -99;
        float beamChangeTime = -9f;
        Paintable lastLook;
        string lastPrompt = "";
        float lookChangeTime = -9f;

        static float PopIn(float t, float dur = 0.2f) => Mathf.Max(0.05f, t < 0f ? 0f : Juice.OutBack(Mathf.Clamp01(t / dur)));
        /// <summary>押した時の飛び出し: 1 → 1.3 → 1(0.28 秒)。</summary>
        static float PopPress(float t) => t < 0f || t > 0.28f ? 1f : 1f + 0.3f * Mathf.Sin(Mathf.PI * t / 0.28f);

        /// <summary>照準の輪(今塗れる色)と、輪の下の弧に並べたビーム残の宝石。</summary>
        void DrawAimRing(float cx, float cy)
        {
            Gem pg = PaintGem;
            int limit = Current.paintLimit;
            Color gc = limit < 0 ? new Color(0.6f, 0.6f, 0.6f) : GemData.UiColorOf(pg);
            float k = Juice.Crosshair;
            float now = Time.unscaledTime;

            var prevM = GUI.matrix;
            var prev = GUI.color;
            ScaleAround(new Vector2(cx, cy), 1f + 0.22f * k + 0.18f * (PopPress(now - KeyPressedAt("LMB")) - 1f));
            float rr = RingRadius * 96f / (96f - 9f); // テクスチャの円は少し内側にある
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(cx - rr + 1f, cy - rr + 1f, rr * 2f, rr * 2f), texRing);
            GUI.color = new Color(gc.r, gc.g, gc.b, 0.92f);
            GUI.DrawTexture(new Rect(cx - rr, cy - rr, rr * 2f, rr * 2f), texRing);
            GUI.matrix = prevM;

            if (limit > 0)
            {
                int left = BeamsLeft;
                if (left != lastBeams) { if (lastBeams != -99) beamChangeTime = now; lastBeams = left; }
                float pop = PopPress(now - beamChangeTime);
                // 下向き(90°)を中心に、20° おきに並べる
                for (int i = 0; i < limit; i++)
                {
                    float deg = 90f - (i - (limit - 1) * 0.5f) * 24f; // 左から順に並べる
                    float rad = deg * Mathf.Deg2Rad;
                    var c = new Vector2(cx + Mathf.Cos(rad) * PipRadius, cy + Mathf.Sin(rad) * PipRadius);
                    bool full = i < left;
                    // 今使った(戻った)宝石だけ、少し飛び出す
                    bool changed = i == left || i == left - 1;
                    var m0 = GUI.matrix;
                    if (changed) ScaleAround(c, pop);
                    // 明るい物の前でも見えるよう、暗い台座を敷く
                    GUI.color = new Color(0.04f, 0.04f, 0.07f, 0.72f);
                    GUI.DrawTexture(new Rect(c.x - 13f, c.y - 15f, 26f, 30f), texSink);
                    GUI.color = Color.white;
                    GemIcon(new Rect(c.x - 9f, c.y - 11f, 18f, 23f),
                        full ? GemData.ColorOf(pg) : (left == 0 ? new Color(1f, 0.45f, 0.4f) : new Color(1f, 1f, 1f, 0.7f)), !full);
                    GUI.matrix = m0;
                }
            }
            GUI.color = prev;
        }

        /// <summary>照準の右: 狙っている物の名前と、押すボタンの吹き出し(狙った時にぽんと出る)。</summary>
        void DrawLookPopup(float cx, float cy)
        {
            var target = player.LookTarget;
            string info = player.LookInfo;
            float now = Time.unscaledTime;

            // 押すボタンを決める
            string key = "", verb = "";
            Color verbCol = Color.white;
            int limit = Current.paintLimit;
            if (target != null)
            {
                if (target.gem == Gem.None && target.canPaint)
                {
                    if (limit < 0) { verb = "<color=#ff9a8a>このステージは塗れない</color>"; }
                    else if (limit > 0 && BeamsLeft == 0) { verb = "<color=#ff9a8a>ビーム残 0(脱色で戻る)</color>"; }
                    else { key = "左クリック"; verb = $"<color=#{Hex(GemData.UiColorOf(PaintGem))}>{GemData.NameOf(PaintGem)}</color>を塗る"; }
                }
                else if (target.gem != Gem.None && target.canBleach && Current.allowBleach)
                {
                    key = "右クリック"; verb = "脱色する";
                }
            }
            string prompt = key + verb;
            if (target != lastLook || prompt != lastPrompt) { lookChangeTime = now; lastLook = target; lastPrompt = prompt; }
            if (target == null || string.IsNullOrEmpty(info)) return;

            float s = PopIn(now - lookChangeTime);
            float x = cx + PipRadius + 22f, y = cy - 30f;
            float infoW = smallStyle.CalcSize(new GUIContent(info)).x;
            float keyW = string.IsNullOrEmpty(key) ? 0f : Mathf.Max(32f, SinkStyle().CalcSize(new GUIContent(key)).x) + 8f;
            float verbW = string.IsNullOrEmpty(verb) ? 0f : smallStyle.CalcSize(new GUIContent(verb)).x;
            float pw = Mathf.Max(infoW, keyW + verbW) + 32f;
            float ph = string.IsNullOrEmpty(verb) ? 36f : 74f;

            var prevM = GUI.matrix;
            ScaleAround(new Vector2(x, y + ph * 0.5f), s); // 照準側(左端)から飛び出す
            Panel(new Rect(x, y, pw, ph));
            GUI.Label(new Rect(x + 16f, y + 6f, pw - 24f, 24f), info, smallStyle);
            if (!string.IsNullOrEmpty(verb))
            {
                float kx = x + 16f;
                if (!string.IsNullOrEmpty(key))
                {
                    string id = key == "左クリック" ? "LMB" : "RMB";
                    kx += KeyCapPop(kx, y + 36f, key, id, 26f, key == "左クリック" ? GemData.UiColorOf(PaintGem) : Color.white) + 8f;
                }
                GUI.Label(new Rect(kx, y + 38f, pw - (kx - x) - 8f, 26f), verb, smallStyle);
            }
            GUI.matrix = prevM;
        }

        // ---------------------------------------------------------------- 画面下: 操作キー(押すとその札が飛び出す)
        readonly System.Collections.Generic.Dictionary<string, float> keyPressedAt = new System.Collections.Generic.Dictionary<string, float>();

        float KeyPressedAt(string id) => keyPressedAt.TryGetValue(id, out var t) ? t : -9f;

        readonly System.Collections.Generic.Dictionary<string, bool> keyHeld = new System.Collections.Generic.Dictionary<string, bool>();

        void NoteKey(string id, bool pressedNow, bool held)
        {
            if (pressedNow) keyPressedAt[id] = Time.unscaledTime;
            keyHeld[id] = held;
        }

        void NoteKeyPresses(UnityEngine.InputSystem.Keyboard kb, UnityEngine.InputSystem.Mouse mouse)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (mouse != null)
            {
                NoteKey("LMB", locked && mouse.leftButton.wasPressedThisFrame, locked && mouse.leftButton.isPressed);
                NoteKey("RMB", locked && mouse.rightButton.wasPressedThisFrame, locked && mouse.rightButton.isPressed);
            }
            NoteKey("Space", kb.spaceKey.wasPressedThisFrame, kb.spaceKey.isPressed);
            NoteKey("W", kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame, kb.wKey.isPressed || kb.upArrowKey.isPressed);
            NoteKey("A", kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame, kb.aKey.isPressed || kb.leftArrowKey.isPressed);
            NoteKey("S", kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame, kb.sKey.isPressed || kb.downArrowKey.isPressed);
            NoteKey("D", kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame, kb.dKey.isPressed || kb.rightArrowKey.isPressed);
            NoteKey("Q", kb.qKey.wasPressedThisFrame, kb.qKey.isPressed);
            NoteKey("H", kb.hKey.wasPressedThisFrame, kb.hKey.isPressed);
            NoteKey("R", kb.rKey.wasPressedThisFrame, kb.rKey.isPressed);
            NoteKey("Esc", kb.escapeKey.wasPressedThisFrame, kb.escapeKey.isPressed);
        }

        // ---- Press Sink ボタン: 青い角丸・白い太字。下に濃い縁があり、押している間は縁の分だけ沈む
        static readonly Color SinkFace = new Color(0.20f, 0.47f, 0.88f);
        static readonly Color SinkLip = new Color(0.09f, 0.24f, 0.55f);
        const float SinkDepth = 4f;
        GUIStyle sinkStyle;

        GUIStyle SinkStyle()
        {
            if (sinkStyle != null) return sinkStyle;
            sinkStyle = new GUIStyle
            {
                border = new RectOffset(9, 9, 9, 9),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 16,
                padding = new RectOffset(12, 12, 0, 0),
                richText = true,
            };
            sinkStyle.normal.background = texSink;
            sinkStyle.normal.textColor = Color.white;
            return sinkStyle;
        }

        /// <summary>どれだけ沈んでいるか(0〜1)。押している間は 1。短く押しても 0.12 秒は沈んで見せ、離すと 0.08 秒で戻る。</summary>
        float SinkAmount(string id)
        {
            float since = Time.unscaledTime - KeyPressedAt(id);
            bool held = keyHeld.TryGetValue(id, out var hh) && hh;
            if (held || since < 0.12f) return 1f;
            return Mathf.Clamp01(1f - (since - 0.12f) / 0.08f);
        }

        /// <summary>押すと沈むキーのボタン。描いた幅を返す(高さは height ＋ 縁 4px)。glow は使わない(互換用)。</summary>
        float KeyCapPop(float x, float y, string label, string id, float height, Color glow)
        {
            var st = SinkStyle();
            float wdt = Mathf.Max(height + 6f, st.CalcSize(new GUIContent(label)).x);
            float sink = SinkAmount(id) * SinkDepth;
            var prevBg = GUI.backgroundColor;
            float a = GUI.color.a;
            // 縁(押していない時に見える、ボタンの厚み)
            GUI.backgroundColor = new Color(SinkLip.r, SinkLip.g, SinkLip.b, 1f);
            GUI.Box(new Rect(x, y + SinkDepth, wdt, height), GUIContent.none, st);
            // 面(押すと縁の上まで沈む。沈んでいる間は少し暗く)
            Color face = Color.Lerp(SinkFace, SinkLip, sink / SinkDepth * 0.25f);
            GUI.backgroundColor = new Color(face.r, face.g, face.b, 1f);
            GUI.Box(new Rect(x, y + sink, wdt, height), label, st);
            GUI.backgroundColor = prevBg;
            return wdt;
        }

        float KeyHintPop(float x, float y, string label, string id, string text, Color glow, float height = 30f)
        {
            x += KeyCapPop(x, y, label, id, height, glow) + 8f;
            float lw = smallStyle.CalcSize(new GUIContent(text)).x;
            GUI.Label(new Rect(x, y + (height + SinkDepth - 26f) * 0.5f, lw + 4f, 26f), text, smallStyle);
            return x + lw + 24f;
        }

        // ---------------------------------------------------------------- 操作キーの配置
        // 左上: 目標の下にヒント・やり直し / 右上: タイムの右に Esc / 右側: 左クリック・右クリック(・Q) / 左下: 十字の移動キー / 下の中央: ジャンプ
        const float UtilH = 48f, KeyH = 30f, Bottom = 40f;

        /// <summary>目標の下の別枠: ヒント・やり直し。</summary>
        void DrawUtilPanel()
        {
            string hintText = hints.Count > 0 ? $"ヒント {hintLevel}/{hints.Count}" : "ヒント";
            float wH = KeyRowWidth("H", hintText), wR = KeyRowWidth("R", "やり直し");
            float x = Edge, y = 40f + 84f + 8f;
            Panel(new Rect(x, y, 16f + wH + wR - 24f + 16f, UtilH));
            float cx = KeyHintPop(x + 16f, y + 7f, "H", "H", hintText, Color.white, KeyH);
            KeyHintPop(cx, y + 7f, "R", "R", "やり直し", Color.white, KeyH);
        }

        /// <summary>KeyHintPop で並べた時の幅(次の札までの間隔 24 を含む)。</summary>
        float KeyRowWidth(string key, string text) =>
            Mathf.Max(KeyH + 6f, SinkStyle().CalcSize(new GUIContent(key)).x) + 8f + smallStyle.CalcSize(new GUIContent(text)).x + 24f;

        const string EscLabel = "Esc　メニュー";
        float EscWidth() => Mathf.Max(KeyH + 6f, SinkStyle().CalcSize(new GUIContent(EscLabel)).x);
        float EscLeft(float w) => w - Edge - EscWidth();

        /// <summary>右上の角: メニューを開く Esc。</summary>
        void DrawEscButton(float w)
        {
            KeyCapPop(EscLeft(w), 40f + 8f, EscLabel, "Esc", 36f, Color.white);
        }

        /// <summary>右側: 左クリック(塗る)・右クリック(脱色)。2色のステージは Q(持ち替え)も。</summary>
        void DrawBeamKeys(float w, float h)
        {
            Gem pg = PaintGem;
            Color pc = GemData.UiColorOf(pg);
            int limit = Current.paintLimit;
            var rows = new System.Collections.Generic.List<(string key, string id, Color icon, bool hollow, string text, bool dim)>
            {
                ("左クリック", "LMB", GemData.ColorOf(pg), false, limit < 0 ? "塗れない" : $"<color=#{Hex(pc)}>塗る</color>", limit < 0),
                ("右クリック", "RMB", Color.white, true, Current.allowBleach ? "脱色" : "<color=#ff8888>脱色できない</color>", !Current.allowBleach),
            };
            if (Current.extraGem != Gem.None)
            {
                Gem other = pg == Current.paintGem ? Current.extraGem : Current.paintGem;
                rows.Add(("Q", "Q", GemData.ColorOf(other), false, $"<color=#{Hex(GemData.UiColorOf(other))}>{GemData.NameOf(other)}</color>に持ち替え", false));
            }
            const float rowH = KeyH + SinkDepth, gap = 12f, pad = 16f, icon = 22f;
            float keyW = 0f, textW = 0f;
            foreach (var r in rows)
            {
                keyW = Mathf.Max(keyW, Mathf.Max(KeyH + 6f, SinkStyle().CalcSize(new GUIContent(r.key)).x));
                textW = Mathf.Max(textW, smallStyle.CalcSize(new GUIContent(r.text)).x);
            }
            float pw = pad + keyW + 10f + icon + 8f + textW + pad;
            float ph = pad + rows.Count * rowH + (rows.Count - 1) * gap + pad;
            float x = w - Edge - pw, y = h * 0.62f;
            Panel(new Rect(x, y, pw, ph));
            float ry = y + pad;
            foreach (var r in rows)
            {
                var prev = GUI.color;
                if (r.dim) GUI.color = new Color(1f, 1f, 1f, prev.a * 0.45f);
                // 札は左端をそろえ、幅もそろえる(押すと沈む)
                KeyCapFixed(x + pad, ry, keyW, r.key, r.id);
                float ix = x + pad + keyW + 10f;
                GemIcon(new Rect(ix, ry + (rowH - 26f) * 0.5f, icon, 26f), r.icon, r.hollow);
                GUI.Label(new Rect(ix + icon + 8f, ry + (rowH - 26f) * 0.5f, textW + 4f, 26f), r.text, smallStyle);
                GUI.color = prev;
                ry += rowH + gap;
            }
        }

        /// <summary>幅を決めた Press Sink の札(縦横の並びをそろえる時用)。</summary>
        void KeyCapFixed(float x, float y, float width, string label, string id, float height = KeyH)
        {
            var st = SinkStyle();
            float sink = SinkAmount(id) * SinkDepth;
            var prevBg = GUI.backgroundColor;
            GUI.backgroundColor = SinkLip;
            GUI.Box(new Rect(x, y + SinkDepth, width, height), GUIContent.none, st);
            Color face = Color.Lerp(SinkFace, SinkLip, sink / SinkDepth * 0.25f);
            GUI.backgroundColor = face;
            GUI.Box(new Rect(x, y + sink, width, height), label, st);
            GUI.backgroundColor = prevBg;
        }

        /// <summary>左下: 十字に並べた移動キー(W A S D)。真ん中に「移動」。</summary>
        void DrawMoveKeys(float h)
        {
            const float kw = 46f, kh = 34f, gap = 8f, pad = 18f;
            float cw = kw * 3f + gap * 2f, ch = (kh + SinkDepth) * 3f + gap * 2f;
            float x = Edge, y = h - Bottom - (ch + pad * 2f);
            Panel(new Rect(x, y, cw + pad * 2f, ch + pad * 2f));
            float ox = x + pad, oy = y + pad, rowH = kh + SinkDepth + gap;
            KeyCapFixed(ox + kw + gap, oy, kw, "W", "W", kh);
            KeyCapFixed(ox, oy + rowH, kw, "A", "A", kh);
            KeyCapFixed(ox + (kw + gap) * 2f, oy + rowH, kw, "D", "D", kh);
            KeyCapFixed(ox + kw + gap, oy + rowH * 2f, kw, "S", "S", kh);
            GUI.Label(new Rect(ox + kw + gap, oy + rowH, kw, kh + SinkDepth), "<color=#cfd6e4>移動</color>",
                new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter });
        }

        /// <summary>下の中央(照準の真下): ジャンプ。</summary>
        void DrawJumpKey(float w, float h)
        {
            float wdt = KeyRowWidth("Space", "ジャンプ") - 24f + 32f;
            float ph = 54f;
            float x = (w - wdt) / 2f, y = h - Bottom - ph;
            Panel(new Rect(x, y, wdt, ph));
            KeyHintPop(x + 16f, y + (ph - KeyH - SinkDepth) * 0.5f, "Space", "Space", "ジャンプ", Color.white, KeyH);
        }

        // ---------------------------------------------------------------- ステージ開始カード
        const float IntroDuration = 2.2f;
        float introStart = -99f;

        void DrawIntroCard(float w, float h)
        {
            float t = Time.unscaledTime - introStart;
            if (t < 0f || t > IntroDuration) return;
            float a = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((IntroDuration - t) / 0.6f);
            float slide = (1f - Juice.OutCubic(t / 0.4f)) * -30f;
            Gem g = Current.paintGem;
            Color uc = GemData.UiColorOf(g);
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            var r = new Rect(w / 2f - 440f, h * 0.2f + slide, 880f, 210f);
            Panel(r);
            Bar(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, 4f), uc);
            GemIcon(new Rect(r.x + 36f, r.y + 46f, 92f, 116f), GemData.ColorOf(g));
            GUI.Label(new Rect(r.x + 150f, r.y + 30f, r.width - 180f, 30f), "<color=#aaaaaa>STAGE</color>", smallStyle);
            GUI.Label(new Rect(r.x + 150f, r.y + 52f, r.width - 180f, 52f),
                $"<color=#{Hex(uc)}>{StageName(stageIndex)}</color>　{StageTitle}", new GUIStyle(h1Style) { alignment = TextAnchor.MiddleLeft, fontSize = 36 });
            string power = $"<color=#{Hex(uc)}>{GemData.Label(g)}</color>";
            if (Current.extraGem != Gem.None) power += $"　＋　<color=#{Hex(GemData.UiColorOf(Current.extraGem))}>{GemData.Label(Current.extraGem)}</color>";
            int lim = Current.paintLimit;
            if (lim > 0) power += $"　　ビーム残 <color=#{Hex(uc)}>{new string('◆', lim)}</color> {lim}";
            else if (lim < 0) power += "　　<color=#ff9a8a>塗れない(脱色だけ)</color>";
            GUI.Label(new Rect(r.x + 150f, r.y + 110f, r.width - 180f, 30f), "使える色: " + power, textStyle);
            string obj = objectives.Count > 0 ? objectives[0].text : FinalObjective;
            GUI.Label(new Rect(r.x + 150f, r.y + 146f, r.width - 180f, 30f), $"<color=#{Hex(uc)}>◆</color> 目標: {obj}", textStyle);
            GUI.color = prev;
        }

        // ---------------------------------------------------------------- 結果画面
        float lastClearTime, lastBestTime;
        int lastRetries, lastHints, lastHintCount;
        bool lastNewRecord;

        /// <summary>ゴールした時に記録をまとめる(OnGoal から呼ぶ)。</summary>
        void RecordResult()
        {
            lastClearTime = attemptTime;
            lastRetries = retries;
            lastHints = hintLevel;
            lastHintCount = hints.Count;
            string key = $"jikko_best_{stageIndex}";
            float best = PlayerPrefs.GetFloat(key, -1f);
            lastNewRecord = best < 0f || lastClearTime < best;
            if (lastNewRecord) PlayerPrefs.SetFloat(key, lastClearTime);
            lastBestTime = lastNewRecord ? lastClearTime : best;
        }

        void DrawResults(float w, float h, bool allClear)
        {
            float t = Time.unscaledTime - clearTime;
            float fade = Mathf.Clamp01(t / 0.25f);
            Gem g = Current.paintGem;
            Color accent = allClear ? LogoColor(0, t) : ClearColor(g, t);
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            Bar(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.5f));

            float pw = 940f, ph = allClear ? 600f : 560f;
            var r = new Rect(w / 2f - pw / 2f, h / 2f - ph / 2f + (1f - Juice.OutCubic(t / 0.35f)) * 40f, pw, ph);
            Panel(r);
            GUI.color = new Color(accent.r, accent.g, accent.b, fade);
            GUI.DrawTexture(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, 4f), texWhite);
            GUI.color = new Color(1f, 1f, 1f, fade);

            if (t > 0.15f)
                DrawPopLabel(new Rect(r.x, r.y + 26f, r.width, 84f), allClear ? "全ステージクリア！" : "STAGE CLEAR!", big,
                    Juice.OutBack((t - 0.15f) / 0.35f), accent);
            Color uc = GemData.UiColorOf(g);
            GUI.Label(new Rect(r.x, r.y + 112f, r.width, 34f), $"<color=#{Hex(uc)}><b>{StageName(stageIndex)}</b></color>　{StageTitle}", textCenter);

            // 記録(1行ずつ順に出す)
            float rowY = r.y + 166f;
            int row = 0;
            void Row(string label, string value)
            {
                float k = Mathf.Clamp01((t - 0.45f - row * 0.12f) / 0.25f);
                var c = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, fade * k);
                float yy = rowY + row * 50f + (1f - k) * 10f;
                Bar(new Rect(r.x + 90f, yy + 46f, r.width - 180f, 1f), new Color(1f, 1f, 1f, 0.1f));
                GUI.Label(new Rect(r.x + 100f, yy, 300f, 46f), label, new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft });
                GUI.Label(new Rect(r.x + 400f, yy, r.width - 500f, 46f), value, valueStyle);
                GUI.color = c;
                row++;
            }
            Row("クリアタイム", FormatTime(lastClearTime) + (lastNewRecord ? "　<color=#ffd966><size=18>NEW RECORD</size></color>" : ""));
            Row("ベストタイム", FormatTime(lastBestTime));
            Row("やり直し", lastRetries == 0 ? "<color=#8fff9f>ノーミス！</color>" : $"{lastRetries} 回");
            Row("ヒント", lastHintCount == 0 ? "-" : lastHints == 0 ? "<color=#8fff9f>使わずにクリア！</color>" : $"{lastHints} / {lastHintCount}");
            if (allClear)
            {
                int cleared = 0;
                for (int i = 0; i < StageCount; i++) if (IsCleared(i)) cleared++;
                Row("クリアしたステージ", $"{cleared} / {StageCount}");
            }

            // ボタン
            float by = r.yMax - 84f, bw = 285f, bhh = 56f, gap = 16f;
            if (t > 0.5f)
            {
                if (allClear)
                {
                    float bx = r.center.x - (bw * 2f + gap) / 2f;
                    if (UiButton(new Rect(bx, by, bw, bhh), "タイトルへ (Enter)")) EnterTitle();
                    if (UiButton(new Rect(bx + bw + gap, by, bw, bhh), "ステージ選択 (Esc)")) EnterSelect();
                }
                else
                {
                    float bx = r.center.x - (bw * 3f + gap * 2f) / 2f;
                    if (UiButton(new Rect(bx, by, bw, bhh), "次のステージへ (Enter)", true)) StartStage(stageIndex + 1);
                    if (UiButton(new Rect(bx + bw + gap, by, bw, bhh), "もう一度 (R)")) RetryStage();
                    if (UiButton(new Rect(bx + (bw + gap) * 2f, by, bw, bhh), "ステージ選択 (Esc)")) EnterSelect();
                }
            }
            GUI.color = prev;
        }

        // ---------------------------------------------------------------- ポーズメニュー
        enum PausePage { Main, Controls, Settings }
        PausePage pausePage;
        bool selectSettings; // ステージ選択画面から開いた設定

        void OpenPause()
        {
            pausePage = PausePage.Main;
            SetState(State.Paused);
        }

        /// <summary>Esc: 設定・操作説明の画面ならメニューに戻り、メニューならゲームに戻る。</summary>
        void PauseBack()
        {
            if (pausePage == PausePage.Settings) GameSettings.Save();
            if (pausePage != PausePage.Main) { pausePage = PausePage.Main; Juice.UiClick(); }
            else SetState(State.Playing);
        }

        void DrawPause(float w, float h)
        {
            Bar(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.6f));
            switch (pausePage)
            {
                case PausePage.Controls: DrawControls(w, h, () => pausePage = PausePage.Main); return;
                case PausePage.Settings: DrawSettings(w, h, () => { GameSettings.Save(); pausePage = PausePage.Main; }); return;
            }

            // 左: メニュー
            var m = new Rect(w / 2f - 480f, h / 2f - 320f, 380f, 640f);
            Panel(m);
            GUI.Label(new Rect(m.x, m.y + 18f, m.width, 56f), "PAUSE", h1Style);
            float bx = m.x + 30f, bw = m.width - 60f, bh = 58f, y = m.y + 92f, step = 70f;
            if (UiButton(new Rect(bx, y, bw, bh), "つづける (Esc)", true)) SetState(State.Playing);
            y += step;
            if (UiButton(new Rect(bx, y, bw, bh), "やり直す (R)")) RetryStage();
            y += step;
            bool canHint = hints.Count > 0 && hintLevel < hints.Count;
            GUI.enabled = canHint;
            string hl = hints.Count == 0 ? "ヒントなし" : canHint ? $"ヒントを見る ({hintLevel + 1}/{hints.Count})" : "ヒントは全部見た";
            if (UiButton(new Rect(bx, y, bw, bh), hl)) OpenHint();
            GUI.enabled = true;
            y += step;
            if (UiButton(new Rect(bx, y, bw, bh), "操作説明")) pausePage = PausePage.Controls;
            y += step;
            if (UiButton(new Rect(bx, y, bw, bh), "設定")) pausePage = PausePage.Settings;
            y += step;
            if (UiButton(new Rect(bx, y, bw, bh), "ステージ選択へ")) EnterSelect();
            y += step;
            if (UiButton(new Rect(bx, y, bw, bh), "タイトルへ")) EnterTitle();

            // 右: いまのステージ
            var info = new Rect(m.xMax + 20f, m.y, 580f, 640f);
            Panel(info);
            Gem g = Current.paintGem;
            Color uc = GemData.UiColorOf(g);
            Bar(new Rect(info.x + 14f, info.y + 10f, info.width - 28f, 4f), uc);
            GemIcon(new Rect(info.x + 28f, info.y + 34f, 58f, 72f), GemData.ColorOf(g));
            GUI.Label(new Rect(info.x + 100f, info.y + 30f, info.width - 120f, 26f), $"<color=#{Hex(uc)}><b>{StageName(stageIndex)}</b>　{GemData.Label(g)}</color>", smallStyle);
            GUI.Label(new Rect(info.x + 100f, info.y + 58f, info.width - 120f, 40f), StageTitle, h2Style);
            float iy = info.y + 124f;
            Bar(new Rect(info.x + 24f, iy, info.width - 48f, 1f), new Color(1f, 1f, 1f, 0.14f));
            iy += 14f;
            string obj = objectiveIndex < objectives.Count ? objectives[objectiveIndex].text : FinalObjective;
            GUI.Label(new Rect(info.x + 28f, iy, info.width - 56f, 30f), $"<color=#{Hex(uc)}>◆</color> 目標: {obj}", textStyle);
            iy += 40f;
            GUI.Label(new Rect(info.x + 28f, iy, info.width - 56f, 28f),
                $"<color=#aaaaaa>タイム</color> {FormatTime(attemptTime)}　　<color=#aaaaaa>やり直し</color> {retries} 回", textStyle);
            iy += 44f;
            if (hintLevel > 0)
            {
                GUI.Label(new Rect(info.x + 28f, iy, info.width - 56f, 26f), $"<color=#ffd966><b>開けたヒント {hintLevel}/{hints.Count}</b></color>", smallStyle);
                iy += 30f;
                for (int i = 0; i < hintLevel; i++)
                {
                    string line = (hints.Count > 1 ? $"{i + 1}. " : "") + hints[i];
                    float lh = textStyle.CalcHeight(new GUIContent(line), info.width - 56f);
                    if (iy + lh > info.yMax - 16f) break;
                    GUI.Label(new Rect(info.x + 28f, iy, info.width - 56f, lh + 4f), line, textStyle);
                    iy += lh + 8f;
                }
            }
            else if (hints.Count > 0)
            {
                string note = "<color=#aaaaaa>詰まったら「ヒントを見る」か H キーで、少しずつヒントが開きます。</color>";
                float nh = textStyle.CalcHeight(new GUIContent(note), info.width - 56f);
                GUI.Label(new Rect(info.x + 28f, iy, info.width - 56f, nh + 4f), note, textStyle);
            }
        }

        // ---------------------------------------------------------------- 操作説明
        static readonly string[,] ControlRows =
        {
            { "W A S D", "移動" },
            { "マウス", "視点を動かす" },
            { "Space", "ジャンプ" },
            { "左クリック", "ペイントビーム(そのステージの色を塗る)" },
            { "右クリック", "脱色ビーム(色を消す)" },
            { "Q / ホイール", "色の持ち替え(2色のステージ)" },
            { "H", "ヒントを1段ずつ開く" },
            { "R", "やり直し" },
            { "Esc", "メニュー・設定" },
        };

        void DrawControls(float w, float h, System.Action back)
        {
            var r = new Rect(w / 2f - 420f, h / 2f - 330f, 840f, 660f);
            Panel(r);
            GUI.Label(new Rect(r.x, r.y + 18f, r.width, 56f), "操作説明", h1Style);
            float y = r.y + 96f;
            for (int i = 0; i < ControlRows.GetLength(0); i++)
            {
                KeyCap(r.x + 80f, y + 4f, ControlRows[i, 0], 32f);
                GUI.Label(new Rect(r.x + 300f, y, r.width - 340f, 40f), ControlRows[i, 1], new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft });
                y += 46f;
            }
            GUI.Label(new Rect(r.x + 60f, y + 6f, r.width - 120f, 30f), "<color=#ffd966>※ 色の付いた物は、一度脱色しないと塗り替えられない</color>", textCenter);
            if (UiButton(new Rect(r.center.x - 130f, r.yMax - 80f, 260f, 56f), "もどる (Esc)")) back();
        }

        // ---------------------------------------------------------------- 設定
        void DrawSettings(float w, float h, System.Action back)
        {
            var r = new Rect(w / 2f - 440f, h / 2f - 390f, 880f, 780f);
            Panel(r);
            GUI.Label(new Rect(r.x, r.y + 18f, r.width, 56f), "設定", h1Style);
            float y = r.y + 96f, lx = r.x + 70f, sx = r.x + 340f, sw = 330f, vx = r.x + 690f;
            bool changed = false;

            void SliderRow(string label, ref float v, float min, float max, string valueText)
            {
                GUI.Label(new Rect(lx, y, 260f, 44f), label, new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft });
                // 標準のスライダーは溝が薄いので、下に溝と、今の値までの色付きの帯を敷く
                Bar(new Rect(sx, y + 21f, sw, 5f), new Color(1f, 1f, 1f, 0.22f));
                Bar(new Rect(sx, y + 21f, sw * Mathf.InverseLerp(min, max, v), 5f), new Color(1f, 0.85f, 0.4f, 0.85f));
                float nv = GUI.HorizontalSlider(new Rect(sx, y + 16f, sw, 20f), v, min, max);
                if (!Mathf.Approximately(nv, v)) { v = nv; changed = true; }
                GUI.Label(new Rect(vx, y, 130f, 44f), valueText, valueStyle);
                y += 60f;
            }
            void ToggleRow(string label, ref bool v)
            {
                GUI.Label(new Rect(lx, y, 260f, 44f), label, new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft });
                if (UiButton(new Rect(sx, y + 2f, 140f, 42f), v ? "オン" : "オフ", v)) { v = !v; changed = true; }
                y += 60f;
            }

            SliderRow("マウス感度", ref GameSettings.Sensitivity, 0.25f, 3f, $"×{GameSettings.Sensitivity:0.00}");
            ToggleRow("視点の上下反転", ref GameSettings.InvertY);
            SliderRow("視野角", ref GameSettings.Fov, 60f, 100f, $"{GameSettings.Fov:0}°");
            SliderRow("全体の音量", ref GameSettings.MasterVolume, 0f, 1f, $"{GameSettings.MasterVolume * 100f:0}%");
            SliderRow("効果音", ref GameSettings.SfxVolume, 0f, 1f, $"{GameSettings.SfxVolume * 100f:0}%");
            SliderRow("環境音", ref GameSettings.AmbientVolume, 0f, 1f, $"{GameSettings.AmbientVolume * 100f:0}%");
            SliderRow("画面の揺れ・フラッシュ", ref GameSettings.EffectStrength, 0f, 1f, $"{GameSettings.EffectStrength * 100f:0}%");
            ToggleRow("タイムを表示", ref GameSettings.ShowTimer);
            bool full = Screen.fullScreen;
            ToggleRow("全画面", ref full);
            if (full != Screen.fullScreen) Screen.fullScreen = full;

            if (changed) GameSettings.Apply();

            float by = r.yMax - 80f;
            if (UiButton(new Rect(r.center.x - 280f, by, 260f, 56f), "初期値に戻す")) GameSettings.ResetToDefault();
            if (UiButton(new Rect(r.center.x + 20f, by, 260f, 56f), "もどる (Esc)", true)) back();
        }
    }
}
