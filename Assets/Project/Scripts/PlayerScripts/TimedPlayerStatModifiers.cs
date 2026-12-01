using System.Collections;
using System.Collections.Generic;
using Project.Scripts.Stats;
using UnityEngine;

namespace Project.Scripts.PlayerScripts
{
    [RequireComponent(typeof(PlayerStats))]
    public sealed class TimedPlayerStatModifiers : MonoBehaviour
    {
        private sealed class ActiveModifier
        {
            public StatModifier Modifier;
            public Coroutine Expiration;
        }

        private readonly Dictionary<StatType, ActiveModifier> activeModifiers = new();
        private PlayerStats stats;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
        }

        public void Apply(StatType stat, float value, float duration)
        {
            if (duration <= 0f)
                return;

            Remove(stat);

            StatModifier modifier = new(stat, value);
            stats.AddModifier(modifier);

            ActiveModifier activeModifier = new() { Modifier = modifier };
            activeModifiers.Add(stat, activeModifier);
            activeModifier.Expiration = StartCoroutine(
                RemoveAfter(stat, activeModifier, duration));
        }

        private IEnumerator RemoveAfter(
            StatType stat,
            ActiveModifier activeModifier,
            float duration)
        {
            yield return new WaitForSeconds(duration);

            if (activeModifiers.TryGetValue(stat, out ActiveModifier current) &&
                current == activeModifier)
            {
                stats.RemoveModifier(activeModifier.Modifier);
                activeModifiers.Remove(stat);
            }
        }

        private void Remove(StatType stat)
        {
            if (!activeModifiers.TryGetValue(stat, out ActiveModifier activeModifier))
                return;

            if (activeModifier.Expiration != null)
                StopCoroutine(activeModifier.Expiration);

            stats.RemoveModifier(activeModifier.Modifier);
            activeModifiers.Remove(stat);
        }

        private void OnDestroy()
        {
            if (!stats)
                return;

            foreach (ActiveModifier activeModifier in activeModifiers.Values)
                stats.RemoveModifier(activeModifier.Modifier);

            activeModifiers.Clear();
        }
    }
}
