using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 塗れる物(Paintable)の水晶モデル(Assets/Models/Crystal)への参照表。
    /// 再生中も読めるよう Resources/CrystalMeshes.asset に置く(メニュー「塗れる物を水晶モデルにする」が作成・更新する)。
    /// モデルは Tools/Blender/make_crystals.py で作る。
    /// </summary>
    public class CrystalMeshSet : ScriptableObject
    {
        public const string ResourcePath = "CrystalMeshes";
        public const string ModelDir = "Assets/Models/Crystal";
        public static readonly string[] BlockNames = { "CrystalBlockA", "CrystalBlockB", "CrystalBlockC" };
        public const string OrbName = "CrystalOrb";

        [Tooltip("箱(Cube)の代わり。形違い")]
        public Mesh[] blocks = new Mesh[3];
        [Tooltip("球(Sphere)の代わり")]
        public Mesh orb;

        static CrystalMeshSet cached;
        static bool loaded;

        public static CrystalMeshSet Get()
        {
            if (!loaded)
            {
                loaded = true;
                cached = Resources.Load<CrystalMeshSet>(ResourcePath);
            }
            return cached;
        }

        public Mesh Block(int i) => blocks != null && blocks.Length > 0 ? blocks[((i % blocks.Length) + blocks.Length) % blocks.Length] : null;

        public bool IsCrystal(Mesh m)
        {
            if (m == null) return false;
            if (m == orb) return true;
            if (blocks != null) foreach (var b in blocks) if (b == m) return true;
            return false;
        }
    }
}
