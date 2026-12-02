using System.Collections.Generic;
using System.Linq;
using JikkoToiro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JikkoToiroEditor
{
    /// <summary>
    /// Stages.cs に書いた「目標」と「ヒント1〜3」だけを、Main.unity に配置済みのβ版10ステージの StageInfo に流し込む。
    /// ステージの配置や飾りには触らない(「ステージをシーンに配置」と違い、手で編集した分は消えない)。
    /// 目標の仕掛けは、Stages.cs で作った物と「名前と、同じ名前の中で何番目か」が同じ物をシーンから探して指定する。
    /// メニュー: 十個十色 > 目標とヒントをシーンに流し込む
    /// </summary>
    public static class StageGuideFiller
    {
        [MenuItem("十個十色/目標とヒントをシーンに流し込む (配置は変えない)")]
        public static void FillMenu()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("十個十色", "再生を止めてから実行してください。", "OK");
                return;
            }
            Fill();
        }

        public static void Fill()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != StageBaker.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(StageBaker.ScenePath, OpenSceneMode.Single);
            }
            var stagesGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Stages");
            if (stagesGo == null)
            {
                Debug.LogError("[十個十色] Main.unity に Stages が見つかりません。");
                return;
            }
            var infos = stagesGo.GetComponentsInChildren<StageInfo>(true);

            // 一時的に組み立てるだけなので、マテリアルは使い回しの1枚、宝石モデルは置かない
            var tempMat = Mat.Make(Color.white);
            Stages.MaterialProvider = c => tempMat;
            Stages.GemSpawner = (g, parent, size, tilt) => null;
            int filled = 0, missing = 0;
            var log = new System.Text.StringBuilder();
            try
            {
                for (int i = 0; i < Stages.BaseCount; i++)
                {
                    var info = infos.FirstOrDefault(s => s.index == i);
                    if (info == null)
                    {
                        log.AppendLine($"  ステージ {i + 1}: シーンに見つからないので飛ばしました");
                        continue;
                    }
                    var temp = new GameObject("__GuideTemp").transform;
                    try
                    {
                        var def = Stages.Build(i, temp);
                        Undo.RecordObject(info, "目標とヒントを流し込む");
                        info.hint1 = def.hint1;
                        info.hint2 = def.hint2;
                        info.hint = def.hint;
                        info.objectives = new List<StageObjective>();
                        foreach (var o in def.objectives)
                        {
                            GameObject target = null;
                            if (o.target != null)
                            {
                                target = FindSame(temp, o.target.transform, info.transform);
                                if (target == null)
                                {
                                    missing++;
                                    log.AppendLine($"  {info.name}: 「{o.text}」の仕掛け {o.target.name} がシーンに見つかりません(Inspector で指定してください)");
                                }
                            }
                            info.objectives.Add(new StageObjective(o.text, target, o.check, o.radius));
                        }
                        EditorUtility.SetDirty(info);
                        filled++;
                    }
                    finally
                    {
                        Object.DestroyImmediate(temp.gameObject);
                    }
                }
            }
            finally
            {
                Stages.MaterialProvider = null;
                Stages.GemSpawner = null;
                Object.DestroyImmediate(tempMat);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[十個十色] {filled} ステージに目標とヒントを流し込み、{StageBaker.ScenePath} を保存しました。" +
                      (missing > 0 ? $" 見つからない仕掛け: {missing} 個\n{log}" : (log.Length > 0 ? "\n" + log : "")));
        }

        /// <summary>
        /// 一時的に組み立てたステージ(tempRoot)の中の物 t と同じ物を、シーンのステージ(sceneRoot)から探す。
        /// 親から順に「名前」と「同じ名前の兄弟の中で何番目か」をたどる(飾りなど後から足した物があってもずれない)。
        /// </summary>
        static GameObject FindSame(Transform tempRoot, Transform t, Transform sceneRoot)
        {
            var path = new List<(string name, int nth)>();
            for (var cur = t; cur != null && cur != tempRoot; cur = cur.parent)
                path.Insert(0, (cur.name, NthOfName(cur)));
            Transform s = sceneRoot;
            foreach (var (name, nth) in path)
            {
                Transform next = null;
                int k = 0;
                foreach (Transform c in s)
                {
                    if (c.name != name) continue;
                    if (k++ == nth) { next = c; break; }
                }
                if (next == null) return null;
                s = next;
            }
            return s != sceneRoot ? s.gameObject : null;
        }

        static int NthOfName(Transform t)
        {
            int k = 0;
            foreach (Transform c in t.parent)
            {
                if (c == t) return k;
                if (c.name == t.name) k++;
            }
            return k;
        }
    }
}
