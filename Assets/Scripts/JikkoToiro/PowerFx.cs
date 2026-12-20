using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 宝石の力(現象)の見た目。コードだけで作る(アセット不要)。
    ///
    /// ずっと出る(Paintable がその力になっている間。Paintable.Apply で付け外しする):
    ///   ルビー【燃焼】   … 上の面から炎がゆらめき、火の粉と薄い煙が昇る。灯りがちらつく
    ///   サファイア【凍結】… 冷気がもやもやと下へ流れ、表面で氷の粒がきらっと光る
    ///   エメラルド【風】  … 風の柱の中を、光の筋が勢いよく吹き上がる
    ///   トパーズ【通電】  … パチパチと火花。電気が流れている間は激しく
    ///   ガーネット【重化】… 重さで押しつぶすように、暗い赤の筋が下へ落ちる
    ///   ダイヤ【光】      … まわりで光がきらきら瞬く
    ///   オニキス【引力】  … 届く範囲のふちから、紫の粒が渦を巻いて吸い込まれる
    ///   パール【浄化】    … やわらかい白い泡がふわふわ昇る
    ///   (アメジスト【幻影】は PhantomFx。オパール【変化】は今の力の見た目に切り替わる)
    ///
    /// その瞬間だけ出る:
    ///   BurnUp  … 木が燃える: 炎が全体を包み、火の粉が散って、煙が昇る
    ///   MeltIce … 氷が溶ける: 湯気が立ち、しずくが落ちる
    ///   Freeze  … 水が凍る: 冷気が広がり、氷のかけらが散って、きらっと光る
    ///
    /// 光る物は Resources/JikkoToiroFx.shader(加算)、煙・湯気・冷気は Sprites/Default(半透明)で描く。
    /// 物(Paintable)の子にはしない(物の大きさの比率で粒がゆがむため)。毎フレーム物の位置に付いていく。
    /// </summary>
    public class PowerFx : MonoBehaviour
    {
        Paintable target;
        Gem gem;
        ParticleSystem main;   // 量を変える物(トパーズ)用
        Light flicker;         // ルビーの灯り
        float flickerBase;

        // ================================================================ ずっと出る
        public static PowerFx Create(Paintable p, Gem e)
        {
            if (p == null) return null;
            if (e == Gem.None || e == Gem.Amethyst || e == Gem.Opal) return null;
            var go = new GameObject("PowerFx(" + GemData.PowerOf(e) + ")");
            var fx = go.AddComponent<PowerFx>();
            fx.target = p;
            fx.gem = e;
            fx.Follow();
            fx.Build();
            return fx;
        }

        /// <summary>粒を出すのをやめ、残っている粒が消えてから片付ける。</summary>
        public void Release()
        {
            target = null;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, 2.5f);
            enabled = false;
        }

        Bounds B => target.Bounds;

        void Follow()
        {
            Bounds b = B;
            switch (gem)
            {
                case Gem.Ruby:
                    transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y, b.center.z), Quaternion.identity);
                    break;
                case Gem.Emerald:
                {
                    var t = target.transform;
                    Vector3 half = t.lossyScale * 0.5f;
                    transform.SetPositionAndRotation(t.position + t.up * half.y, t.rotation);
                    break;
                }
                default:
                    transform.SetPositionAndRotation(b.center, Quaternion.identity);
                    break;
            }
        }

        void LateUpdate()
        {
            if (target == null || !target.isActiveAndEnabled) { Release(); return; }
            Follow();
            if (gem == Gem.Topaz && main != null)
            {
                var em = main.emission;
                em.rateOverTime = target.Powered ? 40f : 5f;
            }
            if (flicker != null)
                flicker.intensity = flickerBase * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 9f, transform.position.x));
        }

        void Build()
        {
            Bounds b = B;
            Vector3 size = b.size;
            float area = Mathf.Clamp(size.x * size.z, 0.5f, 40f);
            float surface = Mathf.Clamp((size.x * size.y + size.y * size.z + size.x * size.z) * 2f, 1f, 80f);

            switch (gem)
            {
                case Gem.Ruby:
                {
                    var foot = new Vector3(size.x * 0.75f, 0.05f, size.z * 0.75f);
                    float s = Mathf.Clamp(Mathf.Sqrt(area) * 0.45f, 0.35f, 1.1f);
                    FireBed(NewPS("FireBed", FxKit.Additive(FxKit.SoftDot), 60), foot, s, Mathf.Clamp(area * 4f, 4f, 20f)).Play();
                    var fire = NewPS("Flames", FxKit.Additive(FxKit.FlameSheet), 200);
                    Box(fire, foot);
                    Life(fire, 0.55f, 0.95f); StartSize(fire, s * 1.1f, s * 1.8f);
                    Rate(fire, Mathf.Clamp(area * 10f, 8f, 60f));
                    Velocity(fire, new Vector3(-0.1f, 0.35f, -0.1f), new Vector3(0.1f, 0.8f, 0.1f));
                    Noise(fire, 0.25f, 1f);
                    SizeCurve(fire, Curve(0f, 0.6f, 0.3f, 1f, 1f, 0.5f));
                    Flames(fire);
                    fire.Play();
                    Embers(NewPS("Embers", FxKit.Additive(FxKit.SoftDot), 120), foot, Mathf.Clamp(area * 3f, 3f, 20f)).Play();
                    var smoke = Smoke(NewPS("Smoke", FxKit.Alpha(FxKit.SmokeSheet), 80), foot, s * 1.4f, s * 2.2f,
                        new Color(0.16f, 0.15f, 0.14f, 0.28f), new Color(0.3f, 0.28f, 0.27f, 0.2f), Mathf.Clamp(area * 2f, 2f, 12f));
                    smoke.transform.localPosition = Vector3.up * s * 1.2f;
                    smoke.Play();
                    // 灯りのちらつき(Paintable の Glow)
                    var glow = target.transform.Find("Glow");
                    if (glow != null && glow.TryGetComponent(out Light l)) { flicker = l; flickerBase = l.intensity; }
                    break;
                }
                case Gem.Sapphire:
                {
                    // 冷気(下へ流れる)
                    var mist = NewPS("ColdMist", FxKit.Alpha(FxKit.SmokeSheet), 120);
                    Sheet(mist, 2, 2);
                    Box(mist, size);
                    Life(mist, 1.6f, 2.6f); StartSize(mist, 0.5f, 0.9f);
                    StartColor(mist, new Color(0.75f, 0.9f, 1f, 0.16f), new Color(0.9f, 0.97f, 1f, 0.1f));
                    Rate(mist, Mathf.Clamp(surface * 0.4f, 3f, 20f));
                    Velocity(mist, new Vector3(-0.12f, -0.35f, -0.12f), new Vector3(0.12f, -0.1f, 0.12f));
                    SizeCurve(mist, Curve(0f, 0.6f, 1f, 1.5f));
                    FadeInOut(mist);
                    Spin(mist);
                    mist.Play();
                    // 氷の粒のきらめき
                    var tw = NewPS("Frost", FxKit.Additive(FxKit.Flare), 80);
                    BoxShell(tw, size * 1.02f);
                    Life(tw, 0.35f, 0.6f); StartSize(tw, 0.1f, 0.18f);
                    StartColor(tw, new Color(0.8f, 0.95f, 1f), new Color(0.6f, 0.85f, 1f));
                    Rate(tw, Mathf.Clamp(surface * 0.3f, 2f, 14f));
                    SizeCurve(tw, Curve(0f, 0f, 0.3f, 1f, 1f, 0f));
                    tw.Play();
                    break;
                }
                case Gem.Emerald:
                {
                    var t = target.transform;
                    float len = target.windLength;
                    Vector3 ls = t.lossyScale;
                    var foot = new Vector3(ls.x * 0.9f, 0.1f, ls.z * 0.9f);
                    float footArea = Mathf.Max(0.5f, ls.x * ls.z);
                    // 空気の筋: 白くうすい、長い筋が吹き上がる(光らせない)
                    var streak = WindPS("AirStreaks", FxKit.Alpha(FxKit.SoftDot), 200, foot, len / 8f, len / 5.5f, 5.5f, 8f, 0.6f);
                    StartSize(streak, 0.025f, 0.045f);
                    StartColor(streak, new Color(1f, 1f, 1f, 0.22f), new Color(0.9f, 1f, 0.95f, 0.12f));
                    Rate(streak, Mathf.Clamp(footArea * 8f, 6f, 40f));
                    FadeInOut(streak);
                    var r = streak.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.09f;
                    r.lengthScale = 5f;
                    streak.Play();
                    // ほこり: 小さな粒がゆらゆら舞い上がる
                    var dust = WindPS("Dust", FxKit.Alpha(FxKit.SoftDot), 120, foot, len / 4f, len / 3f, 2.5f, 4f, 1.4f);
                    StartSize(dust, 0.02f, 0.035f);
                    StartColor(dust, new Color(0.95f, 0.93f, 0.85f, 0.55f), new Color(0.8f, 0.78f, 0.7f, 0.4f));
                    Rate(dust, Mathf.Clamp(footArea * 5f, 4f, 25f));
                    Noise(dust, 0.6f, 1.2f);
                    FadeInOut(dust);
                    dust.Play();
                    // 葉っぱ: くるくる回りながら舞い上がる
                    var leaves = WindPS("Leaves", FxKit.Alpha(FxKit.Leaf), 40, foot, len / 3.5f, len / 2.6f, 2.8f, 4f, 2f);
                    StartSize(leaves, 0.13f, 0.2f);
                    StartColor(leaves, new Color(0.35f, 0.7f, 0.25f), new Color(0.75f, 0.8f, 0.3f));
                    Rate(leaves, Mathf.Clamp(footArea * 1.2f, 1.5f, 6f));
                    Noise(leaves, 0.8f, 0.8f);
                    Tumble(leaves);
                    FadeInOut(leaves);
                    leaves.Play();
                    break;
                }
                case Gem.Topaz:
                {
                    var sp = NewPS("Sparks", FxKit.Additive(FxKit.SoftDot), 200);
                    BoxShell(sp, size);
                    Life(sp, 0.06f, 0.18f); StartSize(sp, 0.03f, 0.06f);
                    StartColor(sp, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.85f, 0.25f));
                    Rate(sp, 5f);
                    var m = sp.main;
                    m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
                    var sh = sp.shape;
                    sh.randomDirectionAmount = 1f;
                    var r = sp.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.05f;
                    r.lengthScale = 1.5f;
                    sp.Play();
                    main = sp;
                    // ときどき光る
                    var fl = NewPS("Arcs", FxKit.Additive(FxKit.Flare), 20);
                    BoxShell(fl, size);
                    Life(fl, 0.06f, 0.1f); StartSize(fl, 0.25f, 0.45f);
                    StartColor(fl, new Color(1f, 0.95f, 0.7f), new Color(1f, 1f, 1f));
                    Rate(fl, 2.5f);
                    fl.Play();
                    break;
                }
                case Gem.Garnet:
                {
                    var fall = NewPS("Weight", FxKit.Additive(FxKit.SoftDot), 120);
                    Box(fall, new Vector3(size.x * 1.1f, size.y * 0.6f, size.z * 1.1f));
                    fall.transform.localPosition = Vector3.up * size.y * 0.6f;
                    Life(fall, 0.4f, 0.7f); StartSize(fall, 0.03f, 0.05f);
                    StartColor(fall, new Color(0.75f, 0.2f, 0.12f, 0.8f), new Color(0.5f, 0.1f, 0.08f, 0.6f));
                    Rate(fall, Mathf.Clamp(area * 6f, 4f, 30f));
                    Velocity(fall, new Vector3(0f, -4f, 0f), new Vector3(0f, -2.5f, 0f));
                    FadeInOut(fall);
                    var r = fall.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.08f;
                    r.lengthScale = 2f;
                    fall.Play();
                    break;
                }
                case Gem.Diamond:
                {
                    var tw = NewPS("Twinkle", FxKit.Additive(FxKit.Flare), 80);
                    Box(tw, size * 1.5f + Vector3.one * 0.6f);
                    Life(tw, 0.5f, 0.9f); StartSize(tw, 0.15f, 0.32f);
                    StartColor(tw, new Color(0.9f, 0.98f, 1f), new Color(0.75f, 0.9f, 1f));
                    Rate(tw, Mathf.Clamp(surface * 0.25f, 3f, 14f));
                    SizeCurve(tw, Curve(0f, 0f, 0.35f, 1f, 1f, 0f));
                    var m = tw.main;
                    m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI / 4f);
                    tw.Play();
                    break;
                }
                case Gem.Onyx:
                {
                    float rad = target.onyxRadius * 0.85f;
                    var pull = NewPS("Pull", FxKit.Additive(FxKit.SoftDot), 200);
                    var sh = pull.shape;
                    sh.enabled = true;
                    if (target.onyx3D) { sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = rad; sh.radiusThickness = 0f; }
                    else { sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = rad; sh.radiusThickness = 0f; sh.rotation = new Vector3(90f, 0f, 0f); }
                    float life = 1.6f;
                    Life(pull, life, life); StartSize(pull, 0.08f, 0.14f);
                    StartColor(pull, new Color(0.6f, 0.35f, 0.95f, 0.9f), new Color(0.4f, 0.2f, 0.7f, 0.7f));
                    Rate(pull, 24f);
                    var v = pull.velocityOverLifetime;
                    v.enabled = true;
                    v.space = ParticleSystemSimulationSpace.Local;
                    v.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                    v.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                    v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                    v.radial = new ParticleSystem.MinMaxCurve(-rad / life * 0.95f);
                    v.orbitalY = new ParticleSystem.MinMaxCurve(0.7f);
                    SizeCurve(pull, Curve(0f, 0.6f, 0.7f, 1f, 1f, 0.2f));
                    FadeInOut(pull);
                    pull.Play();
                    break;
                }
                case Gem.Pearl:
                {
                    var bub = NewPS("Bubbles", FxKit.Additive(FxKit.Ring), 80);
                    Box(bub, size);
                    Life(bub, 1.6f, 2.6f); StartSize(bub, 0.1f, 0.22f);
                    StartColor(bub, new Color(1f, 0.95f, 0.92f, 0.8f), new Color(1f, 0.85f, 0.9f, 0.6f));
                    Rate(bub, Mathf.Clamp(surface * 0.25f, 3f, 12f));
                    Velocity(bub, new Vector3(-0.1f, 0.4f, -0.1f), new Vector3(0.1f, 0.8f, 0.1f));
                    Noise(bub, 0.3f, 0.8f);
                    FadeInOut(bub);
                    bub.Play();
                    break;
                }
            }
        }

        // ================================================================ その瞬間だけ出る
        static readonly Color FireLight = new Color(1f, 0.55f, 0.2f);

        /// <summary>木が燃える(dur 秒は物が燃え落ちるまで。炎はその後も少し残って消える)。</summary>
        public static void BurnUp(Bounds b, float dur)
        {
            float linger = 0.7f;
            var go = OneShot("BurnUp", b.center, dur + linger + 3.5f);
            Vector3 size = b.size;
            float vol = Mathf.Clamp(size.x * size.y * size.z, 0.3f, 40f);
            float s = Mathf.Clamp(Mathf.Min(size.y, Mathf.Max(size.x, size.z)) * 0.35f, 0.6f, 1.6f);

            // 炎の灯り(ちらつきながら消える)
            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(go.transform, false);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = FireLight;
            light.range = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * 1.2f + 3f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            lgo.AddComponent<FlickerLight>().Setup(5f, dur + linger);

            var bed = FireBed(NewPS(go.transform, "FireBed", FxKit.Additive(FxKit.SoftDot), 120), size, s, Mathf.Clamp(vol * 6f, 10f, 40f));
            Duration(bed, dur + linger);
            bed.Play();

            var fire = NewPS(go.transform, "Flames", FxKit.Additive(FxKit.FlameSheet), 400);
            Box(fire, size);
            Duration(fire, dur + linger);
            Life(fire, 0.5f, 0.9f); StartSize(fire, s * 1.1f, s * 1.9f);
            var em = fire.emission;
            em.enabled = true;
            float rate = Mathf.Clamp(vol * 22f, 25f, 140f);
            em.rateOverTime = new ParticleSystem.MinMaxCurve(rate, Curve(0f, 0.6f, 0.15f, 1f, 0.75f, 1f, 1f, 0.2f)); // 燃え上がって、最後は弱まる
            Velocity(fire, new Vector3(-0.2f, 0.6f, -0.2f), new Vector3(0.2f, 1.4f, 0.2f));
            Noise(fire, 0.35f, 1f);
            SizeCurve(fire, Curve(0f, 0.6f, 0.3f, 1f, 1f, 0.5f));
            Flames(fire);
            fire.Play();

            var embers = Embers(NewPS(go.transform, "Embers", FxKit.Additive(FxKit.SoftDot), 200), size, Mathf.Clamp(vol * 8f, 10f, 60f));
            Duration(embers, dur + linger);
            embers.Play();

            var smoke = Smoke(NewPS(go.transform, "Smoke", FxKit.Alpha(FxKit.SmokeSheet), 160), size, s * 1.5f, s * 2.6f,
                new Color(0.12f, 0.11f, 0.1f, 0.42f), new Color(0.24f, 0.22f, 0.21f, 0.3f), Mathf.Clamp(vol * 6f, 8f, 40f));
            Duration(smoke, dur + linger + 0.6f);
            Life(smoke, 2f, 3.2f);
            smoke.transform.localPosition = Vector3.up * size.y * 0.4f;
            smoke.Play();

            // 灰: 黒っぽいかけらがひらひら落ちる
            var ash = NewPS(go.transform, "Ash", FxKit.Alpha(FxKit.Shard), 120);
            Box(ash, size);
            Duration(ash, dur + linger * 0.5f);
            Life(ash, 1.2f, 2f); StartSize(ash, 0.03f, 0.06f);
            StartColor(ash, new Color(0.12f, 0.11f, 0.1f, 0.9f), new Color(0.35f, 0.33f, 0.3f, 0.8f));
            Rate(ash, Mathf.Clamp(vol * 4f, 6f, 30f));
            Velocity(ash, new Vector3(-0.4f, 0.4f, -0.4f), new Vector3(0.4f, 1.2f, 0.4f));
            var am = ash.main;
            am.gravityModifier = 0.12f;
            Noise(ash, 0.8f, 1f);
            Tumble(ash);
            FadeOut(ash, 0.7f);
            ash.Play();
        }

        /// <summary>氷が溶ける: 湯気がうすく立ち、下からしずくが落ちて、足もとに水たまりができて乾く。</summary>
        public static void MeltIce(Bounds b)
        {
            var go = OneShot("MeltIce", b.center, 4f);
            Vector3 size = b.size;
            float vol = Mathf.Clamp(size.x * size.y * size.z, 0.3f, 40f);

            var steam = Smoke(NewPS(go.transform, "Steam", FxKit.Alpha(FxKit.SmokeSheet), 120), size, 0.7f, 1.3f,
                new Color(0.95f, 0.97f, 1f, 0.3f), new Color(0.85f, 0.92f, 1f, 0.2f), Mathf.Clamp(vol * 8f, 10f, 50f));
            Duration(steam, 0.6f);
            Life(steam, 1.2f, 2f);
            steam.Play();

            // しずく: 下の面から落ちる
            var drops = NewPS(go.transform, "Drops", FxKit.Additive(FxKit.SoftDot), 200);
            Box(drops, new Vector3(size.x, 0.05f, size.z));
            drops.transform.localPosition = Vector3.down * size.y * 0.45f;
            Duration(drops, 0.9f);
            Life(drops, 0.4f, 0.8f); StartSize(drops, 0.03f, 0.05f);
            StartColor(drops, new Color(0.55f, 0.75f, 0.9f, 0.8f), new Color(0.8f, 0.9f, 1f, 0.9f));
            Rate(drops, Mathf.Clamp(size.x * size.z * 25f, 15f, 120f));
            Velocity(drops, new Vector3(-0.1f, -0.5f, -0.1f), new Vector3(0.1f, 0f, 0.1f));
            var m = drops.main;
            m.gravityModifier = 1.6f;
            FadeOut(drops, 0.7f);
            var r = drops.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.03f;
            r.lengthScale = 1.2f;
            drops.Play();

            // 水たまり(足もとに床がある時だけ)
            Vector3 bottom = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
            if (Physics.Raycast(bottom, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var puddle = NewPS(go.transform, "Puddle", FxKit.Alpha(FxKit.Puddle), 1);
                puddle.transform.position = hit.point + Vector3.up * 0.02f;
                Burst(puddle, 1);
                float ps = Mathf.Clamp(Mathf.Max(size.x, size.z) * 1.2f, 0.8f, 6f);
                Life(puddle, 3f, 3f); StartSize(puddle, ps, ps);
                StartColor(puddle, new Color(0.6f, 0.75f, 0.9f, 0.55f), new Color(0.6f, 0.75f, 0.9f, 0.55f));
                var pm = puddle.main;
                pm.startRotation3D = true;
                pm.startRotationX = new ParticleSystem.MinMaxCurve(Mathf.PI * 0.5f);
                pm.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                pm.startRotationZ = new ParticleSystem.MinMaxCurve(0f);
                SizeCurve(puddle, Curve(0f, 0.3f, 0.25f, 1f, 1f, 0.9f));
                FadeOut(puddle, 0.5f);
                var pr = puddle.GetComponent<ParticleSystemRenderer>();
                pr.alignment = ParticleSystemRenderSpace.World;
                pr.maxParticleSize = 10f;
                puddle.Play();
            }
        }

        /// <summary>水が凍った: 冷気が広がり、氷のかけらが散ってきらっと光る。</summary>
        public static void Freeze(Bounds b)
        {
            var go = OneShot("Freeze", b.center, 3f);
            Vector3 size = b.size;
            var flat = new Vector3(size.x, 0.1f, size.z);
            float area = Mathf.Clamp(size.x * size.z, 1f, 60f);

            var mist = NewPS(go.transform, "Mist", FxKit.Alpha(FxKit.SmokeSheet), 150);
            Box(mist, flat);
            Burst(mist, Mathf.Clamp(area * 2.5f, 10f, 80f));
            Life(mist, 1f, 1.8f); StartSize(mist, 0.7f, 1.3f);
            StartColor(mist, new Color(0.82f, 0.93f, 1f, 0.32f), new Color(0.95f, 1f, 1f, 0.22f));
            Velocity(mist, new Vector3(-1.2f, 0.1f, -1.2f), new Vector3(1.2f, 0.5f, 1.2f));
            Drag(mist, 2f);
            SizeCurve(mist, Curve(0f, 0.5f, 1f, 1.7f));
            Sheet(mist, 2, 2);
            FadeInOut(mist);
            Spin(mist);
            mist.Play();

            var shards = NewPS(go.transform, "Shards", FxKit.Additive(FxKit.Shard), 120);
            Box(shards, flat);
            Burst(shards, Mathf.Clamp(area * 2f, 10f, 50f));
            Life(shards, 0.5f, 0.9f); StartSize(shards, 0.06f, 0.12f);
            StartColor(shards, new Color(0.75f, 0.92f, 1f), new Color(1f, 1f, 1f));
            Velocity(shards, new Vector3(-2f, 1.5f, -2f), new Vector3(2f, 3.5f, 2f));
            var m = shards.main;
            m.gravityModifier = 1.2f;
            Tumble(shards);
            FadeOut(shards, 0.7f);
            shards.Play();

            var tw = NewPS(go.transform, "Glint", FxKit.Additive(FxKit.Flare), 60);
            Box(tw, flat);
            Burst(tw, Mathf.Clamp(area, 5f, 25f));
            Life(tw, 0.3f, 0.6f); StartSize(tw, 0.2f, 0.4f);
            StartColor(tw, new Color(0.85f, 0.97f, 1f), Color.white);
            SizeCurve(tw, Curve(0f, 0f, 0.3f, 1f, 1f, 0f));
            tw.Play();
        }

        // ================================================================ 部品(炎・火の粉・煙・風)
        /// <summary>炎の根元のぼんやりした赤い光。</summary>
        static ParticleSystem FireBed(ParticleSystem ps, Vector3 box, float s, float rate)
        {
            Box(ps, box);
            Life(ps, 0.4f, 0.7f); StartSize(ps, s * 1.2f, s * 1.9f);
            StartColor(ps, new Color(1f, 0.32f, 0.05f, 0.32f), new Color(1f, 0.5f, 0.1f, 0.22f));
            Rate(ps, rate);
            FadeInOut(ps);
            return ps;
        }

        /// <summary>炎の見た目: 炎の絵(4×4 コマ)を動かし、根元を基準に置き、左右をランダムに反転。</summary>
        static void Flames(ParticleSystem ps)
        {
            Sheet(ps, 4, 4, 1.5f);
            ColorOverLife(ps, new[] { (Color.white, 0f), (new Color(1f, 0.8f, 0.65f), 0.55f), (new Color(1f, 0.45f, 0.35f), 1f) },
                new[] { (0f, 0f), (1f, 0.1f), (0.85f, 0.6f), (0f, 1f) });
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.pivot = new Vector3(0f, 0.42f, 0f); // 絵の下の方が炎の根元
            r.flip = new Vector3(0.5f, 0f, 0f);
        }

        /// <summary>火の粉: 細く伸びて、ゆらゆら昇りながら消える。</summary>
        static ParticleSystem Embers(ParticleSystem ps, Vector3 box, float rate)
        {
            Box(ps, box);
            Life(ps, 0.8f, 1.6f); StartSize(ps, 0.018f, 0.035f);
            StartColor(ps, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.1f));
            Rate(ps, rate);
            Velocity(ps, new Vector3(-0.6f, 1.2f, -0.6f), new Vector3(0.6f, 3f, 0.6f));
            Noise(ps, 1.5f, 2f);
            ColorOverLife(ps, new[] { (Color.white, 0f), (new Color(1f, 0.6f, 0.4f), 0.6f), (new Color(0.8f, 0.2f, 0.1f), 1f) },
                new[] { (1f, 0f), (1f, 0.5f), (0f, 1f) });
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 2f;
            return ps;
        }

        /// <summary>煙・湯気: もこもこした塊(2×2 の絵からランダム)が、回りながらふくらんで昇る。</summary>
        static ParticleSystem Smoke(ParticleSystem ps, Vector3 box, float minSize, float maxSize, Color a, Color b, float rate)
        {
            Box(ps, box);
            Life(ps, 1.4f, 2.2f); StartSize(ps, minSize, maxSize);
            StartColor(ps, a, b);
            Rate(ps, rate);
            Velocity(ps, new Vector3(-0.2f, 0.6f, -0.2f), new Vector3(0.2f, 1.1f, 0.2f));
            Noise(ps, 0.3f, 0.5f);
            SizeCurve(ps, Curve(0f, 0.5f, 1f, 1.8f));
            Sheet(ps, 2, 2);
            FadeInOut(ps);
            Spin(ps, 25f);
            return ps;
        }

        /// <summary>風の柱に沿って吹き上がる粒(柱の向き・ねじれ付き)。</summary>
        ParticleSystem WindPS(string name, Material mat, int max, Vector3 foot, float lifeMin, float lifeMax, float vMin, float vMax, float side)
        {
            var ps = NewPS(name, mat, max);
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = foot;
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local; // 柱の向きに沿って吹く
            Life(ps, lifeMin, lifeMax);
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(-side * 0.2f, side * 0.2f);
            v.y = new ParticleSystem.MinMaxCurve(vMin, vMax);
            v.z = new ParticleSystem.MinMaxCurve(-side * 0.2f, side * 0.2f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(side);
            return ps;
        }

        // ================================================================ 道具
        static GameObject OneShot(string name, Vector3 pos, float destroyAfter)
        {
            var go = new GameObject("Fx_" + name);
            go.transform.position = pos;
            Destroy(go, destroyAfter);
            return go;
        }

        ParticleSystem NewPS(string name, Material mat, int max) => NewPS(transform, name, mat, max);

        static ParticleSystem NewPS(Transform parent, string name, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true;
            m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = max;
            m.startSpeed = 0f;
            var sh = ps.shape;
            sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 2f;
            return ps;
        }

        static void Box(ParticleSystem ps, Vector3 size)
        {
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(Mathf.Max(0.05f, size.x), Mathf.Max(0.01f, size.y), Mathf.Max(0.05f, size.z));
        }

        static void BoxShell(ParticleSystem ps, Vector3 size)
        {
            Box(ps, size);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.BoxShell;
        }

        static void Duration(ParticleSystem ps, float dur)
        {
            var m = ps.main;
            m.loop = false;
            m.duration = Mathf.Max(0.05f, dur);
        }

        static void Burst(ParticleSystem ps, float count)
        {
            var m = ps.main;
            m.loop = false;
            m.duration = 0.1f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(count)) });
        }

        static void Life(ParticleSystem ps, float a, float b) { var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(a, b); }
        static void StartSize(ParticleSystem ps, float a, float b) { var m = ps.main; m.startSize = new ParticleSystem.MinMaxCurve(a, b); }
        static void StartColor(ParticleSystem ps, Color a, Color b) { var m = ps.main; m.startColor = new ParticleSystem.MinMaxGradient(a, b); }
        static void Rate(ParticleSystem ps, float r) { var em = ps.emission; em.enabled = true; em.rateOverTime = r; }

        static void Velocity(ParticleSystem ps, Vector3 min, Vector3 max)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(min.x, max.x);
            v.y = new ParticleSystem.MinMaxCurve(min.y, max.y);
            v.z = new ParticleSystem.MinMaxCurve(min.z, max.z);
        }

        static void Noise(ParticleSystem ps, float strength, float freq)
        {
            var n = ps.noise;
            n.enabled = true;
            n.strength = strength;
            n.frequency = freq;
            n.scrollSpeed = 0.6f;
        }

        static void Drag(ParticleSystem ps, float drag)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.drag = drag;
            lim.multiplyDragByParticleSize = false;
            lim.multiplyDragByParticleVelocity = true;
        }

        static void Spin(ParticleSystem ps, float degPerSec = 40f)
        {
            var m = ps.main;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            float r = degPerSec * Mathf.Deg2Rad;
            rot.z = new ParticleSystem.MinMaxCurve(-r, r);
        }

        /// <summary>絵を x×y コマに分けて使う。cycles > 0 ならコマ送り、0 なら粒ごとにランダムな1コマ。</summary>
        static void Sheet(ParticleSystem ps, int x, int y, float cycles = 0f)
        {
            var t = ps.textureSheetAnimation;
            t.enabled = true;
            t.mode = ParticleSystemAnimationMode.Grid;
            t.numTilesX = x;
            t.numTilesY = y;
            t.animation = ParticleSystemAnimationType.WholeSheet;
            if (cycles > 0f)
            {
                t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                t.cycleCount = Mathf.Max(1, Mathf.RoundToInt(cycles));
            }
            else t.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        }

        /// <summary>3D に回りながら飛ぶ(葉っぱ・灰・氷のかけら)。</summary>
        static void Tumble(ParticleSystem ps, float degPerSec = 400f)
        {
            var m = ps.main;
            m.startRotation3D = true;
            m.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            float r = degPerSec * Mathf.Deg2Rad;
            rot.x = new ParticleSystem.MinMaxCurve(-r, r);
            rot.y = new ParticleSystem.MinMaxCurve(-r, r);
            rot.z = new ParticleSystem.MinMaxCurve(-r, r);
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.alignment = ParticleSystemRenderSpace.World;
        }

        static AnimationCurve Curve(params float[] tv)
        {
            var keys = new Keyframe[tv.Length / 2];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
            var c = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        static void SizeCurve(ParticleSystem ps, AnimationCurve c)
        {
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, c);
        }

        static void ColorOverLife(ParticleSystem ps, (Color c, float t)[] cols, (float a, float t)[] alphas)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[cols.Length];
            for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i].c, cols[i].t);
            var ak = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i].a, alphas[i].t);
            g.SetKeys(ck, ak);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        static void FadeInOut(ParticleSystem ps) =>
            ColorOverLife(ps, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.2f), (1f, 0.6f), (0f, 1f) });

        static void FadeOut(ParticleSystem ps, float holdUntil) =>
            ColorOverLife(ps, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (1f, 0f), (1f, holdUntil), (0f, 1f) });
    }

    /// <summary>演出用の画像(白)とマテリアル。コードで作り、使い回す。</summary>
    public static class FxKit
    {
        static Texture2D softDot, flare, smoke, shard, ring, flameSheet, smokeSheet, leaf, puddle, goalRune;
        static readonly System.Collections.Generic.Dictionary<Texture2D, Material> additive = new System.Collections.Generic.Dictionary<Texture2D, Material>();
        static readonly System.Collections.Generic.Dictionary<Texture2D, Material> alpha = new System.Collections.Generic.Dictionary<Texture2D, Material>();
        static Shader addShader;

        public static Material Additive(Texture2D tex)
        {
            if (additive.TryGetValue(tex, out var m) && m != null) return m;
            if (addShader == null)
            {
                addShader = Resources.Load<Shader>("JikkoToiroFx");
                if (addShader == null || !addShader.isSupported) addShader = Shader.Find("Sprites/Default");
            }
            m = new Material(addShader) { mainTexture = tex };
            additive[tex] = m;
            return m;
        }

        public static Material Alpha(Texture2D tex)
        {
            if (alpha.TryGetValue(tex, out var m) && m != null) return m;
            m = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
            alpha[tex] = m;
            return m;
        }

        static Texture2D NewTex(int n) =>
            new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        delegate float Shape(float fx, float fy);

        static Texture2D Make(int n, Shape f)
        {
            var t = NewTex(n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)));
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>やわらかい丸。</summary>
        public static Texture2D SoftDot => softDot != null ? softDot : softDot = Make(32, (x, y) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
            return a * a * (3f - 2f * a);
        });

        /// <summary>十字に伸びる光。</summary>
        public static Texture2D Flare => flare != null ? flare : flare = Make(64, (x, y) =>
        {
            float r2 = x * x + y * y;
            float a = Mathf.Exp(-r2 * 28f) + Mathf.Exp(-r2 * 5f) * 0.3f
                    + (Mathf.Exp(-Mathf.Abs(y) * 38f) * Mathf.Clamp01(1f - Mathf.Abs(x)) + Mathf.Exp(-Mathf.Abs(x) * 38f) * Mathf.Clamp01(1f - Mathf.Abs(y))) * 0.8f;
            return a * Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 6f);
        });

        /// <summary>煙・湯気・冷気(ふちがもこもこした柔らかい塊)。</summary>
        public static Texture2D Smoke => smoke != null ? smoke : smoke = Make(64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ang = Mathf.Atan2(y, x);
            float edge = 0.75f + 0.12f * Mathf.Sin(ang * 5f) + 0.08f * Mathf.Sin(ang * 9f + 1.3f);
            float n = Mathf.PerlinNoise(x * 3f + 7f, y * 3f + 3f);
            float a = Mathf.Clamp01((edge - r) / 0.45f);
            return a * a * (0.6f + 0.4f * n);
        });

        /// <summary>重ねたノイズ(0〜1 くらい)。</summary>
        static float Fbm(float x, float y, int oct)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f + 31.7f * i, y * f + 17.3f * i); a *= 0.5f; f *= 2f; }
            return s / (1f - Mathf.Pow(0.5f, oct)); // 0〜1 にそろえる
        }

        /// <summary>
        /// 炎の絵(4×4 コマ、各 64px、色付き)。上へ流れるノイズで形がゆらぎ、上の方は舌のように千切れる。
        /// 芯は黄白、外へいくほど橙〜赤(温度の色)。加算で描く。
        /// </summary>
        public static Texture2D FlameSheet
        {
            get
            {
                if (flameSheet != null) return flameSheet;
                const int F = 64, N = 4;
                flameSheet = NewTex(F * N);
                var px = new Color[F * N * F * N];
                for (int k = 0; k < N * N; k++)
                {
                    int cx = (k % N) * F, cy = (N - 1 - k / N) * F; // コマ 0 は左上
                    float t = k * 0.37f;
                    for (int y = 0; y < F; y++)
                        for (int x = 0; x < F; x++)
                        {
                            float u = (x + 0.5f) / F * 2f - 1f, v = (y + 0.5f) / F; // v: 下 0 → 上 1
                            float n = Fbm(u * 2.2f + 7f, v * 3f - t * 2f, 4);
                            float n2 = Fbm(u * 4f + 3f, v * 5f - t * 3.5f, 3);
                            float disp = (n - 0.5f) * 0.75f * v;
                            float w = 0.46f * Mathf.Pow(Mathf.Clamp01(1f - v), 0.55f) * Mathf.Sqrt(Mathf.Clamp01(v * 7f));
                            float d = w - Mathf.Abs(u + disp);
                            float body = Mathf.Clamp01(d / 0.16f);
                            body *= Mathf.Clamp01((n2 - 0.2f - 0.5f * v) * 3f + 0.55f + (1f - v) * 0.4f);
                            float core = Mathf.Clamp01((w * 0.5f - Mathf.Abs(u + disp * 0.6f)) / 0.1f) * Mathf.Clamp01((0.6f - v) * 2.5f);
                            float heat = Mathf.Clamp01(body * 0.55f + core * 0.5f);
                            float r = Mathf.Clamp01(heat * 2.4f);
                            float g = Mathf.Clamp01(Mathf.Pow(heat, 1.4f) * 1.9f - 0.15f);
                            float b = Mathf.Clamp01(Mathf.Pow(heat, 2.5f) * 1.3f - 0.25f);
                            px[(cy + y) * F * N + cx + x] = new Color(r, g, b, Mathf.Clamp01(body * 1.2f));
                        }
                }
                flameSheet.SetPixels(px);
                flameSheet.Apply();
                return flameSheet;
            }
        }

        /// <summary>煙・湯気・冷気の絵(2×2 コマ、各 64px)。ふちがもこもこで、上の方が明るい(光が上から当たって見える)。</summary>
        public static Texture2D SmokeSheet
        {
            get
            {
                if (smokeSheet != null) return smokeSheet;
                const int F = 64, N = 2;
                smokeSheet = NewTex(F * N);
                var px = new Color[F * N * F * N];
                for (int k = 0; k < N * N; k++)
                {
                    int cx = (k % N) * F, cy = (k / N) * F;
                    for (int y = 0; y < F; y++)
                        for (int x = 0; x < F; x++)
                        {
                            float u = (x + 0.5f) / F * 2f - 1f, v = (y + 0.5f) / F * 2f - 1f; // v: 上が +
                            float r = Mathf.Sqrt(u * u + v * v);
                            float n = Fbm(u * 1.8f + k * 11.3f, v * 1.8f + k * 5.7f, 5);
                            float edge = 0.62f + (n - 0.5f) * 0.7f;
                            float m = Mathf.Clamp01((edge - r) / 0.35f);
                            m *= m;
                            float a = m * Mathf.Clamp01(0.55f + 0.9f * (n - 0.5f) + 0.25f);
                            float shade = Mathf.Clamp01(0.72f + 0.22f * v + 0.35f * (n - 0.5f));
                            px[(cy + y) * F * N + cx + x] = new Color(shade, shade, shade, a);
                        }
                }
                smokeSheet.SetPixels(px);
                smokeSheet.Apply();
                return smokeSheet;
            }
        }

        /// <summary>葉っぱ(先のとがった楕円に葉脈。左が明るい)。粒の色で緑や黄緑に染める。</summary>
        public static Texture2D Leaf
        {
            get
            {
                if (leaf != null) return leaf;
                const int n = 32;
                leaf = NewTex(n);
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                        float w = 0.42f * (1f - fy * fy) * (1f + 0.15f * fy);
                        float a = w <= 0f ? 0f : Mathf.Clamp01((w - Mathf.Abs(fx)) * n * 0.5f);
                        float v = fx < 0f ? 1f : 0.8f;
                        if (Mathf.Abs(fx) < 0.04f) v *= 0.7f;                           // 葉脈
                        if (fy < -0.85f && Mathf.Abs(fx) < 0.05f) a = Mathf.Max(a, 0.9f); // 葉柄
                        px[y * n + x] = new Color(v, v, v, a);
                    }
                leaf.SetPixels(px);
                leaf.Apply();
                return leaf;
            }
        }

        /// <summary>水たまり(ふちが不規則な丸、ふちが少し光る)。</summary>
        public static Texture2D Puddle => puddle != null ? puddle : puddle = Make(64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ang = Mathf.Atan2(y, x);
            float edge = 0.78f + 0.1f * Mathf.Sin(ang * 3f + 0.5f) + 0.06f * Mathf.Sin(ang * 7f + 2f);
            float inside = Mathf.Clamp01((edge - r) / 0.08f);
            float rim = Mathf.Exp(-((r - edge + 0.06f) / 0.04f) * ((r - edge + 0.06f) / 0.04f)) * 0.5f;
            return inside * 0.6f + rim;
        });

        /// <summary>
        /// ゴールの魔法陣(上から見た円)。外の二重の輪と目盛り、8つの小さなひし形、2つの正方形を重ねた八芒星、内側の輪、中心のぼんやりした光。
        /// </summary>
        public static Texture2D GoalRune
        {
            get
            {
                if (goalRune != null) return goalRune;
                const int n = 256;
                goalRune = NewTex(n);
                var px = new Color[n * n];
                float pix = 2f / n;
                // 八芒星: 半径 0.78 の正方形を 2 枚(0° と 45°)
                var star = new Vector2[16];
                for (int sq = 0; sq < 2; sq++)
                    for (int i = 0; i < 4; i++)
                    {
                        float a0 = (i * 90f + sq * 45f + 45f) * Mathf.Deg2Rad, a1 = ((i + 1) * 90f + sq * 45f + 45f) * Mathf.Deg2Rad;
                        star[sq * 8 + i * 2] = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.78f;
                        star[sq * 8 + i * 2 + 1] = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.78f;
                    }
                float Line(float d, float w) => Mathf.Clamp01(1f - (d - w) / (pix * 1.5f));
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                        float r = p.magnitude;
                        float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                        float a = 0f;
                        a = Mathf.Max(a, Line(Mathf.Abs(r - 0.95f), 0.012f));
                        a = Mathf.Max(a, Line(Mathf.Abs(r - 0.86f), 0.007f) * 0.8f);
                        a = Mathf.Max(a, Line(Mathf.Abs(r - 0.5f), 0.006f) * 0.7f);
                        // 目盛り(15° おき。長い・短いを交互に)
                        float tick = Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Round(ang / 15f) * 15f)) * Mathf.Deg2Rad * r;
                        bool longTick = Mathf.RoundToInt(ang / 15f) % 2 == 0;
                        if (r > 0.87f && r < (longTick ? 0.94f : 0.91f)) a = Mathf.Max(a, Line(tick, 0.004f) * 0.75f);
                        // 8つのひし形(45° おき、輪の上)
                        for (int k = 0; k < 8; k++)
                        {
                            float ka = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                            var c = new Vector2(Mathf.Cos(ka), Mathf.Sin(ka)) * 0.905f;
                            var d = p - c;
                            var dir = c.normalized;
                            float along = Mathf.Abs(Vector2.Dot(d, dir)), side = Mathf.Abs(dir.x * d.y - dir.y * d.x);
                            float dm = along / 0.065f + side / 0.04f;
                            a = Mathf.Max(a, Mathf.Clamp01((1f - dm) * 8f));
                        }
                        // 八芒星
                        float sd = float.MaxValue;
                        for (int k = 0; k < 16; k += 2)
                        {
                            Vector2 e = star[k + 1] - star[k];
                            float t = Mathf.Clamp01(Vector2.Dot(p - star[k], e) / e.sqrMagnitude);
                            sd = Mathf.Min(sd, (p - star[k] - t * e).magnitude);
                        }
                        a = Mathf.Max(a, Line(sd, 0.006f) * 0.85f);
                        // 中心の光
                        a = Mathf.Max(a, Mathf.Exp(-r * r * 9f) * 0.35f);
                        a *= Mathf.Clamp01((1f - r) * 20f);
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                goalRune.SetPixels(px);
                goalRune.Apply();
                return goalRune;
            }
        }

        /// <summary>かけら(縦長のひし形、左上が明るい)。</summary>
        public static Texture2D Shard
        {
            get
            {
                if (shard != null) return shard;
                const int n = 32;
                shard = NewTex(n);
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Abs(fx) / 0.55f + Mathf.Abs(fy);
                        float a = Mathf.Clamp01((1f - r) * n * 0.4f);
                        float v = fy > 0f ? (fx < 0f ? 1f : 0.75f) : (fx < 0f ? 0.6f : 0.45f);
                        px[y * n + x] = new Color(v, v, v, a);
                    }
                shard.SetPixels(px);
                shard.Apply();
                return shard;
            }
        }

        /// <summary>泡(ふちが光る丸と、小さな光)。</summary>
        public static Texture2D Ring => ring != null ? ring : ring = Make(48, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float d = (r - 0.78f) / 0.1f;
            float hl = Mathf.Exp(-((x + 0.35f) * (x + 0.35f) + (y - 0.35f) * (y - 0.35f)) * 60f);
            return (Mathf.Exp(-d * d) + 0.12f * (r < 0.78f ? 1f : 0f) + hl) * Mathf.Clamp01((1f - r) * 10f);
        });
    }

    /// <summary>炎の灯り: ふっと明るくなり、ちらつきながら、最後は弱まって消える。</summary>
    public class FlickerLight : MonoBehaviour
    {
        Light l;
        float peak, life, t;

        public void Setup(float intensity, float duration)
        {
            l = GetComponent<Light>();
            peak = intensity;
            life = Mathf.Max(0.1f, duration);
        }

        void Update()
        {
            if (l == null) return;
            t += Time.deltaTime;
            float k = t / life;
            float env = Mathf.Clamp01(t / 0.15f) * (k < 0.7f ? 1f : Mathf.Clamp01((1f - k) / 0.3f));
            float n = 0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 11f, 0.37f);
            l.intensity = peak * env * n;
            if (k >= 1f) { l.enabled = false; enabled = false; }
        }
    }

    /// <summary>できた瞬間に、高さ 0 からせり上がる(凍った氷など)。終わったら外れる。</summary>
    public class GrowIn : MonoBehaviour
    {
        public float duration = 0.35f;
        Vector3 target;
        float t;
        bool started;

        /// <summary>途中でも、すぐ元の大きさに戻して終わる(せり上がり中に溶かされた時など)。</summary>
        public void Finish()
        {
            if (started) transform.localScale = target;
            started = false;
            enabled = false;
            Destroy(this);
        }

        void Start()
        {
            started = true;
            target = transform.localScale;
            transform.localScale = new Vector3(target.x, target.y * 0.05f, target.z);
        }

        void Update()
        {
            t += Time.deltaTime / duration;
            float k = Juice.OutBack(t);
            transform.localScale = new Vector3(target.x, target.y * Mathf.Max(0.05f, k), target.z);
            if (t >= 1f)
            {
                transform.localScale = target;
                Destroy(this);
            }
        }
    }
}
