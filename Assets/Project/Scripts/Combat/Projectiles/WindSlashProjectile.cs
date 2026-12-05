using System.Collections.Generic;
using Project.Scripts.Enemies;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Combat.Projectiles
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class WindSlashProjectile : MonoBehaviour
    {
        private Rigidbody2D body;
        private CircleCollider2D hitCollider;
        private SpriteRenderer spriteRenderer;

        private Sprite[] flightFrames;
        private Sprite[] impactFrames;
        private readonly HashSet<Enemy> hitEnemies = new();
        private PlayerCombatEvents sourceEvents;
        private LayerMask targetLayers;
        private float frameDuration;
        private float frameTimer;
        private float lifetime;
        private int damage;
        private bool initialized;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitCollider = GetComponent<CircleCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            hitCollider.isTrigger = true;
            spriteRenderer.sortingOrder = 4;
        }

        public void Initialize(
            Sprite[] flightFrames,
            Sprite[] impactFrames,
            Vector2 direction,
            float speed,
            float frameDuration,
            float lifetime,
            int damage,
            LayerMask targetLayers,
            PlayerCombatEvents sourceEvents)
        {
            if (flightFrames == null || flightFrames.Length == 0 ||
                impactFrames == null || impactFrames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            this.flightFrames = flightFrames;
            this.impactFrames = impactFrames;
            this.frameDuration = Mathf.Max(0.01f, frameDuration);
            this.lifetime = Mathf.Max(0.1f, lifetime);
            this.damage = Mathf.Max(0, damage);
            this.targetLayers = targetLayers;
            this.sourceEvents = sourceEvents;

            direction = direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            spriteRenderer.sprite = this.flightFrames[0];
            body.linearVelocity = direction * speed;
            AlignWithVelocity();
            initialized = true;
        }

        private void FixedUpdate()
        {
            if (initialized)
                AlignWithVelocity();
        }

        private void AlignWithVelocity()
        {
            Vector2 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude < 0.0001f)
                return;

            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            body.MoveRotation(angle);
        }

        private void Update()
        {
            if (!initialized)
                return;

            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            frameTimer += Time.deltaTime;
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                currentFrame = (currentFrame + 1) % flightFrames.Length;
                spriteRenderer.sprite = flightFrames[currentFrame];
            }
        }

        private int currentFrame;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!initialized || !other ||
                (targetLayers.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (!enemy || !hitEnemies.Add(enemy))
                return;

            enemy.TakeDamage(damage);
            sourceEvents?.RaiseDamageDealt(damage);

            Vector2 hitPosition = other.ClosestPoint(transform.position);
            WindSlashImpactEffect.Play(impactFrames, hitPosition,
                transform.rotation, transform.localScale, frameDuration);
        }
    }
}
