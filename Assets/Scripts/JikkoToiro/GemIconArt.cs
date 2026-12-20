using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// UI の宝石アイコンを、コードで描く(画像ファイルを使わない)。
    /// 2 枚重ねで使う:
    ///   Body    … 白黒のカット面(テーブル・クラウン 5 面・パビリオン 3 面・面の境の細い光)。宝石の色に染める
    ///   Overlay … 金の縁(上が明るい)と、左上の白い光とキラッ。染めずにそのまま上に重ねる
    /// 脱色(色の無い宝石)は hollow: 縁の白い帯と、うすい中身 + 金の縁(光は無し)。
    /// 形: 上が平らな五角形(上の平らな所がテーブル、横の角がガードル、下の尖りがキューレット)。
    /// </summary>
    public static class GemIconArt
    {
        // 形の点(-1〜1、上が +)
        static readonly Vector2[] G = { new Vector2(-0.74f, 0.30f), new Vector2(-0.25f, 0.30f), new Vector2(0.25f, 0.30f), new Vector2(0.74f, 0.30f) };
        static readonly Vector2[] T = { new Vector2(-0.40f, 0.86f), new Vector2(0f, 0.86f), new Vector2(0.40f, 0.86f) };
        static readonly Vector2 C = new Vector2(0f, -0.98f);

        const float RimWidth = 0.085f;

        static Vector2[][] crown, pavilion;
        static readonly float[] CrownShade = { 0.92f, 0.74f, 1.00f, 0.80f, 0.66f };
        static readonly float[] PavilionShade = { 0.70f, 0.52f, 0.40f };
        static Vector2[][] facetLines;
        static Vector2[] outline;

        static void Init()
        {
            if (crown != null) return;
            crown = new[]
            {
                new[] { G[0], T[0], G[1] }, new[] { T[0], G[1], T[1] }, new[] { G[1], T[1], G[2] },
                new[] { T[1], G[2], T[2] }, new[] { G[2], T[2], G[3] },
            };
            pavilion = new[] { new[] { G[0], G[1], C }, new[] { G[1], G[2], C }, new[] { G[2], G[3], C } };
            facetLines = new[]
            {
                new[] { G[0], G[3] }, new[] { T[0], G[1] }, new[] { G[1], T[1] }, new[] { T[1], G[2] },
                new[] { G[2], T[2] }, new[] { G[1], C }, new[] { G[2], C },
            };
            outline = new[] { T[0], T[2], G[3], C, G[0] };
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (p - a - t * d).magnitude;
        }

        static bool InTri(Vector2 p, Vector2[] t)
        {
            float d1 = (p.x - t[1].x) * (t[0].y - t[1].y) - (t[0].x - t[1].x) * (p.y - t[1].y);
            float d2 = (p.x - t[2].x) * (t[1].y - t[2].y) - (t[1].x - t[2].x) * (p.y - t[2].y);
            float d3 = (p.x - t[0].x) * (t[2].y - t[0].y) - (t[2].x - t[0].x) * (p.y - t[0].y);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        /// <summary>形の内側までの距離(内側が +、外側が -)。</summary>
        static float Signed(Vector2 p)
        {
            bool inside = false;
            foreach (var t in crown) if (InTri(p, t)) { inside = true; break; }
            if (!inside) foreach (var t in pavilion) if (InTri(p, t)) { inside = true; break; }
            float e = float.MaxValue;
            for (int i = 0; i < outline.Length; i++) e = Mathf.Min(e, SegDist(p, outline[i], outline[(i + 1) % outline.Length]));
            return inside ? e : -e;
        }

        static Texture2D NewTex(int n) =>
            new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };

        /// <summary>染める方(白黒のカット面)。</summary>
        public static Texture2D Body(int n, bool hollow)
        {
            Init();
            var tex = NewTex(n);
            var px = new Color[n * n];
            float pix = 2f / n;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                    float sd = Signed(p);
                    float a = Mathf.Clamp01(sd / pix + 0.5f);
                    if (a <= 0f) { px[y * n + x] = Color.clear; continue; }
                    if (hollow)
                    {
                        // 縁の内側に白い帯、中はうすく
                        float band = Mathf.Clamp01((RimWidth + 0.10f - sd) / pix + 0.5f);
                        px[y * n + x] = new Color(1f, 1f, 1f, a * (0.16f + 0.84f * band));
                        continue;
                    }
                    float v = 0f;
                    for (int i = 0; i < crown.Length; i++) if (InTri(p, crown[i])) { v = CrownShade[i]; break; }
                    if (v == 0f) for (int i = 0; i < pavilion.Length; i++) if (InTri(p, pavilion[i])) { v = PavilionShade[i]; break; }
                    // 面の境の細い光
                    float ld = float.MaxValue;
                    foreach (var l in facetLines) ld = Mathf.Min(ld, SegDist(p, l[0], l[1]));
                    v = Mathf.Clamp01(v + Mathf.Clamp01(1f - ld / (pix * 1.1f)) * 0.35f);
                    v *= 0.85f + 0.15f * (p.y + 1f) * 0.5f; // 上ほど明るく
                    px[y * n + x] = new Color(v, v, v, a);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>重ねる方(金の縁 + 白い光)。染めない。</summary>
        public static Texture2D Overlay(int n, bool hollow)
        {
            Init();
            var tex = NewTex(n);
            var px = new Color[n * n];
            float pix = 2f / n;
            var spotC = new Vector2(-0.30f, 0.62f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                    float sd = Signed(p);
                    float a = Mathf.Clamp01(sd / pix + 0.5f);
                    if (a <= 0f) { px[y * n + x] = Color.clear; continue; }

                    // 白い光(丸い光 + 十字のキラッ)
                    float glint = 0f;
                    if (!hollow)
                    {
                        float dx = p.x - spotC.x, dy = p.y - spotC.y;
                        float d = Mathf.Sqrt(dx * dx + (dy / 0.7f) * (dy / 0.7f));
                        float spot = Mathf.Pow(Mathf.Clamp01(1f - d / 0.20f), 1.5f) * 0.85f;
                        float star = Mathf.Clamp01(1f - Mathf.Abs(dx) / (pix * 0.9f)) * Mathf.Clamp01(1f - Mathf.Abs(dy) / 0.26f)
                                   + Mathf.Clamp01(1f - Mathf.Abs(dy) / (pix * 0.9f)) * Mathf.Clamp01(1f - Mathf.Abs(dx) / 0.20f);
                        glint = Mathf.Clamp01(spot + star * 0.9f) * a;
                    }

                    // 金の縁(上が明るい)
                    float rim = Mathf.Clamp01((RimWidth - sd) / pix + 0.5f) * a;
                    float k = (p.y + 1f) * 0.5f;
                    var gold = new Color(0.72f + 0.28f * k, 0.50f + 0.40f * k, 0.16f + 0.40f * k);

                    float outA = rim + glint * (1f - rim);
                    if (outA <= 0f) { px[y * n + x] = Color.clear; continue; }
                    Color rgb = (gold * rim + Color.white * glint * (1f - rim)) / outA;
                    px[y * n + x] = new Color(rgb.r, rgb.g, rgb.b, outA);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
