using System.Collections.Generic;
using Project.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(TilemapCollider2D))]
public class Hazard : MonoBehaviour
{
    [SerializeField, Min(0f)] private float damagePerHit = 10f;
    [SerializeField, Min(0.05f)] private float repeatDamageInterval = 1f;

    private readonly Dictionary<PlayerHealth, float> nextDamageTime = new();

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void TryDamagePlayer(Collider2D other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (!playerHealth || playerHealth.IsDead || damagePerHit <= 0f)
            return;

        if (nextDamageTime.TryGetValue(playerHealth, out float allowedTime) &&
            Time.time < allowedTime)
            return;

        nextDamageTime[playerHealth] = Time.time + repeatDamageInterval;
        playerHealth.TakeDamage(damagePerHit);
    }
}
