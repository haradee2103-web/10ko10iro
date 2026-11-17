using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>往復する床。サファイア(凍結)で止まる。a・b は親(ステージ)から見たローカル座標。</summary>
    public class Mover : MonoBehaviour
    {
        public Vector3 a, b;

        void OnDrawGizmosSelected()
        {
            var p0 = transform.parent != null ? transform.parent.TransformPoint(a) : a;
            var p1 = transform.parent != null ? transform.parent.TransformPoint(b) : b;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(p0, p1);
            Gizmos.DrawWireCube(p0, transform.lossyScale);
            Gizmos.DrawWireCube(p1, transform.lossyScale);
        }
        public float speed = 3f;
        float t;
        Paintable p;

        void Start() => p = GetComponent<Paintable>();

        void Update()
        {
            if (p != null && p.Effective == Gem.Sapphire) return;
            float len = Mathf.Max(0.01f, Vector3.Distance(a, b));
            t += Time.deltaTime * speed / len;
            transform.localPosition = Vector3.Lerp(a, b, Mathf.PingPong(t, 1f));
        }
    }
}
