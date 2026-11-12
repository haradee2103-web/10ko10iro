using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>レーザーが当たると ON になるセンサー。</summary>
    public class LaserSensor : MonoBehaviour, IActivator
    {
        int lastHitFrame = -10;
        Material mat;
        public bool IsActive => Time.frameCount - lastHitFrame <= 2;
        public void Hit() => lastHitFrame = Time.frameCount;

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
        }

        void Update()
        {
            if (mat != null)
                Mat.SetEmission(mat, IsActive ? new Color(0.3f, 1f, 0.4f) * 2f : new Color(0.15f, 0.02f, 0.02f));
        }
    }
}
