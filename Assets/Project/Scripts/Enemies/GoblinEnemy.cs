using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class GoblinEnemy : Enemy
    {
        private static readonly int Run = Animator.StringToHash("Run");
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Attack2 = Animator.StringToHash("Attack2");
        private static readonly int TakeHit = Animator.StringToHash("TakeHit");
        private static readonly int Death = Animator.StringToHash("Death");

        [Header("Movement")]
        public float moveSpeed = 3f;
        public float detectionDistance = 10f;
        public float daggerDistance = 1.5f;

        [Header("Ground Check")]
        public Transform groundCheck;
        public float groundCheckDistance = 0.2f;
        public LayerMask groundLayer;
        public float wallCheckDistance = 0.3f;
        public float edgeCheckDistance = 0.3f;

        [Header("Dagger Attack")]
        public int daggerDamage = 15;
        public float daggerCooldown = 1f;

        [Header("Bomb Attack")]
        public GameObject bombPrefab;
        public Transform bombSpawnPoint;
        public int bombDamage = 25;
        public float bombCooldown = 2.5f;
        public float bombThrowForce = 7f;

        [Header("References")]
        public PlayerContext playerContext;
        public Animator animator;

        private Transform player;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;

        private float daggerTimer;
        private float bombTimer;

        private bool isAttacking;
        private bool isHurt;
        private bool isThrowingBomb;
        private bool daggerDamageDealt;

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

            daggerTimer -= Time.deltaTime;
            bombTimer -= Time.deltaTime;

            if (!playerContext || !player || !animator)
            {
                SetIdle();
                return;
            }

            if (isHurt || isAttacking || isThrowingBomb)
                return;

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (distance > detectionDistance)
            {
                SetIdle();
                return;
            }

            // ������ �� ����� �� ������� �� ������ ������,
            // �� ��� ���������� ����� ��������� ��� ������.
            if (!IsPlayerOnReachableHeight(player))
            {
                StopHorizontalMovement();

                if (bombTimer <= 0f &&
                    bombPrefab &&
                    bombSpawnPoint)
                {
                    FacePlayer();
                    ThrowBomb();
                }
                else
                {
                    SetIdle();
                }

                return;
            }

            FacePlayer();

            if (distance <= daggerDistance)
            {
                StopHorizontalMovement();
                AttackWithDagger();
            }
            else if (bombTimer <= 0f &&
                     bombPrefab &&
                     bombSpawnPoint)
            {
                StopHorizontalMovement();
                ThrowBomb();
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

            if (isHurt || isAttacking || isThrowingBomb || !player)
            {
                StopHorizontalMovement();
                return;
            }

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (!IsPlayerOnReachableHeight(player) ||
                distance > detectionDistance ||
                distance <= daggerDistance ||
                (bombTimer <= 0f &&
                 bombPrefab &&
                 bombSpawnPoint))
            {
                StopHorizontalMovement();
                return;
            }

            // �� ���������, ���� ��� ������ ��� �����,
            // ������� ���� ��������� ��� �����.
            if (!IsGrounded() || !IsGroundAhead() || IsWallAhead())
            {
                StopHorizontalMovement();
                return;
            }

            rb.linearVelocity = new Vector2(
                facingDirection * moveSpeed,
                rb.linearVelocity.y
            );
        }

        private bool IsGrounded()
        {
            if (groundCheck)
            {
                RaycastHit2D hit = Physics2D.Raycast(
                    groundCheck.position,
                    Vector2.down,
                    groundCheckDistance,
                    groundLayer
                );

                return hit.collider;
            }

            if (!bodyCollider)
                return false;

            Bounds bounds = bodyCollider.bounds;

            Vector2 origin = new Vector2(
                bounds.center.x,
                bounds.min.y + 0.02f
            );

            RaycastHit2D groundHit = Physics2D.Raycast(
                origin,
                Vector2.down,
                groundCheckDistance + 0.05f,
                groundLayer
            );

            return groundHit.collider;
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

        private void MoveToPlayer()
        {
            animator.SetBool(Run, true);
            animator.SetBool(Idle, false);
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

        private void FacePlayer()
        {
            float directionX =
                player.position.x - transform.position.x;

            if (directionX > 0.05f)
                facingDirection = 1;
            else if (directionX < -0.05f)
                facingDirection = -1;

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facingDirection;
            transform.localScale = scale;
        }

        private void SetIdle()
        {
            StopHorizontalMovement();

            if (!animator)
                return;

            animator.SetBool(Run, false);
            animator.SetBool(Idle, true);
        }

        private void AttackWithDagger()
        {
            if (daggerTimer > 0f)
                return;

            daggerTimer = daggerCooldown;
            isAttacking = true;
            daggerDamageDealt = false;

            animator.SetBool(Run, false);
            animator.SetBool(Idle, false);

            animator.SetTrigger(Attack);
        }

        private void ThrowBomb()
        {
            bombTimer = bombCooldown;
            isThrowingBomb = true;

            animator.SetBool(Run, false);
            animator.SetBool(Idle, false);
            animator.SetTrigger(Attack2);
        }

        // ���������� Animation Event � ����� ����� ��������.
        public void DealDaggerDamage()
        {
            if (isDead || !isAttacking || daggerDamageDealt ||
                !playerContext || !player)
                return;

            if (!IsPlayerOnReachableHeight(player))
                return;

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (distance > daggerDistance + 0.3f)
                return;

            PlayerHealth health = playerContext.Health;

            if (health)
            {
                health.TakeDamage(daggerDamage);
                daggerDamageDealt = true;
            }
        }

        // ���������� Animation Event � ������ ������� �����.
        public void SpawnBomb()
        {
            if (isDead || !isThrowingBomb ||
                !bombPrefab || !bombSpawnPoint)
                return;

            GameObject bomb = Instantiate(
                bombPrefab,
                bombSpawnPoint.position,
                Quaternion.identity
            );

            GoblinBomb bombScript = bomb.GetComponent<GoblinBomb>();

            if (!bombScript)
            {
                Debug.LogError("�� ������� ����� ����������� GoblinBomb!");
                Destroy(bomb);
                return;
            }

            bombScript.damage = bombDamage;
            bombScript.throwForce = bombThrowForce;
            bombScript.SetTarget(player, this);
        }

        // Animation Event � ����� �������� �����.
        public void FinishDaggerAttack()
        {
            isAttacking = false;
        }

        // Animation Event � ����� �������� ������.
        public void FinishBombAttack()
        {
            isThrowingBomb = false;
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
            isThrowingBomb = false;

            StopHorizontalMovement();

            if (animator)
            {
                animator.SetBool(Run, false);
                animator.SetBool(Idle, false);
                animator.ResetTrigger("Attack");
                animator.ResetTrigger("Attack2");
                animator.SetTrigger(TakeHit);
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
            isThrowingBomb = false;
            isHurt = false;

            CancelInvoke(nameof(EndHurt));

            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (animator)
            {
                animator.SetBool(Run, false);
                animator.SetBool(Idle, false);
                animator.ResetTrigger("Attack");
                animator.ResetTrigger("Attack2");
                animator.SetTrigger(Death);
            }

            Destroy(gameObject, 2f);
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
