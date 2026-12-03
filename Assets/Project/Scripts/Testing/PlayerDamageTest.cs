using Project.Scripts.PlayerScripts;
using UnityEngine;

namespace Project.Scripts.Testing
{
    public class PlayerDamageTest : MonoBehaviour
    {
        [SerializeField]
        private PlayerHealth target;

        [SerializeField, Min(0f)]
        private float damage = 10f;

        [ContextMenu("Deal Test Damage")]
        public void DealTestDamage()
        {
            if (!target)
                target = FindAnyObjectByType<PlayerHealth>();

            if (!target)
            {
                Debug.LogWarning("PlayerDamageTest: в сцене не найден PlayerHealth.", this);
                return;
            }

            target.TakeDamage(damage);
        }
    }
}
