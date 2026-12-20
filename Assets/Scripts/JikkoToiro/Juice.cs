using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 手応え(爽快感)の演出をまとめて受け持つ。ゲーム側は「何が起きたか」を伝えるだけでよい:
    /// 方針: 演出の量は控えめに。音と小さな粒・照準の反応で手応えを出し、画面の揺れ・フラッシュ・止めは最小限
    /// (失敗した時は揺らさない)。揺れ・フラッシュ・止めは設定の「画面の揺れ・フラッシュ」の強さを掛ける。
    /// Juice.PaintHit(...) / Juice.Activated(...) / Juice.StageClear(...) など。
    /// カメラの揺れ・反動・ヒットストップ・スローモーション・粒子・画面フラッシュ・効果音をここで鳴らす。
    /// 時間の操作(timeScale)はここだけで行うので、演出同士がぶつからない。
    /// </summary>
    public class Juice : MonoBehaviour
    {
        // ---- 調整用の数値(再生中にインスペクターで変えられる)
        [Header("カメラ")]
        // 視点の揺れは控えめ(酔いにくさ優先)。強くしたい時はここを上げる
        public float shakeMove = 0.05f;    // 揺れの最大移動量(m)
        public float shakeRoll = 0.5f;     // 揺れの最大傾き(度)
        public float shakeDecay = 2.6f;    // 揺れの収まる速さ
        public float recoilDegrees = 0.5f; // 発射時の反動(度)
        public float fovPunch = 0.8f;      // 着弾時の視野角の広がり(度)
        public float landDipScale = 0.4f;  // 着地の沈み込みの強さ(1 = 元の強さ)
        [Header("時間")]
        public float hitStop = 0.025f;     // 塗れた瞬間に止める時間(秒)。短く、気付かないくらいの「間」にとどめる
        [Header("音")]
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float ambientVolume = 0.25f;

        static Juice inst;
        public static Juice I
        {
            get
            {
                if (inst == null) inst = new GameObject("Juice").AddComponent<Juice>();
                return inst;
            }
        }

        // ---- カメラへ渡す値(PlayerController が読む)
        public static Vector3 CamOffset { get; private set; }
        public static float CamRoll { get; private set; }
        public static float CamPitch { get; private set; }   // 上向きが正(反動)
        public static float FovAdd { get; private set; }
        public static float Crosshair { get; private set; }  // 0〜1。照準の広がり
        public static Color CrosshairColor { get; private set; } = Color.white;

        float trauma, recoil, fov, cross, landDip;
        Color flashColor;
        float flashAlpha, flashDur = 0.1f, flashT = 1f;
        float stopTimer, slowTimer, slowScale = 1f;
        ParticleSystem ps;
        AudioSource[] srcs;
        int nextSrc;
        AudioSource ambient;
        Texture2D white;

        void Awake()
        {
            inst = this;
            DontDestroyOnLoad(gameObject);
            Sfx.Build();

            srcs = new AudioSource[12];
            for (int i = 0; i < srcs.Length; i++)
            {
                srcs[i] = gameObject.AddComponent<AudioSource>();
                srcs[i].playOnAwake = false;
                srcs[i].spatialBlend = 0f;
            }
            ambient = gameObject.AddComponent<AudioSource>();
            ambient.clip = Sfx.Ambient;
            ambient.loop = true;
            ambient.spatialBlend = 0f;
            ambient.volume = ambientVolume;
            ambient.Play();

            BuildParticles();
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
        }

        void BuildParticles()
        {
            var go = new GameObject("JuiceParticles");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            main.gravityModifier = 0.9f;
            main.startSpeed = 0f;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            // 小さくなりながら消える(ぱっと消えない)
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f)));
            // 空気抵抗で勢いよく飛び出してすっと止まる
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.drag = 2.2f;
            lim.multiplyDragByParticleSize = false;
            lim.multiplyDragByParticleVelocity = true;

            var r = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            var m = new Material(shader);
            m.mainTexture = SoftDot();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        static Texture2D SoftDot()
        {
            const int S = 32;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        // ================================================================ ゲームから呼ぶ出来事
        /// <summary>ペイント/脱色ビームを撃った。</summary>
        public static void Fire(bool paint)
        {
            var j = I;
            j.recoil += j.recoilDegrees;
            j.Play(paint ? Sfx.Shoot : Sfx.BleachShoot, 0.55f, Random.Range(0.95f, 1.05f));
        }

        /// <summary>ビームの通り道に光の粒を散らす。</summary>
        public static void BeamTrail(Vector3 from, Vector3 to, Color c)
        {
            var j = I;
            float len = Vector3.Distance(from, to);
            int n = Mathf.Clamp(Mathf.RoundToInt(len * 0.6f), 3, 10);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, Random.value);
                j.Emit(p, Random.insideUnitSphere * 0.6f, c, Random.Range(0.05f, 0.11f), Random.Range(0.25f, 0.45f), 0.05f);
            }
        }

        /// <summary>色を塗れた。いちばん気持ちよくしたい瞬間。</summary>
        public static void PaintHit(Vector3 point, Vector3 normal, Gem gem)
        {
            var j = I;
            Color c = GemData.ColorOf(gem);
            j.Burst(point, normal, c, 12, 5f, 0.12f);
            j.Burst(point, normal, Color.Lerp(c, Color.white, 0.6f), 5, 7f, 0.06f);
            Fx.Flash(point, c, 1.3f);
            j.AddTrauma(0.12f);
            j.fov += j.fovPunch * Strength;
            j.cross = 1f;
            CrosshairColor = Color.Lerp(c, Color.white, 0.3f);
            j.stopTimer = Mathf.Max(j.stopTimer, j.hitStop * Strength);
            j.Play(Sfx.PaintHit, 0.8f, Random.Range(0.92f, 1.08f));
            j.Play(Sfx.Chime, 0.45f, ChimePitch(gem));
        }

        /// <summary>脱色できた。</summary>
        public static void BleachHit(Vector3 point, Vector3 normal, Gem removed)
        {
            var j = I;
            // 抜けた色がはじけ飛んで、白い粒が残る
            j.Burst(point, normal, GemData.ColorOf(removed), 9, 4f, 0.11f);
            j.Burst(point, normal, Color.white, 6, 2.5f, 0.09f, -0.2f);
            Fx.Flash(point, Color.white, 1.1f);
            j.AddTrauma(0.08f);
            j.cross = 0.7f;
            CrosshairColor = Color.white;
            j.Play(Sfx.BleachHit, 0.75f, Random.Range(0.95f, 1.05f));
        }

        /// <summary>何かができなかった(塗れない・脱色できない等)。</summary>
        public static void Deny()
        {
            var j = I;
            j.cross = 0.4f;
            CrosshairColor = new Color(1f, 0.35f, 0.35f);
            j.Play(Sfx.Deny, 0.5f, 1f);
        }

        /// <summary>スイッチ・受電器・センサーが ON になった。</summary>
        public static void Activated(Vector3 pos, Color c)
        {
            var j = I;
            float near = j.Nearness(pos, 25f);
            if (near <= 0f) return;
            j.Burst(pos + Vector3.up * 0.3f, Vector3.up, c, 10, 3.5f, 0.11f);
            j.AddTrauma(0.04f * near);
            j.Play(Sfx.Activate, 0.6f * near, 1f);
        }

        /// <summary>扉が開き始めた。</summary>
        public static void DoorOpened(Vector3 pos, Vector3 size)
        {
            var j = I;
            float near = j.Nearness(pos, 35f);
            if (near <= 0f) return;
            j.AddTrauma(0.12f * near);
            Vector3 foot = pos + Vector3.down * size.y * 0.5f;
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = foot + new Vector3(Random.Range(-0.5f, 0.5f) * size.x, 0.1f, Random.Range(-0.5f, 0.5f) * size.z);
                j.Emit(p, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 2f), Random.Range(-1.5f, 1.5f)),
                    new Color(0.75f, 0.72f, 0.68f, 0.8f), Random.Range(0.25f, 0.5f), Random.Range(0.5f, 0.9f), -0.05f);
            }
            j.Play(Sfx.Door, 0.8f * near, 1f);
        }

        /// <summary>ルビーで氷・木が溶けた/燃えた。</summary>
        public static void Melted(Vector3 pos, float size, bool ice = false)
        {
            var j = I;
            float near = j.Nearness(pos, 30f);
            if (near <= 0f) return;
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = pos + Random.insideUnitSphere * size * 0.5f;
                Color c = ice ? Color.Lerp(new Color(0.6f, 0.85f, 1f), Color.white, Random.value) // 氷: 水色〜白の粒
                              : Color.Lerp(new Color(1f, 0.35f, 0.05f), new Color(1f, 0.85f, 0.3f), Random.value);
                j.Emit(p, new Vector3(Random.Range(-1f, 1f), Random.Range(1.5f, 4f), Random.Range(-1f, 1f)), c, Random.Range(0.08f, 0.18f), Random.Range(0.5f, 0.9f), -0.3f);
            }
            j.AddTrauma(0.05f * near);
            j.Play(Sfx.Melt, 0.7f * near, Random.Range(0.9f, 1.1f));
        }

        public static void Jumped() => I.Play(Sfx.Jump, 0.35f, Random.Range(0.95f, 1.05f));

        /// <summary>着地した。fallSpeed は着地直前の落下速度(正の値)。</summary>
        public static void Landed(float fallSpeed)
        {
            var j = I;
            float k = Mathf.InverseLerp(4f, 16f, fallSpeed);
            j.landDip = Mathf.Max(j.landDip, Mathf.Lerp(0.06f, 0.22f, k) * j.landDipScale);
            if (k > 0.8f) j.AddTrauma(0.08f * k);
            j.Play(Sfx.Land, Mathf.Lerp(0.3f, 0.7f, k), Random.Range(0.9f, 1.1f));
        }

        public static void Respawned()
        {
            var j = I;
            j.Flash(new Color(0.05f, 0.05f, 0.1f), 0.5f, 0.3f);
            j.Play(Sfx.Respawn, 0.6f, 1f);
        }

        /// <summary>ゴールした。フラッシュ → ファンファーレ → 紙吹雪 → 少しだけスローモーション。</summary>
        public static void StageClear(Gem gem, Transform view)
        {
            var j = I;
            Color c = GemData.ColorOf(gem);
            j.Flash(Color.Lerp(c, Color.white, 0.4f), 0.35f, 0.25f);
            j.Play(Sfx.Clear, 0.8f, 1f);
            j.slowScale = 0.5f;
            j.slowTimer = 0.35f * Strength;
            if (view != null)
            {
                Vector3 origin = view.position + view.forward * 2.5f + Vector3.down * 1.2f;
                Color[] cols = { c, Color.white, Color.Lerp(c, new Color(1f, 0.85f, 0.3f), 0.5f) };
                for (int i = 0; i < 30; i++)
                {
                    Vector3 v = (Vector3.up * 2.5f + Random.insideUnitSphere * 1.4f + view.forward * 0.3f).normalized * Random.Range(5f, 9f);
                    j.Emit(origin + Random.insideUnitSphere * 0.4f, v, cols[i % cols.Length], Random.Range(0.08f, 0.16f), Random.Range(1.2f, 1.8f), 0.35f);
                }
            }
        }

        public static void UiClick() => I.Play(Sfx.Click, 0.5f, Random.Range(0.95f, 1.05f));

        // ================================================================ 中身
        static readonly float[] Pentatonic = { 1f, 1.125f, 1.25f, 1.5f, 1.6667f, 2f, 2.25f, 2.5f, 3f, 3.3333f };

        /// <summary>色ごとに決まった音程(ペンタトニック)。いろいろ塗るとメロディになる。</summary>
        static float ChimePitch(Gem g) => Pentatonic[Mathf.Clamp((int)g - 1, 0, Pentatonic.Length - 1)] * 0.75f;

        float Nearness(Vector3 pos, float range)
        {
            var p = PlayerController.Instance;
            if (p == null) return 1f;
            return Mathf.Clamp01(1f - Vector3.Distance(p.transform.position, pos) / range);
        }

        /// <summary>設定の「画面の揺れ・フラッシュ」の強さ(0〜1)。</summary>
        static float Strength => GameSettings.EffectStrength;

        void AddTrauma(float a) => trauma = Mathf.Clamp01(trauma + a * Strength);

        void Flash(Color c, float alpha, float dur)
        {
            flashColor = c;
            flashAlpha = alpha * Strength;
            flashDur = dur;
            flashT = 0f;
        }

        void Play(AudioClip clip, float vol, float pitch)
        {
            if (clip == null || vol <= 0.001f) return;
            var s = srcs[nextSrc];
            nextSrc = (nextSrc + 1) % srcs.Length;
            s.Stop();
            s.clip = clip;
            s.pitch = pitch;
            s.volume = vol * sfxVolume;
            s.Play();
        }

        void Emit(Vector3 pos, Vector3 vel, Color c, float size, float life, float gravity = 0f)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel + Vector3.up * gravity,
                startColor = c,
                startSize = size,
                startLifetime = life,
            };
            ps.Emit(ep, 1);
        }

        void Burst(Vector3 pos, Vector3 normal, Color c, int count, float speed, float size, float lift = 0.5f)
        {
            if (normal.sqrMagnitude < 0.01f) normal = Vector3.up;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = (normal + Random.insideUnitSphere * 0.9f).normalized;
                Emit(pos + normal * 0.05f, dir * speed * Random.Range(0.4f, 1f) + Vector3.up * lift, c,
                    size * Random.Range(0.6f, 1.3f), Random.Range(0.35f, 0.7f));
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            ambient.volume = ambientVolume;

            // 時間の操作: ポーズ中(timeScale 0)は触らない
            if (stopTimer > 0f) stopTimer -= dt;
            if (slowTimer > 0f) slowTimer -= dt;
            if (Time.timeScale > 0f)
                Time.timeScale = stopTimer > 0f ? 0.05f : slowTimer > 0f ? slowScale : 1f;

            // カメラの揺れ(trauma の2乗で、小さな揺れは控えめ・大きな揺れは派手に)
            trauma = Mathf.Max(0f, trauma - shakeDecay * dt);
            float s = trauma * trauma;
            float t = Time.unscaledTime * 14f; // 低めの周波数で、ガタガタではなくゆらっと揺れる
            Vector3 shake = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.2f, t) - 0.5f, 0f) * 2f * shakeMove * s;
            CamRoll = (Mathf.PerlinNoise(t, t * 0.5f) - 0.5f) * 2f * shakeRoll * s;

            landDip = Mathf.MoveTowards(landDip, 0f, dt * 0.9f);
            CamOffset = shake + Vector3.down * landDip;

            recoil = Mathf.Lerp(recoil, 0f, 1f - Mathf.Exp(-dt * 14f));
            CamPitch = recoil;
            fov = Mathf.Lerp(fov, 0f, 1f - Mathf.Exp(-dt * 9f));
            FovAdd = fov;
            cross = Mathf.Max(0f, cross - dt * 3.5f);
            Crosshair = cross;

            if (flashT < 1f) flashT += dt / flashDur;
        }

        void OnGUI()
        {
            if (flashT >= 1f) return;
            GUI.depth = -100; // ほかの UI より手前
            float k = 1f - flashT;
            Color c = flashColor;
            c.a = flashAlpha * k * k * k; // OutCubic で消える
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = prev;
        }

        // ---- イージング
        public static float OutCubic(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f);

        public static float OutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
