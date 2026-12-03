using Project.Scripts.Enemies;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Combat.Projectiles
{
    [RequireComponent(
        typeof(Rigidbody2D),
        typeof(CircleCollider2D),
        typeof(SpriteRenderer)
    )]
    public sealed class FireballProjectile : MonoBehaviour
    {
        private Rigidbody2D body;
        private CircleCollider2D hitCollider;
        private SpriteRenderer spriteRenderer;

        private Sprite[] flightFrames;
        private Sprite[] impactFrames;
        private float frameDuration;
        private float frameTimer;
        private int currentFrame;

        private float lifetime;
        private int damage;
        private LayerMask targetLayers;
        private int burnDamagePerTick;
        private float burnDuration;
        private float burnTickInterval;
        private PlayerCombatEvents sourceEvents;
        private bool initialized;
        private bool hasHit;
        private bool isImpactAnimation;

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
            int burnDamagePerTick,
            float burnDuration,
            float burnTickInterval,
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
            this.burnDamagePerTick = burnDamagePerTick;
            this.burnDuration = burnDuration;
            this.burnTickInterval = burnTickInterval;
            this.sourceEvents = sourceEvents;

            direction = direction.normalized;
            if (direction == Vector2.zero)
                direction = Vector2.right;

            spriteRenderer.sprite = this.flightFrames[0];
            body.linearVelocity = direction * speed;
            initialized = true;
            AlignWithVelocity();
        }

        private void FixedUpdate()
        {
            if (initialized && !isImpactAnimation)
                AlignWithVelocity();
        }

        private void AlignWithVelocity()
        {
            Vector2 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude < 0.0001f)
                return;

            float angle =
                Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;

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

                if (isImpactAnimation)
                {
                    currentFrame++;
                    if (currentFrame >= impactFrames.Length)
                    {
                        Destroy(gameObject);
                        return;
                    }

                    spriteRenderer.sprite = impactFrames[currentFrame];
                }
                else if (flightFrames.Length > 1)
                {
                    currentFrame = (currentFrame + 1) % flightFrames.Length;
                    spriteRenderer.sprite = flightFrames[currentFrame];
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!initialized || hasHit || !other)
                return;

            if ((targetLayers.value & (1 << other.gameObject.layer)) == 0)
                return;

            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (!enemy)
                return;

            hasHit = true;
            enemy.TakeDamage(damage);
            sourceEvents?.RaiseDamageDealt(damage);

            if (enemy.GetCurrentHealth() > 0 && burnDamagePerTick > 0)
            {
                BurningStatusEffect burning =
                    enemy.GetComponent<BurningStatusEffect>();

                if (!burning)
                {
                    burning = enemy.gameObject
                        .AddComponent<BurningStatusEffect>();
                }

                burning.Apply(
                    burnDamagePerTick,
                    burnDuration,
                    burnTickInterval,
                    sourceEvents
                );
            }

            PlayImpactAnimation(other.ClosestPoint(transform.position));
        }

        private void PlayImpactAnimation(Vector2 position)
        {
            isImpactAnimation = true;
            transform.position = position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            hitCollider.enabled = false;

            currentFrame = 0;
            frameTimer = 0f;
            spriteRenderer.sprite = impactFrames[0];
        }
    }
}
