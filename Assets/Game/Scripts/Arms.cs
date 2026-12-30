using UnityEngine;

namespace P67
{
    /// <summary>Руки героя от первого лица: покачивание, бег, прыжок, тянется к предмету.</summary>
    public class Arms : MonoBehaviour
    {
        public Transform right, left;
        public GameObject flashlight;
        public Renderer bulb;
        [Tooltip("Положение правой руки с фонариком")] public Vector3 rightRest = new Vector3(0.0f, 0.0f, 0.05f);
        [Tooltip("Положение левой руки")] public Vector3 leftRest = new Vector3(0f, 0.02f, 0.04f);

        Vector3 rp, lp, rr, lr;
        float phase, amp, runK, airK, crouchK, dip, reach = 1f, jump = 1f, showR, showL;
        bool moving;
        Quaternion lastCam;
        Vector2 lag;

        public void Drive(float bob, bool isMoving, bool run, bool air, bool crouch, float landDip)
        {
            float dt = Time.deltaTime;
            phase = bob;
            moving = isMoving;
            runK = Mathf.MoveTowards(runK, run ? 1f : 0f, dt * 5f);
            airK = Mathf.MoveTowards(airK, air ? 1f : 0f, dt * 6f);
            crouchK = Mathf.MoveTowards(crouchK, crouch ? 1f : 0f, dt * 5f);
            amp = Mathf.MoveTowards(amp, isMoving ? 1f : 0f, dt * 5f);
            dip = landDip;
        }

        public void Jump() => jump = 0f;
        public void Reach() => reach = 0f;

        void OnEnable() { lastCam = transform.rotation; }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            float dt = Time.deltaTime;
            var p = g.player;
            bool alive = g.State == RunState.Playing || g.State == RunState.Paused || g.State == RunState.Reading;
            bool show = alive && !p.Hidden && !p.Frozen;
            bool light = g.Has("flashlight");
            // Без фонарика правая рука видна только в движении, как и левая
            showR = Mathf.MoveTowards(showR, show ? (light ? 1f : Mathf.Max(runK, airK, 0.45f)) : 0f, dt * 3.5f);
            showL = Mathf.MoveTowards(showL, show ? 1f : 0f, dt * 3.5f);
            right.gameObject.SetActive(show && showR > 0.01f);
            left.gameObject.SetActive(show && showL > 0.01f);
            if (flashlight != null && flashlight.activeSelf != light) flashlight.SetActive(light);
            if (!show || dt <= 0f) { lastCam = transform.rotation; return; }

            // Руки чуть отстают от поворота головы
            var d = Quaternion.Inverse(lastCam) * transform.rotation;
            lastCam = transform.rotation;
            var e = d.eulerAngles;
            var turn = new Vector2(Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.x));
            lag = Vector2.Lerp(lag, Vector2.ClampMagnitude(turn / dt * 0.012f, 5f), 1f - Mathf.Exp(-dt * 9f));

            reach = Mathf.MoveTowards(reach, 1f, dt / 0.55f);
            jump = Mathf.MoveTowards(jump, 1f, dt / 0.6f);
            float grab = Mathf.Sin(Mathf.PI * reach), hop = Mathf.Sin(Mathf.PI * jump);
            float breath = Mathf.Sin(Time.time * 1.5f), s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float walk = amp * (1f - runK), run = amp * runK;

            var bobW = new Vector3(c * 0.006f, -Mathf.Abs(s) * 0.009f, 0f) * walk;
            // На бегу руки работают в противофазе
            var rT = rightRest + bobW + new Vector3(0f, breath * 0.0025f, 0f)
                + new Vector3(-0.015f * run, (0.025f * s - 0.02f) * run, 0.055f * s * run)
                + new Vector3(0f, 0.05f * airK - 0.35f * dip + 0.03f * hop, 0.03f * airK) + new Vector3(0f, -0.02f * crouchK, 0f)
                + new Vector3(0f, -0.30f * (1f - showR), -0.05f * (1f - showR));
            var lT = leftRest + bobW + new Vector3(0f, breath * 0.003f, 0f)
                + new Vector3(0.02f * run, (-0.055f * s + 0.055f) * run, -0.10f * s * run)
                + new Vector3(-0.03f * airK, 0.11f * airK - 0.35f * dip + 0.05f * hop, 0.05f * airK) + new Vector3(0f, -0.03f * crouchK, 0f)
                + new Vector3(0.10f, 0.13f, 0.17f) * grab
                + new Vector3(0f, -0.30f * (1f - showL), 0f);
            var rE = new Vector3(-lag.y * 0.5f + 7f * s * run - 10f * airK + 16f * dip, -lag.x + 2.5f * c * walk, -2f * c * walk);
            var lE = new Vector3(-lag.y * 0.5f - 12f * s * run - 16f * airK - 10f * grab, -lag.x + 14f * grab, 2f * c * walk);
            float k = 1f - Mathf.Exp(-dt * 16f);
            rp = Vector3.Lerp(rp, rT, k); lp = Vector3.Lerp(lp, lT, k);
            rr = Vector3.Lerp(rr, rE, k); lr = Vector3.Lerp(lr, lE, k);
            right.localPosition = rp; right.localRotation = Quaternion.Euler(rr);
            left.localPosition = lp; left.localRotation = Quaternion.Euler(lr);
            if (bulb != null) bulb.enabled = p.flashlight.enabled;
        }
    }
}
