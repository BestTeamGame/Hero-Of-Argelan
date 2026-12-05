using System.Collections.Generic;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class GoblinBomb : MonoBehaviour
    {
        private static readonly int Explode1 = Animator.StringToHash("Explode");

        [Header("����")]
        public int damage = 25;
        public float explosionRadius = 1.5f;

        [Header("����")]
        public float throwForce = 7f;
        public float arcHeight = 3f;
        public float gravityScale = 1.2f;

        [Tooltip("��������� ���������� ����� ����������� �� �����������")]
        public float horizontalAccuracy = 1.2f;

        [Tooltip("��������� ���������� ����� ����������� �� ������")]
        public float verticalAccuracy = 0.4f;

        [Header("�����")]
        public float explosionDuration = 0.6f;
        public Animator animator;

        private Rigidbody2D rb;
        private GoblinEnemy owner;
        private readonly List<Collider2D> overlapResults =
            new List<Collider2D>(16);

        private bool exploded;
        private bool damageApplied;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            if (!animator)
                animator = GetComponent<Animator>();
        }

        public void SetTarget(Transform target, GoblinEnemy goblin)
        {
            owner = goblin;

            if (!target || !rb)
                return;

            exploded = false;
            damageApplied = false;

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.simulated = true;
            rb.gravityScale = gravityScale;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.linearVelocity = Vector2.zero;

            IgnoreOwnerCollisions();
            IgnorePlayerCollisions(target);

            // ���������� ��������� ������ ������ � ������ ������.
            Vector2 start = transform.position;
            Vector2 end = target.position;

            // ��������� ����������� ����� �����������.
            end.x += Random.Range(
                -horizontalAccuracy,
                horizontalAccuracy
            );

            end.y += Random.Range(
                -verticalAccuracy,
                verticalAccuracy
            );

            // ��������� ���������� ���� ���.
            float gravity = Mathf.Abs(
                Physics2D.gravity.y * rb.gravityScale
            );

            gravity = Mathf.Max(gravity, 0.1f);

            float highestPoint = Mathf.Max(start.y, end.y) + arcHeight;

            float heightUp = Mathf.Max(highestPoint - start.y, 0.1f);
            float heightDown = Mathf.Max(highestPoint - end.y, 0.1f);

            float velocityY = Mathf.Sqrt(2f * gravity * heightUp);
            float timeUp = velocityY / gravity;
            float timeDown = Mathf.Sqrt(2f * heightDown / gravity);
            float flightTime = timeUp + timeDown;

            // ������������ �������������� ��������.
            float velocityX = (end.x - start.x) / flightTime;

            velocityX += Random.Range(-0.6f, 0.6f);

            rb.linearVelocity = new Vector2(velocityX, velocityY);

            // ������������� ������ � ������� ������.
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(velocityX);
            transform.localScale = scale;
        }

        private void IgnoreOwnerCollisions()
        {
            if (!owner)
                return;

            Collider2D[] bombColliders =
                GetComponentsInChildren<Collider2D>();

            Collider2D[] ownerColliders =
                owner.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D bombCol in bombColliders)
            {
                foreach (Collider2D ownerCol in ownerColliders)
                {
                    if (bombCol && ownerCol)
                    {
                        Physics2D.IgnoreCollision(
                            bombCol, ownerCol, true
                        );
                    }
                }
            }
        }

        private void IgnorePlayerCollisions(Transform target)
        {
            if (!target)
                return;

            PlayerContext context =
                target.GetComponentInParent<PlayerContext>();

            if (!context)
                context = target.GetComponentInChildren<PlayerContext>();

            if (!context)
                return;

            Collider2D[] bombColliders =
                GetComponentsInChildren<Collider2D>();

            Collider2D[] playerColliders =
                context.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D bombCol in bombColliders)
            {
                foreach (Collider2D playerCol in playerColliders)
                {
                    if (bombCol && playerCol)
                    {
                        Physics2D.IgnoreCollision(
                            bombCol, playerCol, true
                        );
                    }
                }
            }
        }

        private PlayerContext GetPlayerContext(Collider2D other)
        {
            if (!other)
                return null;

            PlayerContext context =
                other.GetComponentInParent<PlayerContext>();

            if (!context)
                context = other.GetComponentInChildren<PlayerContext>();

            return context;
        }

        private bool IsPlayer(Collider2D other)
        {
            return GetPlayerContext(other) ||
                   (other && other.CompareTag("Player"));
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleCollision(collision.collider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleCollision(other);
        }

        private void HandleCollision(Collider2D other)
        {
            if (exploded || !other)
                return;

            // ��� ������� ������ �� �������� �����.
            if (IsPlayer(other))
                return;

            // ���������� ������������ � ��������.
            if (owner &&
                other.GetComponentInParent<GoblinEnemy>() == owner)
                return;

            Explode();
        }

        private void Explode()
        {
            if (exploded)
                return;

            exploded = true;

            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.simulated = false;
            }

            Collider2D[] colliders =
                GetComponentsInChildren<Collider2D>();

            foreach (Collider2D col in colliders)
            {
                col.enabled = false;
            }

            if (animator)
                animator.SetTrigger(Explode1);

            // ���������� ����� ����� ���������� ��������.
            Destroy(gameObject, explosionDuration);
        }

        public void DealExplosionDamage()
        {
            if (!exploded || damageApplied)
                return;

            damageApplied = true;

            overlapResults.Clear();

            ContactFilter2D contactFilter = new ContactFilter2D();
            contactFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);

            int hitCount = Physics2D.OverlapCircle(
                transform.position,
                explosionRadius,
                contactFilter,
                overlapResults
            );

            HashSet<PlayerContext> damagedPlayers =
                new HashSet<PlayerContext>();

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = overlapResults[i];
                if (!hit)
                    continue;

                PlayerContext context = GetPlayerContext(hit);

                if (!context)
                    continue;

                if (context.Health &&
                    damagedPlayers.Add(context))
                {
                    context.Health.TakeDamage(damage);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
