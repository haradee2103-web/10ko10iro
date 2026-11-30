using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
/// <summary>扉などを動かす「条件」。</summary>
    public interface IActivator
    {
        bool IsActive { get; }
    }

    /// <summary>トパーズ同士・発電機・受電器が接していれば電気が流れる。</summary>
    public static class PowerSystem
    {
        static readonly List<Bounds> nodeBounds = new List<Bounds>();
        static readonly List<object> nodes = new List<object>();

        public static void Tick()
        {
            nodes.Clear();
            nodeBounds.Clear();
            var queue = new Queue<int>();

            foreach (var s in PowerSource.All)
            {
                queue.Enqueue(nodes.Count);
                nodes.Add(s);
                nodeBounds.Add(BoundsOf(s.gameObject));
            }
            foreach (var r in PowerReceiver.All)
            {
                r.IsActive = false;
                nodes.Add(r);
                nodeBounds.Add(BoundsOf(r.gameObject));
            }
            foreach (var p in Paintable.All)
            {
                p.Powered = false;
                if (p.Effective != Gem.Topaz) continue;
                nodes.Add(p);
                nodeBounds.Add(p.Bounds);
            }
            // トパーズが沈んでいる水は、水全体が電気を通す
            foreach (var w in WaterVolume.All)
            {
                if (!w.conductive) continue;
                var wc = w.GetComponent<Collider>();
                if (wc == null) continue;
                Bounds wb = wc.bounds;
                bool charged = false;
                foreach (var p in Paintable.All)
                    if (p.Effective == Gem.Topaz && wb.Intersects(p.Bounds)) { charged = true; break; }
                if (!charged) continue;
                nodes.Add(w);
                nodeBounds.Add(wb);
            }

            var visited = new bool[nodes.Count];
            foreach (int i in queue) visited[i] = true;
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Bounds bi = nodeBounds[i];
                bi.Expand(0.3f);
                for (int j = 0; j < nodes.Count; j++)
                {
                    if (visited[j] || !bi.Intersects(nodeBounds[j])) continue;
                    visited[j] = true;
                    if (nodes[j] is PowerReceiver rec) rec.IsActive = true;
                    else if (nodes[j] is Paintable pp) { pp.Powered = true; queue.Enqueue(j); }
                    else if (nodes[j] is WaterVolume) queue.Enqueue(j);
                }
            }
        }

        static Bounds BoundsOf(GameObject g)
        {
            var r = g.GetComponent<Renderer>();
            return r != null ? r.bounds : new Bounds(g.transform.position, g.transform.lossyScale);
        }
    }
}
