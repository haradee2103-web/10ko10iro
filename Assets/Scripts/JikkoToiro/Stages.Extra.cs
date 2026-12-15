using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 追加ステージ(各色 4〜7、全40)。β版の10ステージ(Stages.cs)と同じ部品で組み立てる。
    /// どれもステージの原点(0,0,0)を基準に、スタートから +Z 方向へ進む作り。
    /// </summary>
    public static partial class Stages
    {
        public static readonly Color CrackCol = new Color(0.30f, 0.24f, 0.20f);
        public static readonly Color MetalCol = new Color(0.36f, 0.39f, 0.44f);
        public static readonly Color IceFloorCol = new Color(0.70f, 0.86f, 0.95f);
        public static readonly Color GrateCol = new Color(0.22f, 0.22f, 0.25f);
        public static readonly Color MarkCol = new Color(0.30f, 0.90f, 1.00f);

        static StageDef BuildExtra(Gem g, int n)
        {
            switch (g)
            {
                case Gem.Ruby: return n == 4 ? Ruby4() : n == 5 ? Ruby5() : n == 6 ? Ruby6() : Ruby7();
                case Gem.Sapphire: return n == 4 ? Sapphire4() : n == 5 ? Sapphire5() : n == 6 ? Sapphire6() : Sapphire7();
                case Gem.Emerald: return n == 4 ? Emerald4() : n == 5 ? Emerald5() : n == 6 ? Emerald6() : Emerald7();
                case Gem.Garnet: return n == 4 ? Garnet4() : n == 5 ? Garnet5() : n == 6 ? Garnet6() : Garnet7();
                case Gem.Topaz: return n == 4 ? Topaz4() : n == 5 ? Topaz5() : n == 6 ? Topaz6() : Topaz7();
                case Gem.Amethyst: return n == 4 ? Amethyst4() : n == 5 ? Amethyst5() : n == 6 ? Amethyst6() : Amethyst7();
                case Gem.Diamond: return n == 4 ? Diamond4() : n == 5 ? Diamond5() : n == 6 ? Diamond6() : Diamond7();
                case Gem.Onyx: return n == 4 ? Onyx4() : n == 5 ? Onyx5() : n == 6 ? Onyx6() : Onyx7();
                case Gem.Pearl: return n == 4 ? Pearl4() : n == 5 ? Pearl5() : n == 6 ? Pearl6() : Pearl7();
                default: return n == 4 ? Opal4() : n == 5 ? Opal5() : n == 6 ? Opal6() : Opal7();
            }
        }

        // ================================================================ 追加の部品ヘルパー
        /// <summary>高台・岸など、中まで詰まった床(上面 = top、下面 = y0)。</summary>
        static GameObject Ledge(float x0, float x1, float z0, float z1, float top, float y0 = 0f)
            => Box("Ledge", new Vector3((x0 + x1) / 2f, (y0 + top) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, top - y0, z1 - z0), FloorCol);

        /// <summary>
        /// 天井まで届かない低い仕切り(車止め・越える壁・くぼみの壁)。名前が Wall ではないので、
        /// ダンジョンの飾りで天井までふさがれない。
        /// </summary>
        static GameObject Barrier(float x0, float x1, float z0, float z1, float y1, float y0 = 0f)
            => Box("Barrier", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), WallCol);

        /// <summary>四方を囲む壁(下端 y0 から)。</summary>
        static void EncloseFrom(float x0, float x1, float z0, float z1, float h, float y0)
        {
            Wall(x0 - 1f, x0, z0 - 1f, z1 + 1f, h, y0);
            Wall(x1, x1 + 1f, z0 - 1f, z1 + 1f, h, y0);
            Wall(x0, x1, z0 - 1f, z0, h, y0);
            Wall(x0, x1, z1, z1 + 1f, h, y0);
        }

        /// <summary>触れるとやり直しになる見えない範囲。</summary>
        static void KillVolume(float x0, float x1, float z0, float z1, float y0, float y1, string message = "落ちてしまった…")
        {
            var g = new GameObject("KillZone");
            g.transform.SetParent(root, false);
            g.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var c = g.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            g.AddComponent<KillZone>().message = message;
        }

        /// <summary>奈落。底(上面 = -depth)と、落ちたらやり直しになる範囲。</summary>
        static void Pit(float x0, float x1, float z0, float z1, float depth = 8f)
        {
            Floor(x0, x1, z0, z1, -depth);
            KillVolume(x0, x1, z0, z1, -depth + 0.3f, -1.6f);
        }

        static void PointLight(Vector3 pos, float range, float intensity, Color color)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
        }

        /// <summary>送風機(エメラルドを塗る台)。風は台の上向き(rot で傾ける)。</summary>
        static Paintable Fan(Vector3 pos, Vector3 size, Vector3 rot, float length, Gem initial = Gem.None, float accel = 32f)
        {
            var p = Block(pos, size, initial);
            p.name = "Fan";
            p.transform.rotation = Quaternion.Euler(rot);
            p.windLength = length;
            p.windAccel = accel;
            return p;
        }

        static PowerSource Gen(Vector3 pos, Vector3 size)
        {
            var g = Box("Generator", pos, size, GeneratorCol);
            Mat.SetEmission(g.GetComponent<Renderer>().sharedMaterial, new Color(1f, 0.8f, 0.1f) * 1.5f);
            return g.AddComponent<PowerSource>();
        }

        static PowerReceiver Receiver(Vector3 pos, Vector3 size)
            => Box("Receiver", pos, size, ReceiverCol).AddComponent<PowerReceiver>();

        /// <summary>浄化に使う玉(支柱の上)。postBottom は支柱の下端の高さ。</summary>
        static Paintable Orb(Vector3 pos, float radius, float postBottom)
        {
            float top = pos.y - 0.5f;
            if (top - postBottom > 0.05f)
                Box("OrbPost", new Vector3(pos.x, (top + postBottom) / 2f, pos.z), new Vector3(0.7f, top - postBottom, 0.7f), WallCol);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(root, false);
            orb.transform.position = pos;
            orb.GetComponent<Renderer>().sharedMaterial = MatFor(GemData.Colorless);
            var p = Paint(orb);
            p.pearlRadius = radius;
            return p;
        }

        static GameObject Glass(Vector3 center, Vector3 size)
        {
            var g = Box("Glass", center, size, GlassCol);
            g.AddComponent<BeamThrough>();
            return g;
        }

        static GameObject Pillar(float x, float z, float h = 2f)
            => Box("Pillar", new Vector3(x, h / 2f, z), new Vector3(1f, h, 1f), WallCol);

        /// <summary>凍らせると滑る箱(IceSlider 付き)。</summary>
        static Paintable SlideCrate(Vector3 center, float size, bool heavyUntilFrozen)
        {
            var p = Crate(center, size);
            p.slideWhenFrozen = heavyUntilFrozen;
            var s = p.gameObject.AddComponent<IceSlider>();
            s.pushOnlyWhenSliding = heavyUntilFrozen;
            return p;
        }

        /// <summary>色を塗れない、重い鉄の箱(押せるが、引き寄せや風には動く)。</summary>
        static Rigidbody MetalCrate(Vector3 center, float size, float mass)
        {
            var g = Box("MetalCrate", center, Vector3.one * size, MetalCol);
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 1.5f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return rb;
        }

        /// <summary>A から B へ傾いた板(坂)。上面が A・B を通る。</summary>
        static GameObject SlopeBox(string name, float x0, float x1, float yA, float zA, float yB, float zB, float thick, Color col)
        {
            var a = new Vector3((x0 + x1) / 2f, yA, zA);
            var b = new Vector3((x0 + x1) / 2f, yB, zB);
            Vector3 f = b - a;
            float len = f.magnitude;
            Quaternion q = Quaternion.LookRotation(f / len, Vector3.up);
            Vector3 n = q * Vector3.up;
            var g = Box(name, (a + b) / 2f - n * (thick / 2f), new Vector3(x1 - x0, thick, len), col);
            g.transform.rotation = q;
            return g;
        }

        static void SetParentKeep(Component c, Transform parent) => c.transform.SetParent(parent, true);
        static void SetParentKeep(GameObject g, Transform parent) => g.transform.SetParent(parent, true);

        static Transform Pivot(string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.position = pos;
            return t;
        }

        // ================================================================ ルビー【燃焼】
        static StageDef Ruby4()
        {
            // 上の階: スタートの小部屋。床は氷が3枚あるだけ
            Ledge(-5, 5, -1, 3.1f, 4f);
            float[] xs = { -3.4f, 0f, 3.4f };
            foreach (float x in xs) Meltable("IceFloor", new Vector3(x, 3.8f, 4.6f), new Vector3(3f, 0.4f, 3f), IceCol);
            Barrier(-1.9f, -1.5f, 3.1f, 6.1f, 4f, -3f);
            Barrier(1.5f, 1.9f, 3.1f, 6.1f, 4f, -3f);
            // 奥の棚とブロック(それぞれ目の前の氷だけを溶かす)
            Ledge(-5, 1.9f, 6.1f, 7.1f, 4f, -3f);
            Ledge(1.9f, 5, 6.1f, 7.1f, 4f, 3.6f);
            foreach (float x in xs) Block(new Vector3(x, 4.5f, 6.6f), Vector3.one);
            Wall(-5, 1.9f, 7.1f, 14, 8f);
            Wall(1.9f, 5, 7.1f, 8.1f, 8f, 4f);
            // 下の階: 左と中は水。右だけがゴールへの通路
            Water(-5, 1.5f, 3.1f, 6.1f);
            Floor(1.9f, 5, 3.1f, 14);
            Floor(-5, 5, 14, 22);
            EncloseFrom(-5, 5, -1, 22, 8f, -3f);
            Goal(new Vector3(0, 1, 19.5f), Gem.Ruby);
            return new StageDef
            {
                title = "氷の床を溶かして下の階へ",
                hint = "床は氷が3枚だけ。奥のブロックを燃やすと目の前の氷が溶ける。\n氷は透けている。下に何があるかよく見て、正しい1枚を選ぼう。",
                spawn = new Vector3(0, 4.05f, 0.5f),
            };
        }

        static StageDef Ruby5()
        {
            Floor(-6, 6, -1, 20);
            Wall(-7, -6, -2, 3, 9);
            Wall(-7, -6, 6, 21, 9);
            Wall(-7, -6, 3, 6, 9, 4);
            Wall(6, 7, -2, 21, 9);
            Wall(-6, 6, -2, -1, 9);
            Wall(-6, 6, 20, 21, 9);

            // 正面の高台と、氷のように滑る坂
            Ledge(-2, 2, 6, 8, 3f);
            SlopeBox("Slope", -2, 2, 3f, 8f, 0f, 15f, 0.5f, FloorCol).AddComponent<Slippery>();

            // 氷づけの玉(氷が溶けると、坂の上から転がり出す)
            Vector3 ballPos = new Vector3(0, 3.45f, 8.3f);
            var ice = Meltable("IceShell", ballPos, Vector3.one * 1.5f, IceCol);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Boulder";
            ball.transform.SetParent(root, false);
            ball.transform.position = ballPos;
            ball.GetComponent<Renderer>().sharedMaterial = MatFor(MetalCol);
            var rb = ball.AddComponent<Rigidbody>();
            rb.mass = 2f;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 1.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ball.AddComponent<FrozenIn>().shell = ice;
            Block(new Vector3(0, 3.5f, 6.8f), Vector3.one);

            var plate = Plate(new Vector3(0, 0, 17.3f), 2f, false);
            Barrier(-2, 2, 18.6f, 19.4f, 1.2f);
            MakeDoor(new Vector3(-6.5f, 2f, 4.5f), new Vector3(1f, 4f, 3f), plate);

            Floor(-14, -7, 0, 10);
            Wall(-15, -14, -1, 11, 5);
            Wall(-14, -7, -1, 0, 5);
            Wall(-14, -7, 10, 11, 5);
            Goal(new Vector3(-10.5f, 1, 5), Gem.Ruby);
            return new StageDef
            {
                title = "氷づけの玉",
                hint = "高台の玉は氷づけで動かない。氷の横のブロックを燃やすと…？\n玉が坂を転がってスイッチを押すと、左の扉が開く。",
            };
        }

        static StageDef Ruby6()
        {
            Floor(-4, 4, -1, 6);
            Pit(-4, 4, 6, 20);
            for (int i = 0; i < 7; i++)
                Meltable("WoodBridge", new Vector3(0, -0.2f, 7 + 2 * i), new Vector3(2f, 0.4f, 2f), WoodCol).GetComponent<Meltable>().spreadRadius = 0.6f;
            Floor(-4, 4, 20, 24);
            Meltable("WoodWall", new Vector3(0, 2, 24.3f), new Vector3(8, 4, 0.6f), WoodCol).GetComponent<Meltable>().spreadRadius = 4.3f;
            Block(new Vector3(3f, 0.5f, 23.3f), Vector3.one);
            Floor(-4, 4, 24.6f, 31);
            EncloseFrom(-4, 4, -1, 31, 5f, -8f);
            Goal(new Vector3(0, 1, 28.5f), Gem.Ruby);
            return new StageDef
            {
                title = "燃え落ちる木の橋",
                hint = "木の壁が燃えると、火は木の橋にも燃え移る。\n燃やすのは、どこに立ってから？(失敗したら R でやり直し)",
            };
        }

        static StageDef Ruby7()
        {
            Floor(-9, 13, -1, 29);
            EncloseFrom(-9, 13, -1, 29, 3.5f, 0f);
            // 曲がりくねった通路(通路以外を壁で埋める)
            Wall(-9, -4, -1, 19, 3.5f);
            Wall(4, 13, -1, 3, 3.5f);
            Wall(-4, -2, 4, 19, 3.5f);
            Wall(2, 4, 4, 8, 3.5f);
            Wall(4, 5, 3, 8, 3.5f);
            Wall(8, 13, 3, 8, 3.5f);
            Wall(-2, 9, 12, 22, 3.5f);
            Wall(-3, -2, 19, 22, 3.5f);
            Wall(-3, 13, 26, 29, 3.5f);
            // 通路をふさぐ氷
            Meltable("IceWall", new Vector3(4.3f, 1.75f, 10), new Vector3(0.6f, 3.5f, 4f), IceCol);
            Meltable("IceWall", new Vector3(11, 1.75f, 16.3f), new Vector3(4f, 3.5f, 0.6f), IceCol);
            Meltable("IceWall", new Vector3(3.3f, 1.75f, 24), new Vector3(0.6f, 3.5f, 4f), IceCol);

            Crate(new Vector3(0, 0.5f, 2.5f), 1f);
            PointLight(new Vector3(0, 3f, 1.5f), 8f, 1.6f, new Color(1f, 0.85f, 0.7f));
            Goal(new Vector3(-6, 1, 25), Gem.Ruby);
            return new StageDef
            {
                title = "灯りを運ぶ",
                hint = "この先は真っ暗。ルビーを塗った箱は燃えて周りを照らし、氷も溶かす。\n箱を押して、照らしながらゴールまで運ぼう。",
                spawn = new Vector3(0, 0.05f, 0.5f),
                dark = true,
            };
        }

        // ================================================================ サファイア【凍結】
        static StageDef Sapphire4()
        {
            Floor(-7, 7, -1, 2);
            Box("IceFloor", new Vector3(0, -0.5f, 12), new Vector3(14, 1, 20), IceFloorCol);
            Floor(-7, 7, 2, 22, -1f); // 氷の下に隠れた床(ダンジョンの飾りで天井を張るため)
            Wall(-8, -7, -2, 23, 5);
            Wall(7, 8, -2, 23, 5);
            Wall(-7, 7, -2, -1, 5);
            Wall(-7, -1.5f, 22, 23, 5);
            Wall(1.5f, 7, 22, 23, 5);
            Wall(-1.5f, 1.5f, 22, 23, 5, 4);

            SlideCrate(new Vector3(-4, 0.5f, 4), 1f, true);
            SlideCrate(new Vector3(2, 0.5f, 9), 1f, true);
            Pillar(-4, 17.5f);
            Pillar(5.5f, 16.5f);
            Pillar(0, 11);
            Pillar(3.5f, 5);
            Pillar(-1, 20);
            Pillar(6, 9);
            Pillar(-6, 13);
            var plate = Plate(new Vector3(4.5f, 0, 16.5f), 1.6f, false);
            MakeDoor(new Vector3(0, 2, 22.5f), new Vector3(3, 4, 1), plate);

            Floor(-4, 4, 23, 29);
            Wall(-5, -4, 23, 30, 5);
            Wall(4, 5, 23, 30, 5);
            Wall(-4, 4, 29, 30, 5);
            Goal(new Vector3(0, 1, 26.5f), Gem.Sapphire);
            return new StageDef
            {
                title = "氷すべり",
                hint = "石の箱は重くて押せない。サファイアで凍らせると、押すと止まるまで滑る。\n柱に当てて止めながら、奥のスイッチの上まで滑らせよう。",
            };
        }

        static StageDef Sapphire5()
        {
            Floor(-6, 6, -1, 12);
            Ledge(-6, 6, 12, 18, 3.2f);
            Enclose(-6, 6, -1, 18, 9);

            var a = Block(new Vector3(-1.5f, 0.75f, 8f), new Vector3(2.5f, 0.5f, 2.5f));
            a.name = "MovingFloor";
            var ma = a.gameObject.AddComponent<Mover>();
            ma.a = new Vector3(-1.5f, -0.05f, 8f);
            ma.b = new Vector3(-1.5f, 2.15f, 8f);
            ma.speed = 0.9f;
            var b = Block(new Vector3(1.5f, 2.7f, 10.6f), new Vector3(2.5f, 0.5f, 2.5f));
            b.name = "MovingFloor";
            var mb = b.gameObject.AddComponent<Mover>();
            mb.a = new Vector3(1.5f, 1.15f, 10.6f);
            mb.b = new Vector3(1.5f, 3.75f, 10.6f);
            mb.speed = 0.9f;
            // 止めるとちょうど良い高さの目印
            Box("Mark", new Vector3(-5.97f, 1.1f, 8f), new Vector3(0.06f, 0.08f, 2.5f), MarkCol, 0f, false);
            Box("Mark", new Vector3(5.97f, 2.3f, 10.6f), new Vector3(0.06f, 0.08f, 2.5f), MarkCol, 0f, false);

            Goal(new Vector3(0, 4.2f, 15.5f), Gem.Sapphire);
            return new StageDef
            {
                title = "動く床を2台止める",
                hint = "上下に動く床を凍らせて止め、階段にして高台へ。\n壁の青い線が、ちょうど良い高さの目印。止めすぎたら脱色して動かし直そう。",
            };
        }

        static StageDef Sapphire6()
        {
            Floor(-3, 3, -1, 8.2f);
            Floor(-3, 3, 8.2f, 11.8f, -0.7f);
            Floor(-3, 3, 11.8f, 13.4f);
            Ledge(-3, 3, 13.4f, 24, 4.6f);
            EncloseFrom(-3, 3, -1, 24, 9f, -0.7f);

            var bar = Block(new Vector3(0, 2.9f, 10), new Vector3(5.6f, 0.6f, 6.6f));
            bar.name = "Bar";
            bar.transform.rotation = Quaternion.Euler(80f, 0f, 0f);
            var rot = bar.gameObject.AddComponent<Rotator>();
            rot.axis = Vector3.right;
            rot.degreesPerSecond = 15f;

            Goal(new Vector3(0, 5.6f, 20), Gem.Sapphire);
            return new StageDef
            {
                title = "回る障害物を止める",
                hint = "通路で長い棒が回り続けている。凍らせると、その角度で止まる。\n手前が低く奥が高い坂の角度で止めれば、高台への足場になる。",
            };
        }

        static StageDef Sapphire7()
        {
            Floor(-6, 6, -1, 5);
            Floor(-6, -1.5f, 5, 26);
            Floor(1.5f, 6, 5, 26);
            Box("Curb", new Vector3(-1.65f, 0.15f, 12.5f), new Vector3(0.3f, 0.3f, 15f), FloorCol);
            Box("Curb", new Vector3(1.65f, 0.15f, 12.5f), new Vector3(0.3f, 0.3f, 15f), FloorCol);
            Water(-1.5f, 1.5f, 5, 20).freezeWhole = true;
            Floor(-1.5f, 1.5f, 20, 23);
            Wall(-2, -1.5f, 20, 24, 5);
            Wall(1.5f, 2, 20, 24, 5);
            Wall(-1.5f, 1.5f, 23, 24, 5);
            Box("Grate", new Vector3(0, 3.05f, 20.25f), new Vector3(3, 3.9f, 0.3f), GrateCol);
            var plate = Plate(new Vector3(0, 0, 21.8f), 1.6f, false);

            SlideCrate(new Vector3(0, 0.5f, 3.2f), 1f, false);
            Block(new Vector3(2.6f, 0.5f, 5.6f), Vector3.one);

            Wall(-7, -6, -2, 34, 5);
            Wall(6, 7, -2, 34, 5);
            Wall(-6, 6, -2, -1, 5);
            Wall(-6, 3, 26, 27, 5);
            Wall(3, 6, 26, 27, 5, 4);
            Wall(-6, 6, 33, 34, 5);
            MakeDoor(new Vector3(4.5f, 2, 26.5f), new Vector3(3, 4, 1), plate);
            Floor(-6, 6, 27, 33);
            Goal(new Vector3(4.5f, 1, 30), Gem.Sapphire);
            return new StageDef
            {
                title = "凍った水路",
                hint = "スイッチは水路の向こう、鉄格子の奥。箱を水に落とすと沈んでしまう。\n水路を凍らせてから箱を押し出せば、氷の上を滑っていく。",
            };
        }

        // ================================================================ エメラルド【風】
        static StageDef Emerald4()
        {
            Floor(-6, 6, -1, 6);
            Pit(-6, 6, 6, 11.5f);
            Floor(-6, 6, 11.5f, 21, -1.5f);
            EncloseFrom(-6, 6, -1, 21, 7f, -8f);

            Fan(new Vector3(-3, 1.0f, 0.8f), new Vector3(2, 0.4f, 2.5f), new Vector3(90, 0, 0), 14f);
            var crate = Crate(new Vector3(-3, 0.4f, 2.4f), 0.8f);
            crate.GetComponent<Rigidbody>().linearDamping = 0.3f;
            var plate = Plate(new Vector3(-3, -1.5f, 15), 2f, false);
            Barrier(-6, 0, 15.6f, 16.4f, 0f, -1.5f); // 箱がスイッチの上で止まるように

            // スイッチで下りてくる橋(手前の岸から向こう岸へ、ゆるい下り坂)
            var bridge = SlopeBox("Bridge", 1, 4, 6f, 6f, 4.5f, 11.5f, 0.4f, WoodCol);
            var d = bridge.AddComponent<Door>();
            d.activators.Add(plate);
            d.openOffset = new Vector3(0, -6f, 0);

            Goal(new Vector3(2.5f, -0.5f, 18), Gem.Emerald);
            return new StageDef
            {
                title = "横風で箱を運ぶ",
                hint = "送風機は横向き。前の箱に風を当てて、谷の向こうのスイッチまで飛ばそう。\nスイッチが押されると橋が下りてくる。風の前には立たないこと。",
            };
        }

        static StageDef Emerald5()
        {
            Floor(-5, 5, -1, 8);
            Pit(-5, 5, 8, 18);
            Floor(-5, 5, 18, 30);
            EncloseFrom(-5, 5, -1, 30, 12f, -8f);

            Fan(new Vector3(0, 0.25f, 6.5f), new Vector3(2, 0.5f, 2), Vector3.zero, 9f);
            Wall(-1.5f, 1.5f, 4.3f, 5.1f, 11.5f, 4.5f);
            Fan(new Vector3(0, 8f, 5.35f), new Vector3(3, 0.5f, 6), new Vector3(90, 0, 0), 14f, Gem.None, 30f);

            Goal(new Vector3(0, 1, 26), Gem.Emerald);
            return new StageDef
            {
                title = "風に乗って谷越え",
                hint = "谷の手前に上向きの送風機、その上の空中に横向きの送風機がある。\n両方に塗って、上がってから横風に流されて向こう岸へ。",
            };
        }

        static StageDef Emerald6()
        {
            Floor(-6, 6, -1, 18);
            Wall(-7, -6, -2, 19, 5);
            Wall(6, 7, -2, 19, 5);
            Wall(-6, 6, -2, -1, 5);
            Wall(-6, -1.5f, 18, 19, 5);
            Wall(1.5f, 6, 18, 19, 5);
            Wall(-1.5f, 1.5f, 18, 19, 5, 4);

            var plate = Plate(new Vector3(2, 0, 9), 1.6f, false);
            plate.countsBodies = false;
            plate.countsPlayer = true;
            plate.latch = true;
            var lid = Box("Lid", new Vector3(2, 0.65f, 9), new Vector3(2.2f, 1.3f, 2.2f), WoodCol);
            var rb = lid.AddComponent<Rigidbody>();
            rb.mass = 3f;
            rb.linearDamping = 0.5f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            lid.AddComponent<Unpushable>();
            Fan(new Vector3(-0.6f, 1.0f, 9), new Vector3(2, 0.5f, 2), new Vector3(0, 0, -90), 7f);
            MakeDoor(new Vector3(0, 2, 18.5f), new Vector3(3, 4, 1), plate);

            Floor(-4, 4, 19, 25);
            Wall(-5, -4, 19, 26, 5);
            Wall(4, 5, 19, 26, 5);
            Wall(-4, 4, 25, 26, 5);
            Goal(new Vector3(0, 1, 22.5f), Gem.Emerald);
            return new StageDef
            {
                title = "邪魔な物を吹き飛ばす",
                hint = "扉を開けるスイッチは、重い木のふたの下。ふたは押しても動かない。\n近くの送風機に塗って、ふたを吹き飛ばしてからスイッチを踏もう。",
            };
        }

        static StageDef Emerald7()
        {
            Floor(-6, 6, -1, 11.4f);
            Ledge(-6, 6, 11.4f, 16, 5f);
            Wall(-6, 6, 11.4f, 16, 12f, 7f);
            Enclose(-6, 6, -1, 16, 12);

            // 1段・2段・3段に積んだ箱。いちばん上の箱が送風機(風の柱のてっぺんでぴたりと浮く)
            float[] xs = { -2.2f, 0f, 2.2f };
            for (int s = 0; s < 3; s++)
            {
                int h = s + 1;
                for (int k = 0; k < h - 1; k++)
                    Box("StackCrate", new Vector3(xs[s], k + 0.5f, 10.4f), new Vector3(1.6f, 1, 1.6f), WoodCol);
                var fan = Block(new Vector3(xs[s], h - 0.5f, 10.4f), new Vector3(1.6f, 1, 1.6f));
                fan.name = "Fan";
                fan.windLength = 4f;
                fan.hover = true;
            }

            Goal(new Vector3(0, 6, 14), Gem.Emerald);
            return new StageDef
            {
                title = "高さを選ぶ",
                hint = "積んだ箱のてっぺんに塗ると、風の柱の上でぴたりと浮く。浮く高さは箱の段数しだい。\n奥の棚にちょうど入れる高さはどれ？",
            };
        }

        // ================================================================ ガーネット【重化】
        static StageDef Garnet4()
        {
            Floor(-5, 5, -1, 8);
            Floor(-5, -1, 8, 10);
            Floor(1, 5, 8, 10);
            Floor(-5, 5, 10, 14);
            Box("CrackedFloor", new Vector3(0, -0.5f, 9), new Vector3(2, 1, 2), CrackCol).AddComponent<CrackedFloor>();
            Floor(-5, 5, -1, 24, -5f);
            Wall(-5, 5, 14, 24, 4f, -1f);
            EncloseFrom(-5, 5, -1, 24, 4f, -5f);
            Crate(new Vector3(0, 0.6f, 4), 1.2f);
            Goal(new Vector3(0, -4, 21), Gem.Garnet);
            return new StageDef
            {
                title = "ひびの床を割る",
                hint = "床の一部にひびが入っている。とても重い物が乗れば割れそうだ。\n箱をひびの上まで押してから、重くしよう。",
            };
        }

        static StageDef Garnet5()
        {
            Floor(-5, 5, -1, 5);
            Water(-5, 5, 5, 21);
            Floor(-5, 5, 21, 28);
            EncloseFrom(-5, 5, -1, 28, 5f, -3f);
            foreach (float z in new[] { 8f, 12.5f, 17f })
            {
                var f = Block(new Vector3(0, 0.9f, z), new Vector3(2, 2, 2));
                f.name = "Floater";
                var fl = f.gameObject.AddComponent<Floater>();
                fl.floatY = 0.9f;
                fl.sunkY = -0.95f;
                Box("FanPost", new Vector3(0, -2.45f, z), new Vector3(0.8f, 1.1f, 0.8f), WallCol);
            }
            Goal(new Vector3(0, 1, 25), Gem.Garnet);
            return new StageDef
            {
                title = "沈む足場",
                hint = "深い水場に箱が浮いている。高く浮いていて乗れない。\n重くすると沈んで、水面すれすれの足場になる。",
            };
        }

        static StageDef Garnet6()
        {
            Floor(-4, 4, -1, 15.8f);
            Ledge(-4, 4, 15.8f, 26, 4.4f);
            Enclose(-4, 4, -1, 26, 9);
            Box("FanPost", new Vector3(0, 1.0f, 11), new Vector3(0.6f, 2.0f, 0.6f), WallCol);

            var pivot = Pivot("Seesaw", new Vector3(0, 2.3f, 11));
            var plank = Box("Plank", new Vector3(0, 2.3f, 11), new Vector3(3, 0.3f, 10), WoodCol);
            SetParentKeep(plank, pivot);
            // 背の高い重り(下から見上げても板に隠れずに塗れる)。片側に寄せて、横を歩いて登れるようにする
            var weight = Block(new Vector3(-0.85f, 2.3f + 0.15f + 1.2f, 11 - 4.2f), new Vector3(1.2f, 2.4f, 1.2f));
            SetParentKeep(weight, pivot);
            var ss = pivot.gameObject.AddComponent<Seesaw>();
            ss.weight = weight;
            ss.restAngle = 25f;
            ss.heavyAngle = -25f;
            pivot.localRotation = Quaternion.Euler(25f, 0f, 0f);

            Goal(new Vector3(0, 5.4f, 21), Gem.Garnet);
            return new StageDef
            {
                title = "シーソー",
                hint = "大きなシーソーの高い側に箱が乗っている。\n箱を重くすると反対側が持ち上がって、高台への坂になる。",
            };
        }

        static StageDef Garnet7()
        {
            Floor(-4, 4, -1, 4);
            SlopeBox("Slope", -4, 4, 0f, 4f, 4.39f, 16.06f, 0.5f, FloorCol).AddComponent<Slippery>();
            Ledge(-4, 4, 16.06f, 20, 4.39f);
            Wall(-4, -1.5f, 20, 21, 8.4f, 4.39f);
            Wall(1.5f, 4, 20, 21, 8.4f, 4.39f);
            Ledge(-4, 4, 21, 27, 4.39f);
            Enclose(-4, 4, -1, 27, 8.4f);

            // 坂の途中のスイッチ
            Vector3 f = new Vector3(0, Mathf.Sin(20f * Mathf.Deg2Rad), Mathf.Cos(20f * Mathf.Deg2Rad));
            var plate = Plate(new Vector3(0, 0, 4) + f * 6.4f, 2f, false);
            plate.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);
            MakeDoor(new Vector3(0, 6.39f, 20.5f), new Vector3(3, 4, 1), plate);

            Crate(new Vector3(0, 0.5f, 2.5f), 1f);
            Goal(new Vector3(0, 5.4f, 24), Gem.Garnet);
            return new StageDef
            {
                title = "押してから重くする",
                hint = "坂はつるつるで、箱は手を離すと滑り落ちてしまう。\n坂の途中のスイッチまで押し上げてから、重くして止めよう。",
            };
        }

        // ================================================================ トパーズ【通電】
        static StageDef Topaz4()
        {
            Floor(-6, 6, -1, 24);
            Enclose(-6, 6, -1, 24, 4);
            Wall(-6, -1.5f, 8, 9, 4);
            Wall(1.5f, 6, 8, 9, 4);
            Wall(-6, -1.5f, 16, 17, 4);
            Wall(1.5f, 6, 16, 17, 4);

            Gen(new Vector3(5.5f, 1, 0.5f), new Vector3(1, 2, 1));
            foreach (float z in new[] { 2f, 4f, 6f }) Block(new Vector3(5.5f, 0.5f, z), new Vector3(1, 1, 2));
            var rec = Receiver(new Vector3(5.5f, 1, 7.5f), new Vector3(1, 2, 1));
            MakeDoor(new Vector3(0, 2, 8.5f), new Vector3(3, 4, 1), rec);
            MakeDoor(new Vector3(0, 2, 16.5f), new Vector3(3, 4, 1)).inverted.Add(rec);

            Goal(new Vector3(0, 1, 21), Gem.Topaz);
            return new StageDef
            {
                title = "開く扉と閉まる扉",
                hint = "電気が通ると、1枚目の扉は開いて2枚目は閉まる。\n1枚目を抜けてから、ブロックを脱色して電気を切ろう。",
            };
        }

        static StageDef Topaz5()
        {
            Floor(-7, 7, -1, 20);
            Enclose(-7, 7, -1, 20, 4);
            Wall(-7, -1.5f, 12, 13, 4);
            Wall(1.5f, 7, 12, 13, 4);

            Gen(new Vector3(-6, 1, 4), new Vector3(1, 2, 1));
            Block(new Vector3(-4.5f, 0.5f, 4), new Vector3(2, 1, 1));
            Block(new Vector3(4.5f, 0.5f, 4), new Vector3(2, 1, 1));
            var rec = Receiver(new Vector3(6, 1, 4), new Vector3(1, 2, 1));

            // 発電機と受電器の間を横切る台車。上のブロックが列にそろった瞬間だけつながる
            var cart = Pivot("Cart", new Vector3(0, 0, 0.5f));
            var slab = Box("CartBase", new Vector3(0, 0.15f, 0.5f), new Vector3(6.8f, 0.3f, 1.6f), MetalCol);
            SetParentKeep(slab, cart);
            var blk = Block(new Vector3(0, 0.8f, 0.5f), new Vector3(7.2f, 1, 1)); // 左右のブロックに少し重なる長さ
            SetParentKeep(blk, cart);
            var mv = cart.gameObject.AddComponent<Mover>();
            mv.a = new Vector3(0, 0, 0.5f);
            mv.b = new Vector3(0, 0, 7.5f);
            mv.speed = 2f;

            var door = MakeDoor(new Vector3(0, 2, 12.5f), new Vector3(3, 4, 1), rec);
            door.holdTime = 2.5f;
            Goal(new Vector3(0, 1, 16.5f), Gem.Topaz);
            return new StageDef
            {
                title = "つながる瞬間",
                hint = "発電機と受電器の間を台車が往復している。ブロックが一列にそろった瞬間だけ扉が開く。\n開いている間に駆け抜けよう。",
                spawn = new Vector3(0, 0.05f, 10f),
                spawnYaw = 180f,
            };
        }

        static StageDef Topaz6()
        {
            Floor(-4, 4, -1, 22);
            Floor(4, 9, -1, 18);
            Wall(-5, -4, -2, 23, 4);
            Wall(9, 10, -2, 19, 4);
            Wall(-4, 9, -2, -1, 4);
            Wall(4.1f, 9, 18, 19, 4);
            Wall(4.1f, 5, 18, 23, 4);
            Wall(-4, 4, 22, 23, 4);
            Glass(new Vector3(4, 2, 8.5f), new Vector3(0.2f, 4, 19));
            Wall(-4, -1.5f, 8, 9, 4);
            Wall(1.5f, 3.9f, 8, 9, 4);
            Wall(-4, -1.5f, 16, 17, 4);
            Wall(1.5f, 3.9f, 16, 17, 4);

            // 発電機は1枚目と2枚目の扉の間の向かい。手前側の列(1枚目の扉)はスタートの部屋からも
            // 扉の間の部屋からも見え、奥側の列(2枚目の扉)は扉の間の部屋から見える
            Gen(new Vector3(6.5f, 1, 12), new Vector3(1, 2, 1));
            Block(new Vector3(6.5f, 0.5f, 10.5f), new Vector3(1, 1, 2));
            Block(new Vector3(6.5f, 0.5f, 8.5f), new Vector3(1, 1, 2));
            var left = Receiver(new Vector3(6.5f, 1, 7), new Vector3(1, 2, 1));
            Block(new Vector3(6.5f, 0.5f, 13.5f), new Vector3(1, 1, 2));
            Block(new Vector3(6.5f, 0.5f, 15.5f), new Vector3(1, 1, 2));
            var right = Receiver(new Vector3(6.5f, 1, 17), new Vector3(1, 2, 1));

            MakeDoor(new Vector3(0, 2, 8.5f), new Vector3(3, 4, 1), left);
            MakeDoor(new Vector3(0, 2, 16.5f), new Vector3(3, 4, 1), right).inverted.Add(left);

            Goal(new Vector3(0, 1, 19.5f), Gem.Topaz);
            return new StageDef
            {
                title = "1台の発電機、2つの扉",
                hint = "ガラスの向こうの発電機から、手前側と奥側に受電器がある(ガラス越しに塗れる)。\n2枚目の扉は、手前側に電気が通っていると開かない。",
            };
        }

        static StageDef Topaz7()
        {
            Floor(-6, 6, -1, 6);
            Water(-6, 6, 6, 14).conductive = true;
            Floor(-6, 6, 14, 20);
            Wall(-7, -6, -2, 1, 4, -3);
            Wall(-7, -6, 4, 21, 4, -3);
            Wall(-7, -6, 1, 4, 0f, -3);
            Wall(6, 7, -2, 21, 4, -3);
            Wall(-6, 6, -2, -1, 4, -3);
            Wall(-6, 6, 20, 21, 4, -3);

            Gen(new Vector3(-3, -0.5f, 6.6f), new Vector3(1, 5, 1));
            var rec = Receiver(new Vector3(3, -0.5f, 13.4f), new Vector3(1, 5, 1));
            MakeDoor(new Vector3(-6.5f, 1.75f, 2.5f), new Vector3(1, 3.5f, 3), rec);
            Crate(new Vector3(0, 0.5f, 4), 1f);

            Floor(-12, -7, -1, 6);
            Wall(-13, -12, -2, 7, 4);
            Wall(-12, -7, -2, -1, 4);
            Wall(-12, -7, 6, 7, 4);
            Goal(new Vector3(-9.5f, 1, 2.5f), Gem.Topaz);
            return new StageDef
            {
                title = "水は電気を通す",
                hint = "発電機も受電器も水の中に立っている。水そのものは電気を通さないが…\nトパーズを塗った物を水に沈めると、水全体に電気が流れる。",
            };
        }

        // ================================================================ アメジスト【幻影】
        static StageDef Amethyst4()
        {
            Floor(-5, 5, -1, 4);
            SlopeBox("Slope", -5, 5, 0f, 4f, 1.0f, 11f, 0.5f, FloorCol).AddComponent<Slippery>();
            Ledge(-5, 5, 11, 13, 1.0f);
            Block(new Vector3(0, 2.2f, 12), new Vector3(10, 2.4f, 2)).name = "ThickWall";
            Ledge(-5, 5, 13, 20, 4.6f);
            Enclose(-5, 5, -1, 20, 8);
            Crate(new Vector3(0, 0.6f, 2.5f), 1.2f);
            Goal(new Vector3(0, 5.6f, 17), Gem.Amethyst);
            return new StageDef
            {
                title = "壁に押し込む",
                hint = "坂はつるつるで、箱は手を離すと滑り落ちる。壁を幻影にすると箱を押し込める。\n半分入れたところで脱色すれば、箱は壁に埋まって足場になる。",
            };
        }

        static StageDef Amethyst5()
        {
            Floor(-5, 5, -1, 6);
            Pit(-5, 5, 6, 10.5f, 9f);
            Ledge(-5, 5, 10.5f, 22, 1.0f, -9f);
            EncloseFrom(-5, 5, -1, 22, 9f, -9f);

            var tpl = Crate(new Vector3(0, 7f, 8.25f), 1.2f);
            tpl.name = "CrateTemplate";
            tpl.GetComponent<Rigidbody>().linearDamping = 3.5f;
            tpl.holdAfterPhantom = true;
            tpl.gameObject.SetActive(false);
            var drop = new GameObject("Dropper");
            drop.transform.SetParent(root, false);
            drop.transform.position = new Vector3(0, 7.4f, 8.25f);
            var dr = drop.AddComponent<Dropper>();
            dr.template = tpl.gameObject;
            dr.killY = -6f;
            Box("Hatch", new Vector3(0, 8.85f, 8.25f), new Vector3(2f, 0.3f, 2f), GrateCol, 0f, false);

            Goal(new Vector3(0, 2, 18), Gem.Amethyst);
            return new StageDef
            {
                title = "空中で止める",
                hint = "天井から箱がくり返し落ちてくる。幻影にすると空中で止まり、\n脱色するとその場で実体に戻って足場になる。ちょうど良い高さで止めよう。",
            };
        }

        static StageDef Amethyst6()
        {
            Floor(-6, 6, -1, 4);
            Pit(-6, 6, 4, 25, 9f);
            Ledge(-6, 6, 25, 30, 2.6f, -9f);
            EncloseFrom(-6, 6, -1, 30, 9f, -9f);
            Vector3[] floors =
            {
                new Vector3(0, 0.4f, 6.5f), new Vector3(2, 1.2f, 9.5f), new Vector3(-1, 2.0f, 12.5f),
                new Vector3(1.5f, 2.6f, 15.8f), new Vector3(-1.5f, 2.6f, 19), new Vector3(0.5f, 2.6f, 22.3f),
            };
            foreach (var f in floors)
                Block(new Vector3(f.x, f.y - 0.2f, f.z), new Vector3(2, 0.4f, 2), Gem.Amethyst).name = "PhantomFloor";
            // 実体に戻すと邪魔になる幻影(跳ぶ道をふさぐ壁・頭がつかえる天井)
            Block(new Vector3(0.65f, 4.3f, 14.2f), new Vector3(4.3f, 1.6f, 0.3f), Gem.Amethyst).name = "PhantomWall";
            Block(new Vector3(-1.5f, 4.3f, 19), new Vector3(2.2f, 0.3f, 2.2f), Gem.Amethyst).name = "PhantomCeiling";
            Goal(new Vector3(0, 3.6f, 27.5f), Gem.Amethyst);
            return new StageDef
            {
                title = "見えない床",
                hint = "谷に幻影の床が並んでいる。脱色して実体に戻しながら進もう。\nただし、戻すと道をふさぐ幻影もある。戻す物と順番をよく見て。",
            };
        }

        static StageDef Amethyst7()
        {
            Floor(-5, 5, -1, 18);
            Enclose(-5, 5, -1, 18, 5);
            Wall(-5, -1.5f, 12, 13, 5);
            Wall(1.5f, 5, 12, 13, 5);
            var plate = Plate(new Vector3(0, 0, 7), 2f, false);
            var weight = Crate(new Vector3(0, 0.8f, 7), 1.6f);
            weight.name = "Weight";
            weight.GetComponent<Rigidbody>().mass = 5f;
            weight.gameObject.AddComponent<Unpushable>();
            MakeDoor(new Vector3(0, 2.5f, 12.5f), new Vector3(3, 5, 1)).inverted.Add(plate);
            Goal(new Vector3(0, 1, 15.5f), Gem.Amethyst);
            return new StageDef
            {
                title = "逆スイッチ",
                hint = "このスイッチは、重りが乗っている間は扉を閉じたままにする。\n重りは重くて動かせない。…すり抜けさせれば？",
            };
        }

        // ================================================================ ダイヤ【光】
        static StageDef Diamond4()
        {
            Floor(-6, 6, -1, 5);
            Pit(-6, 6, 5, 25);
            Floor(-6, 6, 25, 30);
            EncloseFrom(-6, 6, -1, 30, 7f, -8f);
            Vector3[] steps =
            {
                new Vector3(-2, 0, 7.5f), new Vector3(1, 0.3f, 10.5f), new Vector3(3, 0.6f, 13.5f),
                new Vector3(0, 0.3f, 16.8f), new Vector3(-3, 0, 19.8f), new Vector3(-0.5f, 0, 22.8f),
            };
            foreach (var s in steps)
                Box("Step", new Vector3(s.x, s.y - 0.2f, s.z), new Vector3(1.8f, 0.4f, 1.8f), FloorCol).AddComponent<RevealByLight>().range = 8f;
            Block(new Vector3(0, 1.0f, 4), new Vector3(0.6f, 2, 0.6f)).name = "LightPillar";
            Box("FanPost", new Vector3(5, -3.5f, 17), new Vector3(0.8f, 9, 0.8f), WallCol);
            Block(new Vector3(5, 1.5f, 17), new Vector3(0.6f, 1, 0.6f)).name = "LightPillar";
            Box("FanPost", new Vector3(-5, -3.5f, 22), new Vector3(0.8f, 9, 0.8f), WallCol);
            Block(new Vector3(-5, 1.5f, 22), new Vector3(0.6f, 1, 0.6f)).name = "LightPillar";
            // 暗闇でも柱の場所がわかるよう、ほのかに照らしておく
            PointLight(new Vector3(5, 2.8f, 17), 2.5f, 0.8f, new Color(0.6f, 0.65f, 1f));
            PointLight(new Vector3(-5, 2.8f, 22), 2.5f, 0.8f, new Color(0.6f, 0.65f, 1f));
            PointLight(new Vector3(0, 3, 1), 6f, 1f, new Color(0.6f, 0.65f, 1f));
            Goal(new Vector3(0, 1, 27.5f), Gem.Diamond);
            return new StageDef
            {
                title = "光で見える足場",
                hint = "真っ暗な谷に、見えない足場が浮かんでいる。\nダイヤを塗った柱の光が届く範囲だけ足場が見える。",
                dark = true,
            };
        }

        static StageDef Diamond5()
        {
            Floor(-7, 7, -1, 23);
            Wall(-8, -7, -2, 24, 5);
            Wall(7, 8, -2, 24, 5);
            Wall(-7, 7, -2, -1, 5);
            Wall(-7, 7, 23, 24, 5);
            Wall(-7, -1.5f, 16, 17, 5);
            Wall(1.5f, 7, 16, 17, 5);

            var em = Box("LaserEmitter", new Vector3(-6.6f, 1.5f, 3), new Vector3(0.6f, 0.6f, 0.6f), EmitterCol, 90f);
            Mat.SetEmission(em.GetComponent<Renderer>().sharedMaterial, new Color(1f, 0.1f, 0.05f));
            em.AddComponent<LaserEmitter>();
            void Board(float x, float z, float rot)
            {
                var b = Block(new Vector3(x, 1.5f, z), new Vector3(0.2f, 2.4f, 1.8f), Gem.None, rot);
                b.name = "MirrorBoard";
                b.laserPass = true;
            }
            Board(-3, 3, -45);
            Board(3, 3, 45);
            Board(3, 7, 45);
            Board(3, 11, -45);
            Board(-3, 11, -45);
            var sensor = Box("LaserSensor", new Vector3(-3, 1.5f, 15.6f), new Vector3(1.2f, 1.2f, 0.6f), SensorCol);
            var ls = sensor.AddComponent<LaserSensor>();
            MakeDoor(new Vector3(0, 2.5f, 16.5f), new Vector3(3, 5, 1), ls);
            PointLight(new Vector3(0, 4, 6), 10f, 1.2f, new Color(0.6f, 0.65f, 1f));
            Goal(new Vector3(0, 1, 20), Gem.Diamond);
            return new StageDef
            {
                title = "3回反射",
                hint = "鏡板は光らせた時だけレーザーを反射する(光っていなければ素通り)。\n5枚のうち正しい3枚だけを光らせて、奥のセンサーへ導こう。",
                dark = true,
            };
        }

        static StageDef Diamond6()
        {
            Floor(-6, 6, -1, 18);
            Wall(-7, -6, -2, 15, 3.5f);
            Wall(6, 7, -2, 19, 3.5f);
            Wall(-6, 6, -2, -1, 3.5f);
            Wall(-7, 6, 18, 19, 3.5f);
            Wall(-6, 2, 8, 15, 3.5f);
            Wall(5, 6, 8, 18, 3.5f);
            var sensorObj = Box("LightSensor", new Vector3(-5.2f, 0.05f, 16.5f), new Vector3(1f, 0.1f, 1f), SensorCol, 0f, false);
            var sensor = sensorObj.AddComponent<LightSensor>();
            MakeDoor(new Vector3(-6.5f, 1.75f, 16.5f), new Vector3(1, 3.5f, 3), sensor);
            Crate(new Vector3(-4.5f, 0.5f, 6), 1f);
            PointLight(new Vector3(0, 2.5f, 1), 7f, 1.2f, new Color(0.6f, 0.65f, 1f));

            Floor(-13, -7, 13, 20);
            Wall(-14, -13, 12, 21, 3.5f);
            Wall(-13, -7, 12, 13, 3.5f);
            Wall(-13, -7, 20, 21, 3.5f);
            Wall(-7, -6, 19, 21, 3.5f);
            Goal(new Vector3(-10, 1, 16.5f), Gem.Diamond);
            return new StageDef
            {
                title = "光センサーの扉",
                hint = "通路の先の扉は、光を当てると開く。でも扉の前は真っ暗だ。\n箱にダイヤを塗って光らせ、扉の前まで押していこう。",
                dark = true,
            };
        }

        static StageDef Diamond7()
        {
            float[][] segs = { new[] { -1f, 8f }, new[] { 10f, 17f }, new[] { 19.5f, 26f }, new[] { 28f, 35f }, new[] { 37.5f, 50f } };
            foreach (var s in segs) Floor(-2, 2, s[0], s[1]);
            for (int i = 0; i < segs.Length - 1; i++) Pit(-2, 2, segs[i][1], segs[i + 1][0]);
            EncloseFrom(-2, 2, -1, 50, 3.5f, -8f);
            foreach (float z in new[] { 3f, 12.5f, 22f, 31f, 41f })
                Block(new Vector3(1.6f, 0.5f, z), new Vector3(0.5f, 1, 0.5f)).name = "LightStand";
            Goal(new Vector3(0, 1, 47.5f), Gem.Diamond);
            return new StageDef
            {
                title = "明かりの持ち替え",
                hint = "暗い通路には、ところどころ穴が開いている。ダイヤを塗れるのは1つだけ。\n前の台を脱色して次の台に塗り直しながら、明かりを先へ移そう。",
                dark = true,
                paintLimit = 1,
            };
        }

        // ================================================================ オニキス【引力】
        static StageDef Onyx4()
        {
            Ledge(-6, 6, -1, 8, 0f, -6f);
            Ledge(-6, 6, 15, 24, 0f, -6f);
            Floor(-6, 6, 8, 15, -6f);
            KillVolume(-6, 6, 8, 15, -5.6f, -2.2f);
            EncloseFrom(-6, 6, -1, 24, 8f, -6f);
            foreach (float z in new[] { 8.1f, 14.9f })
            {
                var b = Block(new Vector3(0, -0.4f, z), new Vector3(3, 1, 0.2f));
                b.name = "OnyxBoard";
                b.onyx3D = true;
                b.onyxAccel = 20f;
            }
            Crate(new Vector3(0, -5.3f, 11.5f), 1.4f);
            Goal(new Vector3(0, 1, 21), Gem.Onyx);
            return new StageDef
            {
                title = "両側から引く",
                hint = "谷の両岸の壁に板がある。オニキスを塗ると、谷底の箱を上下にも引き寄せる。\n両側から引っぱれば、箱は真ん中の空中で止まって足場になる。",
            };
        }

        static StageDef Onyx5()
        {
            Floor(-6, 6, -1, 10);
            Ledge(-1.25f, 1.25f, 10, 15, 0f, -2f);
            Floor(-1.25f, 1.25f, 15, 19.6f, -1.9f);
            // 向こう岸は 10cm だけ高く: 滑ってきた石の箱が縁に乗り上げず、壁に当たって穴に落ちる
            Ledge(-1.25f, 1.25f, 19.6f, 26, 0.1f, -2f);
            Wall(-7, -6, -2, 11, 4);
            Wall(6, 7, -2, 11, 4);
            Wall(-6, 6, -2, -1, 4);
            Wall(-6, -2.25f, 10, 11, 4);
            Wall(2.25f, 6, 10, 11, 4);
            Wall(-2.25f, -1.25f, 10, 26, 4, -2f);
            Wall(1.25f, 2.25f, 10, 26, 4, -2f);
            var board = Block(new Vector3(1.15f, 3f, 22), new Vector3(0.2f, 1.2f, 1.6f));
            board.name = "OnyxBoard";

            var g = Box("StoneCrate", new Vector3(0, 0.95f, 12.5f), new Vector3(2.3f, 1.9f, 4.4f), GemData.Colorless);
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = 2f;
            rb.linearDamping = 1.5f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            g.AddComponent<Unpushable>();
            Paint(g);

            Floor(-4, 4, 26, 32);
            Wall(-5, -4, 25, 33, 4);
            Wall(4, 5, 25, 33, 4);
            Wall(-4, 4, 32, 33, 4);
            Wall(-4, -2.25f, 25, 26, 4);
            Wall(2.25f, 4, 25, 26, 4);
            Goal(new Vector3(0, 1, 29), Gem.Onyx);
            return new StageDef
            {
                title = "穴を埋める",
                hint = "通路に大きな穴。石の箱は重くて押せない。\n穴の向こうの壁の板にオニキスを塗って、箱を引き寄せて穴に落とそう。",
            };
        }

        static StageDef Onyx6()
        {
            Ledge(-8, 8, -1, 4, 0f, -2.5f);
            Floor(-8, 8, 4, 20, -2.5f);
            KillVolume(-8, 8, 4, 20, -2.3f, -1.0f);
            Wall(-9, -8, -2, 21, 5, -2.5f);
            Wall(8, 9, -2, 0, 5, -2.5f);
            Wall(8, 9, 3, 21, 5, -2.5f);
            Wall(8, 9, 0, 3, 0f, -2.5f);
            Wall(8, 9, 0, 3, 5, 3.5f);
            Wall(-8, 8, -2, -1, 5, -2.5f);
            Wall(-8, 8, 20, 21, 5, -2.5f);

            var plates = new MonoBehaviour[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -4f : 4f;
                Barrier(x - 1.5f, x - 0.8f, 18.3f, 20, -1.3f, -2.5f);
                Barrier(x + 0.8f, x + 1.5f, 18.3f, 20, -1.3f, -2.5f);
                var p = Plate(new Vector3(x, -2.5f, 19.2f), 1.4f, false);
                p.minMass = 3f;
                plates[i] = p;
                var b = Block(new Vector3(x, -1.5f, 19.9f), new Vector3(1.6f, 1, 0.2f));
                b.name = "OnyxBoard";
                b.onyxRadius = 7.5f;
            }
            var w = Block(new Vector3(-7.9f, -1.5f, 12), new Vector3(0.2f, 1, 1.6f));
            w.name = "OnyxBoard";
            w.onyxRadius = 7.5f;

            // 右のくぼみのほぼ正面に置く(手前の仕切りの角に引っ掛からないように)
            MetalCrate(new Vector3(3, -2, 13), 1f, 4f);
            Crate(new Vector3(-3, -2, 15), 1f);
            Crate(new Vector3(-5, -2, 17), 1f);
            Crate(new Vector3(6, -2, 9), 1f);
            Crate(new Vector3(-6, -2, 9), 1f);

            var door = MakeDoor(new Vector3(8.5f, 1.75f, 1.5f), new Vector3(1, 3.5f, 3), plates);
            door.any = true;
            Floor(9, 15, -1, 5);
            Wall(15, 16, -2, 6, 4);
            Wall(9, 15, -2, -1, 4);
            Wall(9, 15, 5, 6, 4);
            Goal(new Vector3(12, 1, 2), Gem.Onyx);
            return new StageDef
            {
                title = "必要な物だけ寄せる",
                hint = "スイッチは重い鉄の箱にしか反応しない。奥のくぼみには箱が1つしか入らない。\nどの板に塗れば、鉄の箱だけを範囲に入れられる？(塗ると範囲が床に出る)",
            };
        }

        static StageDef Onyx7()
        {
            Floor(-6, 6, -1, 22.4f);
            Ledge(-6, 6, 22.4f, 28, 3.6f);
            Enclose(-6, 6, -1, 28, 8);

            var cart = Pivot("Cart", new Vector3(0, 0, 3));
            var slab = Block(new Vector3(0, 0.15f, 3), new Vector3(2, 0.3f, 2));
            slab.name = "MovingFloor";
            slab.onyxRadius = 3.6f;
            SetParentKeep(slab, cart);
            var mv = cart.gameObject.AddComponent<Mover>();
            mv.a = new Vector3(0, 0, 3);
            mv.b = new Vector3(0, 0, 18);
            mv.speed = 2.2f;
            mv.paint = slab;
            var car = cart.gameObject.AddComponent<OnyxCarrier>();
            car.body = slab;
            car.dropZone = new Bounds(new Vector3(0, 1.5f, 18.5f), new Vector3(8, 4, 6));
            car.slots.Add(new Vector3(0, 0.6f, 21.8f));
            car.slots.Add(new Vector3(0, 1.8f, 21.8f));
            car.slots.Add(new Vector3(0, 0.6f, 20.6f));

            Crate(new Vector3(2.4f, 0.6f, 7), 1.2f);
            Crate(new Vector3(-2.4f, 0.6f, 11), 1.2f);
            Crate(new Vector3(2.4f, 0.6f, 15), 1.2f);
            Goal(new Vector3(0, 4.6f, 25), Gem.Onyx);
            return new StageDef
            {
                title = "動く床で集める",
                hint = "往復する動く床にオニキスを塗ると、通り道の箱をくっつけて運ぶ。\n奥の端に積み上がった箱を階段にして、高台へ登ろう。",
            };
        }

        // ================================================================ パール【浄化】(脱色ビーム禁止)
        static StageDef Pearl4()
        {
            Floor(-6, 6, -1, 5);
            Pit(-6, 6, 5, 21);
            Floor(-6, 6, 21, 26);
            EncloseFrom(-6, 6, -1, 26, 6f, -8f);
            Box("BridgeTile", new Vector3(0, -0.5f, 6), new Vector3(2, 1, 2), FloorCol);
            foreach (float z in new[] { 8f, 10f, 12f })
                Paint(Box("BridgeTile", new Vector3(0, -0.5f, z), new Vector3(2, 1, 2), FloorCol), Gem.Amethyst);
            var mvf = Block(new Vector3(0, -0.25f, 15), new Vector3(2.5f, 0.5f, 4), Gem.Sapphire);
            mvf.name = "MovingFloor";
            var mv = mvf.gameObject.AddComponent<Mover>();
            mv.a = new Vector3(-4.5f, -0.25f, 15);
            mv.b = new Vector3(4.5f, -0.25f, 15);
            mv.speed = 3f;
            Box("BridgeTile", new Vector3(0, -0.5f, 18), new Vector3(2, 1, 2), FloorCol);
            Box("BridgeTile", new Vector3(0, -0.5f, 20), new Vector3(2, 1, 2), FloorCol);
            Orb(new Vector3(2.6f, 0.5f, 9.8f), 3.2f, -8f);
            Orb(new Vector3(2.6f, 0.5f, 14.5f), 3.2f, -8f);
            Orb(new Vector3(-2.6f, 0.5f, 5.8f), 3.2f, -8f);
            Goal(new Vector3(0, 1, 23.5f), Gem.Pearl);
            return new StageDef
            {
                title = "範囲を選ぶ",
                hint = "脱色ビームは使えない。幻影の床は消したいが、凍って止まった床は残したい。\n浄化の範囲に、消したい物だけが入る玉を選ぼう。",
                allowBleach = false,
            };
        }

        static StageDef Pearl5()
        {
            Floor(-5, 5, -1, 4);
            Pit(-5, 5, 4, 22);
            Floor(-5, 5, 22, 28);
            EncloseFrom(-5, 5, -1, 28, 8f, -8f);
            for (float z = 5; z < 22; z += 2) Box("BridgeTile", new Vector3(0, -0.5f, z), new Vector3(2, 1, 2), FloorCol);
            Fan(new Vector3(0, 0.25f, 8), new Vector3(2, 0.5f, 2), Vector3.zero, 6.5f, Gem.Emerald);
            Barrier(-1.5f, 1.5f, 10, 10.6f, 4.5f);
            foreach (float z in new[] { 14f, 18f })
            {
                Box("FanPost", new Vector3(-3.5f, -3.5f, z), new Vector3(0.5f, 9, 0.5f), WallCol);
                Fan(new Vector3(-3.5f, 1, z), new Vector3(2, 0.5f, 2), new Vector3(0, 0, -90), 7f, Gem.Emerald, 30f);
            }
            Orb(new Vector3(2.5f, 0.5f, 12), 8f, -8f);
            Goal(new Vector3(0, 1, 25), Gem.Pearl);
            return new StageDef
            {
                title = "消したくない物も範囲内",
                hint = "橋の途中の壁は、上向きの風に乗らないと越えられない。その先は横風で渡れない。\n玉を浄化すると、横風も上向きの風もまとめて消える。いつ浄化する？",
                allowBleach = false,
            };
        }

        static StageDef Pearl6()
        {
            Floor(-5, 5, -1, 5);
            Pit(-5, 5, 5, 13);
            Block(new Vector3(0, -0.5f, 9), new Vector3(10, 1, 8), Gem.Amethyst).name = "PhantomFloor";
            Crate(new Vector3(0, 2.6f, 11.4f), 1.2f, Gem.Amethyst);
            Ledge(-5, 5, 13, 22, 2.4f, -8f);
            EncloseFrom(-5, 5, -1, 22, 7f, -8f);
            Orb(new Vector3(3.5f, 1.0f, 3), 9.5f, 0f);
            Goal(new Vector3(0, 3.4f, 18), Gem.Pearl);
            return new StageDef
            {
                title = "浄化の連鎖",
                hint = "幻影の床の上に、幻影の箱が浮いている。\n浄化で床が実体に戻ると、箱はどうなる？",
                allowBleach = false,
            };
        }

        static StageDef Pearl7()
        {
            Floor(-6, 6, -1, 9);
            Ledge(-6, 6, 9, 12, 4.5f, -6f);
            Floor(-6, 6, 12, 20, -6f);
            KillVolume(-6, 6, 12, 20, -5.6f, -1.6f);
            Block(new Vector3(0, 4.3f, 16), new Vector3(2, 0.4f, 8), Gem.Amethyst).name = "PhantomBridge";
            Ledge(-6, 6, 20, 26, 4.5f, -6f);
            EncloseFrom(-6, 6, -1, 26, 10f, -6f);
            Fan(new Vector3(-3, 0.25f, 7.5f), new Vector3(2, 0.5f, 2), Vector3.zero, 6f);
            Orb(new Vector3(2.5f, 5.4f, 9.4f), 11f, 4.5f);
            Goal(new Vector3(0, 5.5f, 23), Gem.Pearl);
            return new StageDef
            {
                title = "自分の塗りも消える",
                hint = "このステージはエメラルドも塗れる(Q で持ち替え)。脱色ビームは使えない。\n浄化は自分で塗った色も消す。高台に渡ってから浄化すると…？",
                allowBleach = false,
                extraGem = Gem.Emerald,
            };
        }

        // ================================================================ オパール【変化】
        static StageDef Opal4()
        {
            Floor(-6, 6, -1, 18);
            Enclose(-6, 6, -1, 18, 5);
            Wall(-6, -1.5f, 12, 13, 5);
            Wall(1.5f, 6, 12, 13, 5);
            Gen(new Vector3(-5.5f, 1, 10.5f), new Vector3(1, 2, 1));
            Box("Stand", new Vector3(-4.5f, 0.25f, 10.5f), new Vector3(1, 0.5f, 1), MetalCol);
            Block(new Vector3(-4.5f, 1, 10.5f), Vector3.one);
            var left = Receiver(new Vector3(-3.5f, 1, 10.5f), new Vector3(1, 2, 1));
            Gen(new Vector3(5.5f, 1, 10.5f), new Vector3(1, 2, 1));
            Box("Stand", new Vector3(4.5f, 0.25f, 10.5f), new Vector3(1, 0.5f, 1), MetalCol);
            Block(new Vector3(4.5f, 1, 10.5f), Vector3.one, Gem.Opal);
            var right = Receiver(new Vector3(3.5f, 1, 10.5f), new Vector3(1, 2, 1));
            MakeDoor(new Vector3(0, 2.5f, 12.5f), new Vector3(3, 5, 1), left, right).holdTime = 2.5f;
            Goal(new Vector3(0, 1, 15.5f), Gem.Opal);
            return new StageDef
            {
                title = "2つをずらす",
                hint = "扉は左右の受電器が同時に通電した時だけ開く。右のオパールはもう変化している。\n左に塗るタイミングをずらして、両方が同時にトパーズになる瞬間を作ろう。",
            };
        }

        static StageDef Opal5()
        {
            Floor(-3, 3, -1, 20);
            Enclose(-3, 3, -1, 20, 4);
            Block(new Vector3(0, 2, 9.5f), new Vector3(6, 4, 3)).name = "ThickWall";
            Goal(new Vector3(0, 1, 16), Gem.Opal);
            return new StageDef
            {
                title = "幻影の2秒",
                hint = "壁に塗ったオパールが幻影になっている2秒の間だけ、すり抜けられる。\n途中で実体に戻ると埋まってしまう。次の属性をよく見て走ろう。",
            };
        }

        static StageDef Opal6()
        {
            Floor(-5, 5, -1, 7.5f);
            Floor(-5, -1.5f, 7.5f, 10.5f);
            Floor(1.5f, 5, 7.5f, 10.5f);
            Floor(-5, 5, 10.5f, 14);
            var crack = Box("CrackedFloor", new Vector3(0, -0.5f, 9), new Vector3(3, 1, 3), CrackCol).AddComponent<CrackedFloor>();
            var fan = Fan(new Vector3(0, 0.25f, 9), new Vector3(2, 0.5f, 2), Vector3.zero, 5f, Gem.Emerald);
            crack.extra.Add(fan.gameObject);
            Crate(new Vector3(0, 3, 9), 1f);
            Floor(-5, 5, -1, 24, -5f);
            Wall(-5, 5, 14, 24, 7f, -1f);
            EncloseFrom(-5, 5, -1, 24, 7f, -5f);
            Goal(new Vector3(0, -4, 21), Gem.Opal);
            return new StageDef
            {
                title = "浮いて、重くなって、割る",
                hint = "ひびの床の上で、軽い箱が風に浮いている。箱にオパールを塗ると…\n重化に切り替わった瞬間に落ちて、床を割るかも。",
            };
        }

        static StageDef Opal7()
        {
            Floor(-6, 6, -1, 13.1f);
            Wall(-7, -6, -2, 3, 4);
            Wall(-7, -6, 6, 14, 4);
            Wall(6, 7, -2, 14, 4);
            Wall(-6, 6, -2, -1, 4);
            Wall(-6, 6, 13.1f, 14.1f, 4);
            // 見た目は差し込んだ箱にわずかに重なり(通電判定用)、当たり判定は少し細くして箱が入るようにする
            var rec = Receiver(new Vector3(2.62f, 1, 12.6f), new Vector3(1, 2, 1));
            var gen = Gen(new Vector3(4.58f, 1, 12.6f), new Vector3(1, 2, 1));
            rec.GetComponent<BoxCollider>().size = new Vector3(0.9f, 1f, 1f);
            gen.GetComponent<BoxCollider>().size = new Vector3(0.9f, 1f, 1f);
            var dock = Box("Dock", new Vector3(3.6f, 0.02f, 12.6f), new Vector3(1.2f, 0.04f, 1.0f), PlateCol, 0f, false);
            dock.AddComponent<PowerDock>().receiver = rec;
            Crate(new Vector3(3.6f, 0.5f, 9), 1f);
            MakeDoor(new Vector3(-6.5f, 1.75f, 4.5f), new Vector3(1, 3.5f, 3), rec).latch = true;
            Floor(-13, -7, 0, 9);
            Wall(-14, -13, -1, 10, 4);
            Wall(-13, -7, -1, 0, 4);
            Wall(-13, -7, 9, 10, 4);
            Goal(new Vector3(-10, 1, 4.5f), Gem.Opal);
            return new StageDef
            {
                title = "次を読む",
                hint = "受電器の前の差し込み口は、すぐに電気が通らない物を押し戻す。\nオパールの箱を、ちょうどトパーズの時に差し込めるよう押していこう。",
            };
        }
    }
}
