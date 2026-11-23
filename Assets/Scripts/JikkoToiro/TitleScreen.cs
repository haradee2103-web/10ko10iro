using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// タイトル画面の背景。ステージから遠く離れた場所に10個の宝石を輪に並べ、専用カメラで映す。
    /// すべて実行時に組み立てるので、シーンに何かを置く必要はない。GameManager が Show / Hide を呼ぶ。
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        static readonly Vector3 Origin = new Vector3(0f, 1000f, 0f); // ステージ(y≒0)から十分離す
        const float RingRadius = 3.4f;
        const float GemSize = 1.0f;
        const float RingSpeed = 12f;   // 輪の回転(度/秒)
        const float SpinSpeed = 55f;   // 宝石の自転(度/秒)

        static readonly Gem[] Order =
        {
            Gem.Ruby, Gem.Sapphire, Gem.Emerald, Gem.Garnet, Gem.Topaz,
            Gem.Amethyst, Gem.Diamond, Gem.Onyx, Gem.Pearl, Gem.Opal,
        };

        Camera cam;
        Transform ring;
        Transform[] gems;
        float[] phases;

        public Camera Cam => cam;
        public bool Visible => gameObject.activeSelf;

        public static TitleScreen Create()
        {
            var go = new GameObject("TitleScreen");
            go.transform.position = Origin;
            var t = go.AddComponent<TitleScreen>();
            t.Build();
            go.SetActive(false);
            return t;
        }

        void Build()
        {
            // カメラ(少し上から輪を見下ろす。上半分はロゴ用に空けておく)
            cam = new GameObject("TitleCamera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0f, 2.4f, -9f);
            cam.transform.LookAt(transform.position + new Vector3(0f, 1.5f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.03f, 0.07f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.depth = 10f;

            // 床(つやのある黒い円盤。宝石の光が映り込む)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "TitleFloor";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            floor.transform.localScale = new Vector3(14f, 0.05f, 14f);
            floor.GetComponent<Renderer>().sharedMaterial = Mat.Make(new Color(0.06f, 0.055f, 0.09f), 0.92f);

            // 中央の台座(淡く光る)
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "TitlePedestal";
            Destroy(pedestal.GetComponent<Collider>());
            pedestal.transform.SetParent(transform, false);
            pedestal.transform.localPosition = new Vector3(0f, -0.82f, 0f);
            pedestal.transform.localScale = new Vector3(RingRadius * 2f + 1.2f, 0.04f, RingRadius * 2f + 1.2f);
            var pm = Mat.Make(new Color(0.12f, 0.11f, 0.16f), 0.8f);
            Mat.SetEmission(pm, new Color(0.03f, 0.025f, 0.05f));
            pedestal.GetComponent<Renderer>().sharedMaterial = pm;

            // 真上からのスポットライト
            var spot = new GameObject("TitleSpot").AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.transform.localPosition = new Vector3(0f, 7f, -1.5f);
            spot.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            spot.type = LightType.Spot;
            spot.spotAngle = 75f;
            spot.range = 16f;
            spot.intensity = 30f;
            spot.color = new Color(1f, 0.96f, 0.92f);

            // 宝石の輪
            ring = new GameObject("GemRing").transform;
            ring.SetParent(transform, false);
            gems = new Transform[Order.Length];
            phases = new float[Order.Length];
            for (int i = 0; i < Order.Length; i++)
            {
                Gem g = Order[i];
                float a = i * Mathf.PI * 2f / Order.Length;
                var holder = new GameObject($"Slot_{g}").transform;
                holder.SetParent(ring, false);
                holder.localPosition = new Vector3(Mathf.Sin(a) * RingRadius, 0f, Mathf.Cos(a) * RingRadius);

                if (GemLibrary.Spawn(g, holder, GemSize, 60f) == null)
                {
                    // 宝石プレハブが無い時は光る球で代用
                    var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(s.GetComponent<Collider>());
                    s.transform.SetParent(holder, false);
                    s.transform.localScale = Vector3.one * GemSize * 0.8f;
                    var m = Mat.Make(GemData.ColorOf(g), 0.9f);
                    Mat.SetEmission(m, GemData.EmissionOf(g));
                    s.GetComponent<Renderer>().sharedMaterial = m;
                }

                // 宝石の色の小さな光(床に色が落ちる)
                var l = new GameObject("Glow").AddComponent<Light>();
                l.transform.SetParent(holder, false);
                l.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                l.type = LightType.Point;
                l.range = 2.6f;
                l.intensity = g == Gem.Onyx ? 0.8f : 2.2f;
                l.color = g == Gem.Onyx ? new Color(0.55f, 0.2f, 0.8f) : GemData.ColorOf(g);
                l.shadows = LightShadows.None;

                gems[i] = holder;
                phases[i] = i * 0.63f;
            }
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            float t = Time.unscaledTime;
            ring.localRotation = Quaternion.Euler(0f, t * RingSpeed, 0f);
            for (int i = 0; i < gems.Length; i++)
            {
                var g = gems[i];
                var p = g.localPosition;
                p.y = Mathf.Sin(t * 1.6f + phases[i]) * 0.15f;
                g.localPosition = p;
                g.localRotation = Quaternion.Euler(0f, t * SpinSpeed + phases[i] * 40f, 0f);
            }
            // カメラをゆっくり揺らして奥行きを出す
            cam.transform.localPosition = new Vector3(Mathf.Sin(t * 0.25f) * 0.6f, 2.4f + Mathf.Sin(t * 0.37f) * 0.15f, -9f);
            cam.transform.LookAt(transform.position + new Vector3(0f, 1.5f, 0f));
        }
    }
}
