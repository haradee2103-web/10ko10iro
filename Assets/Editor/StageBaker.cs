using System.Collections.Generic;
using System.IO;
using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 全10ステージを Assets/Scenes/Main.unity に「配置済みオブジェクト」として書き出すエディタ拡張。
    /// 書き出した後はシーン上で自由に動かしたり足したりして編集できる(再生時はシーンの配置がそのまま使われる)。
    /// メニュー: 十個十色 > ステージをシーンに配置
    /// ※ もう一度実行すると、シーン上のステージは作り直される(手で編集した分は消える)。
    /// </summary>
    public static class StageBaker
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string TemplateScene = "Assets/Scenes/SampleScene.unity";
        const float Spacing = 40f; // ステージどうしの間隔(X方向)

        [MenuItem("十個十色/ステージをシーンに配置 (Main.unity)")]
        public static void BakeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Bake(confirmOverwrite: true);
        }

        /// <summary>バッチモード用(確認なし)。</summary>
        public static void BakeBatch()
        {
            Bake(confirmOverwrite: false);
        }

        static void Bake(bool confirmOverwrite)
        {
            if (!File.Exists(ScenePath))
            {
                if (!AssetDatabase.CopyAsset(TemplateScene, ScenePath))
                {
                    var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(s, ScenePath);
                }
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Stages");
            if (existing != null)
            {
                if (confirmOverwrite && !EditorUtility.DisplayDialog("十個十色",
                        "Main.unity のステージを作り直します。\nシーン上で手で編集した内容は消えます。よろしいですか？", "作り直す", "やめる"))
                    return;
                Object.DestroyImmediate(existing);
            }

            EnsureFolder(Paintable.PaletteDir);
            var palette = new Palette();
            BuildPaintMaterials(palette);

            var stagesRoot = new GameObject("Stages").transform;
            var infos = new List<StageInfo>();
            Stages.MaterialProvider = palette.For;
            Stages.GemSpawner = SpawnGemPrefab;
            try
            {
                for (int i = 0; i < Stages.Count; i++) infos.Add(BuildOne(i, stagesRoot));
            }
            finally
            {
                Stages.MaterialProvider = null;
                Stages.GemSpawner = null;
            }

            // GameManager とプレイヤーもシーンに置く
            var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm == null) gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.stages = infos.ToArray();
            EditorUtility.SetDirty(gm);

            var player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (player == null)
            {
                var pgo = new GameObject("Player");
                pgo.AddComponent<CharacterController>();
                player = pgo.AddComponent<PlayerController>();
            }
            var cam = player.cam != null ? player.cam : Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            player.cam = cam;
            player.transform.position = infos[0].transform.TransformPoint(infos[0].spawn);
            EditorUtility.SetDirty(player);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = stagesRoot.gameObject;
            Debug.Log($"[十個十色] {Stages.Count} ステージを {ScenePath} に配置しました。シーン上で自由に編集できます。");
        }

        static string StageName(int i) => $"Stage{i + 1:00}_{Stages.GemAt(i)}{Stages.NumberAt(i)}";

        /// <summary>1ステージを原点で組み立ててから、決まった位置に並べる。</summary>
        static StageInfo BuildOne(int i, Transform stagesRoot)
        {
            var root = new GameObject(StageName(i)).transform;
            root.SetParent(stagesRoot, false);
            var def = Stages.Build(i, root);
            root.localPosition = Stages.PlacementOf(i);
            var info = root.gameObject.AddComponent<StageInfo>();
            info.index = i;
            info.CopyFrom(def);
            var crystals = CrystalModels.EnsureSet(); // 塗れる物は水晶モデルの形にする(当たり判定はそのまま)
            foreach (var p in root.GetComponentsInChildren<Paintable>(true))
            {
                var r = p.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = PaintMaterial(p.gem);
                CrystalLook.SwapMesh(p.GetComponent<MeshFilter>(), crystals);
            }
            return info;
        }

        /// <summary>
        /// 追加ステージ(各色 4〜7)だけを作り直す。β版の10ステージ(手で編集した分を含む)はそのまま残す。
        /// 作ったステージはダンジョン風に飾ってから保存する。
        /// </summary>
        [MenuItem("十個十色/追加ステージをシーンに配置 (各色 4〜7)")]
        public static void BakeExtraMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BakeExtra(confirm: true);
        }

        public static void BakeExtraBatch() => BakeExtra(confirm: false);

        static void BakeExtra(bool confirm)
        {
            if (!File.Exists(ScenePath)) { Bake(confirmOverwrite: false); return; }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var stagesGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Stages");
            if (stagesGo == null) { Bake(confirmOverwrite: false); return; }
            var stagesRoot = stagesGo.transform;

            var old = stagesRoot.GetComponentsInChildren<StageInfo>(true).Where(s => s.index >= Stages.BaseCount).ToArray();
            if (confirm && old.Length > 0 && !EditorUtility.DisplayDialog("十個十色",
                    $"追加ステージ {old.Length} 個を作り直します(β版の10ステージはそのまま)。\nよろしいですか？", "作り直す", "やめる"))
                return;
            foreach (var s in old) Object.DestroyImmediate(s.gameObject);

            EnsureFolder(Paintable.PaletteDir);
            var palette = new Palette();
            BuildPaintMaterials(palette);
            var built = new List<StageInfo>();
            Stages.MaterialProvider = palette.For;
            Stages.GemSpawner = SpawnGemPrefab;
            try
            {
                for (int i = Stages.BaseCount; i < Stages.Count; i++) built.Add(BuildOne(i, stagesRoot));
            }
            finally
            {
                Stages.MaterialProvider = null;
                Stages.GemSpawner = null;
            }

            DungeonDresser.DressStages(built);

            var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm != null)
            {
                gm.stages = stagesRoot.GetComponentsInChildren<StageInfo>(true).OrderBy(s => s.index).ToArray();
                EditorUtility.SetDirty(gm);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[十個十色] 追加ステージ {built.Count} 個を配置して飾り、{ScenePath} を保存しました。");
        }

        // ---------------------------------------------------------------- 宝石モデル(プレハブのリンクを保って配置)
        static GameObject SpawnGemPrefab(Gem g, Transform parent, float size, float tilt)
        {
            var prefab = GemLibrary.Prefab(g);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            GemLibrary.Fit(go, g, parent, size, tilt);
            return go;
        }

        // ---------------------------------------------------------------- マテリアル(アセットとして保存)
        static readonly Dictionary<Color, string> Names = new Dictionary<Color, string>
        {
            { Stages.FloorCol, "Floor" }, { Stages.WallCol, "Wall" }, { Stages.IceCol, "Ice" },
            { Stages.WoodCol, "Wood" }, { Stages.DoorCol, "Door" }, { Stages.GlassCol, "Glass" },
            { Stages.WaterCol, "Water" }, { Stages.WaterBedCol, "WaterBed" }, { Stages.PlateCol, "PressurePlate" },
            { Stages.GeneratorCol, "Generator" }, { Stages.ReceiverCol, "Receiver" }, { Stages.SensorCol, "LaserSensor" },
            { Stages.EmitterCol, "LaserEmitter" }, { Stages.GoalBaseCol, "GoalBase" }, { GemData.Colorless, "Paint_None" },
            { Stages.CrackCol, "CrackedFloor" }, { Stages.MetalCol, "Metal" }, { Stages.IceFloorCol, "IceFloor" },
            { Stages.GrateCol, "Grate" }, { Stages.MarkCol, "Mark" },
        };

        class Palette
        {
            readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

            public Material For(Color c)
            {
                if (cache.TryGetValue(c, out var m)) return m;
                string name = Names.TryGetValue(c, out var n) ? n : "Color_" + ColorUtility.ToHtmlStringRGBA(c);
                m = LoadOrCreate(name, c, c.a < 0.99f);
                cache[c] = m;
                return m;
            }
        }

        static Material LoadOrCreate(string name, Color c, bool transparent)
        {
            string path = $"{Paintable.PaletteDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = Mat.Make(c);
                AssetDatabase.CreateAsset(m, path);
            }
            Mat.SetColor(m, c);
            Mat.SetTransparent(m, transparent);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildPaintMaterials(Palette palette)
        {
            palette.For(GemData.Colorless);
            foreach (Gem g in System.Enum.GetValues(typeof(Gem)))
            {
                if (g == Gem.None) continue;
                Color c = GemData.ColorOf(g);
                bool phantom = g == Gem.Amethyst;
                if (phantom) c.a = 0.35f;
                var m = LoadOrCreate($"Paint_{g}", c, phantom);
                Mat.SetEmission(m, GemData.EmissionOf(g));
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.75f);
            }
        }

        static Material PaintMaterial(Gem g) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{Paintable.PaletteDir}/Paint_{g}.mat");

        // ---------------------------------------------------------------- その他
        static void AddToBuildSettings(string path)
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
