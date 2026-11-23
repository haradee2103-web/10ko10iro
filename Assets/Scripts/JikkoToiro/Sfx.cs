using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 効果音。音声ファイルは使わず、起動時にコードで波形を合成して AudioClip を作る(プロト用の仮音)。
    /// 再生は Juice が持つ AudioSource で行う。
    /// </summary>
    public static class Sfx
    {
        const int SR = 44100;
        const float TwoPi = Mathf.PI * 2f;

        public static AudioClip Shoot, BleachShoot, PaintHit, Chime, BleachHit, Deny, Activate, Door, Melt, Clear, Click, Jump, Land, Respawn, Ambient;

        static bool built;
        static uint seed = 12345;

        static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed / (float)uint.MaxValue) * 2f - 1f;
        }

        static float Bell(float f, float t) =>
            (Mathf.Sin(TwoPi * f * t) + 0.45f * Mathf.Sin(TwoPi * f * 2.01f * t) + 0.18f * Mathf.Sin(TwoPi * f * 3.98f * t)) / 1.63f;

        /// <summary>波形関数から AudioClip を作る。先頭と末尾 5ms はフェードしてプツッという音を防ぐ。</summary>
        static AudioClip Make(string name, float dur, System.Func<float, float> f, bool fadeEdges = true)
        {
            int n = Mathf.CeilToInt(dur * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
            if (fadeEdges)
            {
                int e = Mathf.Min(n / 2, SR / 200);
                for (int i = 0; i < e; i++)
                {
                    float k = i / (float)e;
                    d[i] *= k;
                    d[n - 1 - i] *= k;
                }
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }

        static float Lp(ref float y, float x, float cutoff)
        {
            y += (1f - Mathf.Exp(-TwoPi * cutoff / SR)) * (x - y);
            return y;
        }

        public static void Build()
        {
            if (built) return;
            built = true;

            // ペイントビーム発射: 高い音から一気に下がる「ピュン」
            float ph = 0f;
            Shoot = Make("sfx_shoot", 0.18f, t =>
            {
                float f = 500f + 1500f * Mathf.Exp(-t * 14f);
                ph += TwoPi * f / SR;
                return (Mathf.Sin(ph) * 0.55f + Mathf.Sin(ph * 2f) * 0.2f) * Mathf.Exp(-t * 20f) + Noise() * 0.25f * Mathf.Exp(-t * 70f);
            });

            // 脱色ビーム発射: 吸い込むような「シュッ」
            float lp = 0f;
            ph = 0f;
            BleachShoot = Make("sfx_bleach_shoot", 0.24f, t =>
            {
                float k = t / 0.24f;
                float noise = Lp(ref lp, Noise(), 600f + 3500f * k);
                float f = 300f + 700f * k;
                ph += TwoPi * f / SR;
                return (noise * 0.7f + Mathf.Sin(ph) * 0.15f) * Mathf.Sin(Mathf.PI * k);
            });

            // 着弾(塗れた): 低い「ボンッ」+ はじける雑音
            lp = 0f;
            ph = 0f;
            PaintHit = Make("sfx_paint_hit", 0.28f, t =>
            {
                float f = 90f + 160f * Mathf.Exp(-t * 28f);
                ph += TwoPi * f / SR;
                return Mathf.Sin(ph) * 0.75f * Mathf.Exp(-t * 16f) + Lp(ref lp, Noise(), 2500f) * 0.6f * Mathf.Exp(-t * 30f);
            });

            // 塗れた時のきらめき(色ごとに音程を変えて鳴らす)
            Chime = Make("sfx_chime", 0.7f, t => Bell(1046.5f, t) * 0.5f * Mathf.Exp(-t * 6f));

            // 脱色できた: 「ポフッ」と抜ける
            float lp2 = 0f;
            ph = 0f;
            BleachHit = Make("sfx_bleach_hit", 0.3f, t =>
            {
                float n = Noise();
                float hp = n - Lp(ref lp2, n, 1500f);
                float f = 500f + 900f * (1f - Mathf.Exp(-t * 12f));
                ph += TwoPi * f / SR;
                return hp * 0.45f * Mathf.Exp(-t * 14f) + Mathf.Sin(ph) * 0.3f * Mathf.Exp(-t * 18f);
            });

            // だめ(塗れない等): 低い2音のブブッ
            Deny = Make("sfx_deny", 0.2f, t =>
            {
                float f = t < 0.09f ? 196f : 147f;
                float sq = Mathf.Sign(Mathf.Sin(TwoPi * f * t));
                float local = t < 0.09f ? t : t - 0.1f;
                return t > 0.09f && t < 0.1f ? 0f : sq * 0.22f * Mathf.Exp(-local * 12f);
            });

            // ギミックが作動: 上がる2音のチャイム
            Activate = Make("sfx_activate", 0.8f, t =>
            {
                float a = Bell(783.99f, t) * Mathf.Exp(-t * 6f);
                float t2 = t - 0.09f;
                float b = t2 > 0f ? Bell(1174.66f, t2) * Mathf.Exp(-t2 * 5f) : 0f;
                return (a + b) * 0.4f;
            });

            // 扉が開く: 重い「ゴゴン」
            lp = 0f;
            Door = Make("sfx_door", 0.9f, t =>
            {
                float body = (Mathf.Sin(TwoPi * 55f * t) + 0.6f * Mathf.Sin(TwoPi * 82.4f * t)) * Mathf.Exp(-t * 5f) * (1f - Mathf.Exp(-t * 60f));
                return body * 0.55f + Lp(ref lp, Noise(), 220f) * 1.2f * Mathf.Exp(-t * 4f);
            });

            // 溶ける・燃える: ジュワッ
            lp = 0f;
            Melt = Make("sfx_melt", 0.8f, t =>
            {
                float n = Noise();
                float hp = n - Lp(ref lp, n, 2500f);
                float crackle = Noise() > 0.995f ? Noise() * 0.8f : 0f;
                return (hp * 0.5f + crackle) * (1f - Mathf.Exp(-t * 40f)) * Mathf.Exp(-t * 4f);
            });

            // ステージクリア: ド・ミ・ソ・ドの上昇アルペジオ
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float[] starts = { 0f, 0.1f, 0.2f, 0.32f };
            Clear = Make("sfx_clear", 1.8f, t =>
            {
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float lt = t - starts[i];
                    if (lt < 0f) continue;
                    float decay = i == notes.Length - 1 ? 2.2f : 5f;
                    s += Bell(notes[i], lt) * Mathf.Exp(-lt * decay);
                }
                return s * 0.32f;
            });

            // UI クリック
            Click = Make("sfx_click", 0.03f, t => Noise() * 0.4f * Mathf.Exp(-t * 220f));

            // ジャンプ・着地
            ph = 0f;
            Jump = Make("sfx_jump", 0.12f, t =>
            {
                float f = 260f + 260f * (t / 0.12f);
                ph += TwoPi * f / SR;
                return Mathf.Sin(ph) * 0.25f * Mathf.Sin(Mathf.PI * t / 0.12f);
            });
            lp = 0f;
            ph = 0f;
            Land = Make("sfx_land", 0.14f, t =>
            {
                float f = 55f + 90f * Mathf.Exp(-t * 30f);
                ph += TwoPi * f / SR;
                return Mathf.Sin(ph) * 0.5f * Mathf.Exp(-t * 30f) + Lp(ref lp, Noise(), 900f) * 0.5f * Mathf.Exp(-t * 40f);
            });

            // 落下してやり直し: 下がっていく「ヒュー」
            lp = 0f;
            ph = 0f;
            Respawn = Make("sfx_respawn", 0.45f, t =>
            {
                float k = t / 0.45f;
                float f = 700f - 550f * k;
                ph += TwoPi * f / SR;
                return (Mathf.Sin(ph) * 0.3f + Lp(ref lp, Noise(), 1200f) * 0.4f) * Mathf.Sin(Mathf.PI * k);
            });

            Ambient = BuildAmbient();
        }

        /// <summary>環境音: 低くこもった部屋鳴り + ゆっくりうねる和音。8秒でつながるループ。</summary>
        static AudioClip BuildAmbient()
        {
            const float dur = 8f;
            int n = Mathf.CeilToInt(dur * SR), xf = SR; // 1秒かけて頭と尻をつなぐ
            var noise = new float[n + xf];
            float y = 0f, y2 = 0f;
            for (int i = 0; i < noise.Length; i++)
            {
                Lp(ref y, Noise(), 160f);
                noise[i] = Lp(ref y2, y, 300f) * 3f;
            }
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float nz = noise[i];
                if (i < xf)
                {
                    float k = i / (float)xf;
                    nz = noise[n + i] * (1f - k) + noise[i] * k;
                }
                // 周波数は8秒でちょうど周期が合うものだけ使う
                float swell = 0.5f + 0.5f * Mathf.Sin(TwoPi * t / dur);
                float pad = (Mathf.Sin(TwoPi * 110f * t) + 0.7f * Mathf.Sin(TwoPi * 165f * t) + 0.35f * Mathf.Sin(TwoPi * 220f * t)) * 0.08f * swell;
                d[i] = Mathf.Clamp(nz * 0.5f + pad, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_ambient", n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
