using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 宝石プレハブ(Assets/Prefabs/Gems)への参照表。ゲームは実行時に組み立てるので、
    /// ビルド後も読めるよう Resources/GemLibrary.asset に置く(エディタ拡張が自動で作成・更新する)。
    /// </summary>
    public class GemLibrary : ScriptableObject
    {
        public const string ResourcePath = "GemLibrary";
        public const string PrefabDir = "Assets/Prefabs/Gems";

        [Tooltip("Gem の順番(None, Ruby, Sapphire, ...)で並べる")]
        public GameObject[] prefabs = new GameObject[11];

        static GemLibrary cached;
        static bool loaded;

        /// <summary>宝石プレハブを返す。無ければ null(呼び出し側は簡易表示にフォールバックする)。</summary>
        public static GameObject Prefab(Gem g)
        {
            if (g == Gem.None) return null;
            if (!loaded)
            {
                loaded = true;
                cached = Resources.Load<GemLibrary>(ResourcePath);
            }
            int i = (int)g;
            if (cached != null && cached.prefabs != null && i < cached.prefabs.Length && cached.prefabs[i] != null)
                return cached.prefabs[i];
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Gem_{g}.prefab");
#else
            return null;
#endif
        }

        /// <summary>宝石モデルを生成し、見た目の中心が parent の原点に来るよう配置する。直径 ≒ size(m)。</summary>
        /// <param name="flatTilt">平たい宝石(カボション等)を横から見ても分かるよう、この角度だけ前に傾ける。</param>
        public static GameObject Spawn(Gem g, Transform parent, float size, float flatTilt = 0f)
        {
            var prefab = Prefab(g);
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent, false);
            Fit(go, g, parent, size, flatTilt);
            return go;
        }

        /// <summary>生成済みの宝石モデルを、大きさ・傾き・中心をそろえて parent の原点に置く(エディタでの配置にも使う)。</summary>
        public static void Fit(GameObject go, Gem g, Transform parent, float size, float flatTilt)
        {
            go.name = $"Gem_{g}";
            go.transform.localPosition = Vector3.zero;

            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;
            foreach (var r in rends)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (Application.isPlaying)
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);

            Bounds b = WorldBounds(rends);
            if (flatTilt != 0f && b.size.y < 0.5f * Mathf.Max(b.size.x, b.size.z))
            {
                go.transform.localRotation = Quaternion.Euler(flatTilt, 0f, 0f) * go.transform.localRotation;
                b = WorldBounds(rends);
            }

            // 大きさをそろえる(モデルごとの大きさの差を吸収)
            float maxExt = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (maxExt > 1e-4f)
                go.transform.localScale *= size / maxExt; // parent は拡大縮小なしの入れ物を想定
            // 中心合わせ
            b = WorldBounds(rends);
            go.transform.position += parent.position - b.center;
        }

        static Bounds WorldBounds(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }
    }
}
