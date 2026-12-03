
using UnityEngine;

namespace Project.Scripts.Enemies
{
    public class Enemy : MonoBehaviour
    {
        [Header("Health")]
        public int maxHealth = 100;
        protected int currentHealth;

        protected bool isDead;

        [Header("Platform Safety")]
        [Tooltip("������������ ������� ������ ��� ������������� ������.")]
        public float maxVerticalChaseDistance = 1.5f;

        protected virtual void Start()
        {
            currentHealth = maxHealth;
        }

        // ���������, ��������� �� ����� �������� �� ��� �� ������.
        // ��� ������������� ������������� ����� ����������� ���������.
        protected bool IsPlayerOnReachableHeight(Transform target)
        {
            if (!target)
                return false;

            float verticalDistance =
                Mathf.Abs(target.position.y - transform.position.y);

            return verticalDistance <= maxVerticalChaseDistance;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        public virtual void TakeDamage(int damage)
        {
            if (isDead || damage <= 0)
                return;

            currentHealth -= damage;
            currentHealth = Mathf.Max(0, currentHealth);

            Debug.Log(gameObject.name + " ������� ����: " + damage);

            if (currentHealth <= 0)
                Die();
        }

        protected virtual void Die()
        {
            if (isDead)
                return;

            isDead = true;

            Debug.Log(gameObject.name + " ����");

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
}
