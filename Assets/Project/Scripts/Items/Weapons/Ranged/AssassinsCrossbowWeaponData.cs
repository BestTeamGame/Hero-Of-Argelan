using Project.Scripts.Combat;
using Project.Scripts.Combat.Projectiles;
using Project.Scripts.Inventory.Items;
using Project.Scripts;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Weapons.Ranged
{
    [CreateAssetMenu(
        menuName = "Project/Weapons/Ranged/Assassin's Crossbow",
        fileName = "AssassinsCrossbow")]
    public sealed class AssassinsCrossbowWeaponData : RangedWeaponData
    {
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField, Min(0f)] private float projectileSpeed = 12f;
        [SerializeField, Min(0f)] private float secondArrowDelay = 0.6f;
        [SerializeField] private LayerMask targetLayers = 1 << 7;

        public override StatType DamageStat => StatType.RangedDamage;

        public override bool CanUse(PlayerContext context)
        {
            return projectilePrefab &&
                   projectilePrefab.GetComponent<Arrow>() &&
                   base.CanUse(context);
        }

        public override void Attack(WeaponAttackContext context)
        {
            if (!projectilePrefab || !context.Origin)
                return;

            float direction = Mathf.Sign(context.Direction.x);
            if (Mathf.Approximately(direction, 0f))
                direction = 1f;

            Vector2 spawnPosition = context.Origin.position;
            int damage = Mathf.CeilToInt(context.Damage);

            if (!DelayedArrowShot.FireArrow(
                    projectilePrefab,
                    spawnPosition,
                    direction,
                    projectileSpeed,
                    damage,
                    targetLayers))
            {
                return;
            }

            DelayedArrowShot.Schedule(
                projectilePrefab,
                spawnPosition,
                direction,
                projectileSpeed,
                damage,
                targetLayers,
                secondArrowDelay);
        }
    }
}
