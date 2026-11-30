using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 感圧スイッチ。requireHeavy の場合はガーネット(重化)した物だけに反応。
    /// 幻影(アメジスト)の物はすり抜けるので反応しない。
    /// </summary>
    public class PressurePlate : MonoBehaviour, IActivator
    {
        public bool requireHeavy = true;
        [Tooltip("物(剛体)に反応する")]
        public bool countsBodies = true;
        [Tooltip("プレイヤーが乗っても反応する")]
        public bool countsPlayer;
        [Tooltip("この重さ以上の物だけに反応(鉄の箱など)")]
        public float minMass;
        [Tooltip("一度押されたら押されたまま")]
        public bool latch;

        public bool IsActive { get; private set; }
        Material mat;

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
        }

        void Update()
        {
            Vector3 half = new Vector3(transform.lossyScale.x * 0.5f, 0.5f, transform.lossyScale.z * 0.5f);
            Vector3 c = transform.position + Vector3.up * 0.5f;
            bool active = false;
            if (countsBodies)
            {
                var hits = Physics.OverlapBox(c, half);
                foreach (var h in hits)
                {
                    var r = h.attachedRigidbody;
                    if (r == null) continue;
                    Vector3 lp = r.position - transform.position;
                    if (Mathf.Abs(lp.x) > half.x || Mathf.Abs(lp.z) > half.z) continue; // 中心が乗っていること
                    var p = r.GetComponent<Paintable>();
                    if (p != null && p.Effective == Gem.Amethyst) continue; // 幻影はすり抜ける
                    if (requireHeavy && (p == null || p.Effective != Gem.Garnet)) continue;
                    if (minMass > 0f && r.mass < minMass) continue;
                    active = true;
                    break;
                }
            }
            if (!active && countsPlayer && PlayerController.Instance != null)
            {
                Vector3 lp = PlayerController.Instance.transform.position - transform.position;
                if (Mathf.Abs(lp.x) <= half.x + 0.2f && Mathf.Abs(lp.z) <= half.z + 0.2f && lp.y > -0.3f && lp.y < 0.6f) active = true;
            }
            if (latch && IsActive) active = true;
            if (active && !IsActive) Juice.Activated(transform.position, new Color(0.4f, 1f, 0.55f));
            IsActive = active;
            if (mat != null)
            {
                Mat.SetColor(mat, active ? new Color(0.3f, 1f, 0.5f) : new Color(0.55f, 0.2f, 0.2f));
                Mat.SetEmission(mat, active ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.25f, 0.05f, 0.05f));
            }
        }
    }
}
