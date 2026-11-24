using System.Collections.Generic;
using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// シーンに配置済みのステージを Low Poly Dungeons Lite のプレハブでダンジョン風に飾るエディタ拡張。
    /// 床(Floor / Ledge)と壁(Wall)の箱はそのまま残して当たり判定に使い、見た目だけを床タイル・石壁で覆う。
    /// 柱・松明・壁飾り・小物も置くが、どれも当たり判定は切ってあるので、仕掛けや遊び方は変わらない。
    /// メニュー: 十個十色 > ステージをダンジョン風に飾る / ダンジョンの飾りを外す
    /// ※ 何度実行しても、前回の飾りを消してから飾り直す。「ステージをシーンに配置」で作り直した後は、もう一度実行する。
    /// </summary>
    public static class DungeonDresser
    {
        const string PrefabDir = "Assets/LowPolyDungeonsLite/Prefabs";
        const string DecoName = "DungeonDeco";
        const string GroundPrefab = "Ground_01"; // 床・天井タイル(4m 四方。天井は上下逆さにして使う。見本シーンと同じ使い方)
        const string BaseMatPath = "Assets/Materials/Stage/DungeonBase.mat";
        const float Tile = 4f;             // 床タイル・壁の基本の大きさ(m)
        const float PanelDepth = 0.24f;    // 壁の表面に貼る石壁の厚み
        const float PanelEmbed = 0.1f;     // そのうち箱に埋める分(残りが手前に出る)
        const float TorchSpacing = 8f;
        const int MaxTorchesPerStage = 8;

        static readonly string[] FloorPrefixes = { "Floor", "Ledge" };
        static readonly string[] WallPrefixes = { "Wall" };
        const string CeilingPrefix = "Ceiling";
        const string WaterPrefix = "Water";        // 水場も天井で覆う範囲に入れる
        const float GrateChance = 0.12f;           // 床タイル1枚あたり、鉄格子を埋め込む確率

        class Kit
        {
            public GameObject ground, wall, column, torch, wallDecor, grate;
            public float groundTile; // 床タイル1枚の元の幅(m)
            public GameObject[] clutter;
            public bool Valid => ground != null && wall != null;
        }

        // ================================================================ メニュー
        [MenuItem("十個十色/ステージをダンジョン風に飾る")]
        static void DressMenu()
        {
            int n = DressOpenScenes();
            if (n < 0) return;
            EditorUtility.DisplayDialog("十個十色", n > 0
                ? $"{n} 個のステージをダンジョン風に飾りました。\nシーンを保存すると残ります(Ctrl+S)。元に戻す時は Ctrl+Z か「ダンジョンの飾りを外す」。"
                : "飾れるステージ(StageInfo)が開いているシーンにありませんでした。\nAssets/Scenes/Main を開いてから実行してください。", "OK");
        }

        [MenuItem("十個十色/ダンジョンの飾りを外す")]
        static void UndressMenu()
        {
            int n = 0;
            foreach (var s in Object.FindObjectsByType<StageInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Undress(s.transform)) n++;
            MarkDirty();
            Debug.Log($"[DungeonDresser] {n} 個のステージの飾りを外しました。");
        }

        /// <summary>バッチモード用: Main.unity を開いて飾り、保存する。</summary>
        public static void DressBatch()
        {
            var scene = EditorSceneManager.OpenScene(StageBaker.ScenePath, OpenSceneMode.Single);
            DressOpenScenes();
            EditorSceneManager.SaveScene(scene);
        }

        static int DressOpenScenes()
        {
            var kit = LoadKit();
            if (!kit.Valid)
            {
                EditorUtility.DisplayDialog("十個十色", $"{PrefabDir} に Ground_01 / Wall_27 のプレハブが見つかりません。", "OK");
                return -1;
            }
            var baseMat = BaseMaterial();
            var stages = Object.FindObjectsByType<StageInfo>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(s => s.index).ToArray();
            foreach (var s in stages) Dress(s, kit, baseMat);
            MarkDirty();
            return stages.Length;
        }

        static void MarkDirty()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i));
        }

        static Kit LoadKit()
        {
            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{n}.prefab");
            var ground = P(GroundPrefab) ?? P("Ground_01");
            float groundTile = 0f;
            if (ground != null)
            {
                var b = WorldBounds(ground); // プレハブ原本のまま測る
                groundTile = Mathf.Max(b.size.x, b.size.z);
            }
            return new Kit
            {
                ground = ground,
                groundTile = groundTile,
                grate = P("Ground_03"),
                wall = P("Wall_27"),
                column = P("Column_01"),
                torch = P("Light_08"),
                wallDecor = P("WallDecor_05"),
                // Box_02(木箱)は使わない: 仕掛けの「押せる箱」と見分けがつかず、すり抜けて紛らわしい
                clutter = new[] { "Rock_01", "Mud_04", "Pot_01", "Wood_02", "Jug_02", "Bottle_05" }
                    .Select(P).Where(p => p != null).ToArray(),
            };
        }

        /// <summary>床・壁の箱の側面や上面に使う、暗い石の色。</summary>
        static Material BaseMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(BaseMatPath);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            Mat.SetColor(m, new Color(0.24f, 0.22f, 0.21f));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(m, BaseMatPath);
            return m;
        }

        // ================================================================ 箱の見分けと大きさ
        struct Box
        {
            public Transform t;
            public Bounds b;
            public bool isFloor;
            public bool isCeiling; // シーンに元からある天井(ダイヤの暗い部屋など)
        }

        /// <summary>仕掛けの付いていない、90度単位で置かれた立方体の床・壁・天井だけを対象にする。</summary>
        static bool TryGetStructure(Transform t, out Box box)
        {
            box = default;
            bool floor = FloorPrefixes.Any(p => t.name.StartsWith(p));
            bool ceiling = !floor && t.name.StartsWith(CeilingPrefix);
            bool wall = !floor && !ceiling && WallPrefixes.Any(p => t.name.StartsWith(p));
            if (!floor && !wall && !ceiling) return false;
            foreach (var c in t.GetComponents<Component>())
                if (!(c is Transform || c is MeshFilter || c is MeshRenderer || c is BoxCollider)) return false;
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") return false;
            Vector3 e = t.eulerAngles;
            if (!Near0(e.x) || !Near0(e.z) || !Near0(Mathf.Repeat(e.y + 1f, 90f) - 1f)) return false;

            Vector3 s = t.lossyScale;
            bool swap = Mathf.Abs(Mathf.Repeat(e.y, 180f) - 90f) < 1f;
            var size = new Vector3(Mathf.Abs(swap ? s.z : s.x), Mathf.Abs(s.y), Mathf.Abs(swap ? s.x : s.z));
            box = new Box { t = t, b = new Bounds(t.position, size), isFloor = floor, isCeiling = ceiling };
            return true;
        }

        static bool Near0(float deg) => Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < 1f;

        static bool IsUnder(Transform t, Transform ancestor)
        {
            for (var p = t; p != null; p = p.parent) if (p == ancestor) return true;
            return false;
        }

        // ================================================================ 飾る
        static bool Undress(Transform stage)
        {
            var deco = stage.Find(DecoName);
            bool any = deco != null;
            if (deco != null) Undo.DestroyObjectImmediate(deco.gameObject);
            // 箱のマテリアルを元に戻す
            foreach (var t in stage.GetComponentsInChildren<Transform>(true))
            {
                if (!TryGetStructure(t, out var box)) continue;
                var r = t.GetComponent<MeshRenderer>();
                var orig = AssetDatabase.LoadAssetAtPath<Material>($"{Paintable.PaletteDir}/{(box.isFloor ? "Floor" : "Wall")}.mat");
                if (r != null && orig != null && r.sharedMaterial != orig)
                {
                    Undo.RecordObject(r, "Undress Dungeon");
                    r.sharedMaterial = orig;
                    any = true;
                }
            }
            return any;
        }

        static void Dress(StageInfo stage, Kit kit, Material baseMat)
        {
            Transform root = stage.transform;
            Undress(root);

            var deco = new GameObject(DecoName).transform;
            deco.SetParent(root, false);
            Undo.RegisterCreatedObjectUndo(deco.gameObject, "Dress Dungeon");
            var floorsT = new GameObject("Floors").transform; floorsT.SetParent(deco, false);
            var wallsT = new GameObject("Walls").transform; wallsT.SetParent(deco, false);
            var propsT = new GameObject("Props").transform; propsT.SetParent(deco, false);
            var ceilT = new GameObject("Ceiling").transform; ceilT.SetParent(deco, false);

            // 床・壁・天井と、それ以外(仕掛け・ゴールなど。小物を置かない場所)を分ける
            var floors = new List<Box>();
            var walls = new List<Box>();
            var ceilings = new List<Box>();
            var waters = new List<Bounds>();
            var keepOut = new List<Bounds>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root || IsUnder(t, deco)) continue;
                if (TryGetStructure(t, out var box))
                {
                    if (box.isFloor) floors.Add(box);
                    else if (box.isCeiling) ceilings.Add(box);
                    else walls.Add(box);
                    continue;
                }
                var r = t.GetComponent<Renderer>();
                var c = t.GetComponent<Collider>();
                Bounds? ob = r != null ? r.bounds : c != null ? c.bounds : (Bounds?)null;
                if (ob == null) continue;
                if (t.name.StartsWith(WaterPrefix)) waters.Add(ob.Value);
                var kb = ob.Value;
                kb.Expand(3f);
                keepOut.Add(kb);
            }
            keepOut.Add(new Bounds(root.TransformPoint(stage.spawn), Vector3.one * 5f));

            var rng = new System.Random(1000 + stage.index * 97);
            float lowestTop = floors.Count > 0 ? floors.Min(f => f.b.max.y) : 0f;
            foreach (var f in floors)
            {
                SetMaterial(f.t, baseMat);
                DressFloor(f, kit, floorsT, keepOut, rng);
                DressRaisedSides(f, lowestTop, kit, wallsT);
            }

            // 遊ぶ場所の中心(壁のどちら側が内側かを決める)
            Vector3 center = root.position;
            float area = 0f;
            Vector3 acc = Vector3.zero;
            foreach (var f in floors)
            {
                float a = f.b.size.x * f.b.size.z;
                acc += f.b.center * a;
                area += a;
            }
            if (area > 0f) center = acc / area;

            var columnSpots = new HashSet<Vector3Int>();
            int torches = 0;
            foreach (var w in walls)
            {
                SetMaterial(w.t, baseMat);
                DressWall(w, kit, wallsT, columnSpots);
                DecorateWall(w, kit, propsT, center, floors, keepOut, stage.dark, rng, ref torches);
            }

            // 天井: 元からある天井の箱は下面をタイルで覆い、無い所は壁の高さに天井を張る
            foreach (var c in ceilings)
            {
                SetMaterial(c.t, baseMat);
                TileCeiling(c.b, c.b.min.y - 0.01f, kit, ceilT);
            }
            foreach (var (rect, h) in CeilingRects(floors, waters, walls))
            {
                if (ceilings.Any(c => OverlapXZ(c.b, rect, 0f))) continue;
                TileCeiling(rect, h, kit, ceilT);
            }
        }

        // ================================================================ 天井
        /// <summary>
        /// 天井を張る範囲と高さを決める。床(と水場)ごとに、周りの壁で一番多い高さを天井の高さにし、
        /// 同じ高さで重なる・接する範囲はまとめる(高台が床と重なっても天井が二重にならない)。壁に囲まれていない所には張らない。
        /// </summary>
        static List<(Bounds rect, float h)> CeilingRects(List<Box> floors, List<Bounds> waters, List<Box> walls)
        {
            var regions = floors.Select(f => f.b).Concat(waters).ToList();
            var list = new List<(Bounds rect, float h)>();
            foreach (var r in regions)
            {
                var weight = new Dictionary<float, float>();
                foreach (var w in walls)
                {
                    if (!OverlapXZ(w.b, r, 1.2f)) continue;
                    float h = Mathf.Round(w.b.max.y * 10f) / 10f;
                    float len = Mathf.Max(w.b.size.x, w.b.size.z);
                    weight[h] = (weight.TryGetValue(h, out var v) ? v : 0f) + len;
                }
                if (weight.Count == 0) continue;
                float best = weight.OrderByDescending(kv => kv.Value).First().Key;
                // 床より高い天井だけ(高台の上面と同じ高さの壁しか無い時などは張らない)
                if (best <= r.max.y + 1.5f) continue;
                var flat = new Bounds(new Vector3(r.center.x, best, r.center.z), new Vector3(r.size.x, 0f, r.size.z));
                list.Add((flat, best));
            }

            // 同じ高さで重なる・接する範囲をまとめる
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int i = 0; i < list.Count && !merged; i++)
                    for (int j = i + 1; j < list.Count && !merged; j++)
                    {
                        if (Mathf.Abs(list[i].h - list[j].h) > 0.05f || !OverlapXZ(list[i].rect, list[j].rect, 0.3f)) continue;
                        var u = list[i].rect;
                        u.Encapsulate(list[j].rect);
                        list[i] = (u, list[i].h);
                        list.RemoveAt(j);
                        merged = true;
                    }
            }
            return list;
        }

        static bool OverlapXZ(Bounds a, Bounds b, float margin) =>
            a.min.x - margin < b.max.x && a.max.x + margin > b.min.x &&
            a.min.z - margin < b.max.z && a.max.z + margin > b.min.z;

        /// <summary>rect の範囲に、上下逆さの床タイルを並べる。タイルの下面(見える面)の高さ = bottom。</summary>
        static void TileCeiling(Bounds rect, float bottom, Kit kit, Transform parent)
        {
            float tile = kit.groundTile > 0.5f ? kit.groundTile : Tile;
            int nx = Mathf.Max(1, Mathf.RoundToInt(rect.size.x / tile));
            int nz = Mathf.Max(1, Mathf.RoundToInt(rect.size.z / tile));
            float cx = rect.size.x / nx, cz = rect.size.z / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var target = new Bounds(new Vector3(rect.min.x + (i + 0.5f) * cx, bottom, rect.min.z + (j + 0.5f) * cz), new Vector3(cx, 0f, cz));
                    var go = Fit(kit.ground, parent, Quaternion.Euler(0f, ((i + j * 3) % 4) * 90f, 180f), target, VAlign.Bottom);
                    // 天井は影を落とさない(日光を遮ると部屋の中が真っ暗になり、謎解きが見えなくなる)
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
        }

        static void SetMaterial(Transform t, Material m)
        {
            var r = t.GetComponent<MeshRenderer>();
            if (r == null || m == null) return;
            Undo.RecordObject(r, "Dress Dungeon");
            r.sharedMaterial = m;
        }

        static void DressFloor(Box f, Kit kit, Transform parent, List<Bounds> keepOut, System.Random rng)
        {
            Bounds b = f.b;
            float tile = kit.groundTile > 0.5f ? kit.groundTile : Tile;
            int nx = Mathf.Max(1, Mathf.RoundToInt(b.size.x / tile));
            int nz = Mathf.Max(1, Mathf.RoundToInt(b.size.z / tile));
            float cx = b.size.x / nx, cz = b.size.z / nz;
            float top = b.max.y;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    // 厚みはモデルのまま(押しつぶすと石の凹凸が消える)。上面を床の高さにそろえ、下は箱の中に埋める
                    var target = new Bounds(
                        new Vector3(b.min.x + (i + 0.5f) * cx, top + 0.01f, b.min.z + (j + 0.5f) * cz),
                        new Vector3(cx, 0f, cz));
                    // 向きを変えて並べ、同じ模様の繰り返しを目立たなくする
                    Fit(kit.ground, parent, Quaternion.Euler(0f, ((i * 3 + j) % 4) * 90f, 0f), target, VAlign.Top);

                    // ところどころ床に鉄格子を埋め込む(仕掛けやスタート地点の近くは避ける)
                    if (kit.grate == null || rng.NextDouble() > GrateChance) continue;
                    var p = target.center + new Vector3((float)(rng.NextDouble() - 0.5) * cx * 0.4f, 0f, (float)(rng.NextDouble() - 0.5) * cz * 0.4f);
                    if (keepOut.Any(k => k.Contains(p + Vector3.up * 0.3f))) continue;
                    var g = Spawn(kit.grate, parent, Quaternion.Euler(0f, rng.Next(4) * 90f, 0f));
                    Bounds gb = WorldBounds(g);
                    g.transform.position += new Vector3(p.x - gb.center.x, top + 0.02f - gb.max.y, p.z - gb.center.z);
                }
        }

        static void DressWall(Box w, Kit kit, Transform parent, HashSet<Vector3Int> columnSpots)
        {
            Bounds b = w.b;
            if (b.size.y < 0.3f) return;
            bool alongX = b.size.x >= b.size.z;
            float len = alongX ? b.size.x : b.size.z;
            float thick = alongX ? b.size.z : b.size.x;
            Vector3 axis = alongX ? Vector3.right : Vector3.forward;
            Vector3 normal0 = alongX ? Vector3.forward : Vector3.right;

            // 両面に石壁を貼る(表が外を向くように)
            PanelFace(b, normal0, kit, parent);
            PanelFace(b, -normal0, kit, parent);

            // 壁の両端に柱(壁の長さの内側に収める。出入口をふさがない)
            if (kit.column != null && len >= 3f && b.size.y >= 2f)
            {
                float foot = thick + 0.3f;
                foreach (float end in new[] { 1f, -1f })
                {
                    Vector3 p = b.center + axis * end * (len / 2f - foot / 2f);
                    var key = Vector3Int.RoundToInt(new Vector3(p.x, b.min.y, p.z) * 2f);
                    if (!columnSpots.Add(key)) continue;
                    Fit(kit.column, parent, Quaternion.identity,
                        new Bounds(new Vector3(p.x, b.center.y, p.z), new Vector3(foot, b.size.y + 0.05f, foot)));
                }
            }
        }

        /// <summary>
        /// 箱の1つの側面(nrm の向きの面)を石壁で覆う。横にも縦にもおよそ4m ごとに並べるので、
        /// 高い壁でもレンガが縦に引き伸ばされない。
        /// </summary>
        static void PanelFace(Bounds b, Vector3 nrm, Kit kit, Transform parent)
        {
            bool faceAlongX = Mathf.Abs(nrm.z) > 0.5f; // 面の横方向が X
            float len = faceAlongX ? b.size.x : b.size.z;
            float thick = faceAlongX ? b.size.z : b.size.x;
            if (len < 0.2f || b.size.y < 0.2f) return;
            Vector3 axis = faceAlongX ? Vector3.right : Vector3.forward;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / Tile));
            int rows = Mathf.Max(1, Mathf.RoundToInt(b.size.y / Tile));
            float cell = len / n, rowH = b.size.y / rows;
            Vector3 face = b.center + nrm * (thick / 2f);
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < n; k++)
                {
                    Vector3 along = axis * (-len / 2f + (k + 0.5f) * cell);
                    Vector3 c = face + along + nrm * (PanelDepth / 2f - PanelEmbed);
                    c.y = b.min.y + (r + 0.5f) * rowH;
                    Vector3 size = faceAlongX ? new Vector3(cell, rowH, PanelDepth) : new Vector3(PanelDepth, rowH, cell);
                    Fit(kit.wall, parent, Quaternion.LookRotation(nrm), new Bounds(c, size));
                }
        }

        /// <summary>高台(周りの床より高い床)の4つの側面を石壁で覆う。</summary>
        static void DressRaisedSides(Box f, float lowestTop, Kit kit, Transform parent)
        {
            if (f.b.max.y < lowestTop + 0.5f) return;
            foreach (var nrm in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
                PanelFace(f.b, nrm, kit, parent);
        }

        /// <summary>内側を向いた面に、松明・壁飾り・小物を置く。</summary>
        static void DecorateWall(Box w, Kit kit, Transform parent, Vector3 center, List<Box> floors, List<Bounds> keepOut,
            bool dark, System.Random rng, ref int torches)
        {
            Bounds b = w.b;
            bool alongX = b.size.x >= b.size.z;
            float len = alongX ? b.size.x : b.size.z;
            float thick = alongX ? b.size.z : b.size.x;
            Vector3 axis = alongX ? Vector3.right : Vector3.forward;
            Vector3 nrm = alongX ? Vector3.forward : Vector3.right;
            Vector3 toCenter = center - b.center;
            if (Vector3.Dot(toCenter, nrm) < 0f) nrm = -nrm;
            Vector3 face = b.center + nrm * (thick / 2f + PanelDepth - PanelEmbed);
            float h = b.size.y;

            // 松明と壁飾り(交互)。暗いステージ(光の謎解き)では明かりを置かない
            if (h >= 2.2f && len >= 3f)
            {
                int slot = 0;
                for (float a = Mathf.Min(2f, len / 2f); a <= len - 1.5f; a += TorchSpacing, slot++)
                {
                    Vector3 p = face + axis * (-len / 2f + a);
                    bool useTorch = slot % 2 == 0 && !dark && kit.torch != null && torches < MaxTorchesPerStage;
                    if (useTorch)
                    {
                        float y = b.min.y + Mathf.Min(2.2f, h - 0.5f);
                        var torch = Against(kit.torch, parent, nrm, new Vector3(p.x, y, p.z));
                        var light = new GameObject("TorchLight").AddComponent<Light>();
                        light.transform.SetParent(torch.transform, false);
                        light.transform.position = new Vector3(p.x, y + 0.25f, p.z) + nrm * 0.45f;
                        light.type = LightType.Point;
                        light.color = new Color(1f, 0.62f, 0.3f);
                        light.range = 7f;
                        light.intensity = 1.6f;
                        light.shadows = LightShadows.None;
                        torches++;
                    }
                    else if (kit.wallDecor != null && h >= 3f)
                    {
                        Against(kit.wallDecor, parent, nrm, new Vector3(p.x, b.min.y + h * 0.7f, p.z));
                    }
                }
            }

            // 床の小物(壁ぎわ、仕掛けやスタート地点から離れた所だけ)
            if (kit.clutter.Length == 0) return;
            for (float a = 3f; a <= len - 1f; a += 6f)
            {
                int count = 1 + rng.Next(3);
                for (int i = 0; i < count; i++)
                {
                    float off = (float)(rng.NextDouble() - 0.5) * 1.6f;
                    float inward = 0.5f + (float)rng.NextDouble() * 0.5f;
                    Vector3 p = face + axis * (-len / 2f + a + off) + nrm * inward;
                    if (!TryFloorTop(p, floors, b.min.y, out float top)) continue;
                    var spot = new Vector3(p.x, top + 0.3f, p.z);
                    if (keepOut.Any(k => k.Contains(spot))) continue;
                    var prefab = kit.clutter[rng.Next(kit.clutter.Length)];
                    OnFloor(prefab, parent, Quaternion.Euler(0f, rng.Next(360), 0f), new Vector3(p.x, top + 0.04f, p.z),
                        ClutterScale(prefab.name));
                }
            }
        }

        static bool TryFloorTop(Vector3 p, List<Box> floors, float near, out float top)
        {
            top = 0f;
            foreach (var f in floors)
            {
                Bounds b = f.b;
                if (p.x < b.min.x + 0.4f || p.x > b.max.x - 0.4f || p.z < b.min.z + 0.4f || p.z > b.max.z - 0.4f) continue;
                if (Mathf.Abs(b.max.y - near) > 0.6f) continue; // 壁の足元と同じ高さの床だけ
                top = b.max.y;
                return true;
            }
            return false;
        }

        // ================================================================ 置き方
        static GameObject Spawn(GameObject prefab, Transform parent, Quaternion rot)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one;
            // 飾りなので当たり判定は切る(仕掛け・ビーム・移動に影響させない)
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return go;
        }

        /// <summary>高さの合わせ方。Fit = 箱の高さに伸び縮み、Top / Bottom = 高さはそのままで上面 / 下面を target の中心の高さに合わせる。</summary>
        enum VAlign { Fit, Top, Bottom }

        /// <summary>プレハブを target の箱にぴったり収まるよう、向き・大きさ・位置を合わせて置く。</summary>
        static GameObject Fit(GameObject prefab, Transform parent, Quaternion rot, Bounds target, VAlign valign = VAlign.Fit)
        {
            var go = Spawn(prefab, parent, rot);
            Bounds b = WorldBounds(go);
            if (b.size.sqrMagnitude < 1e-8f) return go;
            bool keepHeight = valign != VAlign.Fit;
            Vector3 k = new Vector3(Ratio(target.size.x, b.size.x), keepHeight ? 1f : Ratio(target.size.y, b.size.y), Ratio(target.size.z, b.size.z));
            // ワールド軸の倍率を、90度単位で回したローカル軸へ振り分ける
            Vector3 lx = rot * Vector3.right;
            bool xToX = Mathf.Abs(lx.x) > 0.5f;
            go.transform.localScale = new Vector3(xToX ? k.x : k.z, k.y, xToX ? k.z : k.x);
            b = WorldBounds(go);
            Vector3 delta = target.center - b.center;
            if (valign == VAlign.Top) delta.y = target.center.y - b.max.y;
            else if (valign == VAlign.Bottom) delta.y = target.center.y - b.min.y;
            go.transform.position += delta;
            return go;
        }

        static float Ratio(float want, float have) => have > 1e-4f ? want / have : 1f;

        /// <summary>壁に掛ける物。表(+Z)を nrm に向け、背中を壁の面に付ける。大きさはそのまま。</summary>
        static GameObject Against(GameObject prefab, Transform parent, Vector3 nrm, Vector3 anchorOnFace)
        {
            var go = Spawn(prefab, parent, Quaternion.LookRotation(nrm));
            Bounds b = WorldBounds(go);
            Vector3 back = b.center - Vector3.Scale(b.extents, nrm); // nrm は軸方向なので、これで背面の中心
            Vector3 delta = anchorOnFace - back;
            delta.y = anchorOnFace.y - b.center.y;
            go.transform.position += delta;
            return go;
        }

        /// <summary>
        /// 小物の大きさ。当たり判定が無いので、通路をふさいで見える大きな物は小さくする
        /// (Rock_01 は元が人の背丈ほどあり、すり抜けると不自然)。
        /// </summary>
        static float ClutterScale(string prefabName) => prefabName == "Rock_01" ? 0.35f : 1f;

        /// <summary>床に置く物。底面を p.y に合わせ、中心を p の真上にする。</summary>
        static GameObject OnFloor(GameObject prefab, Transform parent, Quaternion rot, Vector3 p, float scale = 1f)
        {
            var go = Spawn(prefab, parent, rot);
            go.transform.localScale = Vector3.one * scale;
            Bounds b = WorldBounds(go);
            go.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
            return go;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            // 非アクティブでも測れるよう、メッシュの頂点範囲から計算する
            bool has = false;
            Bounds total = default;
            foreach (var r in rends)
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds lb = mf.sharedMesh.bounds;
                var m = r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = m.MultiplyPoint3x4(c);
                    if (!has) { total = new Bounds(w, Vector3.zero); has = true; }
                    else total.Encapsulate(w);
                }
            }
            return has ? total : new Bounds(go.transform.position, Vector3.zero);
        }
    }
}
