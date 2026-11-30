using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>光センサー。ダイヤ(光)の物が近くにあると ON。</summary>
    public class LightSensor : MonoBehaviour, IActivator
    {
        public float radius = 2.5f;
        public bool IsActive { get; private set; }
        Material mat;

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
        }

        void Update()
        {
            bool on = false;
            foreach (var p in Paintable.All)
                if (p.Effective == Gem.Diamond && Vector3.Distance(p.Bounds.ClosestPoint(transform.position), transform.position) <= radius) { on = true; break; }
            if (on && !IsActive) Juice.Activated(transform.position, new Color(0.7f, 0.9f, 1f));
            IsActive = on;
            if (mat != null) Mat.SetEmission(mat, on ? new Color(0.6f, 0.9f, 1f) * 2f : new Color(0.05f, 0.08f, 0.12f));
        }
    }
}
