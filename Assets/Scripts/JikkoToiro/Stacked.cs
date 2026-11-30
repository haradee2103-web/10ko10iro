using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>OnyxCarrier が降ろした箱。決まった位置へ落ちて固定される。</summary>
    public class Stacked : MonoBehaviour
    {
        public Vector3 target;
        float t;
        Vector3 from;
        bool started;

        void Update()
        {
            if (!started) { started = true; from = transform.localPosition; }
            t += Time.deltaTime / 0.45f;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, target, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.8f;
            transform.localPosition = p;
            transform.localRotation = Quaternion.identity;
            if (k >= 1f)
            {
                Juice.Landed(6f);
                enabled = false;
            }
        }
    }
}
