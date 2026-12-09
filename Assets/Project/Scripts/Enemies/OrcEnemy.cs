using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class OrcEnemy : Enemy
    {
        private static readonly int IsWalking = Animator.StringToHash("IsWalking");
        private static readonly int IsIdle = Animator.StringToHash("IsIdle");
        private static readonly int Attack1 = Animator.StringToHash("Attack1");
        private static readonly int Attack2 = Animator.StringToHash("Attack2");
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Death = Animator.StringToHash("Death");

        [Header("Movement")]
        public float moveSpeed = 2f;
        public float detectionDistance = 10f;
        public float attackDistance = 1.5f;

        [Header("Ground Check")]
        public Transform groundCheck;
        public LayerMask groundLayer;
        public float groundCheckDistance = 0.3f;
        public float edgeCheckDistance = 0.4f;
        public float wallCheckDistance = 0.2f;

        [Header("Attack")]
        public int attackDamage = 20;
        public float attackCooldown = 1.5f;

        [Header("References")]
        public PlayerContext playerContext;
        public Animator animator;

        private Transform player;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;

        private float attackTimer;
        private bool isAttacking;
        private bool isHurt;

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
        }

        private void Update()
        {
            if (isDead)
                return;

            if (!playerContext || !player || !animator)
            {
                StopHorizontalMovement();
                SetIdleAnimation();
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
                SetIdleAnimation();
                return;
            }

            // ��� �� ���������� ������ �� ������ ������.
            if (!IsPlayerOnReachableHeight(player))
            {
                StopHorizontalMovement();
                SetIdleAnimation();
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

            // �������� ��������� ������� ����� ���������.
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
            // ���� ������� ���� ��� �����, �������� �� �����.
            if (!IsGroundAhead() || IsWallAhead())
            {
                StopHorizontalMovement();
                SetIdleAnimation();
                return;
            }

            if (rb)
            {
                rb.linearVelocity = new Vector2(
                    facingDirection * moveSpeed,
                    rb.linearVelocity.y
                );
            }

            animator.SetBool(IsWalking, true);
            animator.SetBool(IsIdle, false);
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

        private void SetIdleAnimation()
        {
            if (!animator)
                return;

            animator.SetBool(IsWalking, false);
            animator.SetBool(IsIdle, true);
        }

        private void Attack()
        {
            if (attackTimer > 0f)
                return;

            attackTimer = attackCooldown;
            isAttacking = true;

            StopHorizontalMovement();

            animator.SetBool(IsWalking, false);
            animator.SetBool(IsIdle, false);

            // �������� �������� ���� �� ���� ����.
            int attackNumber = Random.Range(0, 2);

            animator.SetTrigger(attackNumber == 0 ? Attack1 : Attack2);
        }

        public override void TakeDamage(int damage)
        {
            if (isDead)
                return;

            base.TakeDamage(damage);

            if (isDead)
                return;

            isHurt = true;
            isAttacking = false;

            StopHorizontalMovement();

            if (animator)
            {
                animator.SetBool(IsWalking, false);
                animator.SetBool(IsIdle, false);
                animator.SetTrigger(Hurt);
            }

            CancelInvoke(nameof(EndHurt));
            Invoke(nameof(EndHurt), 0.5f);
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

            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (animator)
            {
                animator.SetBool(IsWalking, false);
                animator.SetBool(IsIdle, false);
                animator.SetTrigger(Death);
            }

            Destroy(gameObject, 2f);
        }

        // Animation Event � ����� ������ �����.
        public void FinishAttack()
        {
            isAttacking = false;
        }

        // Animation Event � ����� ���������.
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
                Debug.Log("��� ������� ������ ����: " + attackDamage);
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
    }
}
