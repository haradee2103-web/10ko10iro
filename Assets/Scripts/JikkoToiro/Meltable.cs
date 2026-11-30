using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ルビー(燃焼)で溶ける・燃える物(氷・木)。spreadRadius があると、燃えた時に近くの燃える物へ火が移る。</summary>
    public class Meltable : MonoBehaviour
    {
        [Tooltip("0 より大きいと、燃えた時にこの距離までの「火が移る物」に燃え移る(木の橋など)")]
        public float spreadRadius;
        public float spreadDelay = 0.3f;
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
            if (spreadRadius > 0f) StartCoroutine(Spread());
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(s0, new Vector3(s0.x, 0.01f, s0.z), t / 0.5f);
                yield return null;
            }
            // 燃え移る前に消えないよう、広がり終わるまで待つ(当たり判定はもう無くす)
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            foreach (var r in GetComponents<Renderer>()) r.enabled = false;
            while (spreading) yield return null;
            Destroy(gameObject);
        }

        bool spreading;

        IEnumerator Spread()
        {
            spreading = true;
            var b = new Bounds(transform.position, transform.lossyScale);
            var r0 = GetComponent<Renderer>();
            if (r0 != null) b = r0.bounds;
            yield return new WaitForSeconds(spreadDelay);
            b.Expand(spreadRadius * 2f);
            foreach (var h in Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            {
                var m = h.GetComponent<Meltable>();
                if (m != null && m != this && m.spreadRadius > 0f) m.Melt();
            }
            spreading = false;
        }
    }
}
