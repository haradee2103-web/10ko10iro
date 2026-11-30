using UnityEngine;

namespace JikkoToiro
{
    /// <summary>往復する床。サファイア(凍結)で止まる。a・b は親(ステージ)から見たローカル座標。</summary>
    public class Mover : MonoBehaviour
    {
        public Vector3 a, b;
        public float speed = 3f;
        [Tooltip("色の状態を見る物(空なら同じ物の Paintable)")]
        public Paintable paint;
        float t;
        Paintable p;

        void OnDrawGizmosSelected()
        {
            var p0 = transform.parent != null ? transform.parent.TransformPoint(a) : a;
            var p1 = transform.parent != null ? transform.parent.TransformPoint(b) : b;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(p0, p1);
            Gizmos.DrawWireCube(p0, transform.lossyScale);
            Gizmos.DrawWireCube(p1, transform.lossyScale);
        }

        void Start()
        {
            p = paint != null ? paint : GetComponent<Paintable>();
            // 置いた位置から動き始める(止まった状態で置いた床が、溶けた瞬間に端へ飛ばないように)
            Vector3 ab = b - a;
            if (ab.sqrMagnitude > 0.0001f)
                t = Mathf.Clamp01(Vector3.Dot(transform.localPosition - a, ab) / ab.sqrMagnitude);
        }

        void Update()
        {
            if (p != null && p.Effective == Gem.Sapphire) return;
            float len = Mathf.Max(0.01f, Vector3.Distance(a, b));
            t += Time.deltaTime * speed / len;
            transform.localPosition = Vector3.Lerp(a, b, Mathf.PingPong(t, 1f));
        }
    }
}
