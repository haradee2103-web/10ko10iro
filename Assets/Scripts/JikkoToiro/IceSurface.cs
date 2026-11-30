using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>氷の面。乗った IceSlider の箱は押すと止まるまで滑る。</summary>
    public class IceSurface : MonoBehaviour
    {
        void Awake()
        {
            foreach (var c in GetComponents<Collider>()) c.sharedMaterial = PhysMats.Slip;
        }
    }
}
