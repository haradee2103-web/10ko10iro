namespace JikkoToiro
{
    /// <summary>
    /// 各ステージの「ビーム残」(同時に塗っておける数)。想定の解き方で、同時に塗っておく最大の数ちょうど。
    /// 数そのものがヒントになる(いくつ塗る? どれに塗る? を想像させる)。
    /// 数えるのはプレイヤーが塗った物だけ(はじめから色が付いている物は数えない)。脱色・浄化すると戻る。
    /// ここの値がシーンの StageInfo.paintLimit より優先される。
    /// </summary>
    public static partial class Stages
    {
        /// <summary>塗るビームを使わないステージ(脱色だけで進む)。</summary>
        public const int NoPaint = -1;

        // 番号 1, 4, 5, 6, 7 の順(画面の表示では 1〜5)
        static readonly System.Collections.Generic.Dictionary<Gem, int[]> beamLimits = new System.Collections.Generic.Dictionary<Gem, int[]>
        {
            { Gem.Ruby,     new[] { 2, 1, 1, 1, 1 } },
            { Gem.Sapphire, new[] { 5, 1, 2, 1, 1 } },
            { Gem.Emerald,  new[] { 2, 1, 2, 1, 1 } },
            { Gem.Garnet,   new[] { 2, 1, 3, 1, 1 } },
            { Gem.Topaz,    new[] { 5, 3, 3, 2, 1 } },
            { Gem.Amethyst, new[] { 2, 1, 1, NoPaint, 1 } },
            { Gem.Diamond,  new[] { 2, 3, 3, 1, 1 } },
            { Gem.Onyx,     new[] { 1, 2, 1, 1, 1 } },
            { Gem.Pearl,    new[] { 1, 1, 1, 1, 2 } },
            { Gem.Opal,     new[] { 2, 1, 1, 1, 1 } },
        };

        /// <summary>そのステージのビーム残の上限。表に無ければ fallback(シーンの値)。</summary>
        public static int BeamLimitOf(Gem g, int number, int fallback)
        {
            int i = number == 1 ? 0 : number - ExtraFirst + 1;
            if (beamLimits.TryGetValue(g, out var a) && i >= 0 && i < a.Length) return a[i];
            return fallback;
        }
    }
}
