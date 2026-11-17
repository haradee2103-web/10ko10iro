using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 色が付いた物の上に浮かぶ小さな宝石。どの色(属性)が付いているかを一目で分かるようにする。
    /// オパールは「いま効いている属性」の宝石を表示する。
    /// </summary>
    public class GemMarker : MonoBehaviour
    {
        const float Size = 0.7f;
        Paintable target;
        float phase;

        public static GemMarker Create(Paintable target, Gem g)
        {
            var holder = new GameObject($"GemMarker({g})");
            holder.transform.SetParent(target.transform.parent, false);
            holder.transform.position = Position(target, 0f);
            if (GemLibrary.Spawn(g, holder.transform, Size, 60f) == null)
            {
                Destroy(holder);
                return null;
            }
            var m = holder.AddComponent<GemMarker>();
            m.target = target;
            m.phase = Random.value * 6f;
            return m;
        }

        static Vector3 Position(Paintable t, float bob)
        {
            Bounds b = t.Bounds;
            float y = Mathf.Max(b.max.y + 0.6f, 0.6f) + bob; // 水中のブイなどでも水面より上に出す
            return new Vector3(b.center.x, y, b.center.z);
        }

        void LateUpdate()
        {
            if (target == null) { Destroy(gameObject); return; }
            transform.position = Position(target, Mathf.Sin(Time.time * 2f + phase) * 0.08f);
            transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
        }
    }
}
