using Project.Scripts;
using UnityEngine;

// Временный мост между игроком и HUD.
// Здоровье читает из старого класса Player. Маны и монет у игрока пока нет,
// поэтому для них показываются заглушки.
// Когда у игрока появится новая архитектура, достаточно переписать
// только этот файл, сам HUD трогать не придётся.
public class HudPlayerBinder : MonoBehaviour
{
    [Header("Здоровье (реальные данные)")]
    public HudHealthBar healthBar;

    [Header("Заглушки (пока нет реальных данных)")]
    public HudHealthBar manaBar;
    public int demoMana = 100;
    public HudCoinCounter coinCounter;

    private Player player;
    private int lastCurrent = -1;
    private int lastMax = -1;

    void Start()
    {
        if (manaBar != null)
        {
            manaBar.SetValue(demoMana, demoMana);
        }

        if (coinCounter != null)
        {
            coinCounter.SetCoins(0);
        }
    }

    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<Player>();
            if (player == null) return;
        }

        int current = player.GetCurrentHealth();
        int max = player.GetMaxHealth();

        // Обновляем полоску только когда значения изменились
        if (current != lastCurrent || max != lastMax)
        {
            lastCurrent = current;
            lastMax = max;

            if (healthBar != null)
            {
                healthBar.SetHealth(current, max);
            }
        }
    }
}