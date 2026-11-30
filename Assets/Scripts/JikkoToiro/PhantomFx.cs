using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// アメジスト【幻影】で実体が消えた物の見た目。光る殻(JikkoToiro/Phantom)と、立ちのぼる紫の粒を重ねて
    /// 「すり抜けられそう」に見せる。Paintable が幻影になった時に付け、外れた時に消す。
    /// </summary>
    public class PhantomFx : MonoBehaviour
    {
        const string ShellResource = "PhantomShell";
        const string ShellShader = "JikkoToiro/Phantom";
        static Material shellMat, moteMat;
        static Texture2D dot;

        public static PhantomFx Create(Transform target)
        {
            var mf = target.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return null;
            // ステージを複製した時に、元の殻が一緒に写ってくることがある。あればそれを使う
            var existing = target.Find("PhantomFx");
            if (existing != null && existing.TryGetComponent(out PhantomFx old)) return old;

            var go = new GameObject("PhantomFx");
            go.transform.SetParent(target, false);
            var fx = go.AddComponent<PhantomFx>();

            // 光る殻: 元と同じ形を、少しふくらませて重ねる(ふくらみ・ゆらぎはシェーダー側)
            var mat = ShellMaterial();
            if (mat != null)
            {
                var shell = new GameObject("Shell");
                shell.transform.SetParent(go.transform, false);
                shell.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = shell.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // 立ちのぼる粒
            fx.BuildMotes(mf.sharedMesh.bounds, target.lossyScale);
            return fx;
        }

        static Material ShellMaterial()
        {
            if (shellMat != null) return shellMat;
            shellMat = Resources.Load<Material>(ShellResource);
            if (shellMat == null)
            {
                var sh = Shader.Find(ShellShader);
                if (sh != null) shellMat = new Material(sh);
            }
            return shellMat;
        }

        static Material MoteMaterial()
        {
            if (moteMat != null) return moteMat;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            moteMat = new Material(sh) { mainTexture = Dot() };
            return moteMat;
        }

        /// <summary>ふわっとした丸い粒の画像を作る。</summary>
        static Texture2D Dot()
        {
            if (dot != null) return dot;
            const int n = 32;
            dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            dot.Apply();
            return dot;
        }

        void BuildMotes(Bounds localBounds, Vector3 scale)
        {
            var mat = MoteMaterial();
            if (mat == null) return;
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            Vector3 size = Vector3.Scale(localBounds.size, scale);
            float area = Mathf.Max(1f, size.x * size.z + size.x * size.y + size.z * size.y);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.45f, 1f, 0.9f), new Color(1f, 0.8f, 1f, 0.9f));
            main.gravityModifier = -0.05f; // ゆっくり上へ
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.rateOverTime = Mathf.Clamp(area * 1.5f, 6f, 60f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.boxThickness = Vector3.zero;
            shape.position = localBounds.center;
            shape.scale = localBounds.size;
            shape.radiusThickness = 0f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.6f;

            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
        }
    }
}
