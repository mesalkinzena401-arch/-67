using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace P67
{
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        [Header("Части")]
        public Camera cam;
        public Light flashlight;
        public Arms arms;

        [Header("Движение")]
        [SerializeField] float walkSpeed = 2.9f;
        [SerializeField] float runSpeed = 5.1f;
        [SerializeField] float crouchSpeed = 1.45f;
        [SerializeField] float jumpHeight = 0.95f;
        [SerializeField] float interactDistance = 2.5f;

        const float StandHeight = 1.78f, CrouchHeight = 1.05f;
        const int UseMask = (1 << 0) | (1 << 8);

        CharacterController cc;
        float pitch, yaw, vy, bob, stepDist, eye = 1.64f, fallSpeed, coldTimer, shake, airTime, landDip;
        bool flashOn, jumped;
        HideSpot hideSpot;
        Vector3 lastPos;
        Interactable current;

        public float Health { get; private set; } = 100f;
        public float Battery { get; private set; } = 100f;
        public bool Crouching { get; private set; }
        public bool Hidden => hideSpot != null;
        public bool FlashlightOn => flashOn && Battery > 0f && !Hidden;
        public Vector3 HideExit => hideSpot != null ? hideSpot.exit.position : transform.position;
        public bool Frozen { get; set; }
        public bool Grounded => cc.isGrounded;

        /// <summary>Управление для автопроверки: направление в мире, бег, прыжок.</summary>
        public struct BotInput { public bool on, run, jump; public Vector3 dir; }
        [System.NonSerialized] public BotInput bot;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            flashlight.enabled = false;
            lastPos = transform.position;
        }

        public void Setup(float health, float battery)
        {
            Health = Mathf.Clamp(health, 1f, 100f);
            Battery = Mathf.Clamp(battery, 0f, 100f);
        }

        public void Teleport(Transform t) => Teleport(t.position, t.eulerAngles.y);

        public void Teleport(Vector3 pos, float yawAngle)
        {
            hideSpot = null;
            cc.enabled = false;
            transform.position = pos;
            yaw = yawAngle;
            pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localRotation = Quaternion.identity;
            cc.enabled = true;
            vy = 0f;
            airTime = 0f;
            jumped = false;
            lastPos = pos;
        }

        public void Heal(float amount) => Health = Mathf.Min(100f, Health + amount);
        public void AddBattery(float amount) => Battery = Mathf.Min(100f, Battery + amount);

        public void Damage(float amount, Vector3 from)
        {
            if (Game.I.State != RunState.Playing) return;
            Health -= amount;
            shake = 1f;
            Game.I.ui.Hurt();
            if (Health <= 0f) { Health = 0f; Game.I.Died(); }
        }

        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.2f);
            if (g.State != RunState.Playing || Frozen) { current = null; return; }
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (bot.on) { Move(kb); return; }
            if (kb == null || mouse == null) return;

            Look(mouse);
            Flash(kb);
            if (Hidden)
            {
                current = null;
                g.ui.SetPrompt("E   Выйти");
                if (kb.eKey.wasPressedThisFrame) LeaveHide();
                return;
            }
            Move(kb);
            Interact(kb, g);
        }

        void Look(Mouse mouse)
        {
            float k = Mathf.Lerp(0.03f, 0.22f, GameSettings.Mouse);
            var d = mouse.delta.ReadValue() * k;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -84f, 84f);
            if (Hidden)
            {
                float c = hideSpot.view.eulerAngles.y;
                yaw = c + Mathf.Clamp(Mathf.DeltaAngle(c, yaw), -38f, 38f);
                pitch = Mathf.Clamp(pitch, -25f, 25f);
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                return;
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Move(Keyboard kb)
        {
            float dt = Time.deltaTime;
            if (bot.on && bot.dir.sqrMagnitude > 0.01f) { yaw = Quaternion.LookRotation(bot.dir).eulerAngles.y; transform.rotation = Quaternion.Euler(0f, yaw, 0f); pitch = 0f; }
            var input = bot.on ? new Vector2(0f, bot.dir.sqrMagnitude > 0.01f ? 1f : 0f) : new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
            if (input.sqrMagnitude > 1f) input.Normalize();
            bool moving = input.sqrMagnitude > 0.01f;

            bool wantCrouch = !bot.on && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            if (Crouching && !wantCrouch && Physics.SphereCast(transform.position + Vector3.up * 0.6f, 0.26f, Vector3.up, out _, StandHeight - 0.85f, UseMask, QueryTriggerInteraction.Ignore)) wantCrouch = true;
            Crouching = wantCrouch;
            float h = Mathf.MoveTowards(cc.height, Crouching ? CrouchHeight : StandHeight, dt * 4f);
            cc.height = h;
            cc.center = new Vector3(0f, h * 0.5f, 0f);
            eye = Mathf.MoveTowards(eye, Crouching ? 0.92f : 1.64f, dt * 4f);

            // Бег не ограничен: герой не устаёт
            bool run = moving && (bot.on ? bot.run : kb.leftShiftKey.isPressed) && !Crouching && input.y > -0.1f;

            float water = Mathf.Clamp01((0.05f - transform.position.y) / 1.2f);
            float speed = (Crouching ? crouchSpeed : run ? runSpeed : walkSpeed) * (1f - 0.55f * water) * (Health < 30f ? 0.88f : 1f);
            var wish = (transform.right * input.x + transform.forward * input.y) * speed;

            if (cc.isGrounded)
            {
                if (airTime > 0.25f)
                {
                    float hard = Mathf.InverseLerp(3f, 12f, -fallSpeed);
                    landDip = Mathf.Lerp(0.05f, 0.26f, hard);
                    Sfx.I.Play("land", 0.25f + 0.6f * hard);
                    Noise.Emit(transform.position, Mathf.Lerp(6f, 16f, hard));
                }
                if (fallSpeed < -11f) Damage((-fallSpeed - 11f) * 9f, transform.position);
                airTime = 0f;
                jumped = false;
                vy = -3f;
            }
            else
            {
                if (airTime == 0f && !jumped && vy < 0f) vy = 0f;   // сход с края без рывка вниз
                airTime += dt;
                vy -= 18f * dt;
            }
            bool wantJump = bot.on ? bot.jump : kb.spaceKey.wasPressedThisFrame;
            if (wantJump && !jumped && airTime < 0.12f && !Crouching && transform.position.y > -0.6f)
            {
                jumped = true;
                vy = Mathf.Sqrt(2f * 18f * jumpHeight);
                Sfx.I.Play("jump", 0.55f);
                Noise.Emit(transform.position, 5f);
                if (arms != null) arms.Jump();
            }
            fallSpeed = vy;
            var flags = cc.Move((wish + Vector3.up * vy) * dt);
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 0.9f);

            // Холодная вода не даёт уплыть с острова вплавь
            if (transform.position.y < -1.05f)
            {
                coldTimer += dt;
                if (coldTimer > 0.6f)
                {
                    coldTimer = 0f;
                    Game.I.ui.Subtitle("Вода ледяная! Нужно назад, на берег.", 2f);
                    Damage(9f, transform.position);
                }
            }

            var moved = transform.position - lastPos;
            moved.y = 0f;
            lastPos = transform.position;
            float md = Mathf.Min(moved.magnitude, 0.5f);
            stepDist += md;
            bob += md * (run ? 2.5f : 3.0f);
            if (stepDist > (run ? 1.55f : Crouching ? 1.0f : 1.15f) && cc.isGrounded)
            {
                stepDist = 0f;
                Footstep(run, water);
            }
            float amp = moving ? (run ? 0.055f : 0.028f) : 0.006f;
            float idle = Mathf.Sin(Time.time * 1.4f) * 0.004f;
            cam.transform.localPosition = new Vector3(Mathf.Cos(bob) * amp * 0.6f, eye + Mathf.Abs(Mathf.Sin(bob)) * amp + idle - landDip, 0f);
            float sh = shake * shake * 5f;
            cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.Sin(Time.time * 47f) * sh, Mathf.Sin(Time.time * 39f) * sh, -input.x * 0.7f + Mathf.Cos(Time.time * 43f) * sh);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, run ? 72f : 66f, dt * 6f);
            if (arms != null) arms.Drive(bob, moving, run, !cc.isGrounded, Crouching, landDip);
        }

        void Footstep(bool run, float water)
        {
            string n;
            if (water > 0.02f || OnWater()) n = "step_water" + Random.Range(0, 3);
            else n = (IndoorZone.At(transform.position + Vector3.up) != null ? "step_stone" : "step_grass") + Random.Range(0, 3);
            Sfx.I.Play(n, Crouching ? 0.12f : run ? 0.65f : 0.34f, Random.Range(0.92f, 1.08f));
            Noise.Emit(transform.position, Crouching ? 1.6f : run ? 14f : 5.5f);
        }

        bool OnWater() => Physics.Raycast(transform.position + Vector3.up * 1.2f, Vector3.down, out var hit, 1.6f, 1 << 4, QueryTriggerInteraction.Collide) && hit.point.y > transform.position.y;

        void Flash(Keyboard kb)
        {
            bool have = Game.I.Has("flashlight");
            if (have && kb.fKey.wasPressedThisFrame)
            {
                flashOn = !flashOn;
                Sfx.I.Play("click", 0.6f);
                if (flashOn && Battery <= 0f) Game.I.ui.Subtitle("Батарейки сели.", 2f);
            }
            if (FlashlightOn) Battery = Mathf.Max(0f, Battery - Time.deltaTime * 100f / 540f);
            bool low = Battery < 12f && Mathf.PerlinNoise(Time.time * 9f, 0f) < 0.38f;
            flashlight.enabled = have && FlashlightOn && !low;
            var aim = cam.transform.rotation * Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 0.6f, Mathf.Sin(Time.time * 0.8f) * 0.8f, 0f);
            flashlight.transform.rotation = Quaternion.Slerp(flashlight.transform.rotation, aim, Time.deltaTime * 14f);
        }

        void Interact(Keyboard kb, Game g)
        {
            current = null;
            if (Physics.SphereCast(cam.transform.position, 0.10f, cam.transform.forward, out var hit, interactDistance, UseMask, QueryTriggerInteraction.Collide)
                || Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, interactDistance, UseMask, QueryTriggerInteraction.Collide))
                current = hit.collider.GetComponentInParent<Interactable>();
            if (current != null && !current.CanUse) current = null;
            g.ui.SetPrompt(current != null ? "E   " + current.Prompt : "");
            if (current != null && kb.eKey.wasPressedThisFrame && g.ReadClosedFrame != Time.frameCount) {
                if (arms != null) arms.Reach();
                current.Use(this);
            }
        }

        public void Hide(HideSpot spot)
        {
            hideSpot = spot;
            cc.enabled = false;
            transform.position = spot.view.position - Vector3.up * 1.5f;
            cam.transform.position = spot.view.position;
            yaw = spot.view.eulerAngles.y;
            pitch = 0f;
            flashlight.enabled = false;
        }

        public void LeaveHide()
        {
            if (hideSpot == null) return;
            var e = hideSpot.exit;
            Sfx.I.PlayAt("door_creak", e.position + Vector3.up, 0.25f, 10f);
            Teleport(e.position, e.eulerAngles.y);
            Noise.Emit(e.position, 3f);
        }

        public void PulledOut()
        {
            if (hideSpot == null) return;
            LeaveHide();
            shake = 1f;
            Sfx.I.Play("sting", 0.8f);
            Game.I.ui.Subtitle("Меня нашли!", 1.5f);
        }
    }
}
