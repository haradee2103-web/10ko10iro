using UnityEngine;
using UnityEngine.Rendering;

namespace JikkoToiro
{
    /// <summary>
    /// ゴールの見た目。遊ぶ時に GameManager が複製したステージの中に作る(シーンの原本には置かない)。
    /// - 台座: 元の薄い板(GoalBase)の見た目を消し、八角形3段の石の台座(金の象嵌入り)に置き換える
    ///   (Resources/GoalDais_Stone・GoalDais_Gold。Tools/Procedural/make_goal_dais.py で作る)。当たり判定は元の板のまま
    /// - 台座の上: 宝石の色に光る魔法陣がゆっくり回る
    /// - 光の柱: 台座から天井まで。正面ほど明るくふちは消え、上へ明るい帯が昇る(Resources/JikkoToiroGoalBeam.shader)
    /// - 宝石のまわりを光の粒が回り、台座から小さな粒が立ちのぼる。宝石の色の灯りが脈打つ
    /// どれも当たり判定なし(ビームも素通り)。
    /// </summary>
    public class GoalBeacon : MonoBehaviour
    {
        const float DaisScaleY = 0.77f;           // 台座の高さを、浮かぶ宝石に届かない高さまで低くする
        const float DaisHeight = 0.31f * DaisScaleY;

        Color color;
        // 光の柱(シェーダー版)
        Material outerMat, innerMat;
        // 光の柱(シェーダーが無い時の、前の作り)
        Transform outerT;
        Material outer, inner;
        Transform rune;
        Light glow;
        Material stoneMat, goldMat;

        public static GoalBeacon Create(Transform stageRoot, Transform goal, Color color)
        {
            // 台座: 元の板(GoalBase)の床の高さに置き、板の見た目は消す
            float floorY = goal.position.y - 1f;
            var baseBox = FindGoalBase(stageRoot, goal);
            bool dais = Resources.Load<GameObject>("GoalDais_Stone") != null;
            if (baseBox != null)
            {
                floorY = baseBox.bounds.min.y;
                if (dais) baseBox.enabled = false;
            }
            float top = dais ? floorY + DaisHeight : goal.position.y - 0.9f;
            Vector3 basePos = new Vector3(goal.position.x, top, goal.position.z);
            float height = Mathf.Max(3f, CeilingAbove(stageRoot, goal, basePos) - basePos.y);

            var go = new GameObject("GoalBeacon");
            go.transform.SetParent(stageRoot, false);
            go.transform.position = basePos;
            var b = go.AddComponent<GoalBeacon>();
            b.color = color;
            if (dais) b.BuildDais(floorY - top);
            b.BuildBeam(height);
            b.BuildRune();
            b.BuildSparkles(goal.position - basePos);
            b.BuildLight(goal.position - basePos);
            b.Update();
            return b;
        }

        /// <summary>ゴールの真下の薄い板(Stages.Goal が作る GoalBase)。</summary>
        static Renderer FindGoalBase(Transform stageRoot, Transform goal)
        {
            Renderer best = null;
            float bestD = 0.6f;
            foreach (var r in stageRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("GoalBase")) continue;
                Vector3 d = r.bounds.center - goal.position;
                float dxz = new Vector2(d.x, d.z).magnitude;
                if (dxz < bestD && d.y < 0f && d.y > -1.5f) { bestD = dxz; best = r; }
            }
            return best;
        }

        /// <summary>ゴールの真上にある一番低い物(天井)の高さ。見つからなければ少し上まで。</summary>
        static float CeilingAbove(Transform stageRoot, Transform goal, Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var r in stageRoot.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(goal)) continue;
                Bounds b = r.bounds;
                if (b.size == Vector3.zero || b.min.y < p.y + 2.5f) continue;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                best = Mathf.Min(best, b.min.y);
            }
            return best < float.MaxValue ? best : p.y + 8f;
        }

        // ================================================================ 台座
        void BuildDais(float floorOffset)
        {
            var root = new GameObject("GoalDais").transform;
            root.SetParent(transform, false);
            root.localPosition = Vector3.up * floorOffset;
            root.localScale = new Vector3(1f, DaisScaleY, 1f);

            stoneMat = Mat.Make(Color.white, 0.55f);
            var tex = Resources.Load<Texture2D>("GoalDaisStoneTex");
            if (tex != null && stoneMat.HasProperty("_BaseMap")) stoneMat.SetTexture("_BaseMap", tex);
            else Mat.SetColor(stoneMat, new Color(0.62f, 0.6f, 0.57f));
            goldMat = Mat.Make(new Color(1f, 0.76f, 0.33f), 0.82f);
            if (goldMat.HasProperty("_Metallic")) goldMat.SetFloat("_Metallic", 1f);

            Place(Resources.Load<GameObject>("GoalDais_Stone"), root, stoneMat);
            Place(Resources.Load<GameObject>("GoalDais_Gold"), root, goldMat);
        }

        static void Place(GameObject model, Transform parent, Material m)
        {
            if (model == null) return;
            var go = Instantiate(model, parent, false);
            go.transform.localPosition = Vector3.zero;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        }

        // ================================================================ 光の柱
        void BuildBeam(float height)
        {
            var shader = Resources.Load<Shader>("JikkoToiroGoalBeam");
            if (shader != null && shader.isSupported)
            {
                outerMat = new Material(shader);
                innerMat = new Material(shader);
                outerMat.SetFloat("_Height", height);
                innerMat.SetFloat("_Height", height);
                innerMat.SetFloat("_Flow", 0.9f);
                Tube("BeamOuter", 0.62f, height, outerMat);
                Tube("BeamInner", 0.22f, height, innerMat);
                return;
            }
            // シェーダーが使えない時は前の作り(半透明の円柱2本)
            outerT = Column("Outer", 1.3f, height, out outer);
            Column("Inner", 0.4f, height, out inner);
        }

        /// <summary>ふたの無い筒(uv.y = 下 0 → 上 1)。</summary>
        void Tube(string name, float radius, float height, Material m)
        {
            const int seg = 32;
            var v = new Vector3[(seg + 1) * 2];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * radius;
                v[i * 2 + 1] = d * radius + Vector3.up * height;
                n[i * 2] = n[i * 2 + 1] = d;
                uv[i * 2] = new Vector2(i / (float)seg, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)seg, 1f);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tri[i * 6 + 0] = a; tri[i * 6 + 1] = b; tri[i * 6 + 2] = c;
                tri[i * 6 + 3] = c; tri[i * 6 + 4] = b; tri[i * 6 + 5] = d;
            }
            var mesh = new Mesh { name = name, vertices = v, normals = n, uv = uv, triangles = tri };
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        Transform Column(string name, float width, float height, out Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = name;
            DestroyImmediate(c.GetComponent<Collider>()); // 当たり判定なし(ビームも素通り)
            c.transform.SetParent(transform, false);
            c.transform.localPosition = Vector3.up * (height * 0.5f);
            c.transform.localScale = new Vector3(width, height * 0.5f, width);
            var r = c.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            m = Mat.MakeUnlit(color, true);
            r.sharedMaterial = m;
            return c.transform;
        }

        // ================================================================ 魔法陣・光の粒・灯り
        void BuildRune()
        {
            const float size = 1.2f;
            var go = new GameObject("Rune");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.006f;
            var c = new Color(color.r, color.g, color.b, 1f);
            var mesh = new Mesh
            {
                name = "Rune",
                vertices = new[] { new Vector3(-size / 2, 0, -size / 2), new Vector3(-size / 2, 0, size / 2), new Vector3(size / 2, 0, size / 2), new Vector3(size / 2, 0, -size / 2) },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                colors = new[] { c, c, c, c },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = FxKit.Additive(FxKit.GoalRune);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            rune = go.transform;
        }

        void BuildSparkles(Vector3 gemLocal)
        {
            Color light = Color.Lerp(color, Color.white, 0.5f);
            // 宝石のまわりを回る光の粒
            var orbit = NewPS("Orbit", FxKit.Additive(FxKit.Flare), 40);
            orbit.transform.localPosition = gemLocal;
            var sh = orbit.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.85f;
            sh.radiusThickness = 0f;
            var m = orbit.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            m.startColor = new ParticleSystem.MinMaxGradient(light, Color.white);
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = orbit.emission;
            em.rateOverTime = 9f;
            var v = orbit.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.y = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(1.3f);
            FadeInOut(orbit);
            orbit.Play();

            // 台座から立ちのぼる小さな粒
            var rise = NewPS("Rise", FxKit.Additive(FxKit.SoftDot), 60);
            var sh2 = rise.shape;
            sh2.enabled = true;
            sh2.shapeType = ParticleSystemShapeType.Circle;
            sh2.radius = 0.5f;
            sh2.rotation = new Vector3(90f, 0f, 0f);
            var m2 = rise.main;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            m2.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            m2.startColor = new ParticleSystem.MinMaxGradient(light, color);
            var em2 = rise.emission;
            em2.rateOverTime = 12f;
            var v2 = rise.velocityOverLifetime;
            v2.enabled = true;
            v2.space = ParticleSystemSimulationSpace.World;
            v2.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            v2.y = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            v2.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var nz = rise.noise;
            nz.enabled = true;
            nz.strength = 0.15f;
            nz.frequency = 0.8f;
            FadeInOut(rise);
            rise.Play();
        }

        void BuildLight(Vector3 gemLocal)
        {
            var go = new GameObject("GoalLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = gemLocal;
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Color.Lerp(color, Color.white, 0.25f);
            glow.range = 5f;
            glow.shadows = LightShadows.None;
        }

        ParticleSystem NewPS(string name, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true;
            m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = max;
            m.startSpeed = 0f;
            var sh = ps.shape;
            sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void FadeInOut(ParticleSystem ps)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        // ================================================================ 動き
        void Update()
        {
            // ゆっくり脈打つ(約3.5秒で1往復)
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.8f);
            if (outerMat != null)
            {
                outerMat.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Lerp(0.35f, 0.6f, s)));
                innerMat.SetColor("_Color", new Color(color.r, color.g, color.b, Mathf.Lerp(0.8f, 1.2f, s)));
            }
            else if (outer != null)
            {
                Mat.SetColor(outer, new Color(color.r, color.g, color.b, Mathf.Lerp(0.05f, 0.14f, s)));
                Mat.SetColor(inner, new Color(color.r, color.g, color.b, Mathf.Lerp(0.22f, 0.45f, s)));
                float wo = Mathf.Lerp(1.15f, 1.45f, s);
                outerT.localScale = new Vector3(wo, outerT.localScale.y, wo);
            }
            if (rune != null)
            {
                rune.localRotation = Quaternion.Euler(0f, Time.time * 12f, 0f);
                float k = Mathf.Lerp(0.97f, 1.03f, s);
                rune.localScale = new Vector3(k, 1f, k);
            }
            if (glow != null) glow.intensity = Mathf.Lerp(1.1f, 2f, s);
        }

        void OnDestroy()
        {
            if (outer != null) Destroy(outer);
            if (inner != null) Destroy(inner);
            if (outerMat != null) Destroy(outerMat);
            if (innerMat != null) Destroy(innerMat);
            if (stoneMat != null) Destroy(stoneMat);
            if (goldMat != null) Destroy(goldMat);
        }
    }
}
