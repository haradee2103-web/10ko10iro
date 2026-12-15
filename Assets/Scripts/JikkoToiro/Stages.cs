using UnityEngine;

namespace JikkoToiro
{
    public class StageDef
    {
        public Gem paintGem;
        public string title;
        /// <summary>ヒント3(順番やコツ。ほぼ答え)。</summary>
        public string hint;
        /// <summary>ヒント1(どこを見ればいいか)。</summary>
        public string hint1 = "";
        /// <summary>ヒント2(何を塗ればいいか)。</summary>
        public string hint2 = "";
        /// <summary>目標の並び(最後の「ゴールへ進もう」は含めない)。</summary>
        public System.Collections.Generic.List<StageObjective> objectives = new System.Collections.Generic.List<StageObjective>();
        public Vector3 spawn = new Vector3(0f, 0.05f, 1f);
        public float spawnYaw;
        public bool dark;
        public bool allowBleach = true;
        /// <summary>その色の中での番号(β版の10ステージは 1、追加ステージは 4〜7)。</summary>
        public int number = 1;
        /// <summary>同時に塗れる数(0 = 制限なし、-1 = 塗れない)。</summary>
        public int paintLimit;
        /// <summary>Q キーで持ち替えられる2つめの色(None = なし)。</summary>
        public Gem extraGem = Gem.None;
    }

    /// <summary>
    /// β版 全10ステージ(1色1ステージ)の配置データ。
    /// ふだんはエディタのメニュー「十個十色/ステージをシーンに配置」でこれを Main.unity に書き出して使う
    /// (書き出した後はシーン上で自由に編集してよい)。シーンにステージが無い時だけ、実行時にこれで組み立てる。
    /// 並び順はオパール(総まとめ)を最後に置く以外は仮。
    /// </summary>
    public static partial class Stages
    {
        /// <summary>エディタでシーンに書き出す時に差し替える: 色→マテリアル(アセット)。</summary>
        public static System.Func<Color, Material> MaterialProvider;
        /// <summary>エディタでシーンに書き出す時に差し替える: 宝石モデルの生成(プレハブのリンクを保つため)。</summary>
        public static System.Func<Gem, Transform, float, float, GameObject> GemSpawner;

        static Material MatFor(Color c)
        {
            if (MaterialProvider != null) return MaterialProvider(c);
            return c.a < 0.99f ? Mat.MakeTransparent(c) : Mat.Make(c);
        }

        /// <summary>β版の10ステージ(各色 1)。</summary>
        public const int BaseCount = 10;
        /// <summary>追加ステージの番号(各色 4〜7)。</summary>
        public const int ExtraFirst = 4, ExtraPerGem = 4;
        public const int Count = BaseCount + BaseCount * ExtraPerGem;

        /// <summary>色の並び順(β版のステージ順)。</summary>
        public static readonly Gem[] Order =
        {
            Gem.Ruby, Gem.Sapphire, Gem.Emerald, Gem.Garnet, Gem.Topaz,
            Gem.Amethyst, Gem.Diamond, Gem.Onyx, Gem.Pearl, Gem.Opal,
        };

        /// <summary>通し番号 i のステージの色。0〜9 はβ版、10 以降は色ごとに 4〜7 が並ぶ。</summary>
        public static Gem GemAt(int i) => i < BaseCount ? Order[i] : Order[(i - BaseCount) / ExtraPerGem];
        /// <summary>通し番号 i のステージの、色の中での番号。</summary>
        public static int NumberAt(int i) => i < BaseCount ? 1 : ExtraFirst + (i - BaseCount) % ExtraPerGem;

        /// <summary>シーンに並べる位置。β版は X 方向に 40m おき、追加ステージはその色の列の奥(Z)へ 70m おき。</summary>
        public static Vector3 PlacementOf(int i)
        {
            int col = System.Array.IndexOf(Order, GemAt(i));
            int row = i < BaseCount ? 0 : NumberAt(i) - ExtraFirst + 1;
            return new Vector3(col * 40f, 0f, row * 70f);
        }

        static Transform root;

        public static readonly Color FloorCol = new Color(0.42f, 0.39f, 0.36f);
        public static readonly Color WallCol = new Color(0.30f, 0.33f, 0.40f);
        public static readonly Color IceCol = new Color(0.70f, 0.90f, 1.00f, 0.75f);
        public static readonly Color WoodCol = new Color(0.55f, 0.33f, 0.15f);
        public static readonly Color DoorCol = new Color(0.20f, 0.20f, 0.24f);
        public static readonly Color GlassCol = new Color(0.70f, 0.90f, 1.00f, 0.18f);
        public static readonly Color WaterCol = new Color(0.1f, 0.35f, 0.7f, 0.6f);
        public static readonly Color WaterBedCol = new Color(0.05f, 0.12f, 0.2f);
        public static readonly Color PlateCol = new Color(0.55f, 0.2f, 0.2f);
        public static readonly Color GeneratorCol = new Color(0.15f, 0.15f, 0.1f);
        public static readonly Color ReceiverCol = new Color(0.25f, 0.25f, 0.3f);
        public static readonly Color SensorCol = new Color(0.3f, 0.3f, 0.3f);
        public static readonly Color EmitterCol = new Color(0.3f, 0.05f, 0.05f);
        public static readonly Color GoalBaseCol = new Color(0.9f, 0.9f, 0.9f);

        public static StageDef Build(int index, Transform stageRoot)
        {
            root = stageRoot;
            if (index >= BaseCount)
            {
                var def = BuildExtra(GemAt(index), NumberAt(index));
                def.paintGem = GemAt(index);
                def.number = NumberAt(index);
                def.paintLimit = BeamLimitOf(def.paintGem, def.number, def.paintLimit);
                return def;
            }
            StageDef b;
            switch (index)
            {
                case 0: b = Ruby(); break;
                case 1: b = Sapphire(); break;
                case 2: b = Emerald(); break;
                case 3: b = Garnet(); break;
                case 4: b = Topaz(); break;
                case 5: b = Amethyst(); break;
                case 6: b = Diamond(); break;
                case 7: b = Onyx(); break;
                case 8: b = Pearl(); break;
                default: b = Opal(); break;
            }
            b.paintLimit = BeamLimitOf(b.paintGem, b.number, b.paintLimit);
            return b;
        }

        // ================================================================ 部品ヘルパー
        static GameObject Box(string name, Vector3 center, Vector3 size, Color col, float rotY = 0f, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(root, false);
            g.transform.position = center;
            g.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = MatFor(col);
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        /// <summary>床。上面の高さ = top。</summary>
        static GameObject Floor(float x0, float x1, float z0, float z1, float top = 0f)
            => Box("Floor", new Vector3((x0 + x1) / 2f, top - 0.5f, (z0 + z1) / 2f), new Vector3(x1 - x0, 1f, z1 - z0), FloorCol);

        /// <summary>壁。範囲指定(y0〜y1)。</summary>
        static GameObject Wall(float x0, float x1, float z0, float z1, float y1, float y0 = 0f)
            => Box("Wall", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), WallCol);

        /// <summary>四方を囲む壁。</summary>
        static void Enclose(float x0, float x1, float z0, float z1, float h)
        {
            Wall(x0 - 1f, x0, z0 - 1f, z1 + 1f, h);
            Wall(x1, x1 + 1f, z0 - 1f, z1 + 1f, h);
            Wall(x0, x1, z0 - 1f, z0, h);
            Wall(x0, x1, z1, z1 + 1f, h);
        }

        static Paintable Paint(GameObject g, Gem initial = Gem.None)
        {
            var p = g.AddComponent<Paintable>();
            p.SetGem(initial);
            return p;
        }

        static Paintable Block(Vector3 center, Vector3 size, Gem initial = Gem.None, float rotY = 0f)
            => Paint(Box("Block", center, size, GemData.Colorless, rotY), initial);

        static Paintable Crate(Vector3 center, float size, Gem initial = Gem.None)
        {
            var g = Box("Crate", center, Vector3.one * size, GemData.Colorless);
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearDamping = 1.5f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return Paint(g, initial);
        }

        static GameObject Meltable(string name, Vector3 center, Vector3 size, Color col)
        {
            var g = Box(name, center, size, col);
            g.AddComponent<Meltable>();
            return g;
        }

        /// <summary>水場。top は岸(床)の高さ。水面は top-0.3、水底は top-3。</summary>
        static WaterVolume Water(float x0, float x1, float z0, float z1, float top = 0f)
        {
            Box("Water", new Vector3((x0 + x1) / 2f, top - 0.3f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.1f, z1 - z0), WaterCol, 0f, false);
            Box("WaterBed", new Vector3((x0 + x1) / 2f, top - 3.5f, (z0 + z1) / 2f), new Vector3(x1 - x0, 1f, z1 - z0), WaterBedCol);
            var trig = Box("WaterKill", new Vector3((x0 + x1) / 2f, top - 1.6f, (z0 + z1) / 2f), new Vector3(x1 - x0, 2.9f, z1 - z0), WaterCol);
            Object.DestroyImmediate(trig.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(trig.GetComponent<MeshFilter>());
            trig.GetComponent<Collider>().isTrigger = true;
            trig.AddComponent<KillZone>();
            var w = trig.AddComponent<WaterVolume>();
            w.iceTopY = top;
            return w;
        }

        static void Goal(Vector3 pos, Gem g)
        {
            Box("GoalBase", pos + Vector3.down * 0.95f, new Vector3(1.6f, 0.1f, 1.6f), GoalBaseCol);
            var go = new GameObject("Goal");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.8f;
            go.AddComponent<Goal>();

            // 追加された宝石モデル(Assets/Prefabs/Gems)をゴールに使う。無ければ簡易表示
            var spawner = GemSpawner ?? GemLibrary.Spawn;
            if (spawner(g, go.transform, 1.1f, 35f) == null)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(go.transform, false);
                cube.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                cube.transform.localScale = Vector3.one * 0.7f;
                var m = MatFor(GemData.ColorOf(g));
                Mat.SetEmission(m, GemData.ColorOf(g) * 1.5f + new Color(0.2f, 0.2f, 0.2f));
                cube.GetComponent<Renderer>().sharedMaterial = m;
            }
            var l = new GameObject("GoalLight").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point;
            l.color = GemData.ColorOf(g);
            l.range = 6f;
            l.intensity = 3f;
        }

        static Door MakeDoor(Vector3 center, Vector3 size, params MonoBehaviour[] activators)
        {
            var g = Box("Door", center, size, DoorCol);
            var m = g.GetComponent<Renderer>().sharedMaterial;
            Mat.SetEmission(m, new Color(0.05f, 0.05f, 0.12f));
            var d = g.AddComponent<Door>();
            d.activators.AddRange(activators);
            return d;
        }

        static PressurePlate Plate(Vector3 center, float size, bool requireHeavy)
        {
            var g = Box("PressurePlate", center + Vector3.up * 0.02f, new Vector3(size, 0.04f, size), PlateCol, 0f, false);
            var p = g.AddComponent<PressurePlate>();
            p.requireHeavy = requireHeavy;
            return p;
        }

        // ================================================================ 1. ルビー【燃焼】
        static StageDef Ruby()
        {
            Floor(-4, 4, -1, 30);
            Enclose(-4, 4, -1, 30, 4);

            var ice = Meltable("IceWall", new Vector3(0, 2, 10), new Vector3(8, 4, 1), IceCol);
            Block(new Vector3(2.6f, 0.5f, 8.6f), Vector3.one);

            var wood = Meltable("WoodWall", new Vector3(0, 2, 20), new Vector3(8, 4, 0.6f), WoodCol);
            Block(new Vector3(-2.6f, 0.5f, 18.6f), Vector3.one);

            Goal(new Vector3(0, 1, 27), Gem.Ruby);
            return new StageDef
            {
                paintGem = Gem.Ruby,
                title = "ルビー【燃焼】",
                hint1 = "壁のそばに、無色のブロックがぽつんと置いてある。",
                hint2 = "ブロックにルビーを塗ってみよう。",
                hint = "無色のブロックにルビーを塗ると燃え出す。\n近くの氷や木の壁を溶かして先へ進もう。",
                objectives =
                {
                    new StageObjective("氷の壁を消そう", ice),
                    new StageObjective("木の壁を消そう", wood),
                },
            };
        }

        // ================================================================ 2. サファイア【凍結】
        static StageDef Sapphire()
        {
            Floor(-8, 8, -1, 6);
            Water(-8, 8, 6, 18);
            float[] buoyZ = { 7.6f, 10.8f, 14.0f, 17.0f };
            foreach (float z in buoyZ)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "Buoy";
                b.transform.SetParent(root, false);
                b.transform.position = new Vector3(0, -0.8f, z);
                b.transform.localScale = Vector3.one * 0.6f;
                b.GetComponent<Renderer>().sharedMaterial = MatFor(GemData.Colorless);
                Paint(b);
            }

            var midShore = Floor(-8, 8, 18, 20);
            Water(-8, 8, 20, 26);
            var mover = Block(new Vector3(-6, -0.25f, 23), new Vector3(4, 0.5f, 4.2f));
            mover.name = "MovingFloor";
            var mv = mover.gameObject.AddComponent<Mover>();
            mv.a = new Vector3(-6, -0.25f, 23);
            mv.b = new Vector3(6, -0.25f, 23);
            mv.speed = 3f;

            var lane = Floor(-1.5f, 1.5f, 26, 33);
            Wall(-9, -8, -2, 27, 3);
            Wall(8, 9, -2, 27, 3);
            Wall(-9, 9, -2, -1, 3);
            Wall(-8, -1.5f, 26, 27, 3);
            Wall(1.5f, 8, 26, 27, 3);
            Wall(-2.5f, -1.5f, 27, 33, 3);
            Wall(1.5f, 2.5f, 27, 33, 3);
            Wall(-2.5f, 2.5f, 33, 34, 3);

            Goal(new Vector3(0, 1, 31), Gem.Sapphire);
            return new StageDef
            {
                paintGem = Gem.Sapphire,
                title = "サファイア【凍結】",
                hint1 = "水の中に沈んでいる丸いブイと、左右に往復する床に注目。",
                hint2 = "ブイにサファイアを塗ってみよう。動く床にも塗れる。",
                hint = "水に落ちるとやり直し。水中のブイを凍らせると氷の足場ができる。\n動く床も凍らせれば止まる。止める場所をよく見よう。",
                objectives =
                {
                    new StageObjective("1つめの水場の向こう岸へわたろう", midShore, ObjectiveCheck.Reach),
                    new StageObjective("2つめの水場をわたって、奥の通路へ進もう", lane, ObjectiveCheck.Reach),
                },
            };
        }

        // ================================================================ 3. エメラルド【風】
        static StageDef Emerald()
        {
            Floor(-6, 6, -1, 22);
            Enclose(-6, 6, -1, 22, 12);
            var ledge1 = Box("Ledge1", new Vector3(0, 2, 13), new Vector3(12, 4, 6), FloorCol);
            var ledge2 = Box("Ledge2", new Vector3(0, 4, 19), new Vector3(12, 8, 6), FloorCol);

            var fan1 = Block(new Vector3(0, 0.25f, 7.5f), new Vector3(2, 0.5f, 2));
            fan1.name = "Fan";
            fan1.windLength = 7.5f;
            var fan2 = Block(new Vector3(0, 4.25f, 13.5f), new Vector3(2, 0.5f, 2));
            fan2.name = "Fan";
            fan2.windLength = 7f;

            // 軽い箱(風で浮く様子が見られる)
            Crate(new Vector3(-3.5f, 0.4f, 4f), 0.8f);

            Goal(new Vector3(0, 9, 20), Gem.Emerald);
            return new StageDef
            {
                paintGem = Gem.Emerald,
                title = "エメラルド【風】",
                hint1 = "床に置かれた平たい台を見てみよう。1段目の高台の上にもある。",
                hint2 = "平たい台にエメラルドを塗ろう。",
                hint = "平たい台にエメラルドを塗ると上向きの風が吹く。\n風に乗って高台へ飛び移ろう。上の台は、1段目に上ってから塗ろう。",
                objectives =
                {
                    new StageObjective("1段目の高台に上ろう", ledge1, ObjectiveCheck.Reach),
                    new StageObjective("2段目の高台に上ろう", ledge2, ObjectiveCheck.Reach),
                },
            };
        }

        // ================================================================ 4. ガーネット【重化】
        static StageDef Garnet()
        {
            Floor(-6, 6, -1, 22);
            Enclose(-6, 6, -1, 22, 4);

            var plate1 = Plate(new Vector3(-3.5f, 0, 10), 2f, true);
            var plate2 = Plate(new Vector3(3.5f, 0, 10), 2f, true);
            Crate(new Vector3(-3.5f, 0.5f, 5f), 1f);
            Crate(new Vector3(3.5f, 0.5f, 10f), 1f);

            Wall(-6, -1.5f, 14, 15, 4);
            Wall(1.5f, 6, 14, 15, 4);
            MakeDoor(new Vector3(0, 2, 14.5f), new Vector3(3, 4, 1), plate1, plate2);

            Goal(new Vector3(0, 1, 19), Gem.Garnet);
            return new StageDef
            {
                paintGem = Gem.Garnet,
                title = "ガーネット【重化】",
                hint1 = "床のスイッチは2つ。箱も2つある。",
                hint2 = "スイッチに載った箱にガーネットを塗ろう。",
                hint = "スイッチは「とても重い物」にしか反応しない。\n箱は押して運べる。スイッチに載せてから重くしよう。(重くすると押せない)",
                objectives =
                {
                    new StageObjective("右のスイッチを押そう", plate2),
                    new StageObjective("左のスイッチも押そう", plate1),
                },
            };
        }

        // ================================================================ 5. トパーズ【通電】
        static StageDef Topaz()
        {
            Floor(-7, 7, -1, 20);
            Enclose(-7, 7, -1, 20, 4);

            var gen = Box("Generator", new Vector3(-6, 1, 8), new Vector3(1, 2, 1), GeneratorCol);
            Mat.SetEmission(gen.GetComponent<Renderer>().sharedMaterial, new Color(1f, 0.8f, 0.1f) * 1.5f);
            gen.AddComponent<PowerSource>();

            Block(new Vector3(-4.5f, 0.5f, 8), new Vector3(2, 1, 1));
            Block(new Vector3(-2.5f, 0.5f, 8), new Vector3(2, 1, 1), Gem.Garnet);
            Block(new Vector3(-0.5f, 0.5f, 8), new Vector3(2, 1, 1));
            Block(new Vector3(1.5f, 0.5f, 8), new Vector3(2, 1, 1), Gem.Ruby);
            Block(new Vector3(3.5f, 0.5f, 8), new Vector3(2, 1, 1));

            var recv = Box("Receiver", new Vector3(5, 1, 8), new Vector3(1, 2, 1), ReceiverCol);
            var receiver = recv.AddComponent<PowerReceiver>();

            Wall(-7, -1.5f, 12, 13, 4);
            Wall(1.5f, 7, 12, 13, 4);
            MakeDoor(new Vector3(0, 2, 12.5f), new Vector3(3, 4, 1), receiver);

            Goal(new Vector3(0, 1, 17), Gem.Topaz);
            return new StageDef
            {
                paintGem = Gem.Topaz,
                title = "トパーズ【通電】",
                hint1 = "左の発電機と右の受電器の間に、ブロックが一列に並んでいる。",
                hint2 = "並んだブロックを、すべてトパーズにしよう。",
                hint = "左の発電機から右の受電器まで、トパーズのブロックでつなげば扉が開く。\n色が付いたブロックは先に右クリックで脱色しよう。",
                objectives =
                {
                    new StageObjective("受電器に電気を通そう", receiver),
                },
            };
        }

        // ================================================================ 6. アメジスト【幻影】
        static StageDef Amethyst()
        {
            Floor(-4, 4, -1, 11);
            var farSide = Floor(-4, 4, 17, 28);
            Enclose(-4, 4, -1, 28, 5);

            Block(new Vector3(0, 2, 8), new Vector3(8, 4, 1));
            var phantom = Block(new Vector3(0, -0.5f, 14), new Vector3(8, 1, 6), Gem.Amethyst);
            phantom.name = "PhantomFloor";
            Block(new Vector3(0, 2, 21), new Vector3(8, 4, 1), Gem.Garnet);

            Goal(new Vector3(0, 1, 25), Gem.Amethyst);
            return new StageDef
            {
                paintGem = Gem.Amethyst,
                title = "アメジスト【幻影】",
                hint1 = "行く手をふさぐ壁も、穴の上の紫の床も、塗れる物だ。",
                hint2 = "白い壁にはアメジストを。紫の床は脱色しよう。",
                hint = "アメジストを塗った物は実体が消えてすり抜けられる。\n逆に、すり抜けてしまう物は…脱色すれば実体に戻る。\n奥の赤い壁は、脱色してから塗り直そう。",
                objectives =
                {
                    new StageObjective("最初の壁の向こうへ進もう", phantom, ObjectiveCheck.Reach, 1.2f),
                    new StageObjective("穴の向こう岸へわたろう", farSide, ObjectiveCheck.Reach),
                },
            };
        }

        // ================================================================ 7. ダイヤ【光】
        static StageDef Diamond()
        {
            Floor(-7, 7, -1, 20);
            Enclose(-7, 7, -1, 20, 5);
            Box("Ceiling", new Vector3(0, 5.5f, 9.5f), new Vector3(16, 1, 23), WallCol);

            var em = Box("LaserEmitter", new Vector3(-6.6f, 1.5f, 3), new Vector3(0.6f, 0.6f, 0.6f), EmitterCol, 90f);
            Mat.SetEmission(em.GetComponent<Renderer>().sharedMaterial, new Color(1f, 0.1f, 0.05f));
            em.AddComponent<LaserEmitter>();

            Block(new Vector3(3, 1.5f, 3), new Vector3(0.2f, 2.4f, 1.8f), Gem.None, 45f).name = "MirrorA";
            Block(new Vector3(3, 1.5f, 10), new Vector3(0.2f, 2.4f, 1.8f), Gem.None, -45f).name = "MirrorB";

            var sensor = Box("LaserSensor", new Vector3(-6.6f, 1.5f, 10), new Vector3(0.6f, 1.2f, 1.2f), SensorCol);
            var ls = sensor.AddComponent<LaserSensor>();

            Wall(-7, -1.5f, 14, 15, 5);
            Wall(1.5f, 7, 14, 15, 5);
            var door = MakeDoor(new Vector3(0, 2.5f, 14.5f), new Vector3(3, 5, 1), ls);

            // 手がかりの小さな灯り
            var l = new GameObject("DimLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.position = new Vector3(0, 4, 3);
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 1.2f;
            l.color = new Color(0.6f, 0.65f, 1f);

            Goal(new Vector3(0, 1, 18), Gem.Diamond);
            return new StageDef
            {
                paintGem = Gem.Diamond,
                title = "ダイヤ【光】",
                hint1 = "左の壁の赤いレーザーの出口と、左奥のセンサー。部屋の右には斜めの板が2枚ある。",
                hint2 = "斜めの板にダイヤを塗ろう。",
                hint = "暗い部屋。ダイヤを塗った物は周りを照らし、ビームを反射する。\n斜めの板を光らせて、赤いレーザーをセンサー(左奥)へ導こう。",
                objectives =
                {
                    new StageObjective("センサーにレーザーを当てて、扉を開けよう", door),
                },
                dark = true,
            };
        }

        // ================================================================ 8. オニキス【引力】
        static StageDef Onyx()
        {
            Floor(-8, 8, -1, 20);
            Enclose(-8, 8, -1, 20, 5);

            // ガラスの仕切り(床ぎわに箱だけ通れる細いすき間)
            Box("Glass", new Vector3(0, 2.5f, 2), new Vector3(0.3f, 5, 6), GlassCol);
            Box("Glass", new Vector3(0, 2.9f, 6), new Vector3(0.3f, 4.2f, 2), GlassCol);
            Box("Glass", new Vector3(0, 2.5f, 9.5f), new Vector3(0.3f, 5, 5), GlassCol);

            Crate(new Vector3(5, 0.3f, 6), 0.6f);
            Block(new Vector3(-5, 1, 6), new Vector3(1, 2, 1)).name = "Pillar";
            var plate = Plate(new Vector3(-3.8f, 0, 6), 1.4f, false);

            Wall(0.15f, 8, 12, 13, 5);
            Wall(-8, -5, 12, 13, 5);
            Wall(-2, -0.15f, 12, 13, 5);
            MakeDoor(new Vector3(-3.5f, 2.5f, 12.5f), new Vector3(3, 5, 1), plate);

            Goal(new Vector3(-3.5f, 1, 17), Gem.Onyx);
            return new StageDef
            {
                paintGem = Gem.Onyx,
                title = "オニキス【引力】",
                hint1 = "ガラスの仕切りの床ぎわに、細いすき間がある。",
                hint2 = "スイッチのそばの柱にオニキスを塗ろう。",
                hint = "オニキスを塗った物は周りの物を引き寄せる。\nガラスの向こうの箱を、すき間からスイッチの上まで引き寄せよう。",
                objectives =
                {
                    new StageObjective("スイッチの上に箱を載せよう", plate),
                },
                spawn = new Vector3(-4, 0.05f, 1),
            };
        }

        // ================================================================ 9. パール【浄化】
        static StageDef Pearl()
        {
            Floor(-4, 4, -1, 4);
            GameObject hole = null;
            for (int i = 0; i < 6; i++)
            {
                float z = 5 + 2 * i;
                var tile = Box("BridgeTile", new Vector3(0, -0.5f, z), new Vector3(2, 1, 2), FloorCol);
                if (i == 1 || i == 3 || i == 4) Paint(tile, Gem.Amethyst);
                if (i == 1) hole = tile;
            }
            var farSide = Floor(-4, 4, 16, 24);

            foreach (float z in new[] { 9f, 13f })
            {
                Box("FanPost", new Vector3(-3.5f, -2.5f, z), new Vector3(0.5f, 5, 0.5f), WallCol);
                var fan = Box("SideFan", new Vector3(-3.5f, 1f, z), new Vector3(2, 0.5f, 2), GemData.Colorless);
                fan.transform.rotation = Quaternion.Euler(0, 0, -90); // 風は +X 方向(橋の外)へ
                var p = Paint(fan, Gem.Emerald);
                p.windLength = 7f;
                p.windAccel = 30f;
            }

            Box("OrbPost", new Vector3(3.5f, -2.5f, 10), new Vector3(0.8f, 5, 0.8f), WallCol);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(root, false);
            orb.transform.position = new Vector3(3.5f, 0.5f, 10);
            orb.GetComponent<Renderer>().sharedMaterial = MatFor(GemData.Colorless);
            Paint(orb).pearlRadius = 9f;

            Goal(new Vector3(0, 1, 21), Gem.Pearl);
            return new StageDef
            {
                paintGem = Gem.Pearl,
                title = "パール【浄化】",
                hint1 = "橋の紫のタイルは踏めない。横からは風も吹いている。脱色ビームは使えない。",
                hint2 = "橋の右にある、柱の上の玉にパールを塗ろう。",
                hint = "このステージでは脱色ビームが使えない！\nパールを塗った物は、周りの色をまとめて消し去る。",
                objectives =
                {
                    new StageObjective("橋の穴をふさごう", hole, ObjectiveCheck.Cleared),
                    new StageObjective("橋をわたりきろう", farSide, ObjectiveCheck.Reach),
                },
                allowBleach = false,
            };
        }

        // ================================================================ 10. オパール【変化】(総まとめ)
        static StageDef Opal()
        {
            Floor(-4, 4, -1, 8);
            Wall(-5, -4, -2, 8, 5);
            Wall(4, 5, -2, 8, 5);
            Wall(-5, 5, -2, -1, 5);

            Wall(-6, -1, 7.7f, 8.3f, 5);
            Wall(1, 6, 7.7f, 8.3f, 5);
            Wall(-1, 1, 7.7f, 8.3f, 5, 3);
            Block(new Vector3(0, 1.5f, 8), new Vector3(2, 3, 0.6f)).name = "Gate";
            Meltable("IceWall", new Vector3(0, 1.5f, 8.8f), new Vector3(2, 3, 0.5f), IceCol);

            var hall = Floor(-6, 6, 8, 26);
            Wall(-7, -6, 7.7f, 27, 10);
            Wall(6, 7, 7.7f, 27, 10);
            Wall(-6, 6, 26, 27, 10);
            var ledge = Box("Ledge", new Vector3(0, 2, 22), new Vector3(12, 4, 8), FloorCol);
            var fan = Block(new Vector3(0, 0.25f, 15), new Vector3(2, 0.5f, 2));
            fan.name = "Fan";
            fan.windLength = 7f;

            Goal(new Vector3(0, 5, 23), Gem.Opal);
            return new StageDef
            {
                paintGem = Gem.Opal,
                title = "オパール【変化】",
                hint1 = "門の奥には氷の壁。広間には平たい台がある。",
                hint2 = "門と平たい台にオパールを塗って、属性が変わるのを見よう。",
                hint = "オパールは2秒ごとに属性が決まった順番で切り替わる。\nルビー→サファイア→エメラルド→トパーズ→ガーネット→ダイヤ→オニキス→アメジスト→…\nルビーで奥の氷を溶かし、アメジストの間に門を抜け、エメラルドの風で高台へ。",
                objectives =
                {
                    new StageObjective("門の先へ進もう", hall, ObjectiveCheck.Reach),
                    new StageObjective("高台に上ろう", ledge, ObjectiveCheck.Reach),
                },
            };
        }
    }
}
