using UnityEngine;
using Project.Scripts.Inventory;
using Project.Scripts.Inventory.Items;
using UnityEngine.Events;

public class DungeonChest : MonoBehaviour
{
    [Header("Внешний вид")]
    [SerializeField, Tooltip("Спрайт открытого сундука.")]
    private Sprite openSprite;

    [Header("Добыча")]
    [SerializeField] private ItemLootPool lootPool;
    [SerializeField] private WorldItemPickup worldItemPrefab;
    [SerializeField, Min(1)] private int minLootCount = 1;
    [SerializeField, Min(1)] private int maxLootCount = 1;
    [SerializeField] private Vector2 lootKick = new(1.5f, 3f);

    [Header("События")]
    [SerializeField] private UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (onOpened == null) onOpened = new UnityEvent();
    }

    public void ConfigureLoot(
        ItemLootPool pool,
        WorldItemPickup pickupPrefab,
        int lootCountMin,
        int lootCountMax,
        Vector2 kick,
        Sprite defaultOpenSprite)
    {
        if (!lootPool)
            lootPool = pool;
        if (!worldItemPrefab)
            worldItemPrefab = pickupPrefab;

        minLootCount = Mathf.Max(1, lootCountMin);
        maxLootCount = Mathf.Max(minLootCount, lootCountMax);
        lootKick = kick;
        if (!openSprite)
            openSprite = defaultOpenSprite;
    }

    public bool Open()
    {
        if (IsOpen) return false;
        IsOpen = true;

        if (sr != null && openSprite != null) sr.sprite = openSprite;

        DropLoot();

        if (onOpened != null) onOpened.Invoke();
        return true;
    }

    private void DropLoot()
    {
        if (!lootPool || !worldItemPrefab)
        {
            Debug.LogWarning("Для сундука не назначен пул лута или префаб WorldItemPickup.", this);
            return;
        }

        int count = Random.Range(minLootCount, maxLootCount + 1);
        for (int i = 0; i < count; i++)
        {
            ItemData itemData = lootPool.GetRandomItem();
            if (!itemData)
            {
                Debug.LogWarning("В пуле лута сундука нет назначенных предметов.", lootPool);
                break;
            }

            Vector3 spawnPosition = transform.position + Vector3.up * 0.8f;
            spawnPosition.x += Random.Range(-0.2f, 0.2f);

            WorldItemPickup pickup = Instantiate(
                worldItemPrefab,
                spawnPosition,
                Quaternion.identity);
            pickup.Initialize(itemData);

            Rigidbody2D body = pickup.GetComponent<Rigidbody2D>();
            if (body)
            {
                Vector2 impulse = new Vector2(
                    Random.Range(-Mathf.Abs(lootKick.x), Mathf.Abs(lootKick.x)),
                    Mathf.Abs(lootKick.y));
                body.AddForce(impulse, ForceMode2D.Impulse);
            }
        }
    }
}
