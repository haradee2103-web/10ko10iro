using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JikkoToiro
{
    /// <summary>
    /// 一人称プレイヤー。左クリック＝ペイントビーム(ステージの色を塗る)、右クリック＝脱色ビーム。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public Camera cam;
        public float moveSpeed = 5.5f;
        public float jumpSpeed = 7.5f;
        public float gravity = -20f;
        public float mouseSensitivity = 0.12f;
        public float beamRange = 40f;
        public bool inputEnabled;

        /// <summary>照準の先にある物の説明(HUD表示用)。</summary>
        public string LookInfo { get; private set; } = "";
        float fireBlockUntil;
        /// <summary>しばらくビームを撃たない(ステージ選択のクリックが、そのまま塗りにならないように)。</summary>
        public void BlockFire(float seconds) => fireBlockUntil = Time.unscaledTime + seconds;
        public Paintable LookTarget { get; private set; }

        CharacterController cc;
        float yaw, pitch;
        float vy;
        Vector3 extVel;
        Vector3 windAccum;
        LineRenderer beam, beamCore;
        WandView wand;      // 手元のワンド(ビームは先端の宝石から出る)
        bool wandTried;
        Material beamMat, beamCoreMat;
        float beamTimer;
        bool beamShader;    // JikkoToiro/Beam シェーダーで描く(芯・らせん・流れる模様は1本で描ける)
        const float BeamTime = 0.2f;

        // カメラ演出(揺れ・反動・歩きの揺れ・着地の沈み込み)
        bool camInit;
        Vector3 camBase;
        float bobPhase, bobAmount;
        bool wasGrounded = true;
        float lastVy;

        // 操作の快適さ
        const float CoyoteTime = 0.12f;      // 足場から落ちた直後でもジャンプできる時間
        const float JumpBufferTime = 0.12f;  // 着地の少し前に押したジャンプを覚えておく時間
        const float GroundAccel = 55f;       // 動き出し・止まりの速さ(m/s²)。大きいほどきびきび
        const float AirAccel = 28f;
        const float AimAssistRadius = 0.3f;  // ビームの狙い補助(照準のまわりのこの半径にある塗れる物も狙える)
        float coyoteTimer, jumpBuffer;
        Vector3 horizVel;
        // 落ちた時に戻る「安全な足場」(動かない普通の床に少し立っていた場所)
        Vector3 safePos;
        float safeYaw, safeStand;
        bool hasSafe;
        const float SafeStandTime = 0.3f;

        void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;

            var bgo = new GameObject("Beam");
            bgo.transform.SetParent(transform, false);
            beam = bgo.AddComponent<LineRenderer>();
            var beamShaderAsset = Resources.Load<Shader>("JikkoToiroBeam");
            beamShader = beamShaderAsset != null && beamShaderAsset.isSupported;
            beamMat = beamShader ? new Material(beamShaderAsset) : Mat.MakeUnlit(Color.white, true);
            beam.sharedMaterial = beamMat;
            beam.textureMode = LineTextureMode.Stretch; // シェーダーの uv.x = 根元 0 → 先 1
            beam.positionCount = 2;
            beam.widthMultiplier = 0.16f;
            beam.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 1f)); // 先に行くほど太く
            beam.numCapVertices = 4;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.enabled = false;

            // ビームの芯(白く細い線)。色の線と重ねて光って見せる
            var cgo = new GameObject("BeamCore");
            cgo.transform.SetParent(transform, false);
            beamCore = cgo.AddComponent<LineRenderer>();
            beamCoreMat = Mat.MakeUnlit(Color.white, true);
            beamCore.sharedMaterial = beamCoreMat;
            beamCore.positionCount = 2;
            beamCore.widthMultiplier = 0.05f;
            beamCore.widthCurve = beam.widthCurve;
            beamCore.numCapVertices = 4;
            beamCore.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beamCore.enabled = false;
        }

        void ApplyCamera(Vector2 move, bool grounded, float dt)
        {
            if (cam == null) return;
            if (!camInit)
            {
                camInit = true;
                camBase = cam.transform.localPosition;
            }
            // 歩いている時だけ小さく上下に揺れる
            float speed = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            float target = grounded && move.sqrMagnitude > 0.01f ? Mathf.Clamp01(speed / moveSpeed) : 0f;
            bobAmount = Mathf.MoveTowards(bobAmount, target, dt * 4f);
            bobPhase += dt * speed * 1.9f;
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * 0.008f, Mathf.Abs(Mathf.Sin(bobPhase)) * 0.018f, 0f) * bobAmount;
            if (!GameSettings.HeadBob) bob = Vector3.zero; // 設定「歩くときの揺れ」(酔いやすい人向け)

            cam.transform.localPosition = camBase + bob + Juice.CamOffset;
            cam.transform.localRotation = Quaternion.Euler(pitch - Juice.CamPitch, 0f, Juice.CamRoll);
            cam.fieldOfView = GameSettings.Fov + Juice.FovAdd; // 視野角は設定画面で変えられる
        }

        public void Teleport(Vector3 pos, float yawDeg)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = yawDeg;
            pitch = 0f;
            vy = 0f;
            extVel = Vector3.zero;
            windAccum = Vector3.zero;
            hoverFrame = -10;
            wasGrounded = true;
            lastVy = 0f;
            horizVel = Vector3.zero;
            coyoteTimer = jumpBuffer = 0f;
            safePos = pos;
            safeYaw = yawDeg;
            safeStand = 0f;
            hasSafe = true;
        }

        /// <summary>落ちた時に戻る場所(直前に立っていた、動かない普通の床)。</summary>
        public bool TryGetSafePoint(out Vector3 pos, out float yawDeg)
        {
            pos = safePos;
            yawDeg = safeYaw;
            if (!hasSafe) return false;
            // 立っていた床が今もあるか(凍らせた足場が溶けた等で消えていたら使わない)
            Physics.SyncTransforms();
            return Physics.Raycast(safePos + Vector3.up * 0.3f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>足元が「戻ってきても安全な床」か(動く物・塗れる物・すり抜ける物・危険な物の上は除く)。</summary>
        bool OnSafeGround()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 0.5f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            var c = hit.collider;
            if (c.attachedRigidbody != null) return false;
            if (c.GetComponentInParent<Paintable>() != null) return false;
            if (c.GetComponentInParent<Mover>() != null) return false;
            if (c.GetComponentInParent<KillZone>() != null) return false;
            return true;
        }

        /// <summary>エメラルドの風から呼ばれる(加速度)。</summary>
        public void AddWind(Vector3 accel) => windAccum += accel;

        float hoverY;
        int hoverFrame = -10;

        /// <summary>風の柱のてっぺん(足の高さ targetY)でぴたりと浮かせる(Paintable.hover)。</summary>
        public void Hover(float targetY)
        {
            hoverY = hoverFrame == Time.frameCount ? Mathf.Max(hoverY, targetY) : targetY;
            hoverFrame = Time.frameCount;
        }

        void Update()
        {
            if (!wandTried && cam != null) { wandTried = true; wand = WandView.Create(cam, this); }
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 move = Vector2.zero;
            bool jump = false;
            if (inputEnabled && kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                jump = kb.spaceKey.wasPressedThisFrame;
            }
            if (inputEnabled && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 md = mouse.delta.ReadValue();
                float sens = mouseSensitivity * GameSettings.Sensitivity; // 設定画面の感度(倍率)
                float invert = GameSettings.InvertY ? -1f : 1f;
                yaw += md.x * sens;
                pitch = Mathf.Clamp(pitch - md.y * sens * invert, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // ---- 移動
            Vector3 wish = transform.forward * move.y + transform.right * move.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            wish *= moveSpeed;

            float accelY = gravity + windAccum.y;
            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f && accelY <= 0f) vy = -2f;
            // ジャンプは少し早めに押しても、足場から落ちた直後に押しても効く
            if (jump) jumpBuffer = JumpBufferTime;
            else jumpBuffer = Mathf.Max(0f, jumpBuffer - dt);
            coyoteTimer = grounded && vy <= 0f ? CoyoteTime : Mathf.Max(0f, coyoteTimer - dt);
            if (jumpBuffer > 0f && coyoteTimer > 0f)
            {
                vy = jumpSpeed;
                jumpBuffer = coyoteTimer = 0f;
                Juice.Jumped();
            }
            vy += accelY * dt;
            if (windAccum.y > 0f) vy = Mathf.Min(vy, 8f);
            // 浮かせる風: 決まった高さへなめらかに寄せて止める(上下に揺れない)
            if (Time.frameCount - hoverFrame <= 1)
                vy = Mathf.Clamp((hoverY - transform.position.y) * 5f, -5f, 7f);

            Vector3 windH = new Vector3(windAccum.x, 0f, windAccum.z);
            if (windH.sqrMagnitude > 0.01f)
            {
                extVel += windH * dt;
                extVel = Vector3.ClampMagnitude(extVel, 9f);
            }
            else
            {
                extVel = Vector3.MoveTowards(extVel, Vector3.zero, (grounded ? 20f : 6f) * dt);
            }
            windAccum = Vector3.zero;

            // 速さはすぐ最高速にせず、短い時間で寄せる(動き出し・止まりがなめらかになる)
            horizVel = Vector3.MoveTowards(horizVel, wish, (grounded ? GroundAccel : AirAccel) * dt);
            var flags = cc.Move((horizVel + extVel) * dt + Vector3.up * (vy * dt));
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

            // 着地: 落ちてきた速さに応じて沈み込みと音
            bool groundedNow = cc.isGrounded;
            if (groundedNow && !wasGrounded && lastVy < -4f && inputEnabled) Juice.Landed(-lastVy);
            wasGrounded = groundedNow;
            lastVy = vy;
            if (groundedNow && inputEnabled && OnSafeGround())
            {
                safeStand += dt;
                if (safeStand >= SafeStandTime)
                {
                    safePos = transform.position;
                    safeYaw = yaw;
                    hasSafe = true;
                }
            }
            else safeStand = 0f;
            ApplyCamera(move, groundedNow, dt);

            // ---- ビーム
            UpdateLook();
            if (inputEnabled && mouse != null && Cursor.lockState == CursorLockMode.Locked && Time.unscaledTime >= fireBlockUntil)
            {
                if (mouse.leftButton.wasPressedThisFrame) Fire(true);
                else if (mouse.rightButton.wasPressedThisFrame) Fire(false);
            }
            if (beam.enabled)
            {
                // 太く出て、細くなりながら消える
                beamTimer -= Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(beamTimer / BeamTime);
                Color c = beamMat.HasProperty("_BaseColor") ? beamMat.GetColor("_BaseColor") : Color.white;
                c.a = k;
                Mat.SetColor(beamMat, c);
                Mat.SetColor(beamCoreMat, new Color(1f, 1f, 1f, k));
                beam.widthMultiplier = beamShader ? 0.34f * k * k + 0.03f : 0.2f * k * k + 0.02f;
                beamCore.widthMultiplier = 0.06f * k;
                if (beamTimer <= 0f) beam.enabled = beamCore.enabled = false;
            }

            // ---- 落下・水・ゴール判定
            if (transform.position.y < -12f) { GameManager.Instance.Respawn("落ちてしまった…"); return; }
            var hits = Physics.OverlapCapsule(transform.position + Vector3.up * 0.4f, transform.position + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                var kz = h.GetComponent<KillZone>();
                if (kz != null) { GameManager.Instance.Respawn(kz.message); return; }
                if (h.GetComponent<Goal>() != null) { GameManager.Instance.OnGoal(); return; }
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // 軽い箱は押せる。ガーネット(重化)は動かない
            var r = hit.collider.attachedRigidbody;
            if (r == null || r.isKinematic) return;
            if (hit.moveDirection.y < -0.3f) return;
            var p = r.GetComponent<Paintable>();
            if (p != null && p.Effective == Gem.Garnet) return;
            if (r.GetComponent<Unpushable>() != null) return;
            var slider = r.GetComponent<IceSlider>();
            if (slider != null && slider.Push(hit.moveDirection)) return;
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z).normalized * 3f;
            r.linearVelocity = new Vector3(push.x, r.linearVelocity.y, push.z);
        }

        // ---------------------------------------------------------------- ビーム
        bool Trace(out RaycastHit result, out Paintable target)
        {
            result = default;
            target = null;
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var hits = Physics.RaycastAll(ray, beamRange, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            bool any = false;
            foreach (var h in hits)
            {
                if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponent<BeamThrough>() != null) continue; // ガラス越しに塗れる
                var p = h.collider.GetComponent<Paintable>();
                if (h.collider.isTrigger && p == null) continue; // 水面・ゴール判定などは素通り
                result = h;
                target = p;
                any = true;
                break;
            }
            if (target != null) return true;

            // 狙い補助: 照準が塗れる物を少し外れていても、まわり(半径 AimAssistRadius)にあれば狙う。
            // ただし、真っすぐ当たった壁より奥の物は狙わない(壁越しに塗れないように)
            float limit = any ? result.distance + 0.2f : beamRange;
            var near = Physics.SphereCastAll(ray, AimAssistRadius, limit, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(near, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in near)
            {
                if (h.distance <= 0f) continue; // 最初から重なっている物(位置が取れない)
                var p = h.collider.GetComponent<Paintable>();
                if (p == null) continue;
                result = h;
                target = p;
                return true;
            }
            return any;
        }

        void UpdateLook()
        {
            LookTarget = null;
            LookInfo = "";
            if (cam == null) return;
            if (!Trace(out var hit, out var p) || p == null) return;
            LookTarget = p;
            if (p.gem == Gem.None)
                LookInfo = p.canPaint ? "無色(塗れる)" : "無色(塗れない)";
            else if (p.gem == Gem.Opal)
                LookInfo = $"オパール【変化】 いま:{GemData.Label(p.Effective)}";
            else
                LookInfo = GemData.Label(p.gem) + (p.canBleach ? "" : "(脱色できない)");
        }

        void Fire(bool paint)
        {
            var gm = GameManager.Instance;            if (!paint && !gm.Current.allowBleach)
            {
                gm.Toast("このステージでは脱色ビームが使えない！");
                Juice.Deny();
                return;
            }

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool any = Trace(out var hit, out var target);
            Vector3 end = any ? hit.point : ray.origin + ray.direction * beamRange;
            Gem paintGem = gm.PaintGem;
            Color col = paint ? GemData.ColorOf(paintGem) : new Color(0.95f, 0.95f, 0.95f);
            ShowBeam(end, col);
            if (wand != null) wand.OnFire(paint, col);
            Juice.Fire(paint);
            BeamFx.Muzzle(wand != null && wand.Muzzle != null ? wand.Muzzle.position : beam.GetPosition(0), ray.direction, col);

            if (target == null)
            {
                if (any) BeamFx.Touch(hit.point, hit.normal, col); // 塗れない壁など: 小さな光だけ
                return;
            }
            if (paint)
            {
                if (!target.canPaint) { gm.Toast("これには塗れない"); Juice.Deny(); BeamFx.Touch(hit.point, hit.normal, col, true); }
                else if (target.gem != Gem.None) { gm.Toast("もう色が付いている。先に右クリックで脱色しよう"); Juice.Deny(); BeamFx.Touch(hit.point, hit.normal, col, true); }
                else if (gm.Current.paintLimit != 0 && Paintable.CountByPlayer() >= Mathf.Max(0, gm.Current.paintLimit))
                {
                    if (gm.Current.paintLimit < 0) gm.Toast("このステージでは塗れない。脱色ビームだけで進もう");
                    else if (!gm.Current.allowBleach) gm.Toast("ビームが残っていない。R でやり直そう");
                    else gm.Toast("ビームが残っていない。塗った物を脱色すると戻る");
                    Juice.Deny();
                    BeamFx.Touch(hit.point, hit.normal, col, true);
                }
                else
                {
                    target.SetGem(paintGem);
                    target.byPlayer = true;
                    target.Pulse();
                    Juice.PaintHit(hit.point, hit.normal, paintGem);
                    gm.NotePaint();
                    BeamFx.PaintImpact(hit.point, hit.normal, col);
                }
            }
            else
            {
                if (target.gem == Gem.None) { BeamFx.Touch(hit.point, hit.normal, col); return; }
                if (!target.canBleach) { gm.Toast("これは脱色できない"); Juice.Deny(); BeamFx.Touch(hit.point, hit.normal, col, true); return; }
                Gem removed = target.gem;
                target.SetGem(Gem.None);
                target.Pulse();
                Juice.BleachHit(hit.point, hit.normal, removed);
                gm.NoteBleach();
                BeamFx.BleachImpact(hit.point, hit.normal, GemData.ColorOf(removed));
            }
        }


        void ShowBeam(Vector3 end, Color c)
        {
            Vector3 start = wand != null && wand.Muzzle != null
                ? wand.Muzzle.position
                : cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.2f + cam.transform.forward * 0.3f;
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            beamCore.SetPosition(0, start);
            beamCore.SetPosition(1, end);
            c.a = 1f;
            Mat.SetColor(beamMat, c);
            Mat.SetColor(beamCoreMat, Color.white);
            beam.widthMultiplier = beamShader ? 0.36f : 0.22f;
            beamCore.widthMultiplier = 0.06f;
            if (beamShader) beamMat.SetFloat("_Length", Vector3.Distance(start, end));
            beam.enabled = true;
            beamCore.enabled = !beamShader; // シェーダーで描く時は芯もシェーダーが描く
            beamTimer = BeamTime;
            Juice.BeamTrail(start, end, c);
        }
    }
}
