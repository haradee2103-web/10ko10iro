using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>再生中の確認用: ギミックのマテリアルを貼った箱を、プレイヤーの目の前に並べる(見た目の比較用。消すには再生を止める)。</summary>
    public static class GimmickLineup
    {
        static readonly (string mat, Vector3 size, float tilt)[] Items =
        {
            ("Ice", new Vector3(1.6f, 1.6f, 0.5f), 0f), ("IceFloor", new Vector3(1.6f, 0.4f, 1.6f), -60f),
            ("Wood", new Vector3(1.6f, 1.6f, 0.4f), 0f), ("Metal", new Vector3(1.2f, 1.2f, 1.2f), 0f),
            ("Door", new Vector3(1.2f, 1.8f, 0.4f), 0f), ("CrackedFloor", new Vector3(1.6f, 0.4f, 1.6f), -60f),
            ("Grate", new Vector3(1.6f, 1.6f, 0.2f), 0f), ("PressurePlate", new Vector3(1.6f, 0.06f, 1.6f), -60f),
            ("Generator", new Vector3(0.8f, 1.6f, 0.8f), 0f), ("Receiver", new Vector3(0.8f, 1.6f, 0.8f), 0f),
            ("LaserEmitter", new Vector3(0.6f, 0.6f, 0.6f), 0f), ("LaserSensor", new Vector3(0.8f, 0.8f, 0.4f), 0f),
        };

        [MenuItem("十個十色/再生中: ギミックの見本を目の前に並べる")]
        static void Lineup()
        {
            var cam = Camera.main;
            if (!Application.isPlaying || cam == null) return;
            var root = new GameObject("GimmickLineup").transform;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            root.position = cam.transform.position + fwd * 5.0f - Vector3.up * 1.6f;
            root.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
            for (int i = 0; i < Items.Length; i++)
            {
                var it = Items[i];
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Stage/{it.mat}.mat");
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = it.mat;
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root, false);
                int col = i % 4, row = i / 4;
                g.transform.localPosition = new Vector3((1.5f - col) * 1.85f, 3.2f - row * 1.75f, 0f);
                g.transform.localRotation = Quaternion.Euler(it.tilt, 0f, 0f);
                g.transform.localScale = it.size * 0.85f;
                g.GetComponent<Renderer>().sharedMaterial = m;
            }
            var l = new GameObject("LineupLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(1.5f, 3.5f, 3.5f);
            l.type = LightType.Point; l.range = 14f; l.intensity = 3f;
        }

        [MenuItem("十個十色/再生中: ギミックの見本を目の前に並べる", true)]
        static bool Valid() => Application.isPlaying;
    }
}
