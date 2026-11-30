using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 色を塗れる/脱色できる物体。付いている色(宝石)に応じた属性の効果を毎フレーム発揮する。
    /// オパールは一定時間ごとに OpalCycle の順で「実際に効いている属性(Effective)」が切り替わる。
    /// </summary>
    public class Paintable : MonoBehaviour
    {
        public Gem gem = Gem.None;
        public bool canPaint = true;
        public bool canBleach = true;

        [Header("エメラルド(風)")]
        public float windLength = 7f;
        public float windAccel = 32f;

        [Header("オニキス(引力) / パール(浄化)")]
        public float onyxRadius = 11f;
        public float onyxAccel = 14f;
        public float pearlRadius = 9f;

        public Gem Effective { get; private set; } = Gem.None;
        public bool Powered { get; set; }

        static readonly List<Paintable> all = new List<Paintable>();
        public static IReadOnlyList<Paintable> All => all;

        Renderer rend;
        Material mat;
        Collider[] cols;
        bool[] colWasTrigger;
        Rigidbody rb;
        float baseMass;
        bool baseKinematic;
        bool initialized;
        bool applied;
        Gem appliedGem;
        float opalStart;

        Light glow;
        GameObject ice;
        GameObject windVis;
        GemMarker marker;
        PhantomFx phantomFx;
        Gem markerGem;
        Color baseEmission;
        float pulse; // 1→0。塗った/脱色した瞬間に白く光らせる

        void Init()
        {
            if (initialized) return;
            initialized = true;
            rend = GetComponent<Renderer>();
            if (rend != null) mat = rend.material;
            cols = GetComponents<Collider>();
            colWasTrigger = new bool[cols.Length];
            for (int i = 0; i < cols.Length; i++) colWasTrigger[i] = cols[i].isTrigger;
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                baseMass = rb.mass;
                baseKinematic = rb.isKinematic;
            }
        }

        void Awake() => Init();

#if UNITY_EDITOR
        /// <summary>シーン上で初期色を変えた時、見た目もその色にする(Assets/Materials/Stage/Paint_○○.mat)。</summary>
        void OnValidate()
        {
            if (Application.isPlaying) return;
            var r = GetComponent<Renderer>();
            if (r == null) return;
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{PaletteDir}/Paint_{gem}.mat");
            if (m != null && r.sharedMaterial != m) r.sharedMaterial = m;
        }
#endif
        public const string PaletteDir = "Assets/Materials/Stage";
        void OnEnable() => all.Add(this);

        void OnDisable()
        {
            all.Remove(this);
            if (ice != null) Destroy(ice);
            if (windVis != null) Destroy(windVis);
            if (marker != null) Destroy(marker.gameObject);
            marker = null;
        }

        public Bounds Bounds => rend != null ? rend.bounds : new Bounds(transform.position, transform.lossyScale);

        public void SetGem(Gem g)
        {
            if (!Application.isPlaying)
            {
                // エディタでの配置中は値だけ変える(見た目は OnValidate でプレビュー)
                gem = g;
                return;
            }
            Init();
            gem = g;
            if (g == Gem.Opal) opalStart = Time.time;
            Refresh(true);
        }

        public Gem OpalPhase
        {
            get
            {
                int i = Mathf.FloorToInt((Time.time - opalStart) / GemData.OpalPhaseSeconds);
                return GemData.OpalCycle[((i % GemData.OpalCycle.Length) + GemData.OpalCycle.Length) % GemData.OpalCycle.Length];
            }
        }

        public Gem OpalNextPhase
        {
            get
            {
                int i = Mathf.FloorToInt((Time.time - opalStart) / GemData.OpalPhaseSeconds) + 1;
                return GemData.OpalCycle[i % GemData.OpalCycle.Length];
            }
        }

        public float OpalPhaseRemaining =>
            GemData.OpalPhaseSeconds - Mathf.Repeat(Time.time - opalStart, GemData.OpalPhaseSeconds);

        /// <summary>塗った・脱色した瞬間に、物全体を一瞬白く光らせる(手応え用)。</summary>
        public void Pulse() => pulse = 1f;

        void Update()
        {
            Refresh(false);
            Tick();
            // 幻影: 本体はうっすら透けたまま、濃さがゆっくり揺らぐ
            if (Effective == Gem.Amethyst && mat != null)
            {
                Color pc = GemData.ColorOf(Gem.Amethyst);
                pc.a = 0.14f + 0.1f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.3f + transform.position.x * 0.7f));
                Mat.SetColor(mat, pc);
            }
            if (pulse > 0f && mat != null)
            {
                pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime / 0.35f);
                Mat.SetEmission(mat, Color.Lerp(baseEmission, Color.white * 1.2f, pulse * pulse));
            }
        }

        void Refresh(bool force)
        {
            Effective = gem == Gem.Opal ? OpalPhase : gem;
            if (force || !applied || Effective != appliedGem)
            {
                Apply(Effective);
                applied = true;
                appliedGem = Effective;
            }
        }

        // ---------------------------------------------------------------- 見た目・物理状態の切り替え
        void Apply(Gem e)
        {
            // 色
            if (mat != null)
            {
                Color c = GemData.ColorOf(e);
                bool phantom = e == Gem.Amethyst;
                Mat.SetTransparent(mat, phantom);
                if (phantom) c.a = 0.2f;
                Mat.SetColor(mat, c);
                Color em = GemData.EmissionOf(e);
                if (gem == Gem.Opal) em += new Color(0.15f, 0.15f, 0.2f); // オパールは常にうっすら光る
                Mat.SetEmission(mat, em);
                baseEmission = em;
                if (mat.HasProperty("_Smoothness"))
                    mat.SetFloat("_Smoothness", e == Gem.None ? 0.15f : 0.75f);
            }

            // 幻影: すり抜け。光る殻と立ちのぼる粒で「すり抜けられそう」に見せる
            bool trig = e == Gem.Amethyst;
            if (trig)
            {
                if (phantomFx == null && isActiveAndEnabled) phantomFx = PhantomFx.Create(transform);
            }
            else if (phantomFx != null)
            {
                Destroy(phantomFx.gameObject);
                phantomFx = null;
            }
            for (int i = 0; i < cols.Length; i++)
                cols[i].isTrigger = trig || colWasTrigger[i];

            // 重化・凍結・幻影: 剛体の状態
            if (rb != null)
            {
                rb.mass = e == Gem.Garnet ? 500f : baseMass;
                bool kin = baseKinematic || e == Gem.Sapphire || e == Gem.Amethyst;
                if (rb.isKinematic != kin)
                {
                    if (!kin) rb.isKinematic = false;
                    else
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.isKinematic = true;
                    }
                }
            }

            // 光: ダイヤは周囲を照らす。ルビーもほんのり灯る
            if (e == Gem.Diamond || e == Gem.Ruby || e == Gem.Topaz)
            {
                if (glow == null)
                {
                    var lgo = new GameObject("Glow");
                    lgo.transform.SetParent(transform, false);
                    glow = lgo.AddComponent<Light>();
                    glow.type = LightType.Point;
                    glow.shadows = LightShadows.None;
                }
                glow.enabled = true;
                glow.color = e == Gem.Ruby ? new Color(1f, 0.45f, 0.2f) : GemData.ColorOf(e);
                glow.range = e == Gem.Diamond ? 12f : 4f;
                glow.intensity = e == Gem.Diamond ? 8f : 2f;
            }
            else if (glow != null) glow.enabled = false;

            // 凍結: 近くの水面を凍らせる
            if (e == Gem.Sapphire) SpawnIce();
            else if (ice != null) { Destroy(ice); ice = null; }

            // 風: 風の柱を可視化
            if (e == Gem.Emerald) SpawnWindVisual();
            else if (windVis != null) { Destroy(windVis); windVis = null; }

            // 付いている色の宝石を頭上に浮かべる
            if (marker == null || markerGem != e)
            {
                if (marker != null) Destroy(marker.gameObject);
                marker = null;
                markerGem = e;
                if (e != Gem.None && isActiveAndEnabled) marker = GemMarker.Create(this, e);
            }
        }

        void SpawnIce()
        {
            if (ice != null) return;
            Physics.SyncTransforms();
            var hits = Physics.OverlapSphere(transform.position, 2.5f, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                var w = h.GetComponent<WaterVolume>();
                if (w == null) continue;
                ice = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ice.name = "Ice(凍結)";
                ice.transform.SetParent(transform.parent, true);
                ice.transform.position = new Vector3(transform.position.x, w.iceTopY - 0.2f, transform.position.z);
                ice.transform.localScale = new Vector3(3.4f, 0.4f, 3.4f);
                var m = Mat.MakeTransparent(new Color(0.75f, 0.92f, 1f, 0.8f), 0.95f);
                ice.GetComponent<Renderer>().sharedMaterial = m;
                ice.AddComponent<Meltable>();
                Fx.Flash(ice.transform.position, new Color(0.7f, 0.9f, 1f), 3f);
                break;
            }
        }

        void SpawnWindVisual()
        {
            if (windVis != null) return;
            windVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            windVis.name = "Wind(風)";
            DestroyImmediate(windVis.GetComponent<Collider>());
            windVis.transform.SetParent(transform.parent, true);
            Vector3 half = transform.lossyScale * 0.5f;
            windVis.transform.rotation = transform.rotation;
            windVis.transform.position = transform.position + transform.up * (half.y + windLength * 0.5f);
            windVis.transform.localScale = new Vector3(transform.lossyScale.x, windLength, transform.lossyScale.z);
            var c = GemData.ColorOf(Gem.Emerald);
            c.a = 0.12f;
            windVis.GetComponent<Renderer>().sharedMaterial = Mat.MakeUnlit(c, true);
        }

        // ---------------------------------------------------------------- 属性ごとの継続効果
        void Tick()
        {
            switch (Effective)
            {
                case Gem.Ruby: TickBurn(); break;
                case Gem.Emerald: TickWind(); break;
                case Gem.Onyx: TickPull(); break;
                case Gem.Pearl: TickPurify(); break;
            }

            if (Effective == Gem.Topaz && mat != null)
            {
                // 通電中は明滅
                float k = Powered ? 0.6f + Mathf.PingPong(Time.time * 6f, 1.2f) : 0.35f;
                Mat.SetEmission(mat, GemData.ColorOf(Gem.Topaz) * k);
            }
        }

        void TickBurn()
        {
            Bounds b = Bounds;
            var hits = Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.8f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                var m = h.GetComponent<Meltable>();
                if (m != null) m.Melt();
            }
        }

        bool InWind(Vector3 p, Vector3 baseC, Vector3 half)
        {
            Vector3 d = p - baseC;
            float a = Vector3.Dot(d, transform.up);
            if (a < -1.0f || a > windLength) return false;
            if (Mathf.Abs(Vector3.Dot(d, transform.right)) > half.x + 0.25f) return false;
            if (Mathf.Abs(Vector3.Dot(d, transform.forward)) > half.z + 0.25f) return false;
            return true;
        }

        void TickWind()
        {
            Vector3 up = transform.up;
            Vector3 half = transform.lossyScale * 0.5f;
            Vector3 baseC = transform.position + up * half.y;

            var player = PlayerController.Instance;
            if (player != null && InWind(player.transform.position + Vector3.up * 0.9f, baseC, half))
                player.AddWind(up * windAccel);

            // 軽い物を浮かせる・押し流す
            Vector3 center = baseC + up * windLength * 0.5f;
            var hits = Physics.OverlapBox(center, new Vector3(half.x, windLength * 0.5f, half.z), transform.rotation);
            foreach (var h in hits)
            {
                var r = h.attachedRigidbody;
                if (r == null || r.isKinematic || r == rb || r.mass > 5f) continue;
                r.AddForce(up * windAccel * 0.7f, ForceMode.Acceleration);
            }
        }

        void TickPull()
        {
            Vector3 c = transform.position;
            var hits = Physics.OverlapSphere(c, onyxRadius);
            foreach (var h in hits)
            {
                var r = h.attachedRigidbody;
                if (r == null || r.isKinematic || r == rb) continue;
                var p = r.GetComponent<Paintable>();
                if (p != null && p.Effective == Gem.Garnet) continue; // 重すぎて動かない
                Vector3 d = c - r.position;
                d.y = 0f;
                if (d.magnitude < 0.2f) continue;
                r.AddForce(d.normalized * onyxAccel, ForceMode.Acceleration);
            }
        }

        void TickPurify()
        {
            Vector3 c = transform.position;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var p = all[i];
                if (p == this || p.gem == Gem.None || p.gem == Gem.Pearl) continue;
                if (Vector3.Distance(c, p.Bounds.ClosestPoint(c)) > pearlRadius) continue;
                p.SetGem(Gem.None);
                Fx.Flash(p.Bounds.center, GemData.ColorOf(Gem.Pearl), 2f);
            }
        }
    }
}
