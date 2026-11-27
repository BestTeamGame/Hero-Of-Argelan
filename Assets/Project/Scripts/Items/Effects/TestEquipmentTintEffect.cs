using Project.Scripts.Inventory.Items;
using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Items.Effects
{
    [CreateAssetMenu(
        menuName = "Project/Effects/Test Equipment Tint",
        fileName = "TestEquipmentTintEffect"
    )]
    public sealed class TestEquipmentTintEffect : ItemEffect
    {
        [SerializeField]
        private Color tint = Color.cyan;

        public override void OnApply(PlayerContext context)
        {
            SpriteRenderer spriteRenderer =
                context.GetComponent<SpriteRenderer>();

            if (spriteRenderer)
                spriteRenderer.color = tint;
        }

        public override void OnRemove(PlayerContext context)
        {
            SpriteRenderer spriteRenderer =
                context.GetComponent<SpriteRenderer>();

            if (spriteRenderer)
                spriteRenderer.color = Color.white;
        }
    }
}
