
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;
    protected int currentHealth;

    protected bool isDead;

    [Header("Health Bar")]
    [SerializeField] private EnemyHealthBar healthBar;

    [Header("Platform Safety")]
    public float maxVerticalChaseDistance = 1.5f;

    protected virtual void Start()
    {
        currentHealth = maxHealth;

        if (healthBar == null)
            healthBar = GetComponentInChildren<EnemyHealthBar>(true);

        if (healthBar != null)
        {
            healthBar.Hide();
            healthBar.SetHealth(currentHealth, maxHealth);
        }
        else
        {
            Debug.LogError("Ќе найдена полоска здоровь€ у " + gameObject.name);
        }
    }

    protected bool IsPlayerOnReachableHeight(Transform target)
    {
        if (target == null)
            return false;

        float verticalDistance = Mathf.Abs(target.position.y - transform.position.y);

        return verticalDistance <= maxVerticalChaseDistance;
    }

    public virtual void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);

        if (healthBar != null)
        {
            if (currentHealth > 0)
            {
                healthBar.Show();
                healthBar.SetHealth(currentHealth, maxHealth);
            }
            else
            {
                healthBar.Hide();
            }
        }

        Debug.Log(gameObject.name + " получил урон: " + damage);

        if (currentHealth <= 0)
            Die();
    }

    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(gameObject.name + " умер");

        Destroy(gameObject, 2f);
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }
}
