using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>レーザー発射装置。ダイヤ(光)の面で反射する。</summary>
    public class LaserEmitter : MonoBehaviour
    {
        LineRenderer lr;
        readonly List<Vector3> pts = new List<Vector3>();

        void Awake()
        {
            lr = gameObject.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mat.MakeUnlit(new Color(1f, 0.15f, 0.1f));
            lr.widthMultiplier = 0.06f;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            pts.Clear();
            Vector3 d = transform.forward;
            Vector3 o = transform.position + d * (transform.lossyScale.z * 0.5f + 0.02f);
            pts.Add(o);
            for (int i = 0; i < 12; i++)
            {
                if (!Physics.Raycast(o, d, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                {
                    pts.Add(o + d * 80f);
                    break;
                }
                pts.Add(hit.point);
                var sensor = hit.collider.GetComponent<LaserSensor>();
                if (sensor != null) { sensor.Hit(); break; }
                var p = hit.collider.GetComponent<Paintable>();
                if (p != null && p.Effective == Gem.Diamond)
                {
                    d = Vector3.Reflect(d, hit.normal);
                    o = hit.point + d * 0.01f;
                    continue;
                }
                if (p != null && p.laserPass)
                {
                    // 光っていない鏡板は、ただのガラス板。レーザーは素通りする
                    pts.RemoveAt(pts.Count - 1);
                    o = hit.point + d * 0.02f;
                    continue;
                }
                break;
            }
            lr.positionCount = pts.Count;
            lr.SetPositions(pts.ToArray());
        }
    }
}
