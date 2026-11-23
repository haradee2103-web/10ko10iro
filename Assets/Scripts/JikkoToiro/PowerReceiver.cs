using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>受電器。発電機からトパーズ(通電)でつながると ON。</summary>
    public class PowerReceiver : MonoBehaviour, IActivator
    {
        public static readonly List<PowerReceiver> All = new List<PowerReceiver>();
        public bool IsActive { get; set; }
        Material mat;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
        }

        bool wasActive;

        void Update()
        {
            if (IsActive && !wasActive) Juice.Activated(transform.position, new Color(1f, 0.85f, 0.25f));
            wasActive = IsActive;
            if (mat != null)
                Mat.SetEmission(mat, IsActive ? new Color(1f, 0.85f, 0.2f) * 2f : new Color(0.1f, 0.08f, 0.02f));
        }
    }
}
