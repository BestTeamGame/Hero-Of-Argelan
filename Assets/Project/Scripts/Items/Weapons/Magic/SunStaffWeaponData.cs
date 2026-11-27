using Project.Scripts.Combat;
using Project.Scripts.Combat.Projectiles;
using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Weapons.Magic
{
    [CreateAssetMenu(
        menuName = "Project/Weapons/Magic/Fireball Staff",
        fileName = "FireballStaff"
    )]
    public sealed class SunStaffWeaponData : MagicWeaponData
    {
        [SerializeField]
        private Sprite[] flightFrames;

        [SerializeField]
        private Sprite[] impactFrames;

        [SerializeField, Min(0f)]
        private float projectileSpeed = 7f;

        [SerializeField, Min(0.01f)]
        private float animationFrameDuration = 0.08f;

        [SerializeField, Min(0.1f)]
        private float projectileLifetime = 4f;

        [SerializeField, Min(0.01f)]
        private float projectileScale = 0.2f;

        [SerializeField]
        private LayerMask targetLayers = 1 << 7;

        [Header("Burn")]
        [SerializeField, Min(1)]
        private int burnDamagePerTick = 4;

        [SerializeField, Min(0.01f)]
        private float burnDuration = 3f;

        [SerializeField, Min(0.01f)]
        private float burnTickInterval = 1f;

        public override StatType DamageStat => StatType.MagicDamage;

        public override bool CanUse(PlayerContext context)
        {
            return flightFrames != null &&
                   flightFrames.Length > 0 &&
                   impactFrames != null &&
                   impactFrames.Length > 0 &&
                   base.CanUse(context);
        }

        public override void Attack(WeaponAttackContext context)
        {
            if (!context.Origin || flightFrames == null ||
                flightFrames.Length == 0 || impactFrames == null ||
                impactFrames.Length == 0)
            {
                return;
            }

            Vector2 direction = context.Direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            Vector2 spawnPosition =
                (Vector2)context.Origin.position + direction * 0.35f;

            GameObject projectileObject = new("Fireball");
            projectileObject.transform.position = spawnPosition;
            projectileObject.transform.localScale =
                Vector3.one * projectileScale;

            FireballProjectile projectile =
                projectileObject.AddComponent<FireballProjectile>();

            projectile.Initialize(
                flightFrames,
                impactFrames,
                direction,
                projectileSpeed,
                animationFrameDuration,
                projectileLifetime,
                Mathf.CeilToInt(context.Damage),
                targetLayers,
                burnDamagePerTick,
                burnDuration,
                burnTickInterval,
                context.Player.CombatEvents
            );
        }
    }
}
