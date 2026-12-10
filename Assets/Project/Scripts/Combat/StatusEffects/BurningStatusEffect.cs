using System.Collections;
using Project.Scripts.Enemies;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Combat
{
    [DisallowMultipleComponent]
    public sealed class BurningStatusEffect : MonoBehaviour
    {
        private static readonly Color BurnTint =
            new(1f, 0.45f, 0.1f, 1f);

        private Enemy enemy;
        private SpriteRenderer spriteRenderer;
        private Color originalColor;
        private Coroutine burnRoutine;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer)
                originalColor = spriteRenderer.color;
        }

        private void OnDisable()
        {
            if (burnRoutine != null)
            {
                StopCoroutine(burnRoutine);
                burnRoutine = null;
            }

            RestoreColor();
        }

        public void Apply(
            int damagePerTick,
            float duration,
            float tickInterval,
            PlayerCombatEvents sourceEvents)
        {
            if (!enemy)
                enemy = GetComponent<Enemy>();

            if (!enemy || damagePerTick <= 0 || duration <= 0f)
                return;

            tickInterval = Mathf.Max(0.01f, tickInterval);

            if (burnRoutine != null)
                StopCoroutine(burnRoutine);

            ApplyBurnColor();

            burnRoutine = StartCoroutine(
                ApplyBurn(
                    damagePerTick,
                    duration,
                    tickInterval,
                    sourceEvents
                )
            );
        }

        private IEnumerator ApplyBurn(
            int damagePerTick,
            float duration,
            float tickInterval,
            PlayerCombatEvents sourceEvents)
        {
            int tickCount = Mathf.FloorToInt(
                duration / tickInterval + 0.0001f
            );

            for (int i = 0; i < tickCount; i++)
            {
                yield return new WaitForSeconds(tickInterval);

                if (!enemy || enemy.GetCurrentHealth() <= 0)
                    break;

                enemy.TakeDamage(damagePerTick);
                sourceEvents?.RaiseDamageDealt(damagePerTick);
            }

            RestoreColor();
            burnRoutine = null;
        }

        private void ApplyBurnColor()
        {
            if (!spriteRenderer)
                return;

            Color tint = BurnTint;
            tint.a = originalColor.a;
            spriteRenderer.color = Color.Lerp(
                originalColor,
                tint,
                0.7f
            );
        }

        private void RestoreColor()
        {
            if (spriteRenderer)
                spriteRenderer.color = originalColor;
        }
    }
}
