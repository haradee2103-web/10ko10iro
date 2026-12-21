using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// オニキス(引力)・パール(浄化)の届く範囲を、床にはっきり描く(Paintable.SpawnRing が付ける)。
    /// - ふちの線: 薄い塗りつぶしの円だけだと境目が分からないので、くっきりした輪を重ねる
    /// - オニキスだけ: ふちから中心へ向かう「く」の字の矢印が、ゆっくり内側へ流れる(引き寄せる向きが一目で分かる)
    /// 線はワールド座標で描く(親の円は平たく潰した円柱なので、子にすると形がゆがむため)。
    /// </summary>
    public class RangeRing : MonoBehaviour
    {
        const int Segments = 72, Arrows = 8;
        const float Cycle = 1.8f; // 矢印がふちから内側へ流れきるまでの秒数

        Vector3 center;
        float radius;
        Color color;
        bool inward;
        LineRenderer[] arrows;
        Material[] arrowMats;
        Material rimMat;

        public static void Attach(GameObject ringObj, Vector3 center, float radius, Color color, bool inward)
        {
            var rr = ringObj.AddComponent<RangeRing>();
            rr.center = center + Vector3.up * 0.02f;
            rr.radius = radius;
            rr.color = color;
            rr.inward = inward;
            rr.Build();
        }

        LineRenderer Line(string name, Material m, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = m;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        void Build()
        {
            rimMat = Mat.MakeUnlit(new Color(color.r, color.g, color.b, 0.8f), true);
            var rim = Line("Rim", rimMat, 0.07f);
            rim.loop = true;
            rim.positionCount = Segments;
            for (int i = 0; i < Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                rim.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }

            if (!inward) return;
            arrows = new LineRenderer[Arrows];
            arrowMats = new Material[Arrows];
            for (int i = 0; i < Arrows; i++)
            {
                arrowMats[i] = Mat.MakeUnlit(color, true);
                arrows[i] = Line("Arrow" + i, arrowMats[i], 0.06f);
                arrows[i].positionCount = 3;
            }
            Update();
        }

        void Update()
        {
            if (arrows == null) return;
            float size = Mathf.Clamp(radius * 0.06f, 0.25f, 0.6f);
            for (int i = 0; i < Arrows; i++)
            {
                // 半分ずつずらして2つの波にする(いつもどこかに矢印が見える)
                float k = Mathf.Repeat(Time.time / Cycle + (i % 2) * 0.5f, 1f);
                float a = (i + 0.5f) / Arrows * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = new Vector3(-dir.z, 0f, dir.x);
                float rr = Mathf.Lerp(radius * 0.92f, radius * 0.45f, k);
                Vector3 tip = center + dir * rr;
                arrows[i].SetPosition(0, tip + dir * size + side * size * 0.8f);
                arrows[i].SetPosition(1, tip);
                arrows[i].SetPosition(2, tip + dir * size - side * size * 0.8f);
                float alpha = Mathf.Sin(k * Mathf.PI) * 0.85f; // ふちで現れて、内側で消える
                Mat.SetColor(arrowMats[i], new Color(color.r, color.g, color.b, alpha));
            }
        }

        void OnDestroy()
        {
            if (rimMat != null) Destroy(rimMat);
            if (arrowMats != null) foreach (var m in arrowMats) if (m != null) Destroy(m);
        }
    }
}
