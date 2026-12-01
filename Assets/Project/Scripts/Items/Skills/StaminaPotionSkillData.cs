using Project.Scripts.Combat;
using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Skills
{
    [CreateAssetMenu(
        menuName = "Project/Skills/Stamina Potion",
        fileName = "StaminaPotion")]
    public sealed class StaminaPotionSkillData : ActiveSkillData
    {
        [Header("Временные бонусы")]
        [SerializeField, Min(0f)] private float movementSpeedBonus = 0.5f;
        [SerializeField, Min(0f)] private float attackSpeedBonus = 0.5f;
        [SerializeField, Min(0.1f)] private float duration = 8f;

        public override void Use(SkillUseContext context)
        {
            if (context.Player == null)
                return;

            TimedPlayerStatModifiers timedModifiers =
                context.Player.GetComponent<TimedPlayerStatModifiers>();

            if (!timedModifiers)
            {
                timedModifiers = context.Player.gameObject
                    .AddComponent<TimedPlayerStatModifiers>();
            }

            timedModifiers.Apply(
                StatType.MovementSpeed,
                movementSpeedBonus,
                duration);
            timedModifiers.Apply(
                StatType.AttackSpeed,
                attackSpeedBonus,
                duration);
        }
    }
}
