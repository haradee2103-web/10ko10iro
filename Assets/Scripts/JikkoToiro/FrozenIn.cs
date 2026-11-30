using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>氷や岩の中に閉じ込められた物。中身(閉じ込め役)が無くなると動き出す。</summary>
    public class FrozenIn : MonoBehaviour
    {
        public GameObject shell;
        Rigidbody rb;

        void Start()
        {
            rb = GetComponent<Rigidbody>();
            if (rb != null && shell != null) rb.isKinematic = true;
        }

        void Update()
        {
            if (shell != null || rb == null) return;
            rb.isKinematic = false;
            rb.WakeUp();
            enabled = false;
        }
    }
}
