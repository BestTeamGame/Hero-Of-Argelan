
using Project.Scripts;
using Project.Scripts.PlayerScripts;
using UnityEngine;

public class MagicPortal : MonoBehaviour
{
    [Header("Damage")]
    public int damage = 30;
    public float attackRadius = 0.8f;
    public LayerMask playerLayer;

    [Header("References")]
    public Transform attackPoint;

    private bool hasHit;

    public void DealDamage()
    {
        if (hasHit || attackPoint == null)
            return;

        hasHit = true;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            attackPoint.position,
            attackRadius,
            playerLayer
        );

        foreach (Collider2D hit in hits)
        {
            PlayerContext playerContext =
                hit.GetComponentInParent<PlayerContext>();

            if (playerContext == null)
                continue;

            PlayerHealth health = playerContext.Health;

            if (health != null)
            {
                health.TakeDamage(damage);
                Debug.Log("Заклинание нанесло урон: " + damage);
            }
        }
    }

    public void FinishSpell()
    {
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}
