using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.PlayerScripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerMovement : MonoBehaviour
    {
        private static readonly int Speed =
            Animator.StringToHash("Speed");

        [Header("Movement")]
        [SerializeField, Min(0f)]
        private float baseMoveSpeed = 5f;

        [SerializeField, Min(0f)]
        private float jumpForce = 12f;

        [SerializeField, Range(0.1f, 1f)]
        private float jumpReleaseMultiplier = 0.45f;

        [Header("Ground Check")]
        [SerializeField]
        private Transform groundCheck;

        [SerializeField, Min(0f)]
        private float groundCheckRadius = 0.15f;

        [SerializeField]
        private LayerMask groundLayer;

        [Header("Ladder")]
        [SerializeField, Min(0f)]
        private float ladderClimbSpeed = 5f;

        private Rigidbody2D rigidbody;
        private SpriteRenderer spriteRenderer;
        private Animator animator;

        private PlayerStats stats;
        private PlayerHealth health;

        private float moveInput;

        private bool jumpRequested;
        private bool jumpHeld;
        private bool jumpCutRequested;
        private bool isGrounded;
        private bool facingRight = true;
        private bool isTouchingLadder;
        private bool isAttachedToLadder;
        private int ladderLayer;
        private float defaultGravityScale;

        public bool IsGrounded => isGrounded;
        public bool IsFacingRight => facingRight;

        private void Awake()
        {
            rigidbody = GetComponent<Rigidbody2D>();
            defaultGravityScale = rigidbody.gravityScale;
            ladderLayer = LayerMask.NameToLayer("Ladder");
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            stats = GetComponent<PlayerStats>();
            health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            health.Died += OnPlayerDied;
            if (health.IsDead)
                OnPlayerDied();
        }

        private void OnDisable()
        {
            health.Died -= OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            moveInput = 0f;
            jumpRequested = false;
            jumpHeld = false;
            jumpCutRequested = false;
            isTouchingLadder = false;
            DetachFromLadder();
            rigidbody.linearVelocity = new Vector2(
                0f,
                rigidbody.linearVelocity.y);
            rigidbody.angularVelocity = 0f;
        }

        private void Update()
        {
            if (health.IsDead)
            {
                moveInput = 0f;

                UpdateMovementAnimation();

                return;
            }

            UpdateFacingDirection();
            UpdateMovementAnimation();
        }

        private void FixedUpdate()
        {
            UpdateGrounded();

            if (health.IsDead)
            {
                StopHorizontalMovement();
                jumpRequested = false;

                return;
            }

            if (isTouchingLadder && jumpHeld)
                AttachToLadder();

            if (isAttachedToLadder)
            {
                if (!isTouchingLadder)
                {
                    DetachFromLadder();
                }
                else
                {
                    MoveOnLadder();
                    jumpRequested = false;
                    jumpCutRequested = false;
                    return;
                }
            }

            Move();
            TryJump();

            jumpRequested = false;
        }

        public void SetMoveInput(Vector2 input)
        {
            if (health.IsDead)
            {
                moveInput = 0f;
                return;
            }

            moveInput = Mathf.Clamp(
                input.x,
                -1f,
                1f
            );
        }

        public void RequestJump()
        {
            if (health.IsDead)
                return;

            jumpRequested = true;
            jumpHeld = true;
            jumpCutRequested = false;
        }

        public void ReleaseJump()
        {
            jumpHeld = false;

            if (isAttachedToLadder)
            {
                jumpRequested = false;
                jumpCutRequested = false;
                return;
            }

            if (jumpRequested)
            {
                jumpCutRequested = true;
                return;
            }

            if (!isGrounded && rigidbody.linearVelocity.y > 0f)
                CutJumpShort();
        }

        public void Stop()
        {
            moveInput = 0f;
            jumpRequested = false;
            jumpHeld = false;
            jumpCutRequested = false;

            StopHorizontalMovement();
            UpdateMovementAnimation();
        }

        private void Move()
        {
            rigidbody.linearVelocity = new Vector2(
                moveInput * GetMovementSpeed(),
                rigidbody.linearVelocity.y
            );
        }

        private float GetMovementSpeed()
        {
            return baseMoveSpeed * stats.GetStat(StatType.MovementSpeed);
        }

        private void MoveOnLadder()
        {
            rigidbody.gravityScale = 0f;
            rigidbody.linearVelocity = new Vector2(
                moveInput * GetMovementSpeed(),
                jumpHeld ? ladderClimbSpeed : 0f
            );
        }

        private void AttachToLadder()
        {
            isAttachedToLadder = true;
            isGrounded = false;
            rigidbody.gravityScale = 0f;
            rigidbody.linearVelocity = Vector2.zero;
        }

        private void DetachFromLadder()
        {
            isAttachedToLadder = false;

            if (rigidbody)
                rigidbody.gravityScale = defaultGravityScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ladderLayer >= 0 && other.gameObject.layer == ladderLayer)
                isTouchingLadder = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (ladderLayer >= 0 && other.gameObject.layer == ladderLayer)
                isTouchingLadder = false;
        }

        private void TryJump()
        {
            if (!jumpRequested || !isGrounded)
                return;

            rigidbody.linearVelocity = new Vector2(
                rigidbody.linearVelocity.x,
                jumpForce
            );

            isGrounded = false;

            if (!jumpHeld || jumpCutRequested)
                CutJumpShort();

            jumpCutRequested = false;
        }

        private void CutJumpShort()
        {
            if (rigidbody.linearVelocity.y <= 0f)
                return;

            rigidbody.linearVelocity = new Vector2(
                rigidbody.linearVelocity.x,
                rigidbody.linearVelocity.y * jumpReleaseMultiplier
            );
        }

        private void UpdateGrounded()
        {
            if (!groundCheck)
            {
                isGrounded = false;
                return;
            }

            isGrounded = Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            );
        }

        private void UpdateFacingDirection()
        {
            if (moveInput > 0f && !facingRight || moveInput < 0f && facingRight)
            {
                Flip();
            }
        }

        private void Flip()
        {
            facingRight = !facingRight;

            if (spriteRenderer)
            {
                spriteRenderer.flipX =
                    !facingRight;
            }
        }

        private void UpdateMovementAnimation()
        {
            if (!animator)
                return;

            animator.SetFloat(
                Speed,
                Mathf.Abs(moveInput)
            );
        }

        private void StopHorizontalMovement()
        {
            rigidbody.linearVelocity = new Vector2(
                0f,
                rigidbody.linearVelocity.y
            );
        }

        private void OnDrawGizmosSelected()
        {
            if (!groundCheck)
                return;

            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }
    }
}
