using System.IO;
using System.Linq;
using System.Text;
using JikkoToiro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 塗れる物の見た目(メッシュ)と当たり判定がずれていないかを確かめ、各ステージの見た目を画像に撮るメニュー。
    /// メニュー: 十個十色 > 水晶モデルの確認 (当たり判定と撮影)
    /// 結果は Console と Logs/CrystalCheck/ (report.txt と画像)に出る。
    /// </summary>
    public static class CrystalCheck
    {
        const string OutDir = "Logs/CrystalCheck"; // Temp はエディタを閉じると消えるので Logs に出す(どちらも git には入らない)

        /// <summary>バッチモード用: Main.unity を開いて確認・撮影する。</summary>
        public static void RunBatch()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(StageBaker.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Run();
        }

        [MenuItem("十個十色/水晶モデルの確認 (当たり判定と撮影)")]
        static void Run()
        {
            Directory.CreateDirectory(OutDir);
            var scene = SceneManager.GetActiveScene();
            var set = CrystalModels.EnsureSet();
            var sb = new StringBuilder();
            int total = 0, crystal = 0, primitive = 0, other = 0, bad = 0;
            foreach (var p in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Paintable>(true)))
            {
                total++;
                var mf = p.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) { other++; continue; }
                if (set != null && set.IsCrystal(mesh)) crystal++;
                else if (mesh.name == "Cube" || mesh.name == "Sphere") primitive++;
                else other++;
                // メッシュの範囲(ローカル)と当たり判定(ローカル)を比べる
                Bounds mb = mesh.bounds;
                foreach (var c in p.GetComponents<Collider>())
                {
                    Bounds cb;
                    if (c is BoxCollider box) cb = new Bounds(box.center, box.size);
                    else if (c is SphereCollider sph) cb = new Bounds(sph.center, Vector3.one * sph.radius * 2f);
                    else { sb.AppendLine($"  別の当たり判定: {Path(p.transform)} {c.GetType().Name}"); continue; }
                    // オーブは頂点が球面上(直径1)にあるので、軸によって 0.95 程度になる
                    float tol = mesh == set?.orb ? 0.03f : 0.002f;
                    if ((mb.center - cb.center).magnitude > tol || (mb.size - cb.size).magnitude > tol * 2f)
                    {
                        bad++;
                        sb.AppendLine($"  ずれ: {Path(p.transform)} mesh {mesh.name} {mb.center}/{mb.size} collider {cb.center}/{cb.size}");
                    }
                }
            }
            string head = $"塗れる物 {total} 個: 水晶モデル {crystal} / 元の Cube・Sphere {primitive} / その他 {other}。当たり判定とのずれ {bad} 件";
            File.WriteAllText($"{OutDir}/report.txt", head + "\n" + sb);
            Debug.Log($"[十個十色] {head}\n{sb}");
            Capture(scene, crystal > primitive ? "after" : "before");
        }

        static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        /// <summary>各ステージのスタート地点(目の高さ)から、塗れる物の方を向いて撮る。加えて塗れる物の近くからも1枚。</summary>
        static void Capture(Scene scene, string tag)
        {
            var infos = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StageInfo>(true)).OrderBy(s => s.index).ToArray();
            var go = new GameObject("CrystalCheckCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            int shots = 0;
            try
            {
                foreach (var info in infos)
                {
                    if (!info.gameObject.activeInHierarchy) continue;
                    var ps = info.GetComponentsInChildren<Paintable>(true).Where(p => p.GetComponent<Renderer>() != null).ToArray();
                    if (ps.Length == 0) continue;
                    Vector3 eye = info.transform.TransformPoint(info.spawn) + Vector3.up * 1.6f;
                    Vector3 centroid = ps.Aggregate(Vector3.zero, (a, p) => a + p.GetComponent<Renderer>().bounds.center) / ps.Length;
                    cam.transform.position = eye;
                    cam.transform.rotation = Quaternion.LookRotation((centroid - eye).normalized, Vector3.up);
                    Shoot(cam, rt, tex, $"{OutDir}/{tag}_{info.name}_a.png");
                    // いちばん大きい塗れる物を斜め上から
                    var big = ps.OrderByDescending(p => p.GetComponent<Renderer>().bounds.size.sqrMagnitude).First();
                    var b = big.GetComponent<Renderer>().bounds;
                    float d = Mathf.Max(2.5f, b.extents.magnitude * 2.2f);
                    Vector3 dir = (eye - b.center); dir.y = 0f;
                    dir = (dir.sqrMagnitude < 0.01f ? Vector3.back : dir.normalized) + Vector3.up * 0.55f;
                    cam.transform.position = b.center + dir.normalized * d;
                    cam.transform.rotation = Quaternion.LookRotation((b.center - cam.transform.position).normalized, Vector3.up);
                    Shoot(cam, rt, tex, $"{OutDir}/{tag}_{info.name}_b.png");
                    shots += 2;
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
            Debug.Log($"[十個十色] {shots} 枚を {OutDir} に撮りました({tag})");
        }

        static void Shoot(Camera cam, RenderTexture rt, Texture2D tex, string path)
        {
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
        }
    }
}
