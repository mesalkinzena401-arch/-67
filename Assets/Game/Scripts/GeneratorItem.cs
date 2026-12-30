using UnityEngine;

namespace P67
{
    public class GeneratorItem : Interactable
    {
        public Light lamp;

        public override bool CanUse => !Game.I.HasFlag("generator");
        public override string Prompt => Game.I.Has("fuse") ? "Вставить предохранитель и запустить" : "Осмотреть генератор";

        public override void Use(Player player)
        {
            var g = Game.I;
            if (!g.Has("fuse"))
            {
                Sfx.I.PlayAt("click", transform.position, 1f, 10f);
                g.ui.Subtitle("Нет предохранителя. Наверное, он в архиве.", 3.5f);
                return;
            }
            Sfx.I.PlayAt("switch", transform.position, 1f, 30f);
            g.SetFlag("generator");
            Run();
            Noise.Emit(transform.position, 60f);
            g.ui.Subtitle("Заработал! Но грохот слышно на весь корпус. Нужно уходить.", 4.5f);
        }

        void Run()
        {
            Sfx.I.Loop("generator", transform, 0.75f, 26f);
            if (lamp != null) lamp.enabled = true;
        }

        public override void Restore(SaveData data)
        {
            if (lamp != null) lamp.enabled = false;
            if (data.flags.Contains("generator")) Run();
        }
    }
}
