using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace P67
{
    /// <summary>Вступление: кабинет в отделе розыска, задание и дорога на остров.</summary>
    public class Cutscene : MonoBehaviour
    {
        public GameObject office;
        public Vector3 officeOrigin;
        public Animator chief;
        public Transform letter, clock;
        public Light deskLamp, windowLight;
        public GameObject boat;
        public Transform boatSeat;
        public Vector3 boatFrom, boatTo;

        Action done;
        Transform cam, camParent;
        Coroutine run, shot, ride;
        AudioSource clockSound, motor;
        Transform chiefHead;
        bool talking;
        float lampBase;
        public bool Active { get; private set; }

        public void Play(Action finished)
        {
            done = finished;
            Active = true;
            var g = Game.I;
            cam = g.player.cam.transform;
            camParent = cam.parent;
            cam.SetParent(null);
            g.player.cam.fieldOfView = 42f;
            office.SetActive(true);
            foreach (var t in chief.GetComponentsInChildren<Transform>()) if (t.name == "Head") chiefHead = t;
            lampBase = deskLamp.intensity;
            g.ui.Cinema(true);
            clockSound = Sfx.I.Loop("clock", clock, 0.7f, 9f);
            Sfx.I.Music("intro_music", 0.32f);
            run = StartCoroutine(Script());
        }

        public void Skip() { if (Active) StartCoroutine(End(0.5f)); }

        void Update()
        {
            if (!Active) return;
            var kb = Keyboard.current;
            if (run != null && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Skip();
            if (deskLamp != null) deskLamp.intensity = lampBase * (0.96f + 0.05f * Mathf.PerlinNoise(Time.time * 6f, 0f));
            if (windowLight != null) windowLight.intensity = 2.2f + 9f * Mathf.Max(0f, Mathf.PerlinNoise(Time.time * 0.7f, 5f) - 0.72f) * 3f;
        }

        void LateUpdate()
        {
            // Кивки и взгляд, пока капитан говорит
            if (!Active || chiefHead == null || !office.activeSelf) return;
            float k = talking ? 1f : 0.25f, t = Time.time;
            chiefHead.localRotation *= Quaternion.Euler((Mathf.Sin(t * 5.3f) * 2.2f + Mathf.Sin(t * 2.1f) * 3f) * k, Mathf.Sin(t * 0.9f) * 5f * k, Mathf.Sin(t * 1.7f) * 2f * k);
        }

        Vector3 O(float x, float y, float z) => officeOrigin + new Vector3(x, y, z);

        void Shot(Vector3 a, Vector3 b, Vector3 lookA, Vector3 lookB, float time, float fov = 42f)
        {
            if (shot != null) StopCoroutine(shot);
            shot = StartCoroutine(Fly(a, b, lookA, lookB, time, fov));
        }

        IEnumerator Fly(Vector3 a, Vector3 b, Vector3 la, Vector3 lb, float time, float fov)
        {
            Game.I.player.cam.fieldOfView = fov;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / time);
                var p = Vector3.Lerp(a, b, k) + new Vector3(Mathf.Sin(Time.time * 0.9f), Mathf.Sin(Time.time * 1.3f), 0f) * 0.006f;
                cam.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.Lerp(la, lb, k) - p));
                yield return null;
            }
        }

        IEnumerator Say(string clip, string who, string text, float gap = 0.35f)
        {
            talking = who == "Громов";
            float len = Sfx.I.Say(clip);
            Game.I.ui.Subtitle(who + ": «" + text + "»", len);
            yield return new WaitForSeconds(len);
            talking = false;
            yield return new WaitForSeconds(gap);
        }

        IEnumerator Script()
        {
            var ui = Game.I.ui;
            var face = O(0f, 1.60f, 1.55f);
            Shot(O(-2.3f, 1.75f, -2.4f), O(-1.6f, 1.62f, -1.7f), O(0.3f, 1.15f, 1.2f), O(0.1f, 1.25f, 1.4f), 9f, 50f);
            ui.Fade(1f, 0f, 2.2f);
            ui.Caption("Отдел розыска, 22:40\nСледователь Воронов");
            yield return new WaitForSeconds(3.2f);
            yield return Say("vo_g1", "Громов", "Проходи, Воронов. Закрой дверь.", 0.5f);
            ui.Caption("");
            Shot(O(0.75f, 1.45f, -0.55f), O(0.55f, 1.48f, -0.25f), face, face, 8f, 34f);
            yield return Say("vo_g2", "Громов", "Сегодня утром на мой стол легло письмо. Без подписи и без обратного адреса.");
            var l = letter.position;
            Shot(l + new Vector3(-0.16f, 0.62f, -0.55f), l + new Vector3(-0.05f, 0.42f, -0.30f), l, l, 7f, 40f);
            yield return Say("vo_g3", "Громов", "Вот весь текст. «На острове пропал пациент 67. Найдите его».", 0.6f);
            Shot(O(-0.4f, 1.55f, -1.5f), O(0.4f, 1.55f, -1.2f), O(2.9f, 1.55f, -0.6f), O(2.9f, 1.55f, 0.2f), 7f, 46f);
            yield return Say("vo_h1", "Воронов", "Психиатрическая лечебница на острове? Её же закрыли много лет назад.");
            Shot(O(-0.75f, 1.42f, -0.25f), O(-0.55f, 1.46f, 0.05f), face, face, 8f, 32f);
            yield return Say("vo_g4", "Громов", "Закрыли. Я поднял архив. По спискам там было шестьдесят шесть больных.", 0.7f);
            Shot(O(0.2f, 1.50f, 0.10f), O(0.1f, 1.53f, 0.35f), face, face, 6f, 30f);
            yield return Say("vo_h2", "Воронов", "Значит, шестьдесят седьмого не существует.", 0.8f);
            Shot(O(1.5f, 1.25f, -1.0f), O(1.1f, 1.30f, -0.7f), O(0f, 1.35f, 1.5f), O(0f, 1.40f, 1.5f), 9f, 40f);
            yield return Say("vo_g5", "Громов", "Но кто-то просит его найти. Ты лучший следователь отдела. Осмотри все три корпуса.");
            Shot(O(-2.0f, 1.55f, -0.6f), O(-1.5f, 1.55f, -0.3f), O(0.2f, 1.45f, 1.7f), O(0.1f, 1.45f, 1.7f), 7f, 38f);
            yield return Say("vo_g6", "Громов", "Катер ждёт. И ещё, Воронов. Не задерживайся там до ночи.", 0.4f);
            yield return ui.FadeRoutine(0f, 1f, 1.4f);

            // дорога на остров
            if (clockSound != null) clockSound.Stop();
            office.SetActive(false);
            boat.SetActive(true);
            boat.transform.SetPositionAndRotation(boatFrom, Quaternion.LookRotation(boatTo - boatFrom));
            Weather.FogOverride = 0.0062f;
            motor = Sfx.I.Loop("motor", boat.transform, 0.55f, 60f);
            motor.pitch = 0.8f;
            if (shot != null) { StopCoroutine(shot); shot = null; }
            const float T = 17f;
            ride = StartCoroutine(Ride(T));
            yield return new WaitForSeconds(0.6f);
            ui.Fade(1f, 0f, 1.6f);
            ui.Caption("Той же ночью");
            yield return new WaitForSeconds(1.4f);
            yield return Say("vo_h3", "Воронов", "На карте этот остров обвели красным. Никто из рыбаков не согласился подойти ближе.");
            ui.Caption("");
            yield return Say("vo_h4", "Воронов", "В окнах горит свет. А ведь там никого не должно быть.", 1f);
            yield return ride;
            run = null;
            StartCoroutine(End(1.2f));
        }

        IEnumerator Ride(float time)
        {
            var side = boat.transform.right;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                var p = Vector3.Lerp(boatFrom, boatTo, k);
                float y = 0.12f + Mathf.Sin(Time.time * 1.15f) * 0.16f + Mathf.Sin(Time.time * 1.9f) * 0.06f;
                boat.transform.position = new Vector3(p.x, y, p.z);
                boat.transform.rotation = Quaternion.LookRotation(boatTo - boatFrom) * Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 2.4f, 0f, Mathf.Sin(Time.time * 0.9f) * 2.6f);
                if (t < 7.5f)
                {
                    // вид сбоку сзади: катер и остров впереди
                    var c = boat.transform.position - boat.transform.forward * (9f - k * 5f) + side * (4.5f - k * 3f) + Vector3.up * 2.3f;
                    c.y = Mathf.Max(1.5f, c.y);
                    Game.I.player.cam.fieldOfView = 46f;
                    cam.SetPositionAndRotation(c, Quaternion.LookRotation(boat.transform.position + boat.transform.forward * 26f + Vector3.up * 5f - c));
                }
                else
                {
                    Game.I.player.cam.fieldOfView = Mathf.Lerp(58f, 48f, (t - 7.5f) / (time - 7.5f));
                    cam.SetPositionAndRotation(boatSeat.position, boat.transform.rotation * Quaternion.Euler(-4f + Mathf.Sin(Time.time) * 0.8f, Mathf.Sin(Time.time * 0.5f) * 5f, 0f));
                }
                yield return null;
            }
        }

        IEnumerator End(float fade)
        {
            if (!Active) yield break;
            Active = false;
            if (run != null) StopCoroutine(run);
            run = null;
            yield return Game.I.ui.FadeRoutine(0f, 1f, fade);
            if (shot != null) StopCoroutine(shot);
            if (ride != null) StopCoroutine(ride);
            shot = ride = null;
            var g = Game.I;
            Sfx.I.Say(null);
            Sfx.I.Music(null, 0f);
            if (clockSound != null) Destroy(clockSound.gameObject);
            if (motor != null) Destroy(motor.gameObject);
            Weather.FogOverride = 0f;
            office.SetActive(false);
            boat.SetActive(false);
            cam.SetParent(camParent, false);
            cam.localPosition = Vector3.up * 1.64f;
            cam.localRotation = Quaternion.identity;
            g.player.cam.fieldOfView = 66f;
            g.ui.Cinema(false);
            done?.Invoke();
        }
    }
}
