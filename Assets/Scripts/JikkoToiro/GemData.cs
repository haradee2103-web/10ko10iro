using UnityEngine;

namespace JikkoToiro
{
    /// <summary>十個十色で使う10色(宝石)。None は無彩色(脱色状態)。</summary>
    public enum Gem
    {
        None,
        Ruby,      // 燃焼
        Sapphire,  // 凍結
        Emerald,   // 風
        Topaz,     // 通電
        Garnet,    // 重化
        Diamond,   // 光
        Onyx,      // 引力
        Amethyst,  // 幻影
        Pearl,     // 浄化
        Opal,      // 変化
    }

    public static class GemData
    {
        public static readonly Color Colorless = new Color(0.80f, 0.80f, 0.80f);

        /// <summary>オパールが切り替わる順番(固定・ランダムではない)。浄化は自分の周りを消してしまうため除外。</summary>
        public static readonly Gem[] OpalCycle =
        {
            Gem.Ruby, Gem.Sapphire, Gem.Emerald, Gem.Topaz,
            Gem.Garnet, Gem.Diamond, Gem.Onyx, Gem.Amethyst,
        };

        public const float OpalPhaseSeconds = 2f;

        public static Color ColorOf(Gem g)
        {
            switch (g)
            {
                case Gem.Ruby: return new Color(0.88f, 0.07f, 0.27f);
                case Gem.Sapphire: return new Color(0.08f, 0.33f, 0.85f);
                case Gem.Emerald: return new Color(0.20f, 0.80f, 0.45f);
                case Gem.Topaz: return new Color(1.00f, 0.78f, 0.12f);
                case Gem.Garnet: return new Color(0.42f, 0.10f, 0.07f);
                case Gem.Diamond: return new Color(0.88f, 0.98f, 1.00f);
                case Gem.Onyx: return new Color(0.07f, 0.06f, 0.09f);
                case Gem.Amethyst: return new Color(0.62f, 0.36f, 0.88f);
                case Gem.Pearl: return new Color(1.00f, 0.93f, 0.90f);
                case Gem.Opal: return new Color(0.85f, 0.80f, 1.00f);
                default: return Colorless;
            }
        }

        /// <summary>
        /// 暗い帯の上の文字に使う、その宝石の色。色合いはそのままで、暗い色は読める明るさまで持ち上げる。
        /// オニキス(ほぼ黒)は、光らせた時の紫みを使う。
        /// </summary>
        public static Color UiColorOf(Gem g)
        {
            Color c = g == Gem.Onyx ? new Color(0.45f, 0.30f, 0.62f) : ColorOf(g);
            Color.RGBToHSV(c, out float hue, out float sat, out float val);
            return Color.HSVToRGB(hue, sat, Mathf.Max(val, 0.88f));
        }

        public static Color EmissionOf(Gem g)
        {
            Color c = ColorOf(g);
            switch (g)
            {
                case Gem.None: return Color.black;
                case Gem.Diamond: return c * 2.2f;
                case Gem.Pearl: return c * 0.6f;
                case Gem.Onyx: return new Color(0.25f, 0.04f, 0.35f);
                case Gem.Garnet: return c * 0.25f;
                case Gem.Ruby: return c * 0.9f;
                default: return c * 0.35f;
            }
        }

        public static string NameOf(Gem g)
        {
            switch (g)
            {
                case Gem.Ruby: return "ルビー";
                case Gem.Sapphire: return "サファイア";
                case Gem.Emerald: return "エメラルド";
                case Gem.Topaz: return "トパーズ";
                case Gem.Garnet: return "ガーネット";
                case Gem.Diamond: return "ダイヤ";
                case Gem.Onyx: return "オニキス";
                case Gem.Amethyst: return "アメジスト";
                case Gem.Pearl: return "パール";
                case Gem.Opal: return "オパール";
                default: return "無色";
            }
        }

        public static string PowerOf(Gem g)
        {
            switch (g)
            {
                case Gem.Ruby: return "燃焼";
                case Gem.Sapphire: return "凍結";
                case Gem.Emerald: return "風";
                case Gem.Topaz: return "通電";
                case Gem.Garnet: return "重化";
                case Gem.Diamond: return "光";
                case Gem.Onyx: return "引力";
                case Gem.Amethyst: return "幻影";
                case Gem.Pearl: return "浄化";
                case Gem.Opal: return "変化";
                default: return "なし";
            }
        }

        public static string Label(Gem g) => g == Gem.None ? "無色" : $"{NameOf(g)}【{PowerOf(g)}】";
    }
}
