using UnityEngine;

namespace P67
{
    /// <summary>Журнал на пристани: в начале герой расписывается, в конце может забрать его как улику.</summary>
    public class JournalItem : Interactable
    {
        public override bool CanUse => !Game.I.HasFlag("signed") || (Game.I.Data.stage >= 4 && !Game.I.Has("journal"));
        public override string Prompt => Game.I.HasFlag("signed") ? "Забрать журнал приёма" : "Расписаться в журнале";

        public override void Use(Player player)
        {
            var g = Game.I;
            Sfx.I.Play("paper", 0.9f);
            if (!g.HasFlag("signed"))
            {
                g.Read("Журнал", "Остров. Лечебница закрытого типа.\n\nПоследняя запись сделана много лет назад.\nНиже одна пустая строка:\n\n        № 67   ______________________\n\nВы ставите подпись.", () =>
                {
                    g.SetFlag("signed");
                    g.ui.Subtitle("Катер уже уплывает... Эй! Подождите!", 4f);
                });
                return;
            }
            g.Take("journal", "journal");
            g.ui.Toast("Получено: журнал приёма");
            g.ui.Subtitle("67 имён. Последнее моё. Теперь мне поверят.", 4f);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        public override void Restore(SaveData data)
        {
            if (data.items.Contains("journal"))
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        }
    }
}
