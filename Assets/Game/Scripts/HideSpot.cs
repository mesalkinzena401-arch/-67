using UnityEngine;

namespace P67
{
    /// <summary>Шкаф, в котором можно спрятаться.</summary>
    public class HideSpot : Interactable
    {
        public Transform view;
        public Transform exit;

        public override string Prompt => "Спрятаться в шкафу";

        public override void Use(Player player)
        {
            Sfx.I.PlayAt("door_creak", transform.position + Vector3.up, 0.25f, 10f);
            player.Hide(this);
        }
    }
}
