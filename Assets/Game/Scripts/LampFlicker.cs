using UnityEngine;

namespace P67
{
    /// <summary>Лампа: горит, мигает или ждёт электричества. Далёкие лампы выключаются ради скорости.</summary>
    public class LampFlicker : MonoBehaviour
    {
        public Light lamp;
        public Renderer bulb;
        public bool flicker;
        public bool needsPower;
        [Tooltip("Живой огонь: мягко дрожит")] public bool candle;
        public float cullDistance = 38f;

        [System.NonSerialized] public float darkUntil;

        float baseIntensity, timer, level = 1f;
        MaterialPropertyBlock block;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (lamp != null) baseIntensity = lamp.intensity;
            timer = Random.value;
        }

        void Update()
        {
            if (lamp == null) return;
            var cam = Game.I != null && Game.I.player != null ? Game.I.player.cam.transform : null;
            bool power = !needsPower || (Game.I != null && Game.I.HasFlag("generator"));
            float dist = cam != null ? Vector3.Distance(cam.position, transform.position) : 0f;
            // Лампы других этажей видно только вблизи лестниц
            bool sameFloor = cam == null || cullDistance > 100f || Mathf.Abs(cam.position.y - transform.position.y) < 3.2f || dist < 8f;
            bool on = power && dist < cullDistance && sameFloor && Time.time >= darkUntil;
            if (flicker && on)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    bool dark = Random.value < 0.42f;
                    level = dark ? Random.Range(0f, 0.25f) : Random.Range(0.75f, 1.1f);
                    timer = dark ? Random.Range(0.03f, 0.18f) : Random.Range(0.05f, 1.6f);
                }
            }
            else level = candle ? 0.78f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, transform.position.x * 3f) : 1f;
            lamp.enabled = on && level > 0.02f;
            lamp.intensity = baseIntensity * level;
            lamp.shadows = dist < 10f && !candle ? LightShadows.Soft : LightShadows.None;
            if (bulb != null)
            {
                block.SetColor(Emission, lamp.color * (power ? level * 5f : 0f));
                bulb.SetPropertyBlock(block);
            }
        }
    }
}
