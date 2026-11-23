using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ルビー(燃焼)で溶ける・燃える物(氷・木)。</summary>
    public class Meltable : MonoBehaviour
    {
        bool melting;

        public void Melt()
        {
            if (melting) return;
            melting = true;
            StartCoroutine(MeltRoutine());
        }

        IEnumerator MeltRoutine()
        {
            float size = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            Fx.Flash(transform.position, new Color(1f, 0.5f, 0.15f), size * 1.2f);
            Juice.Melted(transform.position, size);
            Vector3 s0 = transform.localScale;
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(s0, new Vector3(s0.x, 0.01f, s0.z), t / 0.5f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
