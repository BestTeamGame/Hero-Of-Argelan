using System.Collections.Generic;
using UnityEngine;

namespace Project.Scripts.Inventory.Items
{
    [CreateAssetMenu(menuName = "Project/Inventory/Item Loot Pool", fileName = "ItemLootPool")]
    public sealed class ItemLootPool : ScriptableObject
    {
        [SerializeField] private List<ItemData> items = new();

        public ItemData GetRandomItem()
        {
            int validItemCount = 0;
            foreach (ItemData item in items)
            {
                if (item)
                    validItemCount++;
            }

            if (validItemCount == 0)
                return null;

            int selectedIndex = Random.Range(0, validItemCount);
            foreach (ItemData item in items)
            {
                if (!item)
                    continue;

                if (selectedIndex-- == 0)
                    return item;
            }

            return null;
        }
    }
}
