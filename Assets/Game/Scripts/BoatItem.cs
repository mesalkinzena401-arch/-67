using System.Collections;
using UnityEngine;

namespace P67
{
    /// <summary>Лодка: заправить, завести, продержаться, уплыть.</summary>
    public class BoatItem : Interactable
    {
        public Transform seat;
        public float warmupSeconds = 60f;

        enum Step { NeedFuel, Warming, Ready, Gone }
        Step step = Step.NeedFuel;
        float left;
        AudioSource motor;

        public bool Warming => step == Step.Warming;
        public override bool CanUse => step != Step.Gone;

        public override string Prompt
        {
            get
            {
                if (step == Step.NeedFuel) return Game.I.Has("canister") ? "Залить топливо и завести мотор" : "Осмотреть лодку";
                return step == Step.Warming ? "Мотор прогревается: " + Mathf.CeilToInt(left) + " с" : "УПЛЫТЬ С ОСТРОВА";
            }
        }

        public override void Use(Player player)
        {
            var g = Game.I;
            if (step == Step.NeedFuel)
            {
                if (g.Data.stage < 4) { g.ui.Subtitle("Я ещё не выяснил, что здесь случилось.", 3f); return; }
                if (!g.Has("canister")) { g.ui.Subtitle("Бак пустой. Нужна канистра.", 3f); return; }
                step = Step.Warming;
                left = warmupSeconds;
                Sfx.I.PlayAt("motor_try", transform.position, 1f, 40f);
                StartCoroutine(StartMotor());
                g.ui.Subtitle("Мотор старый. Ему нужна минута. Только бы продержаться...", 4f);
                g.OnBoatStarted();
            }
            else if (step == Step.Ready)
            {
                step = Step.Gone;
                g.Escape(this);
            }
        }

        IEnumerator StartMotor()
        {
            yield return new WaitForSeconds(1.6f);
            motor = Sfx.I.Loop("motor", transform, 0.8f, 45f);
            motor.pitch = 0.75f;
        }

        public void SkipWarmup() { if (step == Step.Warming) left = 0.05f; }

        void Update()
        {
            if (step != Step.Warming) return;
            left -= Time.deltaTime;
            if (motor != null) motor.pitch = Mathf.Lerp(1f, 0.75f, left / warmupSeconds);
            if (left > 0f) return;
            step = Step.Ready;
            Sfx.I.Play("pickup");
            Game.I.ui.Subtitle("Мотор готов! К лодке!", 4f);
            Game.I.RefreshObjective();
        }
    }
}
