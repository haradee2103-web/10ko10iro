using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>感圧スイッチ。requireHeavy の場合はガーネット(重化)した物だけに反応。</summary>
    public class PressurePlate : MonoBehaviour, IActivator
    {
        public bool requireHeavy = true;
        public bool IsActive { get; private set; }
        Material mat;

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
        }

        void Update()
        {
            Vector3 half = new Vector3(transform.lossyScale.x * 0.5f, 0.5f, transform.lossyScale.z * 0.5f);
            Vector3 c = transform.position + Vector3.up * 0.5f;
            var hits = Physics.OverlapBox(c, half);
            bool active = false;
            foreach (var h in hits)
            {
                var r = h.attachedRigidbody;
                if (r == null) continue;
                Vector3 lp = r.position - transform.position;
                if (Mathf.Abs(lp.x) > half.x || Mathf.Abs(lp.z) > half.z) continue; // 中心が乗っていること
                if (requireHeavy)
                {
                    var p = r.GetComponent<Paintable>();
                    if (p == null || p.Effective != Gem.Garnet) continue;
                }
                active = true;
                break;
            }
            if (active && !IsActive) Juice.Activated(transform.position, new Color(0.4f, 1f, 0.55f));
            IsActive = active;
            if (mat != null)
            {
                Mat.SetColor(mat, active ? new Color(0.3f, 1f, 0.5f) : new Color(0.55f, 0.2f, 0.2f));
                Mat.SetEmission(mat, active ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.25f, 0.05f, 0.05f));
            }
        }
    }
}
