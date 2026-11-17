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
        public Paintable LookTarget { get; private set; }

        CharacterController cc;
        float yaw, pitch;
        float vy;
        Vector3 extVel;
        Vector3 windAccum;
        LineRenderer beam;
        Material beamMat;
        float beamTimer;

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
            beamMat = Mat.MakeUnlit(Color.white, true);
            beam.sharedMaterial = beamMat;
            beam.positionCount = 2;
            beam.widthMultiplier = 0.08f;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.enabled = false;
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
        }

        /// <summary>エメラルドの風から呼ばれる(加速度)。</summary>
        public void AddWind(Vector3 accel) => windAccum += accel;

        void Update()
        {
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
                yaw += md.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - md.y * mouseSensitivity, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // ---- 移動
            Vector3 wish = transform.forward * move.y + transform.right * move.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            wish *= moveSpeed;

            float accelY = gravity + windAccum.y;
            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f && accelY <= 0f) vy = -2f;
            if (grounded && jump) vy = jumpSpeed;
            vy += accelY * dt;
            if (windAccum.y > 0f) vy = Mathf.Min(vy, 8f);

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

            var flags = cc.Move((wish + extVel) * dt + Vector3.up * (vy * dt));
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

            // ---- ビーム
            UpdateLook();
            if (inputEnabled && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                if (mouse.leftButton.wasPressedThisFrame) Fire(true);
                else if (mouse.rightButton.wasPressedThisFrame) Fire(false);
            }
            if (beam.enabled)
            {
                beamTimer -= dt;
                Color c = beamMat.HasProperty("_BaseColor") ? beamMat.GetColor("_BaseColor") : Color.white;
                c.a = Mathf.Clamp01(beamTimer / 0.15f);
                Mat.SetColor(beamMat, c);
                if (beamTimer <= 0f) beam.enabled = false;
            }

            // ---- 落下・水・ゴール判定
            if (transform.position.y < -12f) { GameManager.Instance.Respawn("落ちてしまった…"); return; }
            var hits = Physics.OverlapCapsule(transform.position + Vector3.up * 0.4f, transform.position + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                if (h.GetComponent<KillZone>() != null) { GameManager.Instance.Respawn("水に落ちてしまった…"); return; }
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
            foreach (var h in hits)
            {
                if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
                var p = h.collider.GetComponent<Paintable>();
                if (h.collider.isTrigger && p == null) continue; // 水面・ゴール判定などは素通り
                result = h;
                target = p;
                return true;
            }
            return false;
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
            var gm = GameManager.Instance;
            if (!paint && !gm.Current.allowBleach)
            {
                gm.Toast("このステージでは脱色ビームが使えない！");
                return;
            }

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool any = Trace(out var hit, out var target);
            Vector3 end = any ? hit.point : ray.origin + ray.direction * beamRange;
            Color col = paint ? GemData.ColorOf(gm.Current.paintGem) : new Color(0.95f, 0.95f, 0.95f);
            ShowBeam(end, col);

            if (target == null) return;
            if (paint)
            {
                if (!target.canPaint) gm.Toast("これには塗れない");
                else if (target.gem != Gem.None) gm.Toast("もう色が付いている。先に右クリックで脱色しよう");
                else
                {
                    target.SetGem(gm.Current.paintGem);
                    Fx.Flash(hit.point, col, 1.6f);
                }
            }
            else
            {
                if (target.gem == Gem.None) return;
                if (!target.canBleach) { gm.Toast("これは脱色できない"); return; }
                target.SetGem(Gem.None);
                Fx.Flash(hit.point, Color.white, 1.6f);
            }
        }

        void ShowBeam(Vector3 end, Color c)
        {
            Vector3 start = cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.2f + cam.transform.forward * 0.3f;
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            c.a = 1f;
            Mat.SetColor(beamMat, c);
            beam.enabled = true;
            beamTimer = 0.15f;
        }
    }
}
