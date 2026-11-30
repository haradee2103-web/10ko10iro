using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 受電器の前の「差し込み口」。箱が入っても、すぐに電気が通らなければ押し戻す。
    /// </summary>
    public class PowerDock : MonoBehaviour
    {
        public PowerReceiver receiver;
        public Vector3 ejectLocal = new Vector3(0f, 2f, -5f);
        public float grace = 0.4f;
        Rigidbody inside;
        float since;

        void Update()
        {
            var b = GetComponent<Collider>() != null ? GetComponent<Collider>().bounds : new Bounds(transform.position, transform.lossyScale);
            Rigidbody found = null;
            foreach (var h in Physics.OverlapBox(b.center + Vector3.up * 0.6f, new Vector3(b.extents.x, 0.6f, b.extents.z)))
            {
                var r = h.attachedRigidbody;
                if (r == null) continue;
                Vector3 d = r.position - b.center;
                if (Mathf.Abs(d.x) > b.extents.x || Mathf.Abs(d.z) > b.extents.z) continue;
                found = r;
                break;
            }
            if (found != inside) { inside = found; since = 0f; }
            if (inside == null) return;
            if (!inside.isKinematic)
            {
                // 差し込み口の幅方向は真ん中にそろえる(左右の発電機・受電器に確実に触れるように)
                Vector3 side = transform.right;
                float off = Vector3.Dot(inside.position - b.center, side);
                inside.position -= side * off;
                inside.linearVelocity -= side * Vector3.Dot(inside.linearVelocity, side);
            }
            since += Time.deltaTime;
            if (receiver != null && receiver.IsActive) return;
            if (since > grace && !inside.isKinematic)
            {
                Vector3 v = transform.parent != null ? transform.parent.TransformDirection(ejectLocal) : ejectLocal;
                inside.linearVelocity = v;
                Juice.Deny();
                Fx.Flash(inside.position, new Color(1f, 0.85f, 0.2f), 1.6f);
                inside = null;
            }
        }
    }
}
