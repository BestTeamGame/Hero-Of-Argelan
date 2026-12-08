using Project.Scripts.Enemies;
using Project.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project.Scripts.Services
{
    /// <summary>Связывает генерацию уровня, игрока, босса и завершение забега.</summary>
    public sealed class LevelRuntimeController : MonoBehaviour
    {
        private enum RunState { Playing, Victory, Defeat, SetupError }

        [SerializeField] private GameObject reaperBossPrefab;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private RoomLevelGenerator generator;
        private PlayerContext player;
        private ReaperBoss boss;
        private RunState state = RunState.Playing;

        private void Awake()
        {
            Time.timeScale = 1f;
            generator = FindAnyObjectByType<RoomLevelGenerator>();
            player = FindAnyObjectByType<PlayerContext>();

            // Контроллер задаёт порядок запуска: сначала генерация, затем размещение босса.
            if (generator)
                generator.generateOnStart = false;
        }

        private void Start()
        {
            if (!generator)
            {
                FailSetup("В сцене не найден RoomLevelGenerator.");
                return;
            }

            if (!player)
            {
                FailSetup("В сцене не найден PlayerContext игрока.");
                return;
            }

            player.Health.DeathSequenceCompleted += OnPlayerDeathAnimationCompleted;
            generator.Generate();

            if (!reaperBossPrefab)
            {
                FailSetup("В LevelRuntimeController не назначен префаб ReaperBoss.");
                return;
            }

            Transform spawn = generator.transform.Find("GeneratedObjects/BossArena/BossSpawn");
            if (!spawn)
            {
                FailSetup("После генерации не найден маркер BossSpawn.");
                return;
            }

            GameObject bossObject = Instantiate(
                reaperBossPrefab,
                spawn.position,
                Quaternion.identity,
                spawn.parent);
            boss = bossObject.GetComponent<ReaperBoss>();
            if (!boss)
            {
                Destroy(bossObject);
                FailSetup("В назначенном префабе отсутствует компонент ReaperBoss.");
                return;
            }

            boss.playerContext = player;
            boss.DeathSequenceCompleted += OnBossDeathAnimationCompleted;
            PlaceColliderBottomOnFloor(bossObject, spawn.position.y);
        }

        private void OnDestroy()
        {
            if (player)
                player.Health.DeathSequenceCompleted -= OnPlayerDeathAnimationCompleted;

            if (boss)
                boss.DeathSequenceCompleted -= OnBossDeathAnimationCompleted;

            Time.timeScale = 1f;
        }

        private void OnPlayerDeathAnimationCompleted()
        {
            EndRun(RunState.Defeat);
        }

        private void OnBossDeathAnimationCompleted()
        {
            EndRun(RunState.Victory);
        }

        private void EndRun(RunState result)
        {
            if (state != RunState.Playing)
                return;

            state = result;
            Time.timeScale = 0f;

            if (result == RunState.Victory)
                ShowVictoryScreen();
            else if (result == RunState.Defeat)
                ShowDefeatScreen();
        }

        private void ShowVictoryScreen()
        {
            // TODO: Показать меню победы после анимации смерти босса.
        }

        private void ShowDefeatScreen()
        {
            // TODO: Показать меню поражения после анимации смерти игрока.
        }

        private void FailSetup(string message)
        {
            state = RunState.SetupError;
            Debug.LogError("LevelRuntimeController: " + message, this);
        }

        private static void PlaceColliderBottomOnFloor(GameObject instance, float floorY)
        {
            Collider2D[] colliders = instance.GetComponentsInChildren<Collider2D>();
            float lowestY = float.PositiveInfinity;
            bool foundSolidCollider = false;

            foreach (Collider2D col in colliders)
            {
                if (!col || !col.enabled || col.isTrigger)
                    continue;

                lowestY = Mathf.Min(lowestY, col.bounds.min.y);
                foundSolidCollider = true;
            }

            if (!foundSolidCollider)
                return;

            Vector3 position = instance.transform.position;
            position.y += floorY - lowestY;
            instance.transform.position = position;
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
