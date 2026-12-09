
using UnityEngine;

public class EnemyDrop : MonoBehaviour
{
    [Header("Drop Settings")]
    public GameObject dropPrefab;
    public int dropAmount = 1;

    [Header("Spawn Settings")]
    public Vector2 dropOffset = new Vector2(0f, 0.5f);

    private bool dropped;

    private void OnDestroy()
    {
        if (dropped || dropPrefab == null)
            return;

        dropped = true;

        for (int i = 0; i < dropAmount; i++)
        {
            Vector2 randomOffset = new Vector2(
                Random.Range(-0.5f, 0.5f),
                Random.Range(0f, 0.5f)
            );

            Vector3 spawnPosition = transform.position
                + (Vector3)dropOffset
                + (Vector3)randomOffset;

            Instantiate(dropPrefab, spawnPosition, Quaternion.identity);
        }
    }
}
