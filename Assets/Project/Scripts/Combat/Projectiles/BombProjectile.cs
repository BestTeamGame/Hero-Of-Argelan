using System.Collections.Generic;
using Project.Scripts.Enemies;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Combat.Projectiles
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class BombProjectile : MonoBehaviour
    {
        private const float MinimumFrameDuration = 0.01f;

        private Rigidbody2D body;
        private CircleCollider2D hitCollider;
        private SpriteRenderer spriteRenderer;

        private Sprite[] explosionFrames;
        private PlayerContext owner;
        private PlayerCombatEvents sourceEvents;
        private LayerMask targetLayers;
        private float explosionRadius;
        private float frameDuration;
        private float frameTimer;
        private float remainingLifetime;
        private int damage;
        private int currentFrame;
        private bool initialized;
        private bool exploded;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitCollider = GetComponent<CircleCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            body.gravityScale = 1.2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.angularDamping = 0f;
            hitCollider.isTrigger = false;
            spriteRenderer.sortingOrder = 4;
        }

        public void Initialize(
            Sprite bombSprite,
            Sprite[] explosionFrames,
            PlayerContext owner,
            Vector2 direction,
            float horizontalSpeed,
            float verticalSpeed,
            float gravityScale,
            float explosionRadius,
            float frameDuration,
            float lifetime,
            int damage,
            LayerMask targetLayers)
        {
            if (!bombSprite || explosionFrames == null || explosionFrames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            this.explosionFrames = explosionFrames;
            this.owner = owner;
            sourceEvents = owner ? owner.CombatEvents : null;
            this.targetLayers = targetLayers;
            this.explosionRadius = Mathf.Max(0f, explosionRadius);
            this.frameDuration = Mathf.Max(MinimumFrameDuration, frameDuration);
            remainingLifetime = Mathf.Max(0.1f, lifetime);
            this.damage = Mathf.Max(0, damage);

            direction = direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            body.gravityScale = Mathf.Max(0f, gravityScale);
            body.linearVelocity =
                direction * horizontalSpeed + Vector2.up * verticalSpeed;
            body.angularVelocity = direction.x * -360f;
            spriteRenderer.sprite = bombSprite;
            IgnoreOwnerCollisions();
            initialized = true;
        }

        private void IgnoreOwnerCollisions()
        {
            if (!owner)
                return;

            Collider2D[] ownerColliders =
                owner.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D ownerCollider in ownerColliders)
            {
                if (ownerCollider)
                    Physics2D.IgnoreCollision(hitCollider, ownerCollider);
            }
        }

        private void Update()
        {
            if (!initialized)
                return;

            if (!exploded)
            {
                remainingLifetime -= Time.deltaTime;
                if (remainingLifetime <= 0f)
                    Explode(transform.position);

                return;
            }

            frameTimer += Time.deltaTime;
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                currentFrame++;

                if (currentFrame >= explosionFrames.Length)
                {
                    Destroy(gameObject);
                    return;
                }

                spriteRenderer.sprite = explosionFrames[currentFrame];
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (exploded || !collision.collider)
                return;

            if (owner && collision.collider.GetComponentInParent<PlayerContext>() == owner)
                return;

            Vector2 hitPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;
            Explode(hitPoint);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (exploded || !other || !other.GetComponentInParent<Enemy>())
                return;

            Explode(other.ClosestPoint(transform.position));
        }

        private void Explode(Vector2 position)
        {
            if (exploded)
                return;

            exploded = true;
            transform.position = position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.simulated = false;
            hitCollider.enabled = false;

            spriteRenderer.sprite = explosionFrames[0];
            ApplyAreaDamage();
        }

        private void ApplyAreaDamage()
        {
            if (damage <= 0 || explosionRadius <= 0f)
                return;

            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position,
                explosionRadius);
            HashSet<Enemy> damagedEnemies = new();

            foreach (Collider2D hit in hits)
            {
                if (!hit)
                    continue;

                Enemy enemy = hit.GetComponentInParent<Enemy>();
                if (!enemy || enemy.GetCurrentHealth() <= 0 ||
                    (targetLayers.value & (1 << enemy.gameObject.layer)) == 0 ||
                    !damagedEnemies.Add(enemy))
                {
                    continue;
                }

                enemy.TakeDamage(damage);
                sourceEvents?.RaiseDamageDealt(damage);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
