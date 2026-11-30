using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>摩擦なしの面(すべる坂など)。重化した物だけは止まれる。</summary>
    public class Slippery : MonoBehaviour
    {
        void Awake()
        {
            foreach (var c in GetComponents<Collider>()) c.sharedMaterial = PhysMats.Slip;
        }
    }
}
