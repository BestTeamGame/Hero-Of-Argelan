using Project.Scripts;
using Project.Scripts.Combat;
using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Weapons.Ranged
{
    [CreateAssetMenu(
        menuName = "Project/Weapons/Ranged/Dark Bow",
        fileName = "DarkBow")]
    public sealed class DarkBowWeaponData :
        RangedWeaponData,
        IAlternativeAttackWeapon
    {
        private static readonly Color ArrowTint =
            new(0.18f, 0.12f, 0.24f, 1f);

        [SerializeField] private GameObject projectilePrefab;
        [SerializeField, Min(0f)] private float projectileSpeed = 12f;
        [SerializeField, Min(0.1f)] private float healthCost = 8f;
        [SerializeField] private LayerMask targetLayers = 1 << 7;

        public override StatType DamageStat => StatType.RangedDamage;

        public override bool CanUse(PlayerContext context)
        {
            return HasArrowProjectile() && base.CanUse(context);
        }

        public bool CanUseAlternateAttack(PlayerContext context)
        {
            return context != null && HasArrowProjectile() &&
                   context.Health.CurrentHealth > healthCost;
        }

        public bool TryConsumeAlternateResources(PlayerContext context)
        {
            return context != null &&
                   context.Health.TrySpendHealth(healthCost);
        }

        private bool HasArrowProjectile()
        {
            return projectilePrefab && projectilePrefab.GetComponent<Arrow>();
        }

        public override void Attack(WeaponAttackContext context)
        {
            FireArrow(context, Color.white);
        }

        public void AttackAlternate(WeaponAttackContext context)
        {
            FireArrow(context, ArrowTint);
        }

        private void FireArrow(WeaponAttackContext context, Color tint)
        {
            if (!projectilePrefab || !context.Origin)
                return;

            float direction = Mathf.Sign(context.Direction.x);
            if (Mathf.Approximately(direction, 0f))
                direction = 1f;

            GameObject projectile = Instantiate(
                projectilePrefab,
                context.Origin.position,
                Quaternion.identity);

            Arrow arrow = projectile.GetComponent<Arrow>();
            if (!arrow)
            {
                Debug.LogError(
                    $"Projectile prefab '{projectilePrefab.name}' " +
                    $"does not have a {nameof(Arrow)} component.");
                Destroy(projectile);
                return;
            }

            SpriteRenderer arrowRenderer = projectile.GetComponent<SpriteRenderer>();
            if (arrowRenderer)
                arrowRenderer.color = tint;

            arrow.Initialize(
                direction,
                projectileSpeed,
                Mathf.CeilToInt(context.Damage),
                targetLayers);
        }
    }
}
