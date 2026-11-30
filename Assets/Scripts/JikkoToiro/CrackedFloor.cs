using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ひびの入った床。重化(ガーネット)した物が乗ると割れて消える。</summary>
    public class CrackedFloor : MonoBehaviour
    {
        [Tooltip("一緒に壊れる物(床の上の送風機など)")]
        public List<GameObject> extra = new List<GameObject>();
        public float senseHeight = 2.2f;
        bool broken;

        void Update()
        {
            if (broken) return;
            var b = GetComponent<Collider>().bounds;
            Vector3 c = new Vector3(b.center.x, b.max.y + senseHeight * 0.5f, b.center.z);
            var hits = Physics.OverlapBox(c, new Vector3(b.extents.x, senseHeight * 0.5f, b.extents.z));
            foreach (var h in hits)
            {
                var r = h.attachedRigidbody;
                if (r == null || r.isKinematic) continue;
                var p = r.GetComponent<Paintable>();
                if (p == null || p.Effective != Gem.Garnet) continue;
                Break();
                return;
            }
        }

        void Break()
        {
            broken = true;
            var b = GetComponent<Collider>().bounds;
            Fx.Flash(b.center, new Color(0.6f, 0.4f, 0.3f), Mathf.Max(b.size.x, b.size.z) * 1.4f);
            Juice.Melted(b.center, Mathf.Max(b.size.x, b.size.z));
            foreach (var e in extra) if (e != null) Destroy(e);
            Destroy(gameObject);
        }
    }
}
