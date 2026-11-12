using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>塗った・脱色した時などの広がって消える光。</summary>
    public class Fx : MonoBehaviour
    {
        float t;
        const float Dur = 0.45f;
        float size;
        Material m;
        Color c;

        public static void Flash(Vector3 pos, Color color, float size = 1.5f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "Fx";
            DestroyImmediate(g.GetComponent<Collider>());
            g.transform.position = pos;
            var fx = g.AddComponent<Fx>();
            fx.size = size;
            fx.c = color;
            fx.m = Mat.MakeUnlit(color, true);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = fx.m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.localScale = Vector3.one * 0.1f;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / Dur;
            transform.localScale = Vector3.one * Mathf.Lerp(0.2f, size, k);
            Color cc = c;
            cc.a = 0.5f * (1f - k);
            Mat.SetColor(m, cc);
            if (t >= Dur) Destroy(gameObject);
        }
    }
}
