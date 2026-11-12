using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>往復する床。サファイア(凍結)で止まる。</summary>
    public class Mover : MonoBehaviour
    {
        public Vector3 a, b;
        public float speed = 3f;
        float t;
        Paintable p;

        void Start() => p = GetComponent<Paintable>();

        void Update()
        {
            if (p != null && p.Effective == Gem.Sapphire) return;
            float len = Mathf.Max(0.01f, Vector3.Distance(a, b));
            t += Time.deltaTime * speed / len;
            transform.position = Vector3.Lerp(a, b, Mathf.PingPong(t, 1f));
        }
    }
}
