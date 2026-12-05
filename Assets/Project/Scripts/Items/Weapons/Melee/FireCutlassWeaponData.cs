using Project.Scripts.Combat;
using Project.Scripts.Enemies;
using UnityEngine;

namespace Project.Scripts.Items.Weapons.Melee
{
    [CreateAssetMenu(
        menuName = "Project/Weapons/Melee/Fire Sabre",
        fileName = "FireSabre"
    )]
    public sealed class FireCutlassWeaponData : TestMeleeWeaponData
    {
        [Header("Burn")]
        [SerializeField, Min(1)]
        private int burnDamagePerTick = 4;

        [SerializeField, Min(0.01f)]
        private float burnDuration = 3f;

        [SerializeField, Min(0.01f)]
        private float burnTickInterval = 1f;

        protected override void OnEnemyHit(
            Enemy enemy,
            WeaponAttackContext context)
        {
            if (!enemy || enemy.GetCurrentHealth() <= 0)
                return;

            BurningStatusEffect burning =
                enemy.GetComponent<BurningStatusEffect>();

            if (!burning)
                burning = enemy.gameObject.AddComponent<BurningStatusEffect>();

            burning.Apply(
                burnDamagePerTick,
                burnDuration,
                burnTickInterval,
                context.Player.CombatEvents
            );
        }
    }
}
