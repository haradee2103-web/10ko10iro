using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>水に浮かぶ箱。ふだんは高く浮いて揺れ、重化すると沈んで水面すれすれで止まる。</summary>
    public class Floater : MonoBehaviour
    {
        [Tooltip("浮いている時の中心の高さ(親から見たローカル)")] public float floatY = 1f;
        [Tooltip("沈んだ時の中心の高さ(親から見たローカル)")] public float sunkY = -1f;
        public float bob = 0.12f;
        Paintable p;
        float phase;

        void Start()
        {
            p = GetComponent<Paintable>();
            phase = transform.localPosition.z * 1.7f;
        }

        void Update()
        {
            bool sunk = p != null && p.Effective == Gem.Garnet;
            float target = sunk ? sunkY : floatY + Mathf.Sin(Time.time * 1.8f + phase) * bob;
            var lp = transform.localPosition;
            lp.y = Mathf.MoveTowards(lp.y, target, (sunk ? 2.5f : 1.5f) * Time.deltaTime);
            transform.localPosition = lp;
        }
    }
}
