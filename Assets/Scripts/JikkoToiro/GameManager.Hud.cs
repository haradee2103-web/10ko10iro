using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JikkoToiro
{
    /// <summary>
    /// プレイ中の HUD(uGUI)。Canvas をコードで組み立てる(シーンを編集しなくてよい)。
    /// 授業資料 H02〜H07 に合わせて:
    /// - Canvas Scaler: 1920×1080 を基準に、画面の高さに合わせて拡大・縮小(Match = 高さ)
    /// - アンカー: 角の物は角に、端の物は端に固定する(画面の比率が変わっても位置が崩れない)
    /// - LayoutGroup + ContentSizeFitter: 文字の長さに合わせて枠の大きさが決まる
    /// 配置:
    ///   左上 … ステージ名と今の目標 → その下に H(ヒント)・R(やり直し)→ 開けたヒント
    ///   右上 … タイム・やり直し回数、角に Esc(メニュー)。その下にオパールの今・次
    ///   中央 … 照準・照準の輪(今塗れる色)・輪の下のビーム残・右に狙っている物とボタンの吹き出し
    ///   右側 … 左クリック(塗る)・右クリック(脱色)・Q(持ち替え)
    ///   左下 … 十字の移動キー / 下の中央 … ジャンプ / 画面の 66% の高さ … お知らせ
    /// キーはすべて Press Sink ボタン(押している間は下の縁の分だけ沈む。SinkAmount を使う)。
    /// ステージ開始カード・ゴールの矢印・ポーズ・結果・設定・タイトル・ステージ選択は、まだ IMGUI(GameManager.UI.cs)。
    /// </summary>
    public partial class GameManager
    {
        // ---------------------------------------------------------------- 素材(コードで作る画像)
        static Sprite sprPanel, sprSink, sprGem, sprGemHollow, sprGemOver, sprGemHollowOver, sprRing, sprWhite;
        static Font hudFont;

        static void InitHudSprites()
        {
            if (sprPanel != null) return;
            var tPanel = GemIconArt.Panel(48, 10f, new Color(0.05f, 0.05f, 0.08f, 0.86f), 0.85f, 0.10f, true); // 宝石風の枠(IMGUI と同じ)
            sprPanel = Sprite.Create(tPanel, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            var tSink = MakeRound(32, 8, Color.white, Color.white, 0);
            sprSink = Sprite.Create(tSink, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(9, 9, 9, 9));
            Sprite Full(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            sprGem = Full(GemIconArt.Body(96, false));
            sprGemHollow = Full(GemIconArt.Body(96, true));
            sprGemOver = Full(GemIconArt.Overlay(96, false));
            sprGemHollowOver = Full(GemIconArt.Overlay(96, true));
            var tRing = MakeRingTex(96, 3.5f);
            sprRing = Sprite.Create(tRing, new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 100f);
            var tWhite = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tWhite.SetPixels(px);
            tWhite.Apply();
            sprWhite = Sprite.Create(tWhite, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            hudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ---------------------------------------------------------------- 部品を作る道具
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>アンカーと基準点を同じ点(0〜1)にして、そこからの位置と大きさで置く。</summary>
        static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        static Text NewText(string name, Transform parent, int size, bool bold, TextAnchor align)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = hudFont;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = Color.white;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Image NewPanel(string name, Transform parent) => NewImage(name, parent, sprPanel, Color.white, true);

        /// <summary>宝石アイコン: 染めるカット面の上に、染めない金の縁と光(子の Shine)を重ねる。</summary>
        static Image NewGem(string name, Transform parent)
        {
            var body = NewImage(name, parent, sprGem, Color.white);
            body.preserveAspect = true;
            var shine = NewImage("Shine", body.transform, sprGemOver, Color.white);
            shine.preserveAspect = true;
            var r = shine.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return body;
        }

        static void SetGem(Image body, Color c, bool hollow = false)
        {
            body.sprite = hollow ? sprGemHollow : sprGem;
            body.color = c;
            var shine = body.transform.GetChild(0).GetComponent<Image>();
            shine.sprite = hollow ? sprGemHollowOver : sprGemOver;
            shine.color = new Color(1f, 1f, 1f, c.a);
        }

        static HorizontalLayoutGroup AddRow(GameObject go, RectOffset pad, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.padding = pad;
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return h;
        }

        static VerticalLayoutGroup AddColumn(GameObject go, RectOffset pad, float spacing, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.padding = pad;
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            return v;
        }

        static void FitToContent(GameObject go, bool width = true, bool height = true)
        {
            var f = go.AddComponent<ContentSizeFitter>();
            f.horizontalFit = width ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = height ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        static LayoutElement Size(GameObject go, float w, float h)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (w >= 0f) { le.minWidth = w; le.preferredWidth = w; }
            if (h >= 0f) { le.minHeight = h; le.preferredHeight = h; }
            return le;
        }

        // ---------------------------------------------------------------- Press Sink ボタン(uGUI)
        /// <summary>青い角丸・白い太字のキー。下に濃い縁があり、押している間は縁の分だけ沈んで少し暗くなる。</summary>
        class SinkKey
        {
            public RectTransform root;
            Image face;
            Text label;
            string id;
            float height;

            public SinkKey(Transform parent, string text, string id, float height, float fixedWidth = -1f)
            {
                this.id = id;
                this.height = height;
                root = NewRect("Key_" + id, parent);
                var lip = NewImage("Lip", root, sprSink, SinkLip, true);
                face = NewImage("Face", root, sprSink, SinkFace, true);
                label = NewText("Label", face.transform, 16, true, TextAnchor.MiddleCenter);
                label.text = text;
                float w = fixedWidth > 0f ? fixedWidth : Mathf.Max(height + 6f, label.preferredWidth + 24f);
                Size(root.gameObject, w, height + SinkDepth);
                // 縁は下に固定、面は上に固定(沈むと下へ動く)
                var lr = lip.rectTransform;
                lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f); lr.pivot = new Vector2(0.5f, 0f);
                lr.anchoredPosition = Vector2.zero; lr.sizeDelta = new Vector2(0f, height);
                var fr = face.rectTransform;
                fr.anchorMin = new Vector2(0f, 1f); fr.anchorMax = new Vector2(1f, 1f); fr.pivot = new Vector2(0.5f, 1f);
                fr.anchoredPosition = Vector2.zero; fr.sizeDelta = new Vector2(0f, height);
                var lb = label.rectTransform;
                lb.anchorMin = Vector2.zero; lb.anchorMax = Vector2.one; lb.offsetMin = lb.offsetMax = Vector2.zero;
            }

            public float Width => root.GetComponent<LayoutElement>().preferredWidth;

            public void SetText(string text) => label.text = text;

            public void Tick(float sinkAmount)
            {
                face.rectTransform.anchoredPosition = new Vector2(0f, -sinkAmount * SinkDepth);
                face.color = Color.Lerp(SinkFace, SinkLip, sinkAmount * 0.25f);
            }
        }

        // ---------------------------------------------------------------- HUD の部品
        GameObject hudRoot;
        readonly List<(SinkKey key, string id)> hudKeys = new List<(SinkKey, string)>();

        // 左上
        Image stageBar;
        Text stageHeader, stageObjective;
        Text utilHintText;
        GameObject hintPanel;
        Text hintHead, hintBody;
        // 右上
        GameObject timeChip;
        Text timeValue, retryValue;
        GameObject opalPanel;
        Image opalNowIcon, opalNextIcon, opalGauge;
        Text opalNowText, opalNextText;
        // 中央
        RectTransform centerRoot;
        Image[] crossBars = new Image[4], crossShadows = new Image[4];
        Image ringShadow, ring;
        readonly List<(RectTransform root, Image gem)> pips = new List<(RectTransform, Image)>();
        RectTransform lookPopup;
        Text lookInfo, lookVerb;
        SinkKey lookKeyLeft, lookKeyRight;
        GameObject lookRow;
        // 右側
        RectTransform beamPanel;
        readonly List<(GameObject row, CanvasGroup group, Image icon, Text text)> beamRows = new List<(GameObject, CanvasGroup, Image, Text)>();
        // お知らせ
        CanvasGroup toastGroup;
        Image toastBar;
        Text toastText;

        const int MaxPips = 8;

        void EnsureHud()
        {
            if (hudRoot != null) return;
            InitHudSprites();

            hudRoot = new GameObject("HUD (uGUI)");
            hudRoot.transform.SetParent(transform, false);
            var canvas = hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = hudRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 高さに合わせる(今までの IMGUI と同じ)
            var root = hudRoot.transform;

            BuildTopLeft(root);
            BuildTopRight(root);
            BuildCenter(root);
            BuildBeamKeys(root);
            BuildMoveKeys(root);
            BuildJump(root);
            BuildToast(root);
        }

        // ---- 左上: ステージ名と目標 → H・R → 開けたヒント(縦に積む)
        void BuildTopLeft(Transform root)
        {
            var col = Place(NewRect("TopLeft", root), new Vector2(0f, 1f), new Vector2(Edge, -40f), new Vector2(560f, 0f));
            AddColumn(col.gameObject, new RectOffset(0, 0, 0, 0), 8f);
            FitToContent(col.gameObject, false, true);

            var stage = NewPanel("Stage", col);
            Size(stage.gameObject, 560f, 84f);
            stageBar = NewImage("Bar", stage.transform, sprWhite, Color.white);
            Place(stageBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(4f, 56f));
            stageHeader = NewText("Header", stage.transform, 16, false, TextAnchor.MiddleLeft);
            Place(stageHeader.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -8f), new Vector2(520f, 26f));
            stageObjective = NewText("Objective", stage.transform, 22, false, TextAnchor.MiddleLeft);
            Place(stageObjective.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -38f), new Vector2(520f, 34f));

            // H・R の別枠
            var util = NewPanel("Util", col);
            AddRow(util.gameObject, new RectOffset(16, 16, 7, 7), 8f);
            Size(util.gameObject, -1f, UtilH);
            var hKey = new SinkKey(util.transform, "H", "H", KeyH);
            hudKeys.Add((hKey, "H"));
            utilHintText = NewText("HintText", util.transform, 16, false, TextAnchor.MiddleLeft);
            Size(NewRect("Gap", util.transform).gameObject, 16f, -1f);
            var rKey = new SinkKey(util.transform, "R", "R", KeyH);
            hudKeys.Add((rKey, "R"));
            NewText("RetryText", util.transform, 16, false, TextAnchor.MiddleLeft).text = "やり直し";
            // 枠の幅を中身に合わせる(縦に積む親の幅いっぱいに広がらないよう、入れ物で包む)
            var utilWrap = NewRect("UtilWrap", col);
            util.transform.SetParent(utilWrap, false);
            util.rectTransform.anchorMin = util.rectTransform.anchorMax = util.rectTransform.pivot = new Vector2(0f, 1f);
            util.rectTransform.anchoredPosition = Vector2.zero;
            util.rectTransform.sizeDelta = new Vector2(0f, UtilH);
            FitToContent(util.gameObject, true, false);
            Size(utilWrap.gameObject, 560f, UtilH);

            // 開けたヒント
            var hp = NewPanel("Hints", col);
            hintPanel = hp.gameObject;
            AddColumn(hintPanel, new RectOffset(18, 18, 10, 14), 6f);
            Size(hintPanel, 560f, -1f);
            hintHead = NewText("Head", hp.transform, 16, true, TextAnchor.UpperLeft);
            hintBody = NewText("Body", hp.transform, 19, false, TextAnchor.UpperLeft);
            hintBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            Size(hintBody.gameObject, 524f, -1f);
        }

        // ---- 右上: タイム → Esc(右の角)。その下にオパール
        void BuildTopRight(Transform root)
        {
            var row = Place(NewRect("TopRight", root), new Vector2(1f, 1f), new Vector2(-Edge, -40f), Vector2.zero);
            AddRow(row.gameObject, new RectOffset(0, 0, 0, 0), 16f, TextAnchor.UpperRight);
            FitToContent(row.gameObject);

            var chip = NewPanel("Time", row);
            timeChip = chip.gameObject;
            Size(timeChip, 210f, 56f);
            var tl = NewText("TimeLabel", chip.transform, 16, false, TextAnchor.MiddleLeft);
            tl.text = "<color=#999999>TIME</color>";
            Place(tl.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -4f), new Vector2(120f, 22f));
            timeValue = NewText("TimeValue", chip.transform, 26, true, TextAnchor.MiddleLeft);
            Place(timeValue.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -20f), new Vector2(130f, 32f));
            var rl = NewText("RetryLabel", chip.transform, 16, false, TextAnchor.MiddleRight);
            rl.text = "<color=#999999>やり直し</color>";
            Place(rl.rectTransform, new Vector2(1f, 1f), new Vector2(-16f, -4f), new Vector2(94f, 22f));
            retryValue = NewText("RetryValue", chip.transform, 24, true, TextAnchor.MiddleRight);
            Place(retryValue.rectTransform, new Vector2(1f, 1f), new Vector2(-16f, -20f), new Vector2(94f, 32f));

            // Esc は少し下げて、タイムの縦の真ん中にそろえる
            var escWrap = NewRect("EscWrap", row);
            AddColumn(escWrap.gameObject, new RectOffset(0, 0, 8, 0), 0f);
            var esc = new SinkKey(escWrap, "Esc　メニュー", "Esc", 36f);
            hudKeys.Add((esc, "Esc"));

            // オパール(近くにある時だけ)
            var op = NewPanel("Opal", root);
            opalPanel = op.gameObject;
            Place(op.rectTransform, new Vector2(1f, 1f), new Vector2(-Edge, -104f), new Vector2(340f, 104f));
            var ol = NewText("Label", op.transform, 16, false, TextAnchor.MiddleLeft);
            ol.text = "<color=#aaaaaa>オパール</color>";
            Place(ol.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(200f, 22f));
            opalNowIcon = NewGem("NowIcon", op.transform);
            Place(opalNowIcon.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -34f), new Vector2(24f, 28f));
            opalNowText = NewText("Now", op.transform, 19, false, TextAnchor.MiddleLeft);
            Place(opalNowText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -34f), new Vector2(280f, 28f));
            opalNextIcon = NewGem("NextIcon", op.transform);
            Place(opalNextIcon.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -68f), new Vector2(20f, 24f));
            opalNextText = NewText("Next", op.transform, 16, false, TextAnchor.MiddleLeft);
            Place(opalNextText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -66f), new Vector2(280f, 28f));
            opalGauge = NewImage("Gauge", op.transform, sprWhite, Color.white);
            Place(opalGauge.rectTransform, new Vector2(0f, 0f), new Vector2(16f, 5f), new Vector2(308f, 3f));
        }

        // ---- 中央: 照準・輪・ビーム残・吹き出し
        void BuildCenter(Transform root)
        {
            centerRoot = Place(NewRect("Center", root), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            for (int i = 0; i < 4; i++)
            {
                crossShadows[i] = NewImage("CrossShadow" + i, centerRoot, sprWhite, new Color(0f, 0f, 0f, 0.5f));
                crossBars[i] = NewImage("Cross" + i, centerRoot, sprWhite, Color.white);
            }
            var dot = NewImage("Dot", centerRoot, sprWhite, Color.white);
            Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 2f));

            float rr = RingRadius * 96f / (96f - 9f) * 2f; // テクスチャの円は少し内側にある
            ringShadow = NewImage("RingShadow", centerRoot, sprRing, new Color(0f, 0f, 0f, 0.45f));
            Place(ringShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, -1f), new Vector2(rr, rr));
            ring = NewImage("Ring", centerRoot, sprRing, Color.white);
            Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(rr, rr));

            for (int i = 0; i < MaxPips; i++)
            {
                var pr = Place(NewRect("Pip" + i, centerRoot), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 30f));
                var bed = NewImage("Bed", pr, sprSink, new Color(0.04f, 0.04f, 0.07f, 0.72f), true);
                Place(bed.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 30f));
                var gem = NewGem("Gem", pr);
                Place(gem.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 23f));
                pips.Add((pr, gem));
            }

            // 吹き出し: 照準の右に、左端を基準にして置く(左端から飛び出す)
            var lp = NewPanel("LookPopup", centerRoot);
            lookPopup = lp.rectTransform;
            lookPopup.anchorMin = lookPopup.anchorMax = new Vector2(0.5f, 0.5f);
            lookPopup.pivot = new Vector2(0f, 0.5f);
            lookPopup.anchoredPosition = new Vector2(PipRadius + 22f, 0f);
            AddColumn(lp.gameObject, new RectOffset(16, 16, 6, 8), 4f);
            FitToContent(lp.gameObject);
            lookInfo = NewText("Info", lp.transform, 16, false, TextAnchor.MiddleLeft);
            lookRow = NewRect("Row", lp.transform).gameObject;
            AddRow(lookRow, new RectOffset(0, 0, 0, 0), 8f);
            lookKeyLeft = new SinkKey(lookRow.transform, "左クリック", "LMB", 26f);
            lookKeyRight = new SinkKey(lookRow.transform, "右クリック", "RMB", 26f);
            lookVerb = NewText("Verb", lookRow.transform, 16, false, TextAnchor.MiddleLeft);
        }

        // ---- 右側: 左クリック・右クリック・Q(縦に並べ、キーの幅をそろえる)
        void BuildBeamKeys(Transform root)
        {
            var p = NewPanel("BeamKeys", root);
            beamPanel = p.rectTransform;
            beamPanel.anchorMin = beamPanel.anchorMax = new Vector2(1f, 0.38f); // 上の端を画面の高さ 62% の所に
            beamPanel.pivot = new Vector2(1f, 1f);
            beamPanel.anchoredPosition = new Vector2(-Edge, 0f);
            AddColumn(p.gameObject, new RectOffset(16, 16, 16, 16), 12f);
            FitToContent(p.gameObject);

            var labels = new[] { ("左クリック", "LMB"), ("右クリック", "RMB"), ("Q", "Q") };
            // キーの幅を一番長い札にそろえる
            float keyW = 0f;
            var probe = NewText("Probe", root, 16, true, TextAnchor.MiddleCenter);
            foreach (var l in labels) { probe.text = l.Item1; keyW = Mathf.Max(keyW, Mathf.Max(KeyH + 6f, probe.preferredWidth + 24f)); }
            Destroy(probe.gameObject);

            foreach (var l in labels)
            {
                var row = NewRect("Row_" + l.Item2, p.transform).gameObject;
                AddRow(row, new RectOffset(0, 0, 0, 0), 10f);
                var g = row.AddComponent<CanvasGroup>();
                var key = new SinkKey(row.transform, l.Item1, l.Item2, KeyH, keyW);
                hudKeys.Add((key, l.Item2));
                var icon = NewGem("Icon", row.transform);
                Size(icon.gameObject, 22f, 26f);
                var text = NewText("Text", row.transform, 16, false, TextAnchor.MiddleLeft);
                beamRows.Add((row, g, icon, text));
            }
        }

        // ---- 左下: 十字の移動キー
        void BuildMoveKeys(Transform root)
        {
            const float kw = 46f, kh = 34f, gap = 8f, pad = 18f;
            float cw = kw * 3f + gap * 2f, ch = (kh + SinkDepth) * 3f + gap * 2f;
            var p = NewPanel("MoveKeys", root);
            Place(p.rectTransform, new Vector2(0f, 0f), new Vector2(Edge, Bottom), new Vector2(cw + pad * 2f, ch + pad * 2f));
            float rowH = kh + SinkDepth + gap;
            void Key(string k, float x, float yFromTop)
            {
                var key = new SinkKey(p.transform, k, k, kh, kw);
                Place(key.root, new Vector2(0f, 1f), new Vector2(pad + x, -(pad + yFromTop)), new Vector2(kw, kh + SinkDepth));
                hudKeys.Add((key, k));
            }
            Key("W", kw + gap, 0f);
            Key("A", 0f, rowH);
            Key("D", (kw + gap) * 2f, rowH);
            Key("S", kw + gap, rowH * 2f);
            var t = NewText("Label", p.transform, 16, false, TextAnchor.MiddleCenter);
            t.text = "<color=#cfd6e4>移動</color>";
            Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(pad + kw + gap, -(pad + rowH)), new Vector2(kw, kh + SinkDepth));
        }

        // ---- 下の中央: ジャンプ
        void BuildJump(Transform root)
        {
            var p = NewPanel("Jump", root);
            Place(p.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Bottom), Vector2.zero);
            AddRow(p.gameObject, new RectOffset(16, 16, 8, 8), 8f, TextAnchor.MiddleCenter);
            FitToContent(p.gameObject);
            var key = new SinkKey(p.transform, "Space", "Space", KeyH);
            hudKeys.Add((key, "Space"));
            NewText("Text", p.transform, 16, false, TextAnchor.MiddleLeft).text = "ジャンプ";
        }

        // ---- お知らせ(画面の高さ 66% の所)
        void BuildToast(Transform root)
        {
            var p = NewPanel("Toast", root);
            p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0.5f, 0.34f);
            p.rectTransform.pivot = new Vector2(0.5f, 1f);
            p.rectTransform.anchoredPosition = Vector2.zero;
            p.rectTransform.sizeDelta = new Vector2(660f, 54f);
            toastGroup = p.gameObject.AddComponent<CanvasGroup>();
            toastBar = NewImage("Bar", p.transform, sprWhite, Color.white);
            Place(toastBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(4f, 30f));
            toastText = NewText("Text", p.transform, 19, false, TextAnchor.MiddleCenter);
            var tr = toastText.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(20f, 0f); tr.offsetMax = new Vector2(-10f, 0f);
        }

        // ---------------------------------------------------------------- 毎フレームの更新
        void UpdateHud()
        {
            bool show = Current != null && player != null &&
                        (state == State.Playing || state == State.Paused || state == State.Clear || state == State.AllClear);
            if (!show)
            {
                if (hudRoot != null && hudRoot.activeSelf) hudRoot.SetActive(false);
                return;
            }
            EnsureHud();
            if (!hudRoot.activeSelf) hudRoot.SetActive(true);

            Gem g = Current.paintGem;
            Color uc = GemData.UiColorOf(g);
            Gem pg = PaintGem;
            Color pc = GemData.UiColorOf(pg);
            int limit = Current.paintLimit;
            float now = Time.unscaledTime;

            // ---- 左上
            stageBar.color = uc;
            string extra = Current.extraGem != Gem.None ? $"　＋ <color=#{Hex(GemData.UiColorOf(Current.extraGem))}>{GemData.NameOf(Current.extraGem)}</color>" : "";
            stageHeader.text = $"<color=#{Hex(uc)}><b>{StageName(stageIndex)}</b></color>　<color=#bbbbbb>{StageTitle}</color>{extra}";
            bool done = objectiveIndex < objectives.Count && objectiveDoneAt >= 0f;
            string obj = objectiveIndex < objectives.Count ? objectives[objectiveIndex].text : FinalObjective;
            if (done)
            {
                float k = Mathf.Clamp01((Time.time - objectiveDoneAt) / 0.25f);
                stageObjective.text = $"<color=#{Hex(Color.Lerp(Color.white, new Color(0.45f, 1f, 0.55f), k))}>✓ {obj}</color>";
            }
            else stageObjective.text = $"<color=#{Hex(uc)}>◆</color> {obj}";
            utilHintText.text = hints.Count > 0 ? $"ヒント {hintLevel}/{hints.Count}" : "ヒント";

            bool showHints = hintLevel > 0;
            if (hintPanel.activeSelf != showHints) hintPanel.SetActive(showHints);
            if (showHints)
            {
                hintHead.text = $"<color=#ffd966>ヒント {hintLevel}/{hints.Count}" + (hintLevel < hints.Count ? "　(H で次のヒント)" : "") + "</color>";
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < hintLevel && i < hints.Count; i++)
                {
                    if (i > 0) sb.Append('\n');
                    sb.Append(hints.Count > 1 ? $"{i + 1}. " : "").Append(hints[i]);
                }
                hintBody.text = sb.ToString();
            }

            // ---- 右上
            if (timeChip.activeSelf != GameSettings.ShowTimer) timeChip.SetActive(GameSettings.ShowTimer);
            timeValue.text = FormatTime(attemptTime);
            retryValue.text = retries.ToString();
            UpdateOpal();

            // ---- 中央
            UpdateCrosshair();
            UpdateRingAndPips(pg, limit, now);
            UpdateLookPopup(pg, limit, now);

            // ---- 右側
            var rows = new (string text, Color icon, bool hollow, bool dim, bool show)[3];
            rows[0] = (limit < 0 ? "塗れない" : $"<color=#{Hex(pc)}>塗る</color>", GemData.ColorOf(pg), false, limit < 0, true);
            rows[1] = (Current.allowBleach ? "脱色" : "<color=#ff8888>脱色できない</color>", Color.white, true, !Current.allowBleach, true);
            Gem other = pg == Current.paintGem ? Current.extraGem : Current.paintGem;
            rows[2] = Current.extraGem != Gem.None
                ? ($"<color=#{Hex(GemData.UiColorOf(other))}>{GemData.NameOf(other)}</color>に持ち替え", GemData.ColorOf(other), false, false, true)
                : ("", Color.white, false, false, false);
            for (int i = 0; i < beamRows.Count; i++)
            {
                var r = beamRows[i];
                if (r.row.activeSelf != rows[i].show) r.row.SetActive(rows[i].show);
                r.text.text = rows[i].text;
                SetGem(r.icon, rows[i].icon, rows[i].hollow);
                r.group.alpha = rows[i].dim ? 0.45f : 1f;
            }

            // ---- キーが沈む
            foreach (var (key, id) in hudKeys) key.Tick(SinkAmount(id));

            // ---- お知らせ
            bool showToast = toastTimer > 0f && !string.IsNullOrEmpty(toast);
            if (toastGroup.gameObject.activeSelf != showToast) toastGroup.gameObject.SetActive(showToast);
            if (showToast)
            {
                toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.3f);
                toastBar.color = pc;
                toastText.text = toast;
            }
        }

        void UpdateOpal()
        {
            Paintable opal = null;
            float best = 25f;
            foreach (var p in Paintable.All)
            {
                if (p == null || p.gem != Gem.Opal) continue;
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < best) { best = d; opal = p; }
            }
            bool show = opal != null;
            if (opalPanel.activeSelf != show) opalPanel.SetActive(show);
            if (!show) return;
            ((RectTransform)opalPanel.transform).anchoredPosition = new Vector2(-Edge, GameSettings.ShowTimer ? -104f : -40f);
            SetGem(opalNowIcon, GemData.ColorOf(opal.Effective));
            opalNowText.text = $"いま: <b>{GemData.Label(opal.Effective)}</b>";
            SetGem(opalNextIcon, GemData.ColorOf(opal.OpalNextPhase));
            opalNextText.text = $"<color=#bbbbbb>つぎ: {GemData.Label(opal.OpalNextPhase)}　{opal.OpalPhaseRemaining:0.0}秒</color>";
            float k = Mathf.Clamp01(opal.OpalPhaseRemaining / GemData.OpalPhaseSeconds);
            opalGauge.rectTransform.sizeDelta = new Vector2(308f * k, 3f);
            opalGauge.color = GemData.UiColorOf(opal.OpalNextPhase);
        }

        void UpdateCrosshair()
        {
            float k = Juice.Crosshair;
            float gap = 4f + 10f * k, len = 7f + 4f * k, th = 2f;
            Color c = Color.Lerp(Color.white, Juice.CrosshairColor, Mathf.Clamp01(k * 2f));
            // 上・下・左・右(uGUI は上が +y)
            var pos = new[] { new Vector2(0f, gap + len / 2f), new Vector2(0f, -(gap + len / 2f)), new Vector2(-(gap + len / 2f), 0f), new Vector2(gap + len / 2f, 0f) };
            var size = new[] { new Vector2(th, len), new Vector2(th, len), new Vector2(len, th), new Vector2(len, th) };
            for (int i = 0; i < 4; i++)
            {
                Place(crossShadows[i].rectTransform, new Vector2(0.5f, 0.5f), pos[i] + new Vector2(1f, -1f), size[i]);
                Place(crossBars[i].rectTransform, new Vector2(0.5f, 0.5f), pos[i], size[i]);
                crossBars[i].color = c;
            }
        }

        void UpdateRingAndPips(Gem pg, int limit, float now)
        {
            Color gc = limit < 0 ? new Color(0.6f, 0.6f, 0.6f) : GemData.UiColorOf(pg);
            float s = 1f + 0.22f * Juice.Crosshair + 0.18f * (PopPress(now - KeyPressedAt("LMB")) - 1f);
            ring.color = new Color(gc.r, gc.g, gc.b, 0.92f);
            ring.rectTransform.localScale = ringShadow.rectTransform.localScale = new Vector3(s, s, 1f);

            int count = limit > 0 ? Mathf.Min(limit, MaxPips) : 0;
            int left = 0;
            float pop = 1f;
            if (count > 0)
            {
                left = BeamsLeft;
                if (left != lastBeams) { if (lastBeams != -99) beamChangeTime = now; lastBeams = left; }
                pop = PopPress(now - beamChangeTime);
            }
            for (int i = 0; i < MaxPips; i++)
            {
                var (pr, gem) = pips[i];
                bool on = i < count;
                if (pr.gameObject.activeSelf != on) pr.gameObject.SetActive(on);
                if (!on) continue;
                // 下向きを中心に、24° おきに左から並べる(uGUI は上が +y なので下は -90°)
                float deg = -90f + (i - (count - 1) * 0.5f) * 24f;
                float rad = deg * Mathf.Deg2Rad;
                pr.anchoredPosition = new Vector2(Mathf.Cos(rad) * PipRadius, Mathf.Sin(rad) * PipRadius);
                bool full = i < left;
                bool changed = i == left || i == left - 1;
                float sc = changed ? pop : 1f;
                pr.localScale = new Vector3(sc, sc, 1f);
                SetGem(gem, full ? GemData.ColorOf(pg) : (left == 0 ? new Color(1f, 0.45f, 0.4f) : new Color(1f, 1f, 1f, 0.7f)), !full);
            }
        }

        void UpdateLookPopup(Gem pg, int limit, float now)
        {
            var target = player.LookTarget;
            string info = player.LookInfo;
            string key = "", verb = "";
            if (target != null)
            {
                if (target.gem == Gem.None && target.canPaint)
                {
                    if (limit < 0) verb = "<color=#ff9a8a>このステージは塗れない</color>";
                    else if (limit > 0 && BeamsLeft == 0) verb = "<color=#ff9a8a>ビーム残 0(脱色で戻る)</color>";
                    else { key = "LMB"; verb = $"<color=#{Hex(GemData.UiColorOf(pg))}>{GemData.NameOf(pg)}</color>を塗る"; }
                }
                else if (target.gem != Gem.None && target.canBleach && Current.allowBleach)
                {
                    key = "RMB"; verb = "脱色する";
                }
            }
            string prompt = key + verb;
            if (target != lastLook || prompt != lastPrompt) { lookChangeTime = now; lastLook = target; lastPrompt = prompt; }
            bool show = target != null && !string.IsNullOrEmpty(info);
            if (lookPopup.gameObject.activeSelf != show) lookPopup.gameObject.SetActive(show);
            if (!show) return;

            lookInfo.text = info;
            bool hasVerb = !string.IsNullOrEmpty(verb);
            if (lookRow.activeSelf != hasVerb) lookRow.SetActive(hasVerb);
            lookVerb.text = verb;
            if (lookKeyLeft.root.gameObject.activeSelf != (key == "LMB")) lookKeyLeft.root.gameObject.SetActive(key == "LMB");
            if (lookKeyRight.root.gameObject.activeSelf != (key == "RMB")) lookKeyRight.root.gameObject.SetActive(key == "RMB");
            lookKeyLeft.Tick(SinkAmount("LMB"));
            lookKeyRight.Tick(SinkAmount("RMB"));
            float s = PopIn(now - lookChangeTime);
            lookPopup.localScale = new Vector3(s, s, 1f); // 照準側(左端)から飛び出す
        }
    }
}
