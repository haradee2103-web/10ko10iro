using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace JikkoToiro
{
    /// <summary>
    /// 十個十色 β版プロトタイプの進行管理。タイトル→ステージ→クリアを管理する。
    /// ステージはシーンに配置済みのもの(StageInfo)を使う。遊ぶたびに原本を複製するので、Rでやり直すと配置どおりに戻る。
    /// シーンに GameManager が無い時は自動で生成し、ステージもコードで組み立てる(予備の動作)。
    /// </summary>
    [DefaultExecutionOrder(-1000)] // 配置済みステージの原本を、中身が動き出す前に止めるため最初に動く
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        enum State { Title, Select, Playing, Paused, Clear, AllClear }

        [Tooltip("空なら同じシーンの StageInfo を自動で集める")]
        public StageInfo[] stages;

        State state = State.Title;
        int stageIndex;
        public int StageIndex => stageIndex;
        Transform stageRoot;
        Vector3 spawnPos;
        float spawnYaw;
        PlayerController player;
        TitleScreen titleScreen;
        float titleTime; // タイトルに入ってからの時間(フェードイン用)
        Light sun;
        float sunIntensity = 1f;
        AmbientMode ambientMode;
        Color ambientColor;
        Color ambientSky;

        public StageDef Current { get; private set; }

        string toast = "";
        float toastTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null || FindFirstObjectByType<GameManager>(FindObjectsInactive.Include) != null) return;
            new GameObject("JikkoToiro (GameManager)").AddComponent<GameManager>();
        }

        void Awake()
        {
            Instance = this;
            if (stages == null || stages.Length == 0)
                stages = FindObjectsByType<StageInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            System.Array.Sort(stages, (x, y) => x.index.CompareTo(y.index));
            // 原本は非表示にしておき、遊ぶ時に複製する
            foreach (var s in stages) s.gameObject.SetActive(false);
        }

        void Start() => SetupWorld();

        bool UsePlacedStages => stages != null && stages.Length > 0;
        public int StageCount => UsePlacedStages ? stages.Length : Stages.Count;
        public Gem GemOf(int i) => UsePlacedStages ? stages[i].paintGem : Stages.GemAt(i);
        public int NumberOf(int i) => UsePlacedStages ? stages[i].number : Stages.NumberAt(i);

        bool usingExtra;
        /// <summary>いま左クリックで塗る色(2色あるステージでは Q で持ち替える)。</summary>
        public Gem PaintGem => usingExtra && Current != null && Current.extraGem != Gem.None ? Current.extraGem : Current != null ? Current.paintGem : Gem.None;

        void SetupWorld()
        {
            // 太陽光
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                sun.shadows = LightShadows.Soft;
            }
            sunIntensity = sun.intensity;
            ambientMode = RenderSettings.ambientMode;
            ambientColor = RenderSettings.ambientLight;
            ambientSky = RenderSettings.ambientSkyColor;

            // プレイヤー: シーンに置いてあればそれを使う。無ければ作る(シーンのメインカメラを流用)
            player = FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                var pgo = new GameObject("Player");
                pgo.AddComponent<CharacterController>();
                player = pgo.AddComponent<PlayerController>();
            }
            if (player.cam == null)
            {
                Camera cam = Camera.main;
                if (cam == null)
                {
                    cam = new GameObject("Main Camera").AddComponent<Camera>();
                    cam.tag = "MainCamera";
                    cam.gameObject.AddComponent<AudioListener>();
                }
                cam.transform.SetParent(player.transform, false);
                cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                cam.transform.localRotation = Quaternion.identity;
                cam.nearClipPlane = 0.05f;
                cam.fieldOfView = 70f;
                player.cam = cam;
            }

            _ = Juice.I; // 効果音の合成と環境音の再生を始める
            titleScreen = TitleScreen.Create();
            LoadStage(PlayerPrefs.GetInt("jikko_last", 0));
            EnterTitle();
        }

        // ---------------------------------------------------------------- ステージ管理
        void LoadStage(int index)
        {
            stageIndex = Mathf.Clamp(index, 0, StageCount - 1);
            if (stageRoot != null)
            {
                stageRoot.gameObject.SetActive(false); // 当たり判定やリスト登録をすぐ消す
                Destroy(stageRoot.gameObject);
            }

            if (UsePlacedStages)
            {
                // シーンに配置した原本を複製して遊ぶ
                var src = stages[stageIndex];
                var clone = Instantiate(src.gameObject, src.transform.parent);
                clone.name = src.name + " (Play)";
                clone.SetActive(true);
                stageRoot = clone.transform;
                Current = src.ToDef();
            }
            else
            {
                // 予備: シーンにステージが無い時はコードで組み立てる
                stageRoot = new GameObject($"Stage{stageIndex + 1}").transform;
                Current = Stages.Build(stageIndex, stageRoot);
            }
            // 生成・複製直後の物体の位置を物理にすぐ反映する
            // (同期しないと、原点付近のゴール判定にスタート直後に触れてしまう等が起きる)
            Physics.SyncTransforms();
            ApplyLighting(Current.dark);
            spawnPos = stageRoot.TransformPoint(Current.spawn);
            spawnYaw = Current.spawnYaw + stageRoot.eulerAngles.y;
            player.Teleport(spawnPos, spawnYaw);
            usingExtra = false;
            toast = "";
        }

        void ApplyLighting(bool dark)
        {
            if (dark)
            {
                sun.intensity = 0.02f;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.14f);
            }
            else
            {
                sun.intensity = sunIntensity;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientLight = ambientColor;
                RenderSettings.ambientSkyColor = ambientSky;
            }
        }

        public void StartStage(int index)
        {
            Juice.UiClick();
            LoadStage(index);
            PlayerPrefs.SetInt("jikko_last", stageIndex);
            SetState(State.Playing);
        }

        public void Respawn(string message)
        {
            if (state != State.Playing) return;
            player.Teleport(spawnPos, spawnYaw);
            Toast(message);
            Juice.Respawned();
        }

        public void OnGoal()
        {
            if (state != State.Playing) return;
            PlayerPrefs.SetInt($"jikko_clear_{stageIndex}", 1);
            PlayerPrefs.Save();
            clearTime = Time.unscaledTime;
            Juice.StageClear(Current.paintGem, player.cam != null ? player.cam.transform : player.transform);
            SetState(stageIndex >= StageCount - 1 ? State.AllClear : State.Clear);
        }

        public void Toast(string msg)
        {
            toast = msg;
            toastTimer = 2.5f;
        }

        static bool IsCleared(int i) => PlayerPrefs.GetInt($"jikko_clear_{i}", 0) == 1;

        void EnterTitle() => SetState(State.Title);
        void EnterSelect()
        {
            Juice.UiClick();
            SetState(State.Select);
        }

        float clearTime;

        void SetState(State s)
        {
            if (s == State.Title && state != State.Title) titleTime = 0f;
            state = s;
            // タイトルとステージ選択の間は、専用カメラで宝石の輪を映す
            bool menu = s == State.Title || s == State.Select;
            if (titleScreen != null)
            {
                if (menu) titleScreen.Show(); else titleScreen.Hide();
                if (player != null && player.cam != null) player.cam.enabled = !menu;
            }
            bool playing = s == State.Playing;
            player.inputEnabled = playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            Time.timeScale = s == State.Paused ? 0f : 1f;
        }

        void Update()
        {
            if (Current == null || player == null) return;
            PowerSystem.Tick();
            if (toastTimer > 0f) toastTimer -= Time.unscaledDeltaTime;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            switch (state)
            {
                case State.Title:
                    titleTime += Time.unscaledDeltaTime;
                    if (TryStageKey(kb)) break;
                    // クリックは「離した時」に進める(押した時に進めると、同じクリックがステージ選択のボタンに届いてしまう)
                    if (titleTime > 0.4f &&
                        (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                         (mouse != null && mouse.leftButton.wasReleasedThisFrame)))
                        EnterSelect();
                    break;
                case State.Select:
                    if (TryStageKey(kb)) break;
                    if (kb.escapeKey.wasPressedThisFrame) EnterTitle();
                    break;
                case State.Playing:
                    if (kb.escapeKey.wasPressedThisFrame) SetState(State.Paused);
                    else if (kb.rKey.wasPressedThisFrame) StartStage(stageIndex);
                    else if (Current.extraGem != Gem.None &&
                             (kb.qKey.wasPressedThisFrame || (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)))
                    {
                        usingExtra = !usingExtra;
                        Juice.UiClick();
                    }
                    // エディタで Esc 等によりカーソルが外れた時、クリックで再ロック
                    if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                    break;
                case State.Paused:
                    if (kb.escapeKey.wasPressedThisFrame) SetState(State.Playing);
                    break;
                case State.Clear:
                    if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) StartStage(stageIndex + 1);
                    break;
                case State.AllClear:
                    if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) EnterTitle();
                    break;
            }
        }

        // 数字キーでステージを選ぶ (1〜9, 0 = 10)
        bool TryStageKey(Keyboard kb)
        {
            for (int i = 0; i < Mathf.Min(StageCount, 10); i++)
            {
                Key k = i == 9 ? Key.Digit0 : Key.Digit1 + i;
                if (kb[k].wasPressedThisFrame) { StartStage(i); return true; }
            }
            return false;
        }

        // ---------------------------------------------------------------- UI (IMGUI: プロト用)
        GUIStyle big, mid, small, box, center;

        void InitStyles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            big.normal.textColor = Color.white;
            mid = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            mid.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            small.normal.textColor = Color.white;
            center = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 20, richText = true };
            box = new GUIStyle(GUI.skin.box);
            box.normal.background = Tex(new Color(0f, 0f, 0f, 0.55f));
        }

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        static readonly System.Collections.Generic.Dictionary<Color, Texture2D> swatches = new System.Collections.Generic.Dictionary<Color, Texture2D>();

        static void Swatch(Rect r, Color c)
        {
            if (!swatches.TryGetValue(c, out var t)) { t = Tex(c); swatches[c] = t; }
            GUI.DrawTexture(r, t);
        }

        void OnGUI()
        {
            // 再生中にスクリプトを再コンパイルするとステージ情報が失われる。その場合は何も描かない(再生し直せば戻る)
            if (Current == null || player == null) return;
            InitStyles();
            float w = Screen.width, h = Screen.height;

            switch (state)
            {
                case State.Title: DrawTitle(w, h); break;
                case State.Select: DrawSelect(w, h); break;
                case State.Playing: DrawHud(w, h); break;
                case State.Paused: DrawHud(w, h); DrawPause(w, h); break;
                case State.Clear:
                {
                    DrawHud(w, h);
                    float t = Time.unscaledTime - clearTime;
                    Gem g = Current.paintGem;
                    Color c = ClearColor(g, t);
                    DrawClearBanner(w, h, t, "STAGE CLEAR!", c,
                        $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{GemData.NameOf(g)} {Current.number}</color> のステージをクリアした！",
                        "Enter / Space で次のステージへ");
                    break;
                }
                case State.AllClear:
                {
                    float t = Time.unscaledTime - clearTime;
                    DrawClearBanner(w, h, t, "全ステージクリア！", LogoColor(0, t), "十個十色 β版を遊んでくれてありがとう！", "Enter / Space でタイトルへ");
                    break;
                }
            }
        }

        // ロゴの4文字。時間とともに10色を順にめぐる
        static readonly string[] LogoChars = { "十", "個", "十", "色" };
        static readonly Gem[] LogoCycle =
        {
            Gem.Ruby, Gem.Topaz, Gem.Emerald, Gem.Sapphire, Gem.Amethyst,
            Gem.Opal, Gem.Diamond, Gem.Pearl, Gem.Garnet, Gem.Onyx,
        };
        GUIStyle logo, logoShadow, sub, prompt, foot;

        static Color LogoColor(int charIndex, float t)
        {
            float f = Mathf.Repeat(t * 0.6f + charIndex * 2.5f, LogoCycle.Length);
            int a = Mathf.FloorToInt(f) % LogoCycle.Length, b = (a + 1) % LogoCycle.Length;
            Color c = Color.Lerp(GemData.ColorOf(LogoCycle[a]), GemData.ColorOf(LogoCycle[b]), Mathf.SmoothStep(0f, 1f, f - Mathf.Floor(f)));
            // 暗いオニキス・ガーネットは背景に沈むので明るめに寄せる
            return Color.Lerp(c, Color.white, 0.18f + Mathf.Max(0f, 0.5f - c.maxColorComponent));
        }

        void DrawTitle(float w, float h)
        {
            float t = Time.unscaledTime;
            float fade = Mathf.Clamp01(titleTime / 1.2f);
            int logoSize = Mathf.RoundToInt(Mathf.Clamp(h * 0.16f, 56f, 200f));
            if (logo == null || logo.fontSize != logoSize)
            {
                logo = new GUIStyle(GUI.skin.label) { fontSize = logoSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                logoShadow = new GUIStyle(logo);
                sub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(logoSize * 0.2f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                prompt = new GUIStyle(sub) { fontSize = Mathf.RoundToInt(logoSize * 0.17f) };
                foot = new GUIStyle(small) { wordWrap = false };
            }

            // ロゴ「十個十色」(1文字ずつ色を変え、少し上下に揺らす)
            float charW = logoSize * 1.05f;
            float lx = (w - charW * LogoChars.Length) / 2f;
            float ly = h * 0.1f + (1f - fade) * 30f;
            for (int i = 0; i < LogoChars.Length; i++)
            {
                float bob = Mathf.Sin(t * 1.8f + i * 0.9f) * logoSize * 0.03f;
                var r = new Rect(lx + i * charW, ly + bob, charW, logoSize * 1.25f);
                logoShadow.normal.textColor = new Color(0f, 0f, 0f, 0.6f * fade);
                GUI.Label(new Rect(r.x + logoSize * 0.04f, r.y + logoSize * 0.05f, r.width, r.height), LogoChars[i], logoShadow);
                Color c = LogoColor(i, t);
                c.a = fade;
                logo.normal.textColor = c;
                GUI.Label(r, LogoChars[i], logo);
            }

            float y = ly + logoSize * 1.25f;
            sub.normal.textColor = new Color(1f, 1f, 1f, 0.85f * fade);
            GUI.Label(new Rect(0, y, w, sub.fontSize * 1.6f), "J I K K O   T O I R O", sub);

            // 10色のライン(ステージ順)
            float sw = Mathf.Min(w * 0.5f, logoSize * 4f), seg = sw / 10f;
            float sx = (w - sw) / 2f, sy = y + sub.fontSize * 1.9f;
            for (int i = 0; i < 10; i++)
            {
                Color c = GemData.ColorOf(i < StageCount ? GemOf(i) : LogoCycle[i]);
                c.a = fade;
                Swatch(new Rect(sx + i * seg + 1, sy, seg - 2, 4), c);
            }

            // スタートの案内(点滅)
            if (titleTime > 0.6f)
            {
                float blink = 0.55f + 0.45f * Mathf.Cos(t * 3.2f);
                prompt.normal.textColor = new Color(1f, 1f, 1f, blink);
                GUI.Label(new Rect(0, h * 0.86f, w, prompt.fontSize * 1.6f), "クリック または Enter でスタート", prompt);
            }

            // クリア数と版表記
            int cleared = 0;
            for (int i = 0; i < StageCount; i++) if (IsCleared(i)) cleared++;
            foot.normal.textColor = new Color(1f, 1f, 1f, 0.6f * fade);
            foot.alignment = TextAnchor.LowerLeft;
            GUI.Label(new Rect(16, h - 36, 400, 26), $"★ {cleared} / {StageCount}", foot);
            foot.alignment = TextAnchor.LowerRight;
            GUI.Label(new Rect(w - 416, h - 36, 400, 26), "β版プロトタイプ", foot);
        }

        GUIStyle head, stageBtn, rowLabel;
        readonly System.Collections.Generic.List<Gem> selectGems = new System.Collections.Generic.List<Gem>();
        readonly System.Collections.Generic.List<int> rowStages = new System.Collections.Generic.List<int>();

        /// <summary>ステージ選択。色ごとに1行、その色のステージ(1, 4〜7)を番号順に並べる。</summary>
        void DrawSelect(float w, float h)
        {
            GUI.Box(new Rect(0, 0, w, h), GUIContent.none, box);
            int headSize = Mathf.RoundToInt(Mathf.Clamp(h * 0.055f, 30f, 56f));
            if (head == null || head.fontSize != headSize)
            {
                head = new GUIStyle(big) { fontSize = headSize };
                stageBtn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(headSize * 0.42f), fontStyle = FontStyle.Bold, richText = true };
                rowLabel = new GUIStyle(small) { fontSize = Mathf.RoundToInt(headSize * 0.38f), wordWrap = false, alignment = TextAnchor.MiddleLeft, richText = true };
            }
            float top = h * 0.03f;
            GUI.Label(new Rect(0, top, w, headSize * 1.4f), "ステージ選択", head);
            GUI.Label(new Rect(0, top + headSize * 1.3f, w, 28), "遊ぶステージを選んでください(Esc でタイトルへ)", center);

            selectGems.Clear();
            for (int i = 0; i < StageCount; i++)
                if (!selectGems.Contains(GemOf(i))) selectGems.Add(GemOf(i));

            float gy = top + headSize * 1.3f + 40f;
            float rowH = Mathf.Clamp((h * 0.80f - gy) / Mathf.Max(1, selectGems.Count), 26f, 58f);
            float labelW = Mathf.Min(330f, w * 0.3f);
            int maxCols = 5;
            float gap = 8f;
            float bw = Mathf.Clamp((w * 0.86f - labelW) / maxCols - gap, 54f, 120f);
            float gx = (w - (labelW + maxCols * (bw + gap))) / 2f;
            for (int row = 0; row < selectGems.Count; row++)
            {
                Gem g = selectGems[row];
                float y = gy + row * rowH;
                rowStages.Clear();
                for (int i = 0; i < StageCount; i++) if (GemOf(i) == g) rowStages.Add(i);
                rowStages.Sort((a, b) => NumberOf(a) != NumberOf(b) ? NumberOf(a).CompareTo(NumberOf(b)) : a.CompareTo(b));
                int cleared = 0;
                foreach (int i in rowStages) if (IsCleared(i)) cleared++;

                Swatch(new Rect(gx, y + 4, 14, rowH - 8), GemData.ColorOf(g));
                GUI.Label(new Rect(gx + 22, y, labelW - 26, rowH), $"{GemData.Label(g)}  <size={Mathf.RoundToInt(rowLabel.fontSize * 0.8f)}>★{cleared}/{rowStages.Count}</size>", rowLabel);
                for (int k = 0; k < rowStages.Count && k < maxCols; k++)
                {
                    int i = rowStages[k];
                    var r = new Rect(gx + labelW + k * (bw + gap), y + 3, bw, rowH - 6);
                    string label = IsCleared(i) ? $"{NumberOf(i)} <color=#ffe066>★</color>" : $"{NumberOf(i)}";
                    if (GUI.Button(r, label, stageBtn)) StartStage(i);
                }
            }

            string controls =
                "WASD: 移動　マウス: 視点　Space: ジャンプ　左クリック: ペイント　右クリック: 脱色\n" +
                "R: やり直し　Esc: ポーズ　Q: 色の持ち替え(2色のステージ)　数字キー 1〜0: 各色の 1 を選ぶ\n" +
                "※ 色の付いた物は、一度脱色しないと塗り替えられない";
            GUI.Label(new Rect(w * 0.08f, gy + selectGems.Count * rowH + 8f, w * 0.84f, 90), controls, center);
        }

        void DrawHud(float w, float h)
        {
            // ステージ名とヒント
            GUI.Box(new Rect(12, 12, 560, 128), GUIContent.none, box);
            Swatch(new Rect(22, 22, 14, 40), GemData.ColorOf(Current.paintGem));
            // β版のステージは題名が「ルビー【燃焼】」、追加ステージは中身の題名なので、色と番号を前に付ける
            string heading = Current.number <= 1 ? Current.title : $"{GemData.NameOf(Current.paintGem)} {Current.number}　{Current.title}";
            GUI.Label(new Rect(44, 18, 520, 34), heading, mid);
            GUI.Label(new Rect(22, 60, 540, 80), Current.hint, small);

            // 照準(当たった瞬間に広がって色が付く)
            DrawCrosshair(w / 2f, h / 2f);
            if (!string.IsNullOrEmpty(player.LookInfo))
                GUI.Label(new Rect(w / 2 - 200, h / 2 + 16, 400, 28), player.LookInfo, center);

            // 現在のペイント色
            float bx = w / 2 - 260, by = h - 70;
            GUI.Box(new Rect(bx, by, 520, 56), GUIContent.none, box);
            Swatch(new Rect(bx + 10, by + 10, 36, 36), GemData.ColorOf(PaintGem));
            string bleach = Current.allowBleach ? "右クリック: 脱色" : "脱色ビーム使用不可";
            GUI.Label(new Rect(bx + 56, by + 14, 460, 30), $"左クリック: {GemData.Label(PaintGem)}を塗る　{bleach}", small);
            if (Current.extraGem != Gem.None)
            {
                // 2色のステージ: もう一方の色と持ち替えの案内
                Gem other = PaintGem == Current.paintGem ? Current.extraGem : Current.paintGem;
                GUI.Box(new Rect(bx, by - 40, 520, 36), GUIContent.none, box);
                Swatch(new Rect(bx + 14, by - 32, 20, 20), GemData.ColorOf(other));
                GUI.Label(new Rect(bx + 44, by - 36, 470, 30), $"Q / ホイール: {GemData.Label(other)}に持ち替え", small);
            }
            if (Current.paintLimit > 0)
                GUI.Label(new Rect(bx + 330, by - 26 - (Current.extraGem != Gem.None ? 40 : 0), 190, 26), $"同時に塗れる数: {Current.paintLimit}", small);

            // オパールの今と次
            Paintable opal = null;
            float best = 25f;
            foreach (var p in Paintable.All)
            {
                if (p.gem != Gem.Opal) continue;
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < best) { best = d; opal = p; }
            }
            if (opal != null)
            {
                float ox = w - 340, oy = 12;
                GUI.Box(new Rect(ox, oy, 328, 92), GUIContent.none, box);
                Swatch(new Rect(ox + 10, oy + 12, 18, 30), GemData.ColorOf(opal.Effective));
                GUI.Label(new Rect(ox + 36, oy + 10, 290, 30), $"いま: {GemData.Label(opal.Effective)}", small);
                Swatch(new Rect(ox + 10, oy + 50, 18, 30), GemData.ColorOf(opal.OpalNextPhase));
                GUI.Label(new Rect(ox + 36, oy + 50, 290, 30), $"つぎ: {GemData.Label(opal.OpalNextPhase)}  ({opal.OpalPhaseRemaining:0.0}秒)", small);
            }

            if (toastTimer > 0f && !string.IsNullOrEmpty(toast))
            {
                GUI.Box(new Rect(w / 2 - 280, h * 0.68f, 560, 40), GUIContent.none, box);
                GUI.Label(new Rect(w / 2 - 280, h * 0.68f, 560, 40), toast, center);
            }
        }

        void DrawCrosshair(float cx, float cy)
        {
            float k = Juice.Crosshair;
            float gap = 4f + 10f * k, len = 7f + 4f * k, th = 2f;
            Color c = Color.Lerp(Color.white, Juice.CrosshairColor, Mathf.Clamp01(k * 2f));
            Color shadow = new Color(0f, 0f, 0f, 0.5f);
            var prev = GUI.color;
            // 色は GUI.color で付ける(Swatch は色ごとにテクスチャを作るので、毎フレーム変わる色には使わない)
            for (int pass = 0; pass < 2; pass++)
            {
                GUI.color = pass == 0 ? shadow : c;
                float o = pass == 0 ? 1f : 0f;
                Swatch(new Rect(cx - th / 2 + o, cy - gap - len + o, th, len), Color.white);
                Swatch(new Rect(cx - th / 2 + o, cy + gap + o, th, len), Color.white);
                Swatch(new Rect(cx - gap - len + o, cy - th / 2 + o, len, th), Color.white);
                Swatch(new Rect(cx + gap + o, cy - th / 2 + o, len, th), Color.white);
            }
            Swatch(new Rect(cx - 1, cy - 1, 2, 2), Color.white);
            GUI.color = prev;
        }

        /// <summary>クリア表示の文字色。そのステージの宝石の色(オパールは虹のように色がめぐる)。</summary>
        static Color ClearColor(Gem g, float t) => g == Gem.Opal ? LogoColor(0, t) : GemData.UiColorOf(g);

        /// <summary>
        /// クリア表示(全ステージ共通)。帯が開く → 宝石の色の見出しがはずんで出る → 説明がふわっと出る。
        /// 帯の上下には、その宝石の色の線を引く。
        /// </summary>
        void DrawClearBanner(float w, float h, float t, string title, Color accent, string line1, string line2)
        {
            float bandH = h * 0.36f, cy = h * 0.475f;
            float open = Juice.OutCubic(t / 0.25f);
            float cur = Mathf.Max(6f, bandH * open);
            float top = cy - cur / 2f;
            var prev = GUI.color;
            float a = Mathf.Clamp01(t / 0.12f);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Box(new Rect(0, top, w, cur), GUIContent.none, box);
            // 色がめぐる時も毎フレーム画像を作らないよう、白い線を GUI.color で染める
            GUI.color = new Color(accent.r, accent.g, accent.b, a);
            Swatch(new Rect(0, top, w, 4), Color.white);
            Swatch(new Rect(0, top + cur - 4, w, 4), Color.white);
            GUI.color = prev;

            // 見出しは帯が開いてから出す(壁の上に文字だけが浮かないように)
            float bandTop = cy - bandH / 2f;
            if (t > 0.18f)
                DrawPopLabel(new Rect(0, bandTop + bandH * 0.08f, w, 90), title, big, Juice.OutBack((t - 0.18f) / 0.35f), accent);

            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - 0.45f) / 0.3f));
            GUI.Label(new Rect(0, bandTop + bandH * 0.52f, w, 40), line1, center);
            GUI.Label(new Rect(0, bandTop + bandH * 0.70f, w, 40), line2, center);
            GUI.color = prev;
        }

        /// <summary>scale(0→1、OutBack で少し行き過ぎる)で拡大しながら、縁取りと影付きで文字を出す。</summary>
        static void DrawPopLabel(Rect r, string text, GUIStyle style, float scale, Color tint)
        {
            if (scale <= 0.001f) return;
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), r.center);
            var prevColor = style.normal.textColor;
            // 影
            style.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(r.x + 3, r.y + 4, r.width, r.height), text, style);
            // 縁取り(どの宝石の色でも背景から浮くように)
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            for (int dx = -2; dx <= 2; dx += 2)
                for (int dy = -2; dy <= 2; dy += 2)
                    if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), text, style);
            style.normal.textColor = new Color(tint.r, tint.g, tint.b, 1f);
            GUI.Label(r, text, style);
            style.normal.textColor = prevColor;
            GUI.matrix = m;
        }

        void DrawPause(float w, float h)
        {
            GUI.Box(new Rect(0, 0, w, h), GUIContent.none, box);
            GUI.Label(new Rect(0, h * 0.22f, w, 90), "PAUSE", big);
            float bw = 280, bh = 50, x = (w - bw) / 2, y = h * 0.42f;
            if (GUI.Button(new Rect(x, y, bw, bh), "つづける (Esc)")) SetState(State.Playing);
            if (GUI.Button(new Rect(x, y + 64, bw, bh), "やり直す (R)")) StartStage(stageIndex);
            if (GUI.Button(new Rect(x, y + 128, bw, bh), "ステージ選択へ")) EnterSelect();
        }
    }
}
