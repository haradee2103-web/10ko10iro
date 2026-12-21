using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// オニキスに引かれている間だけ、その物を滑りやすくする(PhysMats.Smooth)。
    /// 引かれなくなって少したつと、元の摩擦に戻る(ほかの仕掛けや押す時の手触りは変えない)。
    /// ガーネット(重化)の物は引かれないので、この部品も付かない。
    /// 引かれている間は、その物からオニキスの中心へ紫の細い線を出す(何が引かれているか一目で分かる)。
    /// </summary>
    public class OnyxPulled : MonoBehaviour
    {
        const float Hold = 0.3f;
        Collider[] cols;
        PhysicsMaterial[] baseMats;
        float lastPull;
        Vector3 pullCenter;
        LineRenderer line;
        static Material lineMat;

        /// <summary>引いている間、毎回呼ぶ(Paintable.TickPull)。center = 引いているオニキスの中心。</summary>
        public static void Mark(Rigidbody r, Vector3 center)
        {
            if (!r.TryGetComponent(out OnyxPulled o)) o = r.gameObject.AddComponent<OnyxPulled>();
            o.lastPull = Time.time;
            o.pullCenter = center;
        }

        void LateUpdate()
        {
            if (line == null)
            {
                if (lineMat == null) lineMat = Mat.MakeUnlit(new Color(0.75f, 0.5f, 1f, 0.55f), true);
                var go = new GameObject("OnyxPullLine"); // 物の子にしない(大きさの比率で線がゆがむため)
                line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.sharedMaterial = lineMat;
                line.widthMultiplier = 0.03f;
                line.positionCount = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
            }
            line.SetPosition(0, transform.position);
            line.SetPosition(1, pullCenter);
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
            if (line != null) Destroy(line.gameObject);
            if (cols == null) return;
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i].sharedMaterial == PhysMats.Smooth) cols[i].sharedMaterial = baseMats[i];
        }
    }
}
