using UnityEngine;

namespace P67
{
    public class Pickup : Interactable
    {
        public string itemId;
        public string title;
        [Tooltip("Реплика героя после подбора")] public string line;

        public override string Prompt => "Взять: " + title;

        public override void Use(Player player)
        {
            var g = Game.I;
            if (itemId == "medkit")
            {
                if (player.Health >= 99f) { g.ui.Subtitle("Я не ранен. Пусть пока лежит здесь.", 2.5f); return; }
                player.Heal(50f);
            }
            else if (itemId == "battery") player.AddBattery(55f);

            Sfx.I.Play("pickup", 0.7f);
            if (!string.IsNullOrEmpty(line)) g.ui.Subtitle(line, 4f);
            g.ui.Toast("Получено: " + title);
            gameObject.SetActive(false);
            g.Take(uid, itemId);
        }

        public override void Restore(SaveData data)
        {
            if (data.taken.Contains(uid)) gameObject.SetActive(false);
        }
    }
}
