using Project.Scripts.Combat;
using Project.Scripts.PlayerScripts;

namespace Project.Scripts.Inventory.Items
{
    public interface IAlternativeAttackWeapon
    {
        bool CanUseAlternateAttack(PlayerContext context);

        bool TryConsumeAlternateResources(PlayerContext context);

        void AttackAlternate(WeaponAttackContext context);
    }
}
