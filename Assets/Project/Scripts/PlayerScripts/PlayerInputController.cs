using Project.Scripts.Inventory;
using Project.Scripts.Inventory.Items;
using Project.Scripts.Inventory.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Project.Scripts.PlayerScripts
{
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerCombat))]
    [RequireComponent(typeof(PlayerSkillController))]
    [RequireComponent(typeof(PlayerConsumables))]
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerInputController : MonoBehaviour
    {
        private PlayerMovement movement;
        private PlayerCombat combat;
        private PlayerSkillController skills;
        private PlayerConsumables consumables;
        private PlayerHealth health;
        private PlayerInventory inventory;
        private InventoryUIController inventoryUI;

        [Header("Подбор предметов")]
        [SerializeField] private WorldItemPickup worldItemPrefab;
        [SerializeField, Min(0.1f)] private float interactionRadius = 1.5f;

        private WorldItemPickup pendingPickup;

        private InputSystem_Actions input;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            skills = GetComponent<PlayerSkillController>();
            consumables = GetComponent<PlayerConsumables>();
            health = GetComponent<PlayerHealth>();
            inventory = GetComponent<PlayerInventory>();
            inventoryUI = FindAnyObjectByType<InventoryUIController>();

            input = new InputSystem_Actions();
        }

        private void Start()
        {
            // Предметы, размещённые в сцене, не должны сталкиваться с игроком.
            WorldItemPickup[] pickups = FindObjectsByType<WorldItemPickup>(FindObjectsSortMode.None);
            foreach (WorldItemPickup pickup in pickups)
                pickup.IgnoreCollisionWith(gameObject);
        }

        private void OnEnable()
        {
            health.Died += OnPlayerDied;
            if (inventoryUI)
                inventoryUI.ReplacementCancelled += OnReplacementCancelled;

            input.Player.Move.performed += OnMove;
            input.Player.Move.canceled += OnMove;

            input.Player.Jump.performed += OnJump;
            input.Player.Jump.canceled += OnJumpReleased;
            
            input.Player.Interact.performed += OnInteract;

            input.Player.Attack1.performed += OnAttack1;
            input.Player.Attack2.performed += OnAttack2;

            input.Player.Skill.performed += OnSkill;

            input.Player.HealthPotion.performed +=
                OnHealthPotion;

            input.Player.ManaPotion.performed +=
                OnManaPotion;

            if (health.IsDead)
            {
                OnPlayerDied();
                return;
            }

            input.Player.Enable();
        }

        private void OnDisable()
        {
            health.Died -= OnPlayerDied;
            if (inventoryUI)
                inventoryUI.ReplacementCancelled -= OnReplacementCancelled;

            input.Player.Move.performed -= OnMove;
            input.Player.Move.canceled -= OnMove;

            input.Player.Jump.performed -= OnJump;
            input.Player.Jump.canceled -= OnJumpReleased;

            input.Player.Interact.performed -= OnInteract;

            input.Player.Attack1.performed -= OnAttack1;
            input.Player.Attack2.performed -= OnAttack2;

            input.Player.Skill.performed -= OnSkill;

            input.Player.HealthPotion.performed -=
                OnHealthPotion;

            input.Player.ManaPotion.performed -=
                OnManaPotion;

            input.Player.Disable();

            movement.SetMoveInput(Vector2.zero);
        }

        private void OnPlayerDied()
        {
            movement.SetMoveInput(Vector2.zero);
            if (inventoryUI && inventoryUI.IsReplacementMode)
                inventoryUI.CancelReplacementMode();
            pendingPickup = null;
            input.Player.Disable();
        }

        private void OnDestroy()
        {
            input?.Dispose();
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            movement.SetMoveInput(
                context.ReadValue<Vector2>()
            );
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            movement.RequestJump();
        }

        private void OnJumpReleased(InputAction.CallbackContext context)
        {
            movement.ReleaseJump();
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            if (health.IsDead || !inventory)
                return;

            if (inventoryUI && inventoryUI.IsReplacementMode)
            {
                ConfirmPendingReplacement();
                return;
            }

            if (inventoryUI && inventoryUI.IsOpen)
            {
                TryDropSelectedItem();
                return;
            }

            DungeonChest chest = FindNearestChest();
            WorldItemPickup pickup = FindNearestPickup();
            if (chest && (!pickup ||
                (chest.transform.position - transform.position).sqrMagnitude <=
                (pickup.transform.position - transform.position).sqrMagnitude))
            {
                chest.Open();
                return;
            }

            TryPickUpNearbyItem();
        }

        private void TryDropSelectedItem()
        {
            if (!inventoryUI.TryGetSelectedItemForDrop(
                    out ItemData selectedItem,
                    out int equipmentSlot,
                    out int keyItemIndex))
                return;

            if (!worldItemPrefab)
            {
                Debug.LogError("Для выброса предмета не назначен префаб WorldItemPickup.", this);
                return;
            }

            Vector3 dropPosition = transform.position +
                Vector3.right * (movement.IsFacingRight ? 0.65f : -0.65f) +
                Vector3.up * 0.35f;
            WorldItemPickup droppedItem = Instantiate(
                worldItemPrefab,
                dropPosition,
                Quaternion.identity);
            droppedItem.IgnoreCollisionWith(gameObject);
            droppedItem.Initialize(selectedItem);

            ItemData removedItem = keyItemIndex >= 0
                ? inventory.RemoveKeyItemAt(keyItemIndex)
                : inventory.UnequipItemInSlot(equipmentSlot);

            if (removedItem != selectedItem)
            {
                Destroy(droppedItem.gameObject);
                if (removedItem)
                {
                    if (removedItem is KeyItemData keyItem)
                        inventory.AddKeyItem(keyItem);
                    else
                        inventory.TryEquipItemInSlot(removedItem, equipmentSlot, out _);
                }
            }
        }

        private void TryPickUpNearbyItem()
        {
            WorldItemPickup pickup = FindNearestPickup();
            if (!pickup)
                return;

            InventoryItemAddResult result = inventory.TryAddToFirstFreeSlot(
                pickup.ItemData,
                out int[] occupiedCompatibleSlots);

            if (result == InventoryItemAddResult.Added)
            {
                pickup.Consume();
                return;
            }

            if (result == InventoryItemAddResult.Unsupported)
            {
                Debug.LogWarning(
                    $"Предмет «{pickup.ItemData.ItemName}» нельзя поместить в инвентарь.",
                    pickup);
                return;
            }

            if (!inventoryUI)
            {
                Debug.LogError(
                    "Для замены предмета нужен InventoryUIController в сцене.",
                    this);
                return;
            }

            pendingPickup = pickup;
            if (!inventoryUI.BeginReplacementMode(
                    pickup.ItemData,
                    occupiedCompatibleSlots))
            {
                pendingPickup = null;
            }
        }

        private WorldItemPickup FindNearestPickup()
        {
            Collider2D[] nearby = Physics2D.OverlapCircleAll(
                transform.position,
                interactionRadius);

            WorldItemPickup closest = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Collider2D hit in nearby)
            {
                WorldItemPickup candidate = hit.GetComponentInParent<WorldItemPickup>();
                if (!candidate || !candidate.CanPickUp)
                    continue;

                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closest = candidate;
                closestDistance = distance;
            }

            return closest;
        }

        private DungeonChest FindNearestChest()
        {
            Collider2D[] nearby = Physics2D.OverlapCircleAll(
                transform.position,
                interactionRadius);

            DungeonChest closest = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Collider2D hit in nearby)
            {
                DungeonChest candidate = hit.GetComponent<DungeonChest>();
                if (!candidate)
                    candidate = hit.GetComponentInParent<DungeonChest>();
                if (!candidate)
                    candidate = hit.GetComponentInChildren<DungeonChest>();
                if (!candidate || candidate.IsOpen)
                    continue;

                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closest = candidate;
                closestDistance = distance;
            }

            return closest;
        }

        private void ConfirmPendingReplacement()
        {
            if (!pendingPickup || !pendingPickup.CanPickUp ||
                !inventoryUI.TryGetSelectedReplacementSlot(out int slot))
                return;

            ItemData oldItem = inventory.GetItemInSlot(slot);
            if (!oldItem || !worldItemPrefab)
                return;

            Vector3 dropPosition = transform.position +
                Vector3.right * (movement.IsFacingRight ? 0.65f : -0.65f) +
                Vector3.up * 0.25f;

            WorldItemPickup droppedItem = Instantiate(
                worldItemPrefab,
                dropPosition,
                Quaternion.identity);
            droppedItem.IgnoreCollisionWith(gameObject);
            droppedItem.Initialize(oldItem);

            if (!droppedItem.CanPickUp)
            {
                Destroy(droppedItem.gameObject);
                return;
            }

            if (!inventory.TryEquipItemInSlot(
                    pendingPickup.ItemData,
                    slot,
                    out ItemData displacedItem))
            {
                Destroy(droppedItem.gameObject);
                return;
            }

            if (displacedItem != oldItem)
            {
                inventory.TryEquipItemInSlot(oldItem, slot, out _);
                Destroy(droppedItem.gameObject);
                return;
            }

            droppedItem.Initialize(displacedItem);

            pendingPickup.Consume();
            pendingPickup = null;
            inventoryUI.CompleteReplacementMode();
        }

        private void OnReplacementCancelled()
        {
            pendingPickup = null;
        }
        
        private void OnAttack1(InputAction.CallbackContext context)
        {
            combat.TryAttackWeapon1();
        }

        private void OnAttack2(InputAction.CallbackContext context)
        {
            combat.TryAttackWeapon2();
        }

        private void OnSkill(InputAction.CallbackContext context)
        {
            skills.TryUseSkill();
        }

        private void OnHealthPotion(InputAction.CallbackContext context)
        {
            consumables.UseHealthPotion();
        }

        private void OnManaPotion(InputAction.CallbackContext context)
        {
            consumables.UseManaPotion();
        }
    }
}
