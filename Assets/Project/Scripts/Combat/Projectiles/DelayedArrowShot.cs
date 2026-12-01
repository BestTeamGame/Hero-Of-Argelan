using System.Collections;
using Project.Scripts;
using UnityEngine;

namespace Project.Scripts.Combat.Projectiles
{
    public sealed class DelayedArrowShot : MonoBehaviour
    {
        private GameObject projectilePrefab;
        private Vector2 spawnPosition;
        private float direction;
        private float speed;
        private int damage;
        private LayerMask targetLayers;
        private float delay;

        public static bool FireArrow(
            GameObject projectilePrefab,
            Vector2 spawnPosition,
            float direction,
            float speed,
            int damage,
            LayerMask targetLayers)
        {
            if (!projectilePrefab)
                return false;

            GameObject projectile = Object.Instantiate(
                projectilePrefab,
                spawnPosition,
                Quaternion.identity);

            Arrow arrow = projectile.GetComponent<Arrow>();
            if (!arrow)
            {
                Debug.LogError(
                    $"Projectile prefab '{projectilePrefab.name}' " +
                    $"does not have a {nameof(Arrow)} component.");
                Object.Destroy(projectile);
                return false;
            }

            arrow.Initialize(direction, speed, damage, targetLayers);
            return true;
        }

        public static void Schedule(
            GameObject projectilePrefab,
            Vector2 spawnPosition,
            float direction,
            float speed,
            int damage,
            LayerMask targetLayers,
            float delay)
        {
            GameObject schedulerObject = new("DelayedArrowShot");
            DelayedArrowShot scheduler =
                schedulerObject.AddComponent<DelayedArrowShot>();

            scheduler.projectilePrefab = projectilePrefab;
            scheduler.spawnPosition = spawnPosition;
            scheduler.direction = direction;
            scheduler.speed = speed;
            scheduler.damage = damage;
            scheduler.targetLayers = targetLayers;
            scheduler.delay = Mathf.Max(0f, delay);
            scheduler.StartCoroutine(scheduler.FireAfterDelay());
        }

        private IEnumerator FireAfterDelay()
        {
            yield return new WaitForSeconds(delay);
            FireArrow(
                projectilePrefab,
                spawnPosition,
                direction,
                speed,
                damage,
                targetLayers);
            Destroy(gameObject);
        }
    }
}
