using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using JikkoToiro;
using UnityEditor;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// 再生中に、オニキスの追加ステージ(各色の 2〜5)の解き方を自動で実行し、箱などの動きを記録するテスト用メニュー。
    /// 結果は Logs/OnyxTest.txt に書く。メニュー: 十個十色 > 再生中: オニキスの自動テスト
    /// </summary>
    public static class OnyxAutoTest
    {
        struct Step { public float at; public System.Action act; }

        static readonly List<Step> steps = new List<Step>();
        static float start;
        static int next;
        static readonly StringBuilder log = new StringBuilder();

        [MenuItem("十個十色/再生中: オニキスの自動テスト")]
        static void Run()
        {
            var gm = GameManager.Instance;
            var idx = Enumerable.Range(0, gm.StageCount)
                .Where(i => gm.GemOf(i) == Gem.Onyx && gm.NumberOf(i) >= 4)
                .OrderBy(i => gm.NumberOf(i)).ToList();
            log.Clear();
            steps.Clear();
            float t = 0f;
            void At(float dt, System.Action a) { t += dt; steps.Add(new Step { at = t, act = a }); }

            // ---- 2(両側から引く): 片方 → 3秒後にもう片方。逆の順番も
            foreach (bool reverse in new[] { false, true })
            {
                int i = idx[0];
                At(0f, () => { gm.StartStage(i); Log($"== オニキス2 両側から引く (順番 {(reverse ? "奥→手前" : "手前→奥")})"); });
                At(1f, () => { var b = Boards(); Paint(reverse ? b.Last() : b.First()); Snap("1枚目を塗った", "Crate"); });
                for (int k = 1; k <= 3; k++) At(1f, () => Snap("…", "Crate"));
                At(0f, () => { var b = Boards(); Paint(reverse ? b.First() : b.Last()); Snap("2枚目を塗った", "Crate"); });
                for (int k = 1; k <= 5; k++) At(1f, () => Snap("…", "Crate"));
                At(1f, () => { detail = true; Snap("止まった後", "Crate"); detail = false; });
            }
            // ---- 3(穴を埋める)
            {
                int i = idx[1];
                At(1f, () => { gm.StartStage(i); Log("== オニキス3 穴を埋める"); });
                At(1f, () => { Paint(Boards().First()); Snap("板を塗った", "StoneCrate"); });
                for (int k = 1; k <= 4; k++) At(1f, () => Snap("…", "StoneCrate"));
                At(1f, () => { detail = true; Snap("止まった後", "StoneCrate"); detail = false; });
            }
            // ---- 4(必要な物だけ寄せる): 右の板(x=4 側)
            {
                int i = idx[2];
                At(1f, () => { gm.StartStage(i); Log("== オニキス4 必要な物だけ寄せる"); });
                At(1f, () =>
                {
                    var right = Boards().OrderByDescending(b => Local(b.transform).x).ThenByDescending(b => Local(b.transform).z).First();
                    Paint(right);
                    Snap("右の板を塗った", "MetalCrate");
                });
                for (int k = 1; k <= 5; k++) At(1f, () => { Snap("…", "MetalCrate"); Plates(); });
                At(1f, () => { detail = true; Snap("止まった後", "MetalCrate"); detail = false; });
            }
            // ---- 5(動く床で集める)
            {
                int i = idx[3];
                At(1f, () => { gm.StartStage(i); Log("== オニキス5 動く床で集める"); });
                At(1f, () => { Paint(Root().GetComponentsInChildren<Paintable>().First(p => p.name == "MovingFloor")); Snap("動く床を塗った", "Crate"); });
                for (int k = 1; k <= 16; k++) At(1f, () => Snap("…", "Crate"));
            }
            At(0.5f, Save);

            start = (float)EditorApplication.timeSinceStartup;
            next = 0;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Debug.Log($"[OnyxAutoTest] 開始(約{t:0}秒)");
        }

        [MenuItem("十個十色/再生中: オニキスの自動テスト", true)]
        static bool CanRun() => Application.isPlaying && GameManager.Instance != null;

        static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            float now = (float)EditorApplication.timeSinceStartup - start;
            while (next < steps.Count && steps[next].at <= now)
            {
                try { steps[next].act(); }
                catch (System.Exception e) { Log("ERROR: " + e.Message); }
                next++;
            }
            if (next >= steps.Count) EditorApplication.update -= Tick;
        }

        static Transform Root()
        {
            foreach (var s in Object.FindObjectsByType<StageInfo>(FindObjectsSortMode.None))
                if (s.gameObject.activeInHierarchy) return s.transform;
            return null;
        }

        static Vector3 Local(Transform t) => Root().InverseTransformPoint(t.position);

        static List<Paintable> Boards() => Root().GetComponentsInChildren<Paintable>()
            .Where(p => p.name == "OnyxBoard").OrderBy(p => Local(p.transform).z).ThenBy(p => Local(p.transform).x).ToList();

        static void Paint(Paintable p)
        {
            p.SetGem(Gem.Onyx);
            Log($"  塗る: {p.name} @ {Local(p.transform):F2}");
        }

        static bool detail;
        static void Snap(string label, string prefix)
        {
            var sb = new StringBuilder($"  t={Time.timeSinceLevelLoad:0.0} {label}:");
            foreach (var rb in Root().GetComponentsInChildren<Rigidbody>())
            {
                if (!rb.name.StartsWith(prefix)) continue;
                sb.Append($" [{rb.name} pos={Local(rb.transform):F2} v={rb.linearVelocity.magnitude:0.00} kin={rb.isKinematic} sleep={rb.IsSleeping()} con={rb.constraints} m={rb.mass} parent={rb.transform.parent.name}]");
                if (label != "…" || detail)
                {
                    var col = rb.GetComponent<Collider>();
                    var b = col.bounds;
                    var touch = Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.03f, rb.rotation, ~0, QueryTriggerInteraction.Collide)
                        .Where(c => c.attachedRigidbody != rb).Select(c => $"{c.name}{(c.isTrigger ? "(trig)" : "")}{(c.enabled ? "" : "(off)")}@{Local(c.transform):F1} size={c.bounds.size:F1}");
                    sb.Append("\n      触れている: " + string.Join(", ", touch));
                    sb.Append($"\n      collider size={b.size:F2} center={Local(col.transform):F2} type={col.GetType().Name} mat={(col.sharedMaterial ? col.sharedMaterial.name : "none")}");
                    Vector3 sum = Vector3.zero;
                    foreach (var p in Object.FindObjectsByType<Paintable>(FindObjectsSortMode.None))
                    {
                        if (p.Effective != Gem.Onyx) continue;
                        Vector3 d = p.transform.position - rb.position;
                        if (!p.onyx3D) d.y = 0f;
                        float dist = d.magnitude;
                        if (dist < 0.2f || !Physics.OverlapSphere(p.transform.position, p.onyxRadius).Any(c => c.attachedRigidbody == rb)) continue;
                        float k = p.onyxFalloff > 0.01f ? Mathf.Clamp01(dist / p.onyxFalloff) : 1f;
                        sum += d / dist * p.onyxAccel * k;
                    }
                    sb.Append($"\n      引く力の合計(加速度)={sum:F1} 重力込み={(sum + Physics.gravity):F1}");
                }
            }
            Log(sb.ToString());
        }

        static void Plates()
        {
            var sb = new StringBuilder("    スイッチ:");
            foreach (var p in Root().GetComponentsInChildren<PressurePlate>()) sb.Append($" {p.name}@{Local(p.transform):F1}={p.IsActive}");
            foreach (var d in Root().GetComponentsInChildren<Door>()) sb.Append($" 扉={(d.IsOpen ? "開" : "閉")}");
            Log(sb.ToString());
        }

        static void Log(string s) => log.AppendLine(s);

        static void Save()
        {
            string path = Path.Combine(Application.dataPath, "..", "Logs", "OnyxTest.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, log.ToString());
            Debug.Log($"[OnyxAutoTest] 終わり → {path}");
        }
    }
}
