using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// ビームの発射と着弾の演出(コードだけで作る。アセット不要)。
    /// Juice の光の粒・画面の揺れ・音とは別に、形のある光を足す:
    ///   flare … 十字に光が伸びる閃光(画面を向く。ぱっと開いて消える)
    ///   ring  … 当たった面に沿って広がる光の輪(面の向きに合わせる)
    ///   shard … 宝石のかけら(ひし形。回りながら飛んで落ちる)
    /// 発射: ワンドの先に小さな閃光と、ビームの向きの輪、前へ散る火花。
    /// 塗れた: 宝石の色の大きな輪 + 白い輪、閃光、色のかけらが飛び散る。
    /// 脱色: 白い輪、閃光、抜けた色のかけらがぽろぽろ落ちる。
    /// 当たったが何も起きない/できない: 小さな輪と閃光だけ。
    /// 粒は Resources/JikkoToiroFx.shader(加算)で描く。読めない時は Sprites/Default。
    /// </summary>
    public class BeamFx : MonoBehaviour
    {
        static BeamFx inst;
        static BeamFx I
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("BeamFx");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<BeamFx>();
                    inst.Build();
                }
                return inst;
            }
        }

        ParticleSystem flares, rings, shards;

        // ================================================================ ゲームから呼ぶ
        /// <summary>撃った瞬間(ワンドの先)。</summary>
        public static void Muzzle(Vector3 pos, Vector3 dir, Color c)
        {
            var j = I;
            c = Glow(c);
            j.Flare(pos, Color.Lerp(c, Color.white, 0.5f), 0.17f, 0.10f);
            j.Flare(pos, Color.white, 0.08f, 0.07f);
            j.Ring(pos, dir, c, 0.16f, 0.16f, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 v = (dir + Random.insideUnitSphere * 0.6f).normalized * Random.Range(1.5f, 3f);
                j.Shard(pos, v, Color.Lerp(c, Color.white, 0.4f), Random.Range(0.012f, 0.02f), Random.Range(0.12f, 0.22f));
            }
        }

        /// <summary>色を塗れた。</summary>
        public static void PaintImpact(Vector3 point, Vector3 normal, Color c)
        {
            var j = I;
            c = Glow(c);
            Vector3 p = point + normal * 0.02f;
            j.Ring(p, normal, c, 1.1f, 0.42f, 0.95f);
            j.Ring(p, normal, Color.white, 0.55f, 0.24f, 0.7f);
            j.Flare(p, Color.Lerp(c, Color.white, 0.35f), 0.9f, 0.18f);
            j.Flare(p, Color.white, 0.4f, 0.12f);
            for (int i = 0; i < 10; i++)
            {
                Vector3 v = (normal + Random.insideUnitSphere * 0.8f).normalized * Random.Range(1.5f, 4f) + Vector3.up * 1.2f;
                Color sc = i % 3 == 0 ? Color.Lerp(c, Color.white, 0.5f) : c;
                j.Shard(p, v, sc, Random.Range(0.05f, 0.09f), Random.Range(0.5f, 0.9f));
            }
        }

        /// <summary>脱色できた(removed = 抜けた色)。</summary>
        public static void BleachImpact(Vector3 point, Vector3 normal, Color removed)
        {
            var j = I;
            removed = Glow(removed);
            Vector3 p = point + normal * 0.02f;
            j.Ring(p, normal, Color.white, 0.9f, 0.36f, 0.85f);
            j.Ring(p, normal, removed, 0.5f, 0.28f, 0.6f);
            j.Flare(p, Color.white, 0.7f, 0.15f);
            for (int i = 0; i < 8; i++)
            {
                // 色が抜け落ちる: 勢いは弱く、ほぼ真下へ落ちる
                Vector3 v = (normal * 0.8f + Random.insideUnitSphere * 0.6f) * Random.Range(1f, 2.5f);
                j.Shard(p, v, removed, Random.Range(0.045f, 0.08f), Random.Range(0.6f, 1.0f));
            }
        }

        /// <summary>当たったけれど何も起きなかった・できなかった。deny なら赤っぽく。</summary>
        public static void Touch(Vector3 point, Vector3 normal, Color c, bool deny = false)
        {
            var j = I;
            c = deny ? new Color(1f, 0.4f, 0.35f) : Glow(c);
            Vector3 p = point + normal * 0.02f;
            j.Ring(p, normal, c, 0.35f, 0.2f, 0.6f);
            j.Flare(p, Color.Lerp(c, Color.white, 0.4f), 0.25f, 0.1f);
        }

        /// <summary>暗い色(オニキスなど)は加算だと見えないので、少し明るくする。</summary>
        static Color Glow(Color c)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (m < 0.5f) c = Color.Lerp(c, new Color(0.75f, 0.72f, 0.85f), 0.5f - m);
            c.a = 1f;
            return c;
        }

        // ================================================================ 粒を出す
        void Flare(Vector3 pos, Color c, float size, float life)
        {
            flares.Emit(new ParticleSystem.EmitParams
            {
                position = pos, velocity = Vector3.zero, startColor = c, startSize = size, startLifetime = life,
                rotation = Random.Range(0f, 45f),
            }, 1);
        }

        void Ring(Vector3 pos, Vector3 facing, Color c, float size, float life, float alpha)
        {
            if (facing.sqrMagnitude < 0.0001f) facing = Vector3.up;
            c.a = alpha;
            rings.Emit(new ParticleSystem.EmitParams
            {
                position = pos, velocity = Vector3.zero, startColor = c, startSize = size, startLifetime = life,
                rotation3D = Quaternion.LookRotation(facing.normalized).eulerAngles,
            }, 1);
        }

        void Shard(Vector3 pos, Vector3 vel, Color c, float size, float life)
        {
            shards.Emit(new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startColor = c, startSize = size, startLifetime = life,
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(200f, 600f) * (Random.value < 0.5f ? -1f : 1f),
            }, 1);
        }

        // ================================================================ 組み立て
        void Build()
        {
            var shader = Resources.Load<Shader>("JikkoToiroFx");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Sprites/Default");

            // ぱっと開いて消える
            var pop = new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f));
            flares = MakeSystem("Flares", shader, FlareTex(), pop, FadeOut(0.4f), 0f, 0f, false);

            // 勢いよく広がって、ゆっくり止まる
            var grow = new AnimationCurve(new Keyframe(0f, 0.15f, 0f, 3.2f), new Keyframe(1f, 1f, 0.15f, 0f));
            rings = MakeSystem("Rings", shader, RingTex(), grow, FadeOut(0f), 0f, 0f, true);

            // 少し縮みながら最後に消える
            var shrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0f));
            shards = MakeSystem("Shards", shader, ShardTex(), shrink, FadeOut(0.7f), 1.3f, 2.4f, false);
        }

        /// <summary>a まで不透明、そこから最後に向けて消える。</summary>
        static Gradient FadeOut(float holdUntil)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, Mathf.Clamp(holdUntil, 0f, 0.99f)), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem MakeSystem(string name, Shader shader, Texture2D tex, AnimationCurve size, Gradient fade,
                                  float gravity, float drag, bool worldAligned)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            main.startRotation3D = worldAligned;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, size);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);
            if (drag > 0f)
            {
                var lim = ps.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.drag = drag;
                lim.multiplyDragByParticleSize = false;
                lim.multiplyDragByParticleVelocity = true;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = new Material(shader) { mainTexture = tex };
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = worldAligned ? ParticleSystemRenderSpace.World : ParticleSystemRenderSpace.View;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.minParticleSize = 0f;
            r.maxParticleSize = 4f; // 近くで大きく見えても切らない
            ps.Play();
            return ps;
        }

        // ================================================================ 形(白い画像)
        static Texture2D NewTex(int n) =>
            new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        /// <summary>十字に光が伸びる閃光。</summary>
        static Texture2D FlareTex()
        {
            const int n = 64;
            var t = NewTex(n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                    float r2 = fx * fx + fy * fy;
                    float core = Mathf.Exp(-r2 * 28f);
                    float glow = Mathf.Exp(-r2 * 5f) * 0.35f;
                    float spikeX = Mathf.Exp(-Mathf.Abs(fy) * 38f) * Mathf.Clamp01(1f - Mathf.Abs(fx));
                    float spikeY = Mathf.Exp(-Mathf.Abs(fx) * 38f) * Mathf.Clamp01(1f - Mathf.Abs(fy));
                    float a = Mathf.Clamp01(core + glow + (spikeX + spikeY) * 0.8f);
                    a *= Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 6f); // 端は 0
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>光の輪(内側はうすく光る)。</summary>
        static Texture2D RingTex()
        {
            const int n = 96;
            var t = NewTex(n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(fx * fx + fy * fy);
                    float d = (r - 0.8f) / 0.07f;
                    float ring = Mathf.Exp(-d * d);
                    float inner = r < 0.8f ? 0.12f * r / 0.8f : 0f;
                    float a = Mathf.Clamp01(ring + inner) * Mathf.Clamp01((1f - r) * 12f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>宝石のかけら(縦長のひし形、左上が明るい面)。</summary>
        static Texture2D ShardTex()
        {
            const int n = 32;
            var t = NewTex(n);
            var px = new Color[n * n];
            float pix = 2f / n;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Abs(fx) / 0.55f + Mathf.Abs(fy);
                    float a = Mathf.Clamp01((1f - r) / (pix * 1.6f) + 0.5f);
                    float v = fy > 0f ? (fx < 0f ? 1f : 0.75f) : (fx < 0f ? 0.6f : 0.45f);
                    px[y * n + x] = new Color(v, v, v, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
