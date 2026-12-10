using System;
using UnityEngine;

namespace Project.Scripts.Enemies
{
    [Serializable]
    public class EnemyDropEntry
    {
        public GameObject dropPrefab;
        [Min(0)] public int minAmount = 1;
        [Min(0)] public int maxAmount = 1;
    }

    public class EnemyDrop : MonoBehaviour
    {
        [Header("Настройки выпадения")]
        [SerializeField] private EnemyDropEntry[] drops;
        [SerializeField] private Vector2 dropOffset = new(0f, 0.5f);

        private bool dropped;

        private void OnDestroy()
        {
            if (dropped || !Application.isPlaying)
                return;

            dropped = true;
            if (drops == null)
                return;

            foreach (EnemyDropEntry entry in drops)
            {
                if (entry == null || !entry.dropPrefab)
                    continue;

                int min = Mathf.Max(0, entry.minAmount);
                int max = Mathf.Max(min, entry.maxAmount);
                int amount = UnityEngine.Random.Range(min, max + 1);

                for (int i = 0; i < amount; i++)
                {
                    Vector2 randomOffset = new(
                        UnityEngine.Random.Range(-0.5f, 0.5f),
                        UnityEngine.Random.Range(0f, 0.5f));
                    Vector3 position = transform.position + (Vector3)dropOffset + (Vector3)randomOffset;
                    Instantiate(entry.dropPrefab, position, Quaternion.identity);
                }
            }
        }
    }
}