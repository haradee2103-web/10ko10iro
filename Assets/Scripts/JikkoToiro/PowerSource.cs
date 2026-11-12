using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>発電機。</summary>
    public class PowerSource : MonoBehaviour
    {
        public static readonly List<PowerSource> All = new List<PowerSource>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
