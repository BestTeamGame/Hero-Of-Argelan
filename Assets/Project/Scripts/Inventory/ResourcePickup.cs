using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Inventory
{
    public enum PickupResourceType
    {
        Coins,
        Arrows
    }

    [RequireComponent(typeof(Collider2D))]
    public sealed class ResourcePickup : MonoBehaviour
    {
        [SerializeField] private PickupResourceType resourceType;
        [SerializeField, Min(1)] private int amount = 1;
        private bool collected;

        private void Awake()
        {
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected)
                return;

            PlayerInventory inventory = other.GetComponentInParent<PlayerInventory>();
            if (!inventory)
                return;

            bool added = resourceType switch
            {
                PickupResourceType.Coins => AddCoins(inventory),
                PickupResourceType.Arrows => inventory.AddArrows(amount),
                _ => false
            };

            if (!added)
                return;

            collected = true;
            Destroy(gameObject);
        }

        private bool AddCoins(PlayerInventory inventory)
        {
            inventory.AddCoins(amount);
            return true;
        }
    }
}