using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>天井から箱をくり返し落とす。止めた(幻影・空中で固まった)箱がある間は落とさない。</summary>
    public class Dropper : MonoBehaviour
    {
        public GameObject template;
        public float interval = 2.6f;
        [Tooltip("この高さ(ローカル)より下に落ちた箱は消す")] public float killY = -6f;
        readonly List<Paintable> live = new List<Paintable>();
        float timer = 0.5f;

        void Update()
        {
            Transform stage = transform.parent;
            bool holding = false;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                if (p == null) { live.RemoveAt(i); continue; }
                if (p.Held || p.Effective == Gem.Amethyst) holding = true;
                float y = stage != null ? stage.InverseTransformPoint(p.transform.position).y : p.transform.position.y;
                if (y < killY) { Destroy(p.gameObject); live.RemoveAt(i); }
            }
            if (holding || template == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;
            var g = Instantiate(template, template.transform.parent);
            g.name = "FallingCrate";
            g.transform.position = transform.position;
            g.SetActive(true);
            var pp = g.GetComponent<Paintable>();
            if (pp != null) live.Add(pp);
        }
    }
}
