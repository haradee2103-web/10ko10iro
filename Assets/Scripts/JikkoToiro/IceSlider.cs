using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 氷の上の箱。氷の上にいる時か、サファイアで凍っている時(Paintable.slideWhenFrozen)は、
    /// 押すと縦横どちらかにまっすぐ、何かに当たるまで滑る。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class IceSlider : MonoBehaviour
    {
        [Tooltip("凍っていない(滑らない)時は重くて押せない")]
        public bool pushOnlyWhenSliding;
        public float slideSpeed = 6f;

        Rigidbody rb;
        Paintable p;
        Collider col;
        PhysicsMaterial baseMat;
        float baseDamping;
        RigidbodyConstraints baseConstraints;
        bool moving;
        float moveTime;

        public bool Sliding { get; private set; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            p = GetComponent<Paintable>();
            col = GetComponent<Collider>();
            baseMat = col != null ? col.sharedMaterial : null;
            baseDamping = rb.linearDamping;
            baseConstraints = rb.constraints;
        }

        void FixedUpdate()
        {
            if (rb.isKinematic) { Sliding = false; return; }
            bool frozen = p != null && p.slideWhenFrozen && p.Effective == Gem.Sapphire;
            bool onIce = false;
            float half = col != null ? col.bounds.extents.y : 0.5f;
            if (Physics.Raycast(rb.position, Vector3.down, out var hit, half + 0.25f, ~0, QueryTriggerInteraction.Ignore))
                onIce = hit.collider.GetComponent<IceSurface>() != null;
            bool heavy = p != null && p.Effective == Gem.Garnet;
            Sliding = (frozen || onIce) && !heavy;

            if (col != null && !heavy) col.sharedMaterial = Sliding ? PhysMats.Slip : baseMat;
            rb.linearDamping = Sliding ? 0.02f : baseDamping;

            if (moving)
            {
                Vector3 v = rb.linearVelocity;
                if (Time.time - moveTime > 0.15f && new Vector2(v.x, v.z).magnitude < 0.25f)
                {
                    moving = false;
                    rb.constraints = baseConstraints;
                    rb.linearVelocity = new Vector3(0f, v.y, 0f);
                }
            }
            else if (!Sliding && rb.constraints != baseConstraints) rb.constraints = baseConstraints;
        }

        /// <summary>プレイヤーが押した。押せたら true。</summary>
        public bool Push(Vector3 dir)
        {
            if (!Sliding) return pushOnlyWhenSliding; // 重くて押せない時は「普通の押し」もさせない
            if (moving) return true;
            Vector3 axis = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? new Vector3(Mathf.Sign(dir.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(dir.z));
            rb.constraints = baseConstraints | (axis.x != 0f ? RigidbodyConstraints.FreezePositionZ : RigidbodyConstraints.FreezePositionX);
            rb.linearVelocity = axis * slideSpeed + Vector3.up * rb.linearVelocity.y;
            moving = true;
            moveTime = Time.time;
            return true;
        }
    }
}
