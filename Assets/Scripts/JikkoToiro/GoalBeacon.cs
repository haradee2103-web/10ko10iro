using UnityEngine;
using UnityEngine.Rendering;

namespace JikkoToiro
{
    /// <summary>
    /// ゴールから天井まで立つ、宝石の色の光の柱(当たり判定なし、ゆっくり脈打つ)。
    /// 遊ぶ時に GameManager が複製したステージの中に立てる(シーンの原本には置かない)。
    /// </summary>
    public class GoalBeacon : MonoBehaviour
    {
        Color color;
        Transform outerT;
        Material outer, inner;

        public static GoalBeacon Create(Transform stageRoot, Transform goal, Color color)
        {
            Vector3 basePos = goal.position + Vector3.down * 0.9f; // ゴールの台の上から
            float height = Mathf.Max(3f, CeilingAbove(stageRoot, goal, basePos) - basePos.y);

            var go = new GameObject("GoalBeacon");
            go.transform.SetParent(stageRoot, false);
            go.transform.position = basePos;
            var b = go.AddComponent<GoalBeacon>();
            b.color = color;
            b.outerT = b.Column("Outer", 1.3f, height, out b.outer);
            b.Column("Inner", 0.4f, height, out b.inner);
            b.Update();
            return b;
        }

        /// <summary>ゴールの真上にある一番低い物(天井)の高さ。見つからなければ少し上まで。</summary>
        static float CeilingAbove(Transform stageRoot, Transform goal, Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var r in stageRoot.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(goal)) continue;
                Bounds b = r.bounds;
                if (b.size == Vector3.zero || b.min.y < p.y + 2.5f) continue;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                best = Mathf.Min(best, b.min.y);
            }
            return best < float.MaxValue ? best : p.y + 8f;
        }

        Transform Column(string name, float width, float height, out Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = name;
            DestroyImmediate(c.GetComponent<Collider>()); // 当たり判定なし(ビームも素通り)
            c.transform.SetParent(transform, false);
            c.transform.localPosition = Vector3.up * (height * 0.5f);
            c.transform.localScale = new Vector3(width, height * 0.5f, width);
            var r = c.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            m = Mat.MakeUnlit(color, true);
            r.sharedMaterial = m;
            return c.transform;
        }

        void Update()
        {
            // ゆっくり脈打つ(約3.5秒で1往復)
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.8f);
            Mat.SetColor(outer, new Color(color.r, color.g, color.b, Mathf.Lerp(0.05f, 0.14f, s)));
            Mat.SetColor(inner, new Color(color.r, color.g, color.b, Mathf.Lerp(0.22f, 0.45f, s)));
            float wo = Mathf.Lerp(1.15f, 1.45f, s);
            outerT.localScale = new Vector3(wo, outerT.localScale.y, wo);
        }

        void OnDestroy()
        {
            if (outer != null) Destroy(outer);
            if (inner != null) Destroy(inner);
        }
    }
}
