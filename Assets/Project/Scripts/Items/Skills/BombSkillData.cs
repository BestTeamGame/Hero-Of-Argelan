using Project.Scripts.Combat;
using Project.Scripts.Combat.Projectiles;
using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.Items.Skills
{
    [CreateAssetMenu(
        menuName = "Project/Skills/Bomb",
        fileName = "Bomb")]
    public sealed class BombSkillData : ActiveSkillData
    {
        [SerializeField] private Sprite bombSprite;
        [SerializeField] private Sprite[] explosionFrames;

        [Header("Бросок")]
        [SerializeField, Min(0f)] private float horizontalSpeed = 5f;
        [SerializeField, Min(0f)] private float verticalSpeed = 5f;
        [SerializeField, Min(0f)] private float gravityScale = 1.2f;
        [SerializeField, Min(0.1f)] private float projectileLifetime = 3f;
        [SerializeField, Min(0.01f)] private float scale = 0.35f;

        [Header("Взрыв")]
        [SerializeField, Min(0f)] private float damage = 35f;
        [SerializeField, Min(0f)] private float explosionRadius = 1.5f;
        [SerializeField, Min(0.01f)] private float explosionFrameDuration = 0.08f;
        [SerializeField] private LayerMask targetLayers = 1 << 7;

        public override bool CanUse(PlayerContext context)
        {
            return bombSprite && explosionFrames != null &&
                   explosionFrames.Length > 0 && base.CanUse(context);
        }

        public override void Use(SkillUseContext context)
        {
            if (context.Player == null || !bombSprite ||
                explosionFrames == null || explosionFrames.Length == 0)
            {
                return;
            }

            Vector2 direction = context.Direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            Transform origin = context.Origin ? context.Origin : context.Player.transform;
            Vector2 spawnPosition =
                (Vector2)origin.position + direction * 0.45f + Vector2.up * 0.2f;

            GameObject bombObject = new("Bomb");
            bombObject.transform.position = spawnPosition;
            bombObject.transform.localScale = Vector3.one * scale;

            BombProjectile projectile = bombObject.AddComponent<BombProjectile>();
            projectile.Initialize(
                bombSprite,
                explosionFrames,
                context.Player,
                direction,
                horizontalSpeed,
                verticalSpeed,
                gravityScale,
                explosionRadius,
                explosionFrameDuration,
                projectileLifetime,
                Mathf.CeilToInt(damage),
                targetLayers);
        }
    }
}
