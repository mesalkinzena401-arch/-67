using UnityEngine;

namespace P67
{
    /// <summary>Всё, с чем можно взаимодействовать клавишей E.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Уникальный номер для сохранений")] public string uid;

        public virtual bool CanUse => true;
        public abstract string Prompt { get; }
        public abstract void Use(Player player);

        /// <summary>Вызывается при старте и загрузке, чтобы восстановить состояние.</summary>
        public virtual void Restore(SaveData data) { }
    }
}
