using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>サファイア(凍結)で氷の足場が作られる水面。</summary>
    public class WaterVolume : MonoBehaviour
    {
        public static readonly List<WaterVolume> All = new List<WaterVolume>();

        public float iceTopY = 0f;
        [Tooltip("凍らせると水全体が一枚の氷になる(水路など)")]
        public bool freezeWhole;
        [Tooltip("トパーズ(通電)の物が沈むと、水全体に電気が流れる")]
        public bool conductive;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
