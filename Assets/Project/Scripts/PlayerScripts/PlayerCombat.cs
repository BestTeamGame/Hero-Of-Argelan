using System.Linq;
using Project.Scripts.Combat;
using Project.Scripts.Inventory.Items;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.PlayerScripts
{
    [RequireComponent(typeof(PlayerContext))]
    [RequireComponent(typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerCombatEvents))]
    [RequireComponent(typeof(Animator))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Attack")]
        [SerializeField] private Transform attackOrigin;

        private PlayerContext context;

        private PlayerInventory inventory;
        private PlayerStats stats;
        private PlayerHealth health;
        private PlayerCombatEvents combatEvents;
        private Animator animator;

        private WeaponData pendingWeapon;
        private WeaponData attackAnimationWeapon;
        private IAlternativeAttackWeapon pendingAlternateAttack;
        private WeaponAttackContext pendingAttackContext;
        private bool hasPendingAttack;
        private bool isAttackAnimationPlaying;
        private bool attackAnimationObserved;
        private int attackAnimationWeaponSlot;

        private float weapon1NextAttackTime;
        private float weapon2NextAttackTime;

        public WeaponData Weapon1 =>
            inventory.WeaponSlot1;

        public WeaponData Weapon2 =>
            inventory.WeaponSlot2;

        public float Weapon1CooldownRemaining =>
            Mathf.Max(
                0f,
                weapon1NextAttackTime - Time.time
            );

        public float Weapon2CooldownRemaining =>
            Mathf.Max(
                0f,
                weapon2NextAttackTime - Time.time
            );

        private void Awake()
        {
            context = GetComponent<PlayerContext>();

            inventory = GetComponent<PlayerInventory>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<PlayerHealth>();

            combatEvents = GetComponent<PlayerCombatEvents>();
            
            animator = GetComponent<Animator>();

            if (!attackOrigin)
                attackOrigin = transform;
        }

        public bool TryAttackWeapon1()
        {
            return TryAttack(
                Weapon1,
                ref weapon1NextAttackTime,
                1
            );
        }

        public bool TryAttackWeapon2()
        {
            return TryAttack(
                Weapon2,
                ref weapon2NextAttackTime,
                2
            );
        }

        private bool TryAttack(
            WeaponData weapon,
            ref float nextAttackTime,
            int weaponSlot)
        {
            if (hasPendingAttack || isAttackAnimationPlaying)
                return false;

            if (health.IsDead)
                return false;

            if (!weapon)
                return false;

            bool cooldownReady = Time.time >= nextAttackTime;
            IAlternativeAttackWeapon alternateAttack =
                weapon as IAlternativeAttackWeapon;
            bool weaponCanUse = weapon.CanUse(context);
            bool useAlternateAttack = alternateAttack != null &&
                (!cooldownReady || !weaponCanUse);

            if (!useAlternateAttack && !cooldownReady)
                return false;

            if (useAlternateAttack)
            {
                if (alternateAttack == null ||
                    !alternateAttack.CanUseAlternateAttack(context) ||
                    !alternateAttack.TryConsumeAlternateResources(context))
                {
                    return false;
                }
            }
            else if (!weaponCanUse || !weapon.TryConsumeResources(context))
            {
                return false;
            }

            float damage =
                CalculateDamage(weapon);

            Vector2 direction =
                GetAttackDirection();

            WeaponAttackContext attackContext =
                new(
                    context,
                    attackOrigin,
                    direction,
                    damage
                );

            if (!useAlternateAttack &&
                HasAttackAnimation(weapon.AttackAnimationTrigger))
            {
                pendingWeapon = weapon;
                pendingAlternateAttack = useAlternateAttack
                    ? alternateAttack
                    : null;
                pendingAttackContext = attackContext;
                hasPendingAttack = true;
                isAttackAnimationPlaying = true;
                attackAnimationObserved = false;
                attackAnimationWeapon = weapon;
                attackAnimationWeaponSlot = weaponSlot;
                animator.SetTrigger(weapon.AttackAnimationTrigger);
            }
            else
            {
                PerformAttack(weapon, alternateAttack, useAlternateAttack,
                    attackContext);
                combatEvents.RaiseAttackPerformed();
            }

            if (!useAlternateAttack && !isAttackAnimationPlaying)
                nextAttackTime = GetNextAttackTime(weapon);

            return true;
        }
        
        public void DealSwordDamage()
        {
            PerformPendingAttack();
        }
        
        public void ShootArrow()
        {
            PerformPendingAttack();
        }

        public void AttackAnimationFinished()
        {
            FinishAttackAnimation();
        }

        private void Update()
        {
            if (!isAttackAnimationPlaying || !animator)
                return;

            AnimatorStateInfo currentState =
                animator.GetCurrentAnimatorStateInfo(0);
            bool currentIsAttack = currentState.IsTag("Attack");
            bool nextIsAttack = animator.IsInTransition(0) &&
                animator.GetNextAnimatorStateInfo(0).IsTag("Attack");

            attackAnimationObserved |= currentIsAttack || nextIsAttack;
            if (!attackAnimationObserved)
                return;

            if (animator.IsInTransition(0))
            {
                if (!nextIsAttack)
                    FinishAttackAnimation();

                return;
            }

            if (!currentIsAttack)
                FinishAttackAnimation();
        }

        private void FinishAttackAnimation()
        {
            if (!isAttackAnimationPlaying)
                return;

            isAttackAnimationPlaying = false;
            attackAnimationObserved = false;

            if (hasPendingAttack)
            {
                hasPendingAttack = false;
                pendingWeapon = null;
                pendingAlternateAttack = null;
            }

            WeaponData finishedWeapon = attackAnimationWeapon;
            attackAnimationWeapon = null;

            if (!finishedWeapon)
                return;

            float nextAttackTime = GetNextAttackTime(finishedWeapon);
            if (attackAnimationWeaponSlot == 1)
                weapon1NextAttackTime = nextAttackTime;
            else if (attackAnimationWeaponSlot == 2)
                weapon2NextAttackTime = nextAttackTime;
        }

        private void PerformPendingAttack()
        {
            if (!hasPendingAttack)
                return;

            WeaponData weapon = pendingWeapon;
            IAlternativeAttackWeapon alternateAttack = pendingAlternateAttack;
            WeaponAttackContext attackContext = pendingAttackContext;

            hasPendingAttack = false;
            pendingWeapon = null;
            pendingAlternateAttack = null;

            if (health.IsDead || !weapon)
                return;

            PerformAttack(
                weapon,
                alternateAttack,
                alternateAttack != null,
                attackContext);
            combatEvents.RaiseAttackPerformed();
        }

        private static void PerformAttack(
            WeaponData weapon,
            IAlternativeAttackWeapon alternateAttack,
            bool useAlternateAttack,
            WeaponAttackContext attackContext)
        {
            if (useAlternateAttack)
                alternateAttack.AttackAlternate(attackContext);
            else
                weapon.Attack(attackContext);
        }

        private bool HasAttackAnimation(string triggerName)
        {
            if (!animator || string.IsNullOrEmpty(triggerName))
                return false;

            return animator.parameters.Any(parameter =>
                parameter.type == AnimatorControllerParameterType.Trigger
                && parameter.name == triggerName);
        }
        
        private float GetNextAttackTime(
            WeaponData weapon)
        {
            float attackSpeed =
                stats.GetStat(
                    StatType.AttackSpeed
                );

            attackSpeed =
                Mathf.Max(
                    0.01f,
                    attackSpeed
                );

            float cooldown =
                weapon.AttackCooldown /
                attackSpeed;

            return Time.time + cooldown;
        }

        private float CalculateDamage(
            WeaponData weapon)
        {
            float multiplier =
                stats.GetStat(weapon.DamageStat);

            float damage = weapon.BaseDamage * multiplier;
            float criticalChance = stats.GetStat(StatType.CritChance);

            if (criticalChance > 0f &&
                (criticalChance >= 1f || Random.value < criticalChance))
            {
                damage *= stats.GetStat(StatType.CritMultiplier);
            }

            return damage;
        }

        private Vector2 GetAttackDirection()
        {
            return context.Movement.IsFacingRight
                ? Vector2.right
                : Vector2.left;
        }
    }
}
