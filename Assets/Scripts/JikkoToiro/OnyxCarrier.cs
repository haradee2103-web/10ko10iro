using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// オニキスの動く台。引き寄せて触れた箱をくっつけて運び、端の「降ろし場」に着くと決まった位置に積み上げる。
    /// </summary>
    public class OnyxCarrier : MonoBehaviour
    {
        public Paintable body;
        [Tooltip("ここに入った箱を降ろす(親から見たローカルの範囲)")] public Bounds dropZone;
        [Tooltip("降ろした箱を置く場所(親から見たローカル。順に埋まる)")] public List<Vector3> slots = new List<Vector3>();

        readonly List<Rigidbody> carried = new List<Rigidbody>();
        int filled;

        void Update()
        {
            if (body == null) return;
            Transform stage = transform.parent;
            if (body.Effective == Gem.Onyx)
            {
                Bounds b = body.Bounds;
                b.Expand(0.3f);
                foreach (var h in Physics.OverlapBox(b.center, b.extents))
                {
                    var r = h.attachedRigidbody;
                    if (r == null || r.isKinematic || carried.Contains(r) || r.GetComponent<Stacked>() != null) continue;
                    // 補間が残っていると、親(動く床)と一緒に動けず少しずつ置いていかれる(降ろし場に届かない)
                    r.interpolation = RigidbodyInterpolation.None;
                    var pp = r.GetComponent<Paintable>();
                    if (pp != null) pp.Pin(); // 速度を 0 にしてから止める(止めた後に速度を触ると警告が出る)
                    r.isKinematic = true;
                    r.transform.SetParent(transform, true);
                    carried.Add(r);
                    Juice.Activated(r.position, new Color(0.5f, 0.3f, 0.7f));
                }
            }
            for (int i = carried.Count - 1; i >= 0; i--)
            {
                var r = carried[i];
                if (r == null) { carried.RemoveAt(i); continue; }
                Vector3 lp = stage != null ? stage.InverseTransformPoint(r.position) : r.position;
                if (!dropZone.Contains(lp) || filled >= slots.Count) continue;
                carried.RemoveAt(i);
                r.transform.SetParent(stage, true);
                var s = r.gameObject.AddComponent<Stacked>();
                s.target = slots[filled++];
            }
        }
    }
}
