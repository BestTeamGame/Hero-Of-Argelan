
using Project.Scripts;
using Project.Scripts.PlayerScripts;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class SpellEnemy : Enemy
{
    [Header("Movement")]
    public float moveSpeed = 2f;
    public float detectionDistance = 8f;
    public float attackDistance = 1.5f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.3f;
    public float edgeCheckDistance = 0.3f;
    public float wallCheckDistance = 0.2f;

    [Header("Attack")]
    public int attackDamage = 20;
    public float attackCooldown = 1.5f;

    [Header("Spell")]
    public GameObject spellPrefab;
    public float spellDistance = 6f;
    public float spellCooldown = 4f;
    public Vector2 spellOffset = new Vector2(0f, 1.5f);

    [Header("References")]
    public PlayerContext playerContext;
    public Animator animator;

    private Transform player;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;

    private float attackTimer;
    private float spellTimer;

    private bool isAttacking;
    private bool isCasting;
    private bool isHurt;

    private int facingDirection = 1;

    protected override void Start()
    {
        base.Start();

        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (playerContext == null)
            playerContext = FindFirstObjectByType<PlayerContext>();

        if (playerContext != null)
            player = playerContext.transform;

        rb.freezeRotation = true;
    }

    private void Update()
    {
        if (isDead)
            return;

        if (playerContext == null || player == null || animator == null)
        {
            StopMovement();
            SetIdleAnimation();
            return;
        }

        attackTimer -= Time.deltaTime;
        spellTimer -= Time.deltaTime;

        if (isAttacking || isCasting || isHurt)
            return;

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > detectionDistance || !IsPlayerOnReachableHeight(player))
        {
            StopMovement();
            SetIdleAnimation();
            return;
        }

        FacePlayer();

        if (distance <= attackDistance)
        {
            StopMovement();
            SetIdleAnimation();
            Attack();
            return;
        }

        if (distance >= spellDistance && spellTimer <= 0f)
        {
            StopMovement();
            SetIdleAnimation();
            CastSpell();
            return;
        }

        MoveToPlayer();
    }

    private void FixedUpdate()
    {
        if (isDead || isAttacking || isCasting || isHurt ||
            player == null || playerContext == null)
        {
            StopMovement();
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > detectionDistance ||
            distance <= attackDistance ||
            !IsPlayerOnReachableHeight(player))
        {
            StopMovement();
            return;
        }

        if (!CanMoveForward())
        {
            StopMovement();
            return;
        }

        rb.linearVelocity = new Vector2(
            facingDirection * moveSpeed,
            rb.linearVelocity.y
        );
    }

    private void MoveToPlayer()
    {
        if (!CanMoveForward())
        {
            StopMovement();
            SetIdleAnimation();
            return;
        }

        rb.linearVelocity = new Vector2(
            facingDirection * moveSpeed,
            rb.linearVelocity.y
        );

        animator.SetBool("IsWalking", true);
        animator.SetBool("IsIdle", false);
    }

    private bool CanMoveForward()
    {
        if (groundCheck == null)
            return true;

        RaycastHit2D groundHit = Physics2D.Raycast(
            groundCheck.position,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );

        if (groundHit.collider == null)
            return false;

        Vector2 edgePosition = (Vector2)groundCheck.position +
            Vector2.right * facingDirection * edgeCheckDistance;

        RaycastHit2D edgeHit = Physics2D.Raycast(
            edgePosition,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );

        if (edgeHit.collider == null)
            return false;

        RaycastHit2D wallHit = Physics2D.Raycast(
            groundCheck.position,
            Vector2.right * facingDirection,
            wallCheckDistance,
            groundLayer
        );

        return wallHit.collider == null;
    }

    private void FacePlayer()
    {
        if (player == null || spriteRenderer == null)
            return;

        float direction = player.position.x - transform.position.x;

        if (direction > 0.05f)
        {
            facingDirection = 1;
            spriteRenderer.flipX = true;
        }
        else if (direction < -0.05f)
        {
            facingDirection = -1;
            spriteRenderer.flipX = false;
        }
    }

    private void Attack()
    {
        if (attackTimer > 0f)
            return;

        attackTimer = attackCooldown;
        isAttacking = true;

        StopMovement();

        animator.SetBool("IsWalking", false);
        animator.SetBool("IsIdle", false);
        animator.SetTrigger("Attack");
    }

    private void CastSpell()
    {
        if (spellTimer > 0f)
            return;

        spellTimer = spellCooldown;
        isCasting = true;

        StopMovement();

        animator.SetBool("IsWalking", false);
        animator.SetBool("IsIdle", false);
        animator.SetTrigger("CastSpell");
    }

    public void DealDamage()
    {
        if (!isAttacking || playerContext == null || player == null)
            return;

        if (!IsPlayerOnReachableHeight(player))
            return;

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > attackDistance + 0.3f)
            return;

        PlayerHealth health = playerContext.Health;

        if (health != null)
        {
            health.TakeDamage(attackDamage);
            Debug.Log("Маг нанес обычный урон: " + attackDamage);
        }
    }

    public void SpawnSpell()
    {
        if (spellPrefab == null || player == null)
            return;

        Vector3 spawnPosition = player.position + (Vector3)spellOffset;

        Instantiate(spellPrefab, spawnPosition, Quaternion.identity);
    }

    public void FinishAttack()
    {
        isAttacking = false;
        SetIdleAnimation();
    }

    public void FinishCastSpell()
    {
        isCasting = false;
        SetIdleAnimation();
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
        isCasting = false;

        StopMovement();

        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsIdle", false);
            animator.SetTrigger("Hurt");
        }

        CancelInvoke(nameof(EndHurt));
        Invoke(nameof(EndHurt), 0.5f);
    }

    private void EndHurt()
    {
        isHurt = false;
        SetIdleAnimation();
    }

    protected override void Die()
    {
        if (isDead)
            return;

        isDead = true;

        isAttacking = false;
        isCasting = false;
        isHurt = false;

        CancelInvoke();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsIdle", false);
            animator.SetTrigger("Death");
        }

        Destroy(gameObject, 2f);
    }

    private void StopMovement()
    {
        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void SetIdleAnimation()
    {
        if (animator == null)
            return;

        animator.SetBool("IsWalking", false);
        animator.SetBool("IsIdle", true);
    }
}
