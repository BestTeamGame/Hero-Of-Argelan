using System;
using Project.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.UI;

namespace Project.Scripts.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ReaperBoss : Enemy
    {
        private static readonly int IsWalking = Animator.StringToHash("IsWalking");
        private static readonly int Attack1 = Animator.StringToHash("Attack");
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Death = Animator.StringToHash("Death");
        private static readonly int DeathState = Animator.StringToHash("Base Layer.Reaper_death");

        [Header("Movement")]
        public float moveSpeed = 1.5f;
        public float detectionDistance = 10f;
        public float attackDistance = 2f;

        [Header("Ground Check")]
        public Transform groundCheck;
        public LayerMask groundLayer;
        public float groundCheckDistance = 0.3f;
        public float edgeCheckDistance = 0.3f;
        public float wallCheckDistance = 0.2f;

        [Header("Attack")]
        public int attackDamage = 40;
        public float attackCooldown = 2f;

        [Header("References")]
        public PlayerContext playerContext;
        public Animator animator;
        public Slider healthSlider;

        [Header("Boss Settings")]
        public float hurtDuration = 0.5f;
        public float destroyDelay = 2f;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;

        private Transform player;

        private float attackTimer;
        private bool isAttacking;
        private bool isHurt;
        private bool deathSequenceCompleted;

        public event Action DeathSequenceCompleted;

        private int facingDirection = 1;

        protected override void Start()
        {
            base.Start();

            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();

            if (!animator)
                animator = GetComponentInChildren<Animator>();

            if (!playerContext)
                playerContext = FindAnyObjectByType<PlayerContext>();

            if (playerContext)
                player = playerContext.transform;

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.freezeRotation = true;

            if (healthSlider)
                healthSlider.interactable = false;

            UpdateHealthBar();
        }

        private void Update()
        {
            if (isDead)
            {
                UpdateDeathSequence();
                return;
            }

            if (!playerContext || !player || !animator)
            {
                StopHorizontalMovement();
                SetWalkingAnimation(false);
                return;
            }

            attackTimer -= Time.deltaTime;

            if (isHurt || isAttacking)
                return;

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (distance > detectionDistance)
            {
                StopHorizontalMovement();
                SetWalkingAnimation(false);
                return;
            }

            // ���� �� ���������� ������ �� ������ ������.
            if (!IsPlayerOnReachableHeight(player))
            {
                StopHorizontalMovement();
                SetWalkingAnimation(false);
                return;
            }

            FacePlayer();

            if (distance <= attackDistance)
            {
                StopHorizontalMovement();
                Attack();
            }
            else
            {
                MoveToPlayer();
            }
        }

        private void FixedUpdate()
        {
            if (isDead || !rb)
                return;

            if (isAttacking || isHurt || !player)
            {
                StopHorizontalMovement();
                return;
            }

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            // ��������� ������, ���������� � ����������� ����� ���������.
            if (distance > detectionDistance ||
                distance <= attackDistance ||
                !IsPlayerOnReachableHeight(player) ||
                !IsGroundAhead() ||
                IsWallAhead())
            {
                StopHorizontalMovement();
            }
        }

        private void MoveToPlayer()
        {
            // �� ��������� ����� ������� � ���� ��� ���� ������ �����.
            if (!IsGroundAhead() || IsWallAhead())
            {
                StopHorizontalMovement();
                SetWalkingAnimation(false);
                return;
            }

            if (rb)
            {
                rb.linearVelocity = new Vector2(
                    facingDirection * moveSpeed,
                    rb.linearVelocity.y
                );
            }

            SetWalkingAnimation(true);
        }

        private void FacePlayer()
        {
            float directionX = player.position.x - transform.position.x;

            if (directionX > 0.05f)
                facingDirection = 1;
            else if (directionX < -0.05f)
                facingDirection = -1;

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facingDirection;
            transform.localScale = scale;
        }

        private bool IsGroundAhead()
        {
            if (!groundCheck)
                return true;

            Vector2 origin = (Vector2)groundCheck.position +
                             Vector2.right * (facingDirection * edgeCheckDistance);

            RaycastHit2D hit = Physics2D.Raycast(
                origin,
                Vector2.down,
                groundCheckDistance,
                groundLayer
            );

            return hit.collider;
        }

        private bool IsWallAhead()
        {
            if (!bodyCollider)
                return false;

            Bounds bounds = bodyCollider.bounds;

            Vector2 origin = new Vector2(
                bounds.center.x,
                bounds.center.y
            );

            RaycastHit2D hit = Physics2D.Raycast(
                origin,
                Vector2.right * facingDirection,
                bounds.extents.x + wallCheckDistance,
                groundLayer
            );

            return hit.collider;
        }

        private void StopHorizontalMovement()
        {
            if (!rb)
                return;

            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        private void SetWalkingAnimation(bool walking)
        {
            if (!animator)
                return;

            animator.SetBool(IsWalking, walking);
        }

        private void Attack()
        {
            if (attackTimer > 0f)
                return;

            attackTimer = attackCooldown;
            isAttacking = true;

            StopHorizontalMovement();
            SetWalkingAnimation(false);

            animator.SetTrigger(Attack1);
        }

        public override void TakeDamage(int damage)
        {
            if (isDead)
                return;

            base.TakeDamage(damage);

            UpdateHealthBar();

            if (isDead)
                return;

            isHurt = true;
            isAttacking = false;

            StopHorizontalMovement();
            CancelInvoke(nameof(EndHurt));

            SetWalkingAnimation(false);
            animator.SetTrigger(Hurt);

            Invoke(nameof(EndHurt), hurtDuration);
        }

        private void EndHurt()
        {
            if (isDead)
                return;

            isHurt = false;
        }

        protected override void Die()
        {
            if (isDead)
                return;

            isDead = true;
            isAttacking = false;
            isHurt = false;

            CancelInvoke(nameof(EndHurt));
            StopHorizontalMovement();

            if (rb)
                rb.simulated = false;

            SetWalkingAnimation(false);

            if (healthSlider)
                healthSlider.value = 0;

            bool hasDeathAnimation = animator &&
                animator.runtimeAnimatorController &&
                animator.HasState(0, DeathState);

            if (hasDeathAnimation)
                animator.SetTrigger(Death);
            else
                CompleteDeathSequence();
        }

        private void UpdateDeathSequence()
        {
            if (deathSequenceCompleted)
                return;

            if (!animator || !animator.runtimeAnimatorController ||
                !animator.HasState(0, DeathState))
            {
                CompleteDeathSequence();
                return;
            }

            if (animator.IsInTransition(0))
                return;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash == DeathState && state.normalizedTime >= 1f)
                CompleteDeathSequence();
        }

        private void CompleteDeathSequence()
        {
            if (deathSequenceCompleted)
                return;

            deathSequenceCompleted = true;
            DeathSequenceCompleted?.Invoke();
            Destroy(gameObject, destroyDelay);
        }

        // Событие анимации: начало атаки.
        public void FinishAttack()
        {
            isAttacking = false;
        }

        // Событие анимации: конец атаки.
        public void DealDamage()
        {
            if (isDead || !isAttacking ||
                !playerContext || !player)
                return;

            if (!IsPlayerOnReachableHeight(player))
                return;

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (distance > attackDistance + 0.3f)
                return;

            PlayerHealth health = playerContext.Health;

            if (health)
            {
                Debug.Log("Reaper ������� ������ ����: " + attackDamage);
                health.TakeDamage(attackDamage);
            }
            else
            {
                Debug.LogWarning("PlayerHealth �� ������ � PlayerContext!");
            }
        }

        private new bool IsPlayerOnReachableHeight(Transform target)
        {
            if (!target)
                return false;

            return Mathf.Abs(
                target.position.y - transform.position.y
            ) < 1.5f;
        }

        private void UpdateHealthBar()
        {
            if (!healthSlider)
                return;

            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }
}
