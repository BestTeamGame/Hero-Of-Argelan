using System;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.PlayerScripts
{
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerCombatEvents))]
    public class PlayerHealth : MonoBehaviour
    {
        private static readonly int Hurt =
            Animator.StringToHash("Hurt");

        private static readonly int Death =
            Animator.StringToHash("Death");

        private static readonly int DeathState =
            Animator.StringToHash("Base Layer.Soldier_death");

        private PlayerStats stats;
        private PlayerCombatEvents combatEvents;

        private Animator animator;

        [SerializeField]
        private float currentHealth;

        private bool isDead;
        private bool deathSequenceCompleted;

        public float CurrentHealth => currentHealth;

        public float MaxHealth =>
            stats.GetStat(StatType.MaxHealth);

        public bool IsDead => isDead;

        public event Action<float, float> HealthChanged;
        public event Action Died;
        // Подписать UI смерти в будущем
        public event Action DeathSequenceCompleted;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            combatEvents = GetComponent<PlayerCombatEvents>();

            animator = GetComponent<Animator>();

            currentHealth = MaxHealth;
        }

        private void OnEnable()
        {
            stats.StatChanged += OnStatChanged;
        }

        private void OnDisable()
        {
            stats.StatChanged -= OnStatChanged;
        }

        private void Update()
        {
            if (!isDead || deathSequenceCompleted)
                return;

            if (!animator || !animator.runtimeAnimatorController ||
                !animator.HasState(0, DeathState))
            {
                CompleteDeathSequence();
                return;
            }

            if (animator.IsInTransition(0))
                return;

            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            if (state.fullPathHash != DeathState || state.normalizedTime < 1f)
                return;

            CompleteDeathSequence();
        }

        public bool TakeDamage(float damage)
        {
            if (isDead || damage <= 0f)
                return false;

            float defensePercent = stats.GetStat(StatType.Defense);
            damage -= damage * (defensePercent / 100f);

            float previousHealth = currentHealth;

            currentHealth = Mathf.Max(
                0f,
                currentHealth - damage
            );

            float actualDamage =
                previousHealth - currentHealth;

            if (actualDamage <= 0f)
                return false;

            combatEvents.RaiseDamageTaken(actualDamage);

            HealthChanged?.Invoke(
                currentHealth,
                MaxHealth
            );

            if (currentHealth <= 0f)
                Die();
            else if (animator)
                animator.SetTrigger(Hurt);

            return true;
        }

        public bool TrySpendHealth(float amount)
        {
            if (isDead || amount <= 0f || currentHealth <= amount)
                return false;

            return TakeDamage(amount);
        }

        public bool Heal(float amount)
        {
            if (isDead || amount <= 0f)
                return false;

            float previousHealth = currentHealth;

            currentHealth = Mathf.Min(
                currentHealth + amount,
                MaxHealth
            );

            if (Mathf.Approximately(
                    previousHealth,
                    currentHealth))
            {
                return false;
            }

            HealthChanged?.Invoke(
                currentHealth,
                MaxHealth
            );

            return true;
        }

        private void Die()
        {
            if (isDead)
                return;

            isDead = true;

            currentHealth = 0f;

            bool hasDeathAnimation = animator &&
                animator.runtimeAnimatorController &&
                animator.HasState(0, DeathState);

            if (hasDeathAnimation)
            {
                animator.ResetTrigger(Hurt);
                animator.SetTrigger(Death);
            }

            HealthChanged?.Invoke(
                currentHealth,
                MaxHealth
            );

            Died?.Invoke();

            if (!hasDeathAnimation)
                CompleteDeathSequence();
        }

        private void CompleteDeathSequence()
        {
            if (deathSequenceCompleted)
                return;

            deathSequenceCompleted = true;
            Time.timeScale = 0f;
            DeathSequenceCompleted?.Invoke();
        }

        private void OnStatChanged(StatType stat)
        {
            if (stat != StatType.MaxHealth)
                return;

            currentHealth = Mathf.Min(
                currentHealth,
                MaxHealth
            );

            HealthChanged?.Invoke(
                currentHealth,
                MaxHealth
            );
        }
    }
}
