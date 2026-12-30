using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace P67
{
    /// <summary>Дождь, молнии, туман и общий свет снаружи и внутри.</summary>
    public class Weather : MonoBehaviour
    {
        public Light moon;
        public ParticleSystem rain;
        public Volume volume;
        public Color outdoorAmbient = new Color(0.62f, 0.74f, 0.88f);
        public Color indoorAmbient = new Color(0.050f, 0.058f, 0.064f);
        public Color outdoorFog = new Color(0.300f, 0.345f, 0.390f);
        public Color indoorFog = new Color(0.012f, 0.015f, 0.018f);

        /// <summary>Плотность тумана на время кат-сцены, 0 значит обычная.</summary>
        public static float FogOverride;
        static readonly int FlashId = Shader.PropertyToID("_P67Flash"), MoonId = Shader.PropertyToID("_P67Moon");

        float mix, flash, moonBase, nextFlash = 14f;
        ColorAdjustments color;
        Vignette vignette;
        ChromaticAberration chroma;

        void Start()
        {
            FogOverride = 0f;
            if (moon != null) moonBase = moon.intensity;
            if (volume != null)
            {
                var p = volume.profile;
                p.TryGet(out color);
                p.TryGet(out vignette);
                p.TryGet(out chroma);
            }
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            var pos = g.player.cam.transform.position;
            var zone = IndoorZone.At(pos);
            mix = Mathf.MoveTowards(mix, zone != null ? 1f : 0f, Time.deltaTime * 1.4f);
            Sfx.I.SetIndoor(zone != null);

            nextFlash -= Time.deltaTime;
            if (nextFlash <= 0f) { nextFlash = Random.Range(16f, 42f); StartCoroutine(Lightning()); }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            var amb = Color.Lerp(outdoorAmbient, indoorAmbient, mix) + new Color(0.35f, 0.42f, 0.55f) * flash * Mathf.Lerp(1f, 0.08f, mix);
            RenderSettings.ambientSkyColor = amb * 1.25f;
            RenderSettings.ambientEquatorColor = amb;
            RenderSettings.ambientGroundColor = amb * 0.55f;
            RenderSettings.fogColor = Color.Lerp(outdoorFog, indoorFog, mix) * (1f + flash * 1.4f);
            RenderSettings.fogDensity = FogOverride > 0f && zone == null ? FogOverride : Mathf.Lerp(0.0115f, 0.024f, mix);
            g.player.cam.backgroundColor = RenderSettings.fogColor;
            Shader.SetGlobalFloat(FlashId, flash);
            if (moon != null) Shader.SetGlobalVector(MoonId, -moon.transform.forward);
            if (moon != null) moon.intensity = moonBase * (1f - 0.85f * mix) + flash * 5f * (1f - 0.8f * mix);

            if (rain != null)
            {
                rain.transform.position = pos + Vector3.up * 9f + g.player.cam.transform.forward * 3f;
                var em = rain.emission;
                em.enabled = zone == null;
            }

            float hurt = 1f - g.player.Health / 100f;
            if (color != null)
            {
                color.postExposure.Override(Mathf.Lerp(-0.7f, 1.5f, GameSettings.Brightness));
                color.saturation.Override(-34f - 40f * hurt * hurt);
            }
            if (vignette != null) vignette.intensity.Override(0.28f + 0.22f * hurt + 0.10f * Sfx.I.HeartTarget);
            if (chroma != null) chroma.intensity.Override(0.08f + 0.55f * hurt * hurt + 0.35f * Sfx.I.HeartTarget);
        }

        IEnumerator Lightning()
        {
            float power = Random.Range(0.5f, 1f);
            for (int i = 0; i < 3; i++)
            {
                flash = power * Random.Range(0.4f, 1f);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.10f));
                flash = 0f;
                yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
            }
            yield return new WaitForSeconds(Mathf.Lerp(2.6f, 0.5f, power));
            Sfx.I.Play(power > 0.75f ? "thunder0" : "thunder1", 0.35f + 0.4f * power);
        }
    }
}
