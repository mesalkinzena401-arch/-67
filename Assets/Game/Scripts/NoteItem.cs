using UnityEngine;

namespace P67
{
    /// <summary>Записка, документ или карта пациента. Остаётся на месте, её можно перечитать.</summary>
    public class NoteItem : Interactable
    {
        public string title;
        [TextArea(4, 14)] public string body;
        [Tooltip("Предмет, который игрок получает после чтения")] public string itemId;
        [Tooltip("Событие, которое случается после чтения")] public string flag;
        [Tooltip("Один из пяти документов для лучшей концовки")] public bool document;

        public override string Prompt => "Читать: " + title;

        public override void Use(Player player)
        {
            Sfx.I.Play("paper", 0.8f);
            Game.I.Read(title, body, () =>
            {
                var g = Game.I;
                bool first = !g.Data.taken.Contains(uid);
                if (first && document) g.ui.Toast("Документ найден: " + (g.DocumentCount + 1) + " из " + Game.DocumentsTotal);
                if (first && !string.IsNullOrEmpty(flag)) g.SetFlag(flag);
                if (first) g.Take(uid, document ? "doc_" + uid : itemId);
            });
        }
    }
}
