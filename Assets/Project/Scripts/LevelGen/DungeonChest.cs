using UnityEngine;
using UnityEngine.Events;

/// Сундук. Ничего не знает ни об игроке, ни о генераторе уровня, сам ничего не отслеживает.
/// Открывается вызовом Open() из любого скрипта.
public class DungeonChest : MonoBehaviour
{
    [Tooltip("Спрайт открытого сундука. Пусто = спрайт не меняется.")]
    public Sprite openSprite;

    [Tooltip("Что выпадает при открытии (префабы). Необязательно.")]
    public GameObject[] loot;

    [Tooltip("Куда подбрасывать выпавший предмет, если у него есть Rigidbody2D")]
    public Vector2 lootKick = new Vector2(2f, 5f);

    [Tooltip("Вызывается один раз при открытии")]
    public UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (onOpened == null) onOpened = new UnityEvent();
    }

    /// Открывает сундук, возвращает true, если он открылся сейчас.
    public bool Open()
    {
        if (IsOpen) return false;
        IsOpen = true;

        if (sr != null && openSprite != null) sr.sprite = openSprite;

        if (loot != null && loot.Length > 0)
        {
            GameObject prefab = loot[Random.Range(0, loot.Length)];
            if (prefab != null)
            {
                GameObject item = Instantiate(prefab, transform.position + Vector3.up * 0.8f, Quaternion.identity);
                Rigidbody2D rb = item.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = new Vector2(Random.Range(-lootKick.x, lootKick.x), lootKick.y);
            }
        }

        if (onOpened != null) onOpened.Invoke();
        return true;
    }
}