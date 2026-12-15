using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// オニキスに引かれている間だけ、その物を滑りやすくする(PhysMats.Smooth)。
    /// 引かれなくなって少したつと、元の摩擦に戻る(ほかの仕掛けや押す時の手触りは変えない)。
    /// ガーネット(重化)の物は引かれないので、この部品も付かない。
    /// </summary>
    public class OnyxPulled : MonoBehaviour
    {
        const float Hold = 0.3f;
        Collider[] cols;
        PhysicsMaterial[] baseMats;
        float lastPull;

        /// <summary>引いている間、毎回呼ぶ(Paintable.TickPull)。</summary>
        public static void Mark(Rigidbody r)
        {
            if (!r.TryGetComponent(out OnyxPulled o)) o = r.gameObject.AddComponent<OnyxPulled>();
            o.lastPull = Time.time;
        }

        void OnEnable()
        {
            cols = GetComponents<Collider>();
            baseMats = new PhysicsMaterial[cols.Length];
            for (int i = 0; i < cols.Length; i++)
            {
                baseMats[i] = cols[i].sharedMaterial;
                cols[i].sharedMaterial = PhysMats.Smooth;
            }
            lastPull = Time.time;
        }

        void FixedUpdate()
        {
            if (Time.time - lastPull > Hold) Destroy(this);
        }

        void OnDestroy()
        {
            if (cols == null) return;
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i].sharedMaterial == PhysMats.Smooth) cols[i].sharedMaterial = baseMats[i];
        }
    }
}
