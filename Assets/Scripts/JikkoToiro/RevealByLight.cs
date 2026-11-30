using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ダイヤ(光)の光が届く範囲でだけ見える物(見えない足場)。当たり判定はいつもある。</summary>
    public class RevealByLight : MonoBehaviour
    {
        public float range = 12f;
        Renderer rend;
        float fade;
        Material mat;
        Color baseColor;

        void Start()
        {
            rend = GetComponent<Renderer>();
            if (rend != null)
            {
                mat = rend.material;
                baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                rend.enabled = false;
            }
        }

        void Update()
        {
            if (rend == null) return;
            bool lit = false;
            Vector3 c = rend.bounds.center;
            foreach (var p in Paintable.All)
            {
                if (p.Effective != Gem.Diamond) continue;
                if (Vector3.Distance(p.Bounds.center, c) <= range) { lit = true; break; }
            }
            fade = Mathf.MoveTowards(fade, lit ? 1f : 0f, Time.deltaTime * 3f);
            rend.enabled = fade > 0.01f;
            if (rend.enabled) Mat.SetEmission(mat, new Color(0.35f, 0.45f, 0.6f) * fade);
        }
    }
}
