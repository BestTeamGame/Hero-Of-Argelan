using Project.Scripts.Combat;
using Project.Scripts.Combat.Projectiles;
using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Weapons.Magic
{
    [CreateAssetMenu(
        menuName = "Project/Weapons/Magic/Wind Staff",
        fileName = "WindStaff")]
    public sealed class WindStaffWeaponData : MagicWeaponData
    {
        [SerializeField] private Sprite[] flightFrames;
        [SerializeField] private Sprite[] impactFrames;

        [SerializeField, Min(0f)] private float projectileSpeed = 8f;
        [SerializeField, Min(0.01f)] private float animationFrameDuration = 0.08f;
        [SerializeField, Min(0.1f)] private float projectileLifetime = 4f;
        [SerializeField, Min(0.01f)] private float projectileScale = 0.2f;
        [SerializeField] private LayerMask targetLayers = 1 << 7;

        public override StatType DamageStat => StatType.MagicDamage;

        public override bool CanUse(PlayerContext context)
        {
            return flightFrames is { Length: > 0 } &&
                   impactFrames is { Length: > 0 } &&
                   base.CanUse(context);
        }

        public override void Attack(WeaponAttackContext context)
        {
            if (!context.Origin || flightFrames == null || flightFrames.Length == 0 ||
                impactFrames == null || impactFrames.Length == 0)
            {
                return;
            }

            Vector2 direction = context.Direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            Vector2 spawnPosition = (Vector2)context.Origin.position + direction * 0.35f;
            GameObject projectileObject = new("WindSlash")
            {
                transform =
                {
                    position = spawnPosition,
                    localScale = Vector3.one * projectileScale
                }
            };

            WindSlashProjectile projectile =
                projectileObject.AddComponent<WindSlashProjectile>();
            projectile.Initialize(
                flightFrames,
                impactFrames,
                direction,
                projectileSpeed,
                animationFrameDuration,
                projectileLifetime,
                Mathf.CeilToInt(context.Damage),
                targetLayers,
                context.Player.CombatEvents);
        }
    }
}
