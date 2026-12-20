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

        public enum Kind { Auto, Ice, Wood }
        [Tooltip("燃え方の見た目。Auto は名前に Wood が入っていれば木(炎と煙)、それ以外は氷(湯気としずく)")]
        public Kind kind;
        public bool IsWood => kind == Kind.Wood || (kind == Kind.Auto && name.Contains("Wood"));
        bool melting;

        public void Melt()
        {
            if (melting) return;
            melting = true;
            StartCoroutine(MeltRoutine());
        }

        IEnumerator MeltRoutine()
        {
            if (TryGetComponent(out GrowIn grow)) grow.Finish(); // せり上がり中なら、先に元の大きさに
            float size = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            bool wood = IsWood;
            var rend = GetComponent<Renderer>();
            Bounds bounds = rend != null ? rend.bounds : new Bounds(transform.position, transform.lossyScale);
            Fx.Flash(transform.position, wood ? new Color(1f, 0.5f, 0.15f) : new Color(0.75f, 0.9f, 1f), size * 1.2f);
            Juice.Melted(transform.position, size, !wood);
            // 木は炎に包まれて煙が昇る(燃え移る間も燃え続ける)。氷は湯気が立ってしずくが落ちる
            if (wood) PowerFx.BurnUp(bounds, 0.5f + (spreadRadius > 0f ? spreadDelay : 0f));
            else PowerFx.MeltIce(bounds);
            Vector3 s0 = transform.localScale;
            Vector3 p0 = transform.position;
            float h0 = transform.lossyScale.y;
            if (spreadRadius > 0f) StartCoroutine(Spread());

            // 見た目: 木は黒く焦げて、中から赤く燃える。氷は透けていく
            Material mat = rend != null ? rend.material : null;
            Color c0 = mat == null ? Color.white : mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
            var charred = new Color(0.07f, 0.055f, 0.045f, c0.a);
            var ember = new Color(1f, 0.32f, 0.06f);

            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.5f);
                // 下を床に付けたまま崩れる(木は焦げてから一気に、氷はじわじわ)
                float squash = wood ? k * k : k;
                transform.localScale = Vector3.Lerp(s0, new Vector3(s0.x, 0.01f, s0.z), squash);
                transform.position = p0 - transform.up * (h0 - transform.lossyScale.y) * 0.5f;
                if (mat != null)
                {
                    if (wood)
                    {
                        Mat.SetColor(mat, Color.Lerp(c0, charred, Mathf.Clamp01(k * 2f)));
                        float glow = Mathf.Clamp01(k * 2.5f) * (0.6f + 0.6f * Mathf.PerlinNoise(Time.time * 12f, p0.x));
                        Mat.SetEmission(mat, ember * glow * 1.5f);
                    }
                    else
                    {
                        var c = c0;
                        c.a = c0.a * (1f - k * 0.8f);
                        Mat.SetColor(mat, c);
                    }
                }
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
