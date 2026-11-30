using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ずっと回る棒など。サファイアで凍らせると止まる。</summary>
    public class Rotator : MonoBehaviour
    {
        public Vector3 axis = Vector3.right;
        public float degreesPerSecond = 15f;
        Paintable p;

        void Start() => p = GetComponent<Paintable>();

        void Update()
        {
            if (p != null && p.Effective == Gem.Sapphire) return;
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.World);
        }
    }
}
