using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// 手元のビーム発射ワンド(Assets/Resources/Wand.fbx。Tools/Blender/make_wand.py で作る)。
    /// - カメラの右下に持たせ、先端の台座に「今塗る色」の宝石をはめる(Q で持ち替えると宝石も替わる)
    /// - 撃つと少し反動で引いて、先端の宝石が光る(脱色ビームは白く光って、宝石が一瞬しぼむ)
    /// - 視点を動かすと少し遅れてついてきて、歩くとわずかに揺れる(控えめ。設定の「画面の揺れ・フラッシュ」で弱まる)
    /// ビームは Muzzle(宝石の先)から出る。
    /// </summary>
    public class WandView : MonoBehaviour
    {
        // 持たせる位置(カメラから見て。m)と、先端を向ける方向(少し上・少し内側)
        static readonly Vector3 HoldPos = new Vector3(0.15f, -0.14f, 0.28f);
        static readonly Vector3 PointDir = new Vector3(-0.22f, 0.55f, 1f);
        const float Length = 0.24f;      // 全長(m)。FBX の単位の設定に左右されないよう、読み込んだ後に測ってそろえる
        const float GemSize = Length * 0.206f; // 宝石の直径(m)。台座の爪にちょうど収まる大きさ(make_wand.py の GEM_R と全長の比)
        const float GripAlong = 0.3f;    // 石突きから 30% の所を手の位置にする

        public Transform Muzzle { get; private set; }

        Transform kick, gemHolder;
        Light gemLight;
        GameObject gemModel;
        Gem shownGem = Gem.None;
        PlayerController player;
        CharacterController cc;
        Camera cam;

        float recoil, recoilVel;      // 反動(0 → 1 → 0 にばねで戻る)
        float flash;                  // 宝石の光(撃った瞬間 1、すぐ消える)
        Color flashColor = Color.white;
        float squeeze;                // 脱色の時、宝石が一瞬しぼむ
        Vector2 sway, swayVel;        // 視点の動きに遅れてついてくる分
        Quaternion lastCamRot;
        float bobPhase;

        /// <summary>カメラの子にワンドを作る。モデルが無ければ null(ビームは今まで通り画面の右下から出る)。</summary>
        public static WandView Create(Camera cam, PlayerController player)
        {
            var prefab = Resources.Load<GameObject>("Wand");
            if (prefab == null || cam == null) return null;
            var root = new GameObject("WandView");
            root.transform.SetParent(cam.transform, false);
            root.transform.localPosition = HoldPos;
            var v = root.AddComponent<WandView>();
            v.Build(prefab, cam, player);
            return v;
        }

        void Build(GameObject prefab, Camera c, PlayerController p)
        {
            cam = c;
            player = p;
            cc = p.GetComponent<CharacterController>();
            lastCamRot = cam.transform.rotation;

            kick = new GameObject("Kick").transform;
            kick.SetParent(transform, false);

            var model = Instantiate(prefab, kick, false);
            model.name = "WandModel";
            Transform butt = Find(model.transform, "Butt"), tip = Find(model.transform, "Tip"), socket = Find(model.transform, "GemSocket");
            if (butt != null && tip != null)
            {
                float len = (tip.position - butt.position).magnitude;
                if (len > 1e-5f) model.transform.localScale *= Length / len;
            }

            // 石突き→先端 の向きを、持たせたい方向にそろえる(モデルの軸の向きに左右されない)
            if (butt != null && tip != null)
            {
                Vector3 axis = kick.InverseTransformPoint(tip.position) - kick.InverseTransformPoint(butt.position);
                model.transform.localRotation = Quaternion.FromToRotation(axis, PointDir.normalized) * model.transform.localRotation;
                // 少しひねって、爪が斜めに見えるように
                model.transform.localRotation = Quaternion.AngleAxis(20f, PointDir.normalized) * model.transform.localRotation;
                Vector3 b = kick.InverseTransformPoint(butt.position), t = kick.InverseTransformPoint(tip.position);
                model.transform.localPosition -= Vector3.Lerp(b, t, GripAlong);
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MaterialFor(mats[i] != null ? mats[i].name : "");
                r.sharedMaterials = mats;
            }

            // 宝石の入れ物(拡大縮小なし。GemLibrary.Fit がそう想定している)と、宝石の光
            gemHolder = new GameObject("Gem").transform;
            gemHolder.SetParent(kick, false);
            gemHolder.position = socket != null ? socket.position : model.transform.position;
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(kick, false);
            Muzzle.position = tip != null ? tip.position : gemHolder.position;

            gemLight = new GameObject("GemLight").AddComponent<Light>();
            gemLight.transform.SetParent(gemHolder, false);
            gemLight.type = LightType.Point;
            gemLight.range = 0.9f;
            gemLight.intensity = 0f;
            gemLight.shadows = LightShadows.None;
        }

        static Transform Find(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return c;
            return null;
        }

        static Material metal, grip, wood;

        static Material MaterialFor(string name)
        {
            if (name.Contains("Metal"))
            {
                if (metal == null)
                {
                    metal = Mat.Make(new Color(0.86f, 0.66f, 0.34f), 0.78f);
                    if (metal.HasProperty("_Metallic")) metal.SetFloat("_Metallic", 1f);
                }
                return metal;
            }
            if (name.Contains("Grip"))
            {
                if (grip == null) grip = Mat.Make(new Color(0.20f, 0.11f, 0.07f), 0.3f);
                return grip;
            }
            if (wood == null) wood = Mat.Make(new Color(0.36f, 0.21f, 0.11f), 0.45f);
            return wood;
        }

        /// <summary>撃った時に PlayerController から呼ぶ。paint = 塗るビーム、false = 脱色ビーム。</summary>
        public void OnFire(bool paint, Color beamColor)
        {
            recoilVel += 9f * Mathf.Lerp(0.5f, 1f, GameSettings.EffectStrength);
            flash = 1f;
            flashColor = paint ? beamColor : Color.white;
            if (!paint) squeeze = 1f;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var gm = GameManager.Instance;
            Gem g = gm != null && gm.Current != null ? gm.PaintGem : Gem.None;

            // ---- 宝石を今の塗る色にする
            if (g != shownGem)
            {
                if (gemModel != null) Destroy(gemModel);
                gemHolder.localScale = Vector3.one; // GemLibrary.Fit は拡大縮小なしの入れ物を想定
                gemModel = g != Gem.None ? GemLibrary.Spawn(g, gemHolder, GemSize) : null;
                shownGem = g;
                squeeze = -0.6f; // 持ち替えた時に少しふくらんで見せる
            }

            // ---- 反動(ばね): 撃つと後ろへ引いて少し上を向き、すぐ戻る
            float k = 220f, d = 2f * Mathf.Sqrt(k) * 0.75f;
            recoilVel += (-k * recoil - d * recoilVel) * dt;
            recoil += recoilVel * dt;
            flash = Mathf.Max(0f, flash - dt * 4f);
            squeeze = Mathf.MoveTowards(squeeze, 0f, dt * 5f);

            // ---- 視点の動きに少し遅れる(回した方向と逆へ数 mm ずれて戻る)
            Quaternion now = cam.transform.rotation;
            Quaternion delta = now * Quaternion.Inverse(lastCamRot);
            lastCamRot = now;
            delta.ToAngleAxis(out float ang, out Vector3 ax);
            if (ang > 180f) ang -= 360f;
            Vector3 local = cam.transform.InverseTransformDirection(ax) * ang;
            Vector2 target = new Vector2(-local.y, local.x) * 0.0012f;
            target = Vector2.ClampMagnitude(target, 0.02f);
            sway = Vector2.SmoothDamp(sway, target, ref swayVel, 0.08f, Mathf.Infinity, dt);

            // ---- 歩くとわずかに上下に揺れる
            float speed = cc != null ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0f;
            bool grounded = cc != null && cc.isGrounded;
            if (grounded && speed > 0.5f) bobPhase += dt * speed * 1.6f;
            float bobAmt = grounded && GameSettings.HeadBob ? Mathf.Clamp01(speed / 5f) * 0.006f : 0f;
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * bobAmt * 0.6f, Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmt, 0f);

            float s = Mathf.Lerp(0.4f, 1f, GameSettings.EffectStrength);
            kick.localPosition = (new Vector3(sway.x, sway.y, 0f) + bob) * s + new Vector3(0f, recoil * 0.008f, -recoil * 0.04f);
            kick.localRotation = Quaternion.Euler(-recoil * 9f, 0f, 0f);

            // ---- 宝石の光と大きさ
            if (gemModel != null)
            {
                float pop = 1f + flash * 0.25f - Mathf.Max(0f, squeeze) * 0.25f + Mathf.Max(0f, -squeeze) * 0.3f;
                gemHolder.localScale = Vector3.one * pop;
            }
            Color baseCol = g != Gem.None ? GemData.UiColorOf(g) : Color.white;
            gemLight.color = Color.Lerp(baseCol, flashColor, flash);
            gemLight.intensity = (g != Gem.None ? 0.25f : 0f) + flash * 2.2f * Mathf.Lerp(0.5f, 1f, GameSettings.EffectStrength);
        }
    }
}
