using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// ビームを当てられる物(Paintable)を水晶の見た目にする。
    /// - 形: Unity 標準の Cube / Sphere のメッシュを、Blender で作った水晶モデル(CrystalMeshSet)に差し替える。
    ///   大きさは同じ(Cube = -0.5〜0.5 の立方体、Sphere = 直径1)なので、当たり判定・スケール・位置はそのまま
    /// - 色: マテリアルを水晶シェーダー(JikkoToiro/Crystal)にする。シェーダーは URP/Lit と同じ名前の項目を使うので、
    ///   色・発光・半透明の切り替えはそのまま効く
    /// </summary>
    public static class CrystalLook
    {
        public const string ShaderName = "JikkoToiro/Crystal";
        static Shader shader;
        static bool searched;

        public static Shader Shader
        {
            get
            {
                if (!searched) { shader = Shader.Find(ShaderName); searched = true; }
                return shader;
            }
        }

        /// <summary>この物専用のマテリアル m を水晶にする(形も水晶モデルに差し替える)。塗れない物には鉄の帯を巻く。</summary>
        public static void Apply(Material m, Renderer r, bool canPaint)
        {
            var mf = r != null ? r.GetComponent<MeshFilter>() : null;
            SwapMesh(mf, CrystalMeshSet.Get());
            if (m == null || Shader == null) return;
            if (m.shader != Shader) m.shader = Shader; // 同じ名前の項目(色・発光・半透明の設定)は引き継がれる
            UseGlassQueue(m);
            // 箱の辺を光らせる処理(_Box)は、元の Cube のままの時だけ使う。水晶モデルは丸めた辺そのものが光る
            bool box = mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Cube");
            m.SetFloat("_Box", box ? 1f : 0f);
            SetLocked(m, !canPaint);
        }

        /// <summary>
        /// 不透明の水晶は、後ろの景色(URP の Opaque Texture)を透かして描くので、不透明な物を描き終えた後に描く。
        /// 描く順はシェーダーの Queue(Transparent-100)に任せる。半透明(幻影)の時は Mat.SetTransparent の順のまま。
        /// </summary>
        public static void UseGlassQueue(Material m)
        {
            if (m == null || m.shader != Shader) return;
            bool transparent = m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
            if (!transparent) m.renderQueue = -1;
        }

        public static void SetLocked(Material m, bool locked)
        {
            if (m != null && m.HasProperty("_Locked")) m.SetFloat("_Locked", locked ? 1f : 0f);
        }

        /// <summary>
        /// Unity 標準の Cube なら水晶ブロック、Sphere なら水晶オーブにする。差し替えたら true。
        /// 古い水晶モデル(名前が CrystalBlock で始まる別のメッシュ)や、メッシュが見つからない物
        /// (消したモデルを指していた物。当たり判定の形で決める)も今のモデルにする。
        /// </summary>
        public static bool SwapMesh(MeshFilter mf, CrystalMeshSet set)
        {
            if (mf == null || set == null) return false;
            var cur = mf.sharedMesh;
            bool block, ball;
            if (cur == null)
            {
                block = mf.GetComponent<BoxCollider>() != null;
                ball = !block && mf.GetComponent<SphereCollider>() != null;
            }
            else
            {
                block = cur.name == "Cube" || (cur.name.StartsWith("CrystalBlock") && !set.IsCrystal(cur));
                ball = cur.name == "Sphere" || (cur.name.StartsWith("CrystalOrb") && cur != set.orb);
            }
            Mesh next = block ? set.Block(BlockIndex(mf.transform.position)) : ball ? set.orb : null;
            if (next == null || next == cur) return false;
            mf.sharedMesh = next;
            return true;
        }

        /// <summary>ブロックの形違いを位置で決める(同じ場所なら毎回同じ形。エディタと再生中で一致する)。</summary>
        public static int BlockIndex(Vector3 worldPos)
        {
            int x = Mathf.RoundToInt(worldPos.x * 2f), y = Mathf.RoundToInt(worldPos.y * 2f), z = Mathf.RoundToInt(worldPos.z * 2f);
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (int)(h % 3u);
            }
        }
    }
}
