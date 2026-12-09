using Project.Scripts.Inventory.Items;
using UnityEngine;

namespace Project.Scripts.Inventory
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class WorldItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemData itemData;
        [SerializeField] private SpriteRenderer itemRenderer;
        [SerializeField, Min(0.1f)] private float maxVisualSize = 0.75f;

        private bool consumed;

        public ItemData ItemData => itemData;
        public bool CanPickUp => !consumed && itemData;

        private void Awake()
        {
            RefreshVisual();
        }

        private void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player)
                IgnoreCollisionWith(player);
        }

        private void OnValidate()
        {
            if (!itemRenderer)
                itemRenderer = GetComponentInChildren<SpriteRenderer>();

            RefreshVisual();
        }

        public void Initialize(ItemData data)
        {
            itemData = data;
            RefreshVisual();
        }

        public void Consume()
        {
            if (consumed)
                return;

            consumed = true;
            Destroy(gameObject);
        }

        public void IgnoreCollisionWith(GameObject other)
        {
            if (!other)
                return;

            Collider2D[] pickupColliders = GetComponentsInChildren<Collider2D>();
            Collider2D[] otherColliders = other.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D pickupCollider in pickupColliders)
            {
                foreach (Collider2D otherCollider in otherColliders)
                {
                    if (pickupCollider && otherCollider)
                        Physics2D.IgnoreCollision(pickupCollider, otherCollider);
                }
            }
        }

        private void RefreshVisual()
        {
            if (!itemRenderer)
                return;

            itemRenderer.sprite = itemData ? itemData.Icon : null;
            itemRenderer.enabled = itemRenderer.sprite != null;

            if (!itemRenderer.sprite)
                return;

            Vector2 size = itemRenderer.sprite.bounds.size;
            float largestDimension = Mathf.Max(size.x, size.y);
            float scale = largestDimension > 0f
                ? maxVisualSize / largestDimension
                : 1f;

            itemRenderer.transform.localScale = Vector3.one * scale;
        }
    }
}
