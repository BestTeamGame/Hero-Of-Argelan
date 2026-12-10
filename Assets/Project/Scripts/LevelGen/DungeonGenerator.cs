using System.Collections.Generic;
using Project.Scripts.Inventory;
using Project.Scripts.Inventory.Items;
using UnityEngine;
using UnityEngine.Tilemaps;

/// Генератор данжа из комнат (версия 5).
///  - Комнаты разной формы: холмы, неровный пол, пещерные и сводчатые потолки, низкие тоннели, углубления.
///  - Широкие залы: соседние комнаты иногда сливаются в один большой зал.
///  - Интерьер по темам: склад, тюрьма, склеп, галерея (мебель стопками, клетки, цепи, арки, окна, паутина...).
///  - Сундуки: интерактивные, из спрайта тайла (E рядом с сундуком), на постаментах, алтарях, полках и уступах.
///  - Проверка проходимости от старта до выхода.
/// Все тайлы необязательны: чего не назначено, того просто не будет.
public class RoomLevelGenerator : MonoBehaviour
{
    public enum RoomType { Normal, Treasure, Trap, Hall, Start, Boss }
    public enum ShapeStyle { Plain, Rolling, Hill, Sunken, Cave, CaveCeil, Vault, Tunnel }
    public enum Theme { Storage, Prison, Crypt, Gallery }
    public enum ShaftStyle { Platforms, Ladders, Mixed }

    // =====================================================================
    [Header("1. TILEMAPS (объекты из Hierarchy)")]
    [Tooltip("Стены. Нужен коллайдер.")]
    public Tilemap ground;
    [Tooltip("Деревянные платформы (односторонние). Необязательно.")]
    public Tilemap platforms;
    [Tooltip("Фон комнат. Необязательно.")]
    public Tilemap background;
    [Tooltip("Декор спереди фона, без коллайдера. Необязательно.")]
    public Tilemap decor;
    [Tooltip("Шипы и пилы. Нужен Tilemap Collider 2D (Is Trigger) и скрипт Hazard.")]
    public Tilemap hazards;
    [Tooltip("Лестницы. Нужен Tilemap Collider 2D (Is Trigger) и слой Ladder.")]
    public Tilemap ladders;

    // =====================================================================
    [Header("2. СТЕНЫ (9 частей)")]
    [Tooltip("Dungeon Tile Set_0")] public TileBase wallTL;
    [Tooltip("Dungeon Tile Set_1")] public TileBase wallT;
    [Tooltip("Dungeon Tile Set_2")] public TileBase wallTR;
    [Tooltip("Dungeon Tile Set_11")] public TileBase wallL;
    [Tooltip("Dungeon Tile Set_12")] public TileBase wallC;
    [Tooltip("Dungeon Tile Set_13")] public TileBase wallR;
    [Tooltip("Dungeon Tile Set_22")] public TileBase wallBL;
    [Tooltip("Dungeon Tile Set_23")] public TileBase wallB;
    [Tooltip("Dungeon Tile Set_24")] public TileBase wallBR;
    [Tooltip("Кирпичи у краёв стены: 14, 15, 25, 26, 27, 28, 43, 44 (без более светлых 16, 17, 45)")]
    public TileBase[] wallFill;
    [Tooltip("Тёмные тайлы для глубины массива стен (чем дальше от комнаты, тем темнее): 12, 49, 21, 31, 46, 55, 65. Необязательно.")]
    public TileBase[] wallDeepTiles;

    // =====================================================================
    [Header("3. ДЕРЕВЯННЫЕ ПЛАТФОРМЫ")]
    [Tooltip("Dungeon Tile Set_69")] public TileBase platformLeft;
    [Tooltip("Dungeon Tile Set_70 (обязателен)")] public TileBase platformMid;
    [Tooltip("Dungeon Tile Set_71")] public TileBase platformRight;

    // =====================================================================
    [Header("4. ЛЕСТНИЦЫ")]
    [Tooltip("Dungeon Tile Set_91. У тайла поставьте Collider Type = Grid")]
    public TileBase ladderTile;
    [Tooltip("Dungeon Tile Set_72 (верхнее звено, необязательно)")]
    public TileBase ladderTopTile;
    public ShaftStyle shaftStyle = ShaftStyle.Mixed;
    [Range(0f, 1f)] public float ladderShaftChance = 0.5f;

    // =====================================================================
    [Header("5. ЛОВУШКИ")]
    [Tooltip("Шипы: 117, 118, 119, 120, 121, 122")]
    public TileBase[] spikeTiles;
    [Tooltip("Dungeon Tile Set_130")] public TileBase sawFloorL;
    [Tooltip("Dungeon Tile Set_131")] public TileBase sawFloorM;
    [Tooltip("Dungeon Tile Set_132")] public TileBase sawFloorR;
    [Tooltip("Dungeon Tile Set_127")] public TileBase sawCeilL;
    [Tooltip("Dungeon Tile Set_128")] public TileBase sawCeilM;
    [Tooltip("Dungeon Tile Set_129")] public TileBase sawCeilR;
    [Range(0f, 1f)] public float sawCeilChance = 0.5f;

    // =====================================================================
    [Header("6. СУНДУКИ")]
    [Tooltip("Dungeon Tile Set_78. Из его спрайта генератор сам делает интерактивный сундук (нужен скрипт DungeonChest).")]
    public TileBase chestClosed;
    [Tooltip("Dungeon Tile Set_79. Спрайт открытого сундука.")]
    public TileBase chestOpen;
    [Tooltip("Свои сундуки-префабы (pivot = Bottom). Если заданы, используются вместо сгенерированных.")]
    public GameObject[] chestPrefabs;
    [Tooltip("Переиспользуемый пул предметов для сундуков.")]
    public ItemLootPool chestLootPool;
    [Tooltip("Префаб выпадающего предмета с WorldItemPickup.")]
    public WorldItemPickup worldItemPrefab;
    [Tooltip("Минимум и максимум предметов из сундука.")]
    public Vector2Int chestLootCount = new(1, 1);
    [Tooltip("Сила разброса предметов при выпадении: X — в стороны, Y — вверх.")]
    public Vector2 chestLootKick = new(1.5f, 3f);
    [Range(0f, 1f)] public float chestChanceNormal = 0.18f;
    public Vector2Int chestsInTreasureRoom = new Vector2Int(1, 2);
    [Tooltip("Порядок отрисовки сундуков. Игрок должен быть выше.")]
    public int chestSortingOrder = -2;

    // =====================================================================
    [Header("7. МЕБЕЛЬ НА ПОЛУ (тайлы)")]
    [Tooltip("Ящики и блоки, ставятся стопкой: 86, 76")]
    public TileBase[] crateTiles;
    [Tooltip("Бочки: 107")]
    public TileBase[] barrelTiles;
    [Tooltip("Кувшины: 108, 109")]
    public TileBase[] potTiles;
    [Tooltip("Кости и черепа: 111, 112, 113")]
    public TileBase[] boneTiles;
    [Tooltip("Указатели: 84, 85")]
    public TileBase[] signTiles;
    [Tooltip("Заборы: 92, 93, 94, 95")]
    public TileBase[] fenceTiles;

    // =====================================================================
    [Header("8. ПОТОЛОК И СТЕНЫ (тайлы)")]
    [Tooltip("Цепи: 98, 99, 100")]
    public TileBase[] chainTiles;
    [Tooltip("Dungeon Tile Set_101")] public TileBase garlandL;
    [Tooltip("Dungeon Tile Set_102")] public TileBase garlandM;
    [Tooltip("Dungeon Tile Set_103")] public TileBase garlandR;
    [Tooltip("Dungeon Tile Set_105")] public TileBase cageTop;
    [Tooltip("Dungeon Tile Set_115")] public TileBase cageBottom;
    [Tooltip("Dungeon Tile Set_123")] public TileBase cobwebLeft;
    [Tooltip("Dungeon Tile Set_126")] public TileBase cobwebRight;
    [Tooltip("Dungeon Tile Set_41 (левая половина каменного клина)")] public TileBase stalactiteL;
    [Tooltip("Dungeon Tile Set_42 (правая половина)")] public TileBase stalactiteR;
    [Tooltip("Dungeon Tile Set_29")] public TileBase windowTL;
    [Tooltip("Dungeon Tile Set_30")] public TileBase windowTR;
    [Tooltip("Dungeon Tile Set_35")] public TileBase windowBL;
    [Tooltip("Dungeon Tile Set_36")] public TileBase windowBR;
    [Tooltip("Dungeon Tile Set_7")] public TileBase eyesTL;
    [Tooltip("Dungeon Tile Set_8")] public TileBase eyesTR;
    [Tooltip("Dungeon Tile Set_18")] public TileBase eyesBL;
    [Tooltip("Dungeon Tile Set_19")] public TileBase eyesBR;
    [Tooltip("Арка 2x3, ровно 6 тайлов в порядке: 3, 4, 14, 15, 25, 26 (верх-лево, верх-право, середина-лево, середина-право, низ-лево, низ-право)")]
    public TileBase[] archTiles;
    [Tooltip("Dungeon Tile Set_88")] public TileBase doorTop;
    [Tooltip("Dungeon Tile Set_97")] public TileBase doorBottom;
    [Range(0f, 2f)] public float decorDensity = 1f;

    // =====================================================================
    [Header("9. ФОН")]
    [Tooltip("Тёмные кирпичи: 20, 21, 31, 32, 33, 34, 46, 47, 55, 56, 57, 65, 66, 67")]
    public TileBase[] backgroundTiles;
    [Tooltip("Однотонный тёмный тайл: Dungeon Tile Set_49. Делает фон спокойнее.")]
    public TileBase backgroundPlain;
    [Range(0f, 1f)] public float backgroundPlainChance = 0.45f;

    // =====================================================================
    [Header("10. СЕТКА КОМНАТ")]
    public int gridCols = 5;
    public int gridRows = 4;
    public int roomW = 24;
    public int roomH = 16;
    public int wall = 2;

    [Header("11. ФОРМЫ КОМНАТ")]
    [Tooltip("Шанс, что комната не прямоугольная (холмы, пещерные и сводчатые потолки, тоннели)")]
    [Range(0f, 1f)] public float shapeVariety = 0.9f;
    [Tooltip("Шанс слить соседние комнаты в один широкий зал")]
    [Range(0f, 1f)] public float mergeChance = 0.35f;
    [Tooltip("Максимальная ширина зала в комнатах (1 = залы отключены)")]
    public int maxMergeSpan = 3;

    [Header("12. ПРОХОДЫ")]
    public int doorHeight = 4;
    public int shaftWidth = 4;
    [Tooltip("Перепад высоты между платформами в шахте. Подберите под свой прыжок.")]
    public int climbStep = 3;
    [Range(0f, 1f)] public float sideRoomChance = 0.5f;

    [Header("13. ТИПЫ КОМНАТ (веса)")]
    public float weightNormal = 5f;
    public float weightTrap = 2f;
    public float weightHall = 2f;
    public float weightTreasure = 1.5f;
    [Range(0f, 1f)] public float sideRoomTreasureChance = 0.5f;

    [Header("14. НАПОЛНЕНИЕ КОМНАТ")]
    public Vector2Int platformsPerRoom = new Vector2Int(1, 3);
    public Vector2Int platformLength = new Vector2Int(3, 5);

    [Header("15. ПРЕФАБЫ (необязательно)")]
    [Tooltip("Готовые комнаты: префабы с Tilemap внутри")]
    public GameObject[] roomPrefabs;
    [Range(0f, 1f)] public float prefabChance = 0.3f;
    [Tooltip("Стоят на полу, pivot = Bottom")] public GameObject[] floorProps;
    [Tooltip("Висят с потолка, pivot = Top")] public GameObject[] ceilingProps;
    [Tooltip("На стене 2x2, pivot = Center")] public GameObject[] wallProps;
    public Vector2Int propsPerRoom = new Vector2Int(0, 3);
    [Tooltip("Враги (pivot = Bottom)")] public GameObject[] enemyPrefabs;
    public Vector2Int enemiesPerRoom = new Vector2Int(0, 2);

    [Header("16. ИГРОК И ВЫХОД")]
    public Transform player;
    [Tooltip("pivot = Bottom, ставится на пол комнаты выхода. Необязательно.")]
    public Transform exitMarker;

    [Header("17. ПРОВЕРКА И SEED")]
    [Tooltip("Проверять, что от старта до выхода можно дойти, и пересоздавать уровень, если нет")]
    public bool ensureSolvable = true;
    public int maxAttempts = 12;
    public bool randomSeed = true;
    public int seed;
    public bool generateOnStart = true;

    // =====================================================================
    [Header("18. АРЕНА БОССА (только комната)")]
    [Tooltip("Необязательно: ставится в центр арены на пол (pivot = Bottom). Самого босса генератор не создаёт.")]
    public Transform bossMarker;
    // Границы арены в мировых координатах (для будущей логики боя)
    [HideInInspector] public Rect arenaEntryZone, arenaFightBounds, arenaEntryGate, arenaExitGate;

    [Header("19. ПРОВЕРКА ПРОХОДИМОСТИ (прыжки)")]
    [Tooltip("Максимальная высота прыжка в клетках")]
    public int maxJumpUp = 4;
    [Tooltip("Максимальная длина прыжка по горизонтали в клетках")]
    public int maxJumpAcross = 6;

    [Header("20. ПЕТЛИ И СЛОЖНОСТЬ")]
    [Tooltip("Дополнительные двери между соседними комнатами (петли вне основного пути)")]
    public Vector2Int extraDoors = new Vector2Int(1, 2);
    [Tooltip("Насколько чаще ловушки по мере удаления от старта (0 = ровно)")]
    [Range(0f, 3f)] public float trapGrowth = 1.65f;

    // =====================================================================
    const byte AIR = 0, WALL = 1, PLAT = 2, CUSTOM = 3;
    const int ArenaCells = 2;   // арена занимает 2 клетки справа от нижнего ряда

    class RoomInfo
    {
        public int c0, r, span, ox, oy, w, floorY, ceilY;
        public List<int> shafts = new List<int>();
        public RoomType type;
        public ShapeStyle style;
        public Theme theme;
        public bool prefab;
        public int[] floorH, ceilD;
    }

    System.Random rng;
    int W, H;
    byte[,] kind;
    TileBase[,] tile;
    bool[,] inside, used;
    TileBase[,] decorT, hazardT, ladderT;
    bool[,] open, linkRight, linkDown, onPath;
    int totalCols;
    int[] colShaftX;      // одна позиция шахты на колонку: шахты друг над другом совпадают
    bool[] colLadder;     // в колонке лестницы или платформы
    int[,] dist;
    bool[,] critical;
    List<Vector2Int> criticalPath;
    int maxDist;
    RoomInfo startRoom, arenaRoom;
    RoomInfo[,] roomOf;
    List<RoomInfo> roomList;
    List<Vector3Int> chestCells;
    Vector2Int startCell;
    Transform spawned;

    // ---------- Доступность возможностей ----------
    bool LaddersOn { get { return ladders != null && ladderTile != null; } }
    bool SpikesOn { get { return hazards != null && Has(spikeTiles); } }
    bool SawFloorOn { get { return hazards != null && sawFloorL != null && sawFloorM != null && sawFloorR != null; } }
    bool SawCeilOn { get { return hazards != null && sawCeilL != null && sawCeilM != null && sawCeilR != null; } }
    bool TrapsOn { get { return SpikesOn || SawFloorOn || SawCeilOn; } }
    bool ChestsOn { get { return Has(chestPrefabs) || SpriteOf(chestClosed) != null || (decor != null && chestClosed != null); } }
    bool ArchOn { get { return Has(archTiles) && archTiles.Length == 6 && AllSet(archTiles); } }

    static bool Has<T>(T[] a) { return a != null && a.Length > 0; }
    static bool AllSet(TileBase[] a) { for (int i = 0; i < a.Length; i++) if (a[i] == null) return false; return true; }
    T Pick<T>(T[] a) { return a[rng.Next(a.Length)]; }

    static Sprite SpriteOf(TileBase t)
    {
        var tt = t as Tile;
        return tt != null ? tt.sprite : null;
    }

    void Start()
    {
        if (generateOnStart) Generate();
    }

    [ContextMenu("Clear")]
    public void ClearLevel()
    {
        if (ground != null) ground.ClearAllTiles();
        if (platforms != null) platforms.ClearAllTiles();
        if (background != null) background.ClearAllTiles();
        if (decor != null) decor.ClearAllTiles();
        if (hazards != null) hazards.ClearAllTiles();
        if (ladders != null) ladders.ClearAllTiles();
        DestroySpawned();
    }

    [ContextMenu("Generate")]
    public void Generate()
    {
        if (!Validate()) return;

        if (randomSeed) seed = Random.Range(int.MinValue, int.MaxValue);

        int attempts = ensureSolvable ? Mathf.Max(1, maxAttempts) : 1;
        int tries = 0;
        bool ok = false;
        for (int a = 0; a < attempts; a++)
        {
            BuildWorld(unchecked(seed + a * 7919));
            tries = a + 1;
            ok = !ensureSolvable || IsSolvable();
            if (ok) break;
        }
        if (ensureSolvable && !ok)
            Debug.LogWarning("RoomLevelGenerator: не удалось получить проходимый уровень за " + attempts + " попыток.");

        Apply();

        DestroySpawned();
        spawned = new GameObject("GeneratedObjects").transform;
        spawned.SetParent(transform, false);
        SpawnObjects();
        PlaceMarkers();

        int treasure = 0, trap = 0, hall = 0, merged = 0;
        foreach (var rm in roomList)
        {
            if (rm.type == RoomType.Treasure) treasure++;
            else if (rm.type == RoomType.Trap) trap++;
            else if (rm.type == RoomType.Hall) hall++;
            if (rm.span > 1) merged++;
        }
        Debug.Log("Уровень сгенерирован. Seed: " + seed + " (попыток: " + tries + "). Комнат: " + roomList.Count +
                  " (залов: " + merged + ", сокровищниц: " + treasure + ", ловушек: " + trap + ", высоких залов: " + hall + ")");
    }

    // Строит модель мира (без записи в Tilemap)
    void BuildWorld(int s)
    {
        rng = new System.Random(s);

        BuildLayout();   // задаёт totalCols

        W = totalCols * roomW;
        H = gridRows * roomH;
        kind = new byte[W, H];
        tile = new TileBase[W, H];
        inside = new bool[W, H];
        used = new bool[W, H];
        decorT = new TileBase[W, H];
        hazardT = new TileBase[W, H];
        ladderT = new TileBase[W, H];
        chestCells = new List<Vector3Int>();

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
                kind[x, y] = WALL;

        BuildRooms();

        foreach (var rm in roomList) BuildRoom(rm);
        for (int r = 0; r < gridRows; r++)
            for (int c = 0; c < totalCols; c++)
                BuildLinks(c, r);

        Despeckle();

        foreach (var rm in roomList)
            if (!rm.prefab) Furnish(rm);
    }

    // Можно ли пройти от старта до выхода (по свободным клеткам, без учёта прыжков)
    // ---------- Проверка проходимости: ходьба, падение, прыжки, платформы, лестницы ----------

    const int DXR = 14;      // максимальный горизонтальный снос при прыжке или падении
    const int TMAX = 30;     // максимальная длительность полёта в шагах

    // Клетка свободна для тела: воздух или односторонняя платформа, без шипов и пил
    bool Free(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return false;
        byte k = kind[x, y];
        return (k == AIR || k == PLAT) && hazardT[x, y] == null;
    }

    bool SolidOrPlat(int x, int y)
    {
        byte k = K(x, y);
        return k == WALL || k == CUSTOM || k == PLAT;
    }

    bool HazardAt(int x, int y)
    {
        return x >= 0 && y >= 0 && x < W && y < H && hazardT[x, y] != null;
    }

    // Здесь можно стоять: свободная клетка, над ней место для головы, под ногами опора или лестница
    bool NodeOk(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return false;
        if (kind[x, y] != AIR || hazardT[x, y] != null) return false;
        if (!Free(x, y + 1)) return false;
        if (ladderT[x, y] != null) return true;
        return SolidOrPlat(x, y - 1);
    }

    void Visit(int x, int y, bool[,] seen, Queue<int> q)
    {
        if (x < 0 || y < 0 || x >= W || y >= H || seen[x, y]) return;
        seen[x, y] = true;
        q.Enqueue(y * W + x);
    }

    void TryGrab(int x, int y, bool[,] seen, Queue<int> q)
    {
        if (x >= 0 && y >= 0 && x < W && y < H && ladderT[x, y] != null && NodeOk(x, y)) Visit(x, y, seen, q);
    }

    static double YOff(int t, int apex, bool fall, double c)
    {
        if (fall) return -c * t * t;
        double ta = System.Math.Sqrt(apex / c);
        return apex - c * (t - ta) * (t - ta);
    }

    // Один прыжок (или падение) по параболе. Можно в любой момент шагнуть влево, вправо или остаться на месте.
    void Simulate(int x0, int y0, int apex, bool fall, double c, bool[,] seen, Queue<int> q, bool[,] vis)
    {
        double ta = fall ? 0.0 : System.Math.Sqrt(apex / c);
        System.Array.Clear(vis, 0, vis.Length);
        vis[DXR, 0] = true;
        for (int t = 0; t < TMAX; t++)
        {
            int Y = y0 + (int)System.Math.Floor(YOff(t, apex, fall, c) + 1e-9);
            int Yn = y0 + (int)System.Math.Floor(YOff(t + 1, apex, fall, c) + 1e-9);
            bool canLand = fall || (t + 1) >= ta - 1e-9;
            bool any = false;
            for (int di = 0; di <= 2 * DXR; di++)
            {
                if (!vis[di, t]) continue;
                any = true;
                int X = x0 + (di - DXR);
                for (int m = -1; m <= 1; m++)
                {
                    int ndi = di + m;
                    if (ndi < 0 || ndi > 2 * DXR) continue;
                    int Xn = X + m;
                    if (m != 0 && (!Free(Xn, Y) || !Free(Xn, Y + 1))) continue;   // шаг в сторону на этой высоте

                    if (Yn > Y)   // подъём: платформы пропускают снизу, стены нет
                    {
                        bool blocked = false;
                        for (int yy = Y + 1; yy <= Yn + 1 && !blocked; yy++)
                            if (!Free(X, yy) || !Free(Xn, yy)) blocked = true;
                        if (blocked) continue;
                        vis[ndi, t + 1] = true;
                        TryGrab(Xn, Yn, seen, q);
                    }
                    else          // ровно или вниз
                    {
                        bool landed = false, dead = false;
                        for (int yy = Y - 1; yy >= Yn && !landed && !dead; yy--)
                        {
                            if (SolidOrPlat(Xn, yy))
                            {
                                landed = true;
                                if (canLand && NodeOk(Xn, yy + 1)) Visit(Xn, yy + 1, seen, q);
                            }
                            else if (HazardAt(Xn, yy) || !Free(Xn, yy)) dead = true;
                        }
                        if (landed || dead) continue;
                        if (!Free(Xn, Yn) || !Free(Xn, Yn + 1)) continue;
                        if (canLand && NodeOk(Xn, Yn) && SolidOrPlat(Xn, Yn - 1)) { Visit(Xn, Yn, seen, q); continue; }
                        vis[ndi, t + 1] = true;
                        TryGrab(Xn, Yn, seen, q);
                    }
                }
            }
            if (!any) return;
        }
    }

    bool IsSolvable()
    {
        int sx = startRoom.ox + wall + 1, sy = startRoom.floorY;
        int tx = L(arenaRoom) + 2, ty = arenaRoom.floorY;
        if (!NodeOk(sx, sy) || !NodeOk(tx, ty)) return false;

        double c = (double)Mathf.Max(1, maxJumpUp) / ((Mathf.Max(2, maxJumpAcross) * 0.5) * (Mathf.Max(2, maxJumpAcross) * 0.5));
        var heights = new List<int>();
        heights.Add(Mathf.Max(1, maxJumpUp));
        int h2 = Mathf.Max(2, maxJumpUp * 3 / 4);
        if (!heights.Contains(h2)) heights.Add(h2);
        if (!heights.Contains(2)) heights.Add(2);

        var seen = new bool[W, H];
        var q = new Queue<int>();
        var vis = new bool[2 * DXR + 1, TMAX + 1];
        Visit(sx, sy, seen, q);

        while (q.Count > 0)
        {
            int v = q.Dequeue();
            int x = v % W, y = v / W;
            if (x == tx && y == ty) return true;

            for (int d = -1; d <= 1; d += 2)
            {
                int nx = x + d;
                if (NodeOk(nx, y)) Visit(nx, y, seen, q);
                else if (Free(nx, y) && kind[nx, y] == AIR && Free(nx, y + 1)) Simulate(nx, y, 0, true, c, seen, q, vis);
            }
            if (ladderT[x, y] != null)
            {
                if (NodeOk(x, y + 1)) Visit(x, y + 1, seen, q);
                if (NodeOk(x, y - 1)) Visit(x, y - 1, seen, q);
                else if (Free(x, y - 1) && kind[x, y - 1] == AIR && ladderT[x, y - 1] == null) Simulate(x, y - 1, 0, true, c, seen, q, vis);
            }
            foreach (int h in heights) Simulate(x, y, h, false, c, seen, q, vis);
        }
        return seen[tx, ty];
    }

    bool Validate()
    {
        if (ground == null) { Debug.LogError("RoomLevelGenerator: не назначен Ground (Tilemap)."); return false; }
        if (wallC == null && !Has(wallFill)) { Debug.LogError("RoomLevelGenerator: назначьте хотя бы Wall C или Wall Fill."); return false; }
        if (platformMid == null) { Debug.LogError("RoomLevelGenerator: не назначен Platform Mid."); return false; }
        if (roomW < 2 * wall + shaftWidth + 10) { Debug.LogError("RoomLevelGenerator: roomW слишком мал для таких стен/шахты."); return false; }
        if (roomH < 2 * wall + 8) { Debug.LogError("RoomLevelGenerator: roomH слишком мал (минимум 2*wall + 8)."); return false; }
        if (gridCols < 1 || gridRows < 1) { Debug.LogError("RoomLevelGenerator: размер сетки должен быть >= 1."); return false; }

        string off = "";
        if (decor == null) off += " декор-тайлы (нет Decor Tilemap);";
        if (!TrapsOn) off += " ловушки (нет Hazards Tilemap или тайлов);";
        if (!LaddersOn) off += " лестницы (нет Ladders Tilemap или Ladder Tile), шахты будут на платформах;";
        if (!ChestsOn) off += " сундуки;";
        if (Has(archTiles) && !ArchOn) off += " арки (в Arch Tiles должно быть ровно 6 назначенных тайлов);";
        if (off != "") Debug.LogWarning("RoomLevelGenerator: отключено:" + off);
        return true;
    }

    // ---------- Планировка комнат ----------

    bool IsSpecial(int c, int r)
    {
        return c == startCell.x && r == startCell.y;
    }

    void BuildLayout()
    {
        totalCols = gridCols + ArenaCells;
        open = new bool[totalCols, gridRows];
        onPath = new bool[totalCols, gridRows];
        linkRight = new bool[totalCols, gridRows];
        linkDown = new bool[totalCols, gridRows];

        // Одна позиция шахты и один тип прохода на колонку: шахты друг над другом совпадают
        colShaftX = new int[totalCols];
        colLadder = new bool[totalCols];
        for (int c = 0; c < totalCols; c++)
        {
            colShaftX[c] = rng.Next(wall + 5, roomW - wall - shaftWidth - 4);
            colLadder[c] = LaddersOn && (shaftStyle == ShaftStyle.Ladders ||
                           (shaftStyle == ShaftStyle.Mixed && rng.NextDouble() < ladderShaftChance));
        }

        int col = rng.Next(gridCols);
        int row = 0;
        open[col, row] = true;
        onPath[col, row] = true;
        startCell = new Vector2Int(col, row);

        while (true)
        {
            int dir = rng.Next(5); // 0,1 = влево; 2,3 = вправо; 4 = вниз
            if (dir == 4)
            {
                if (row == gridRows - 1) break;
                Link(col, row, col, row + 1);
                row++;
            }
            else
            {
                int nc = col + (dir < 2 ? -1 : 1);
                bool blocked = nc < 0 || nc >= gridCols || open[nc, row];
                if (blocked)
                {
                    if (row == gridRows - 1) continue;
                    Link(col, row, col, row + 1);
                    row++;
                }
                else
                {
                    Link(col, row, nc, row);
                    col = nc;
                }
            }
            open[col, row] = true;
            onPath[col, row] = true;
        }

        // Путь дошёл до нижнего ряда. Продолжаем его вправо до последней колонки:
        // к арене ведёт только горизонтальный проход, последний шаг пути всегда горизонтальный.
        int bottom = gridRows - 1;
        int right = col;
        for (int c = 0; c < gridCols; c++) if (open[c, bottom] && c > right) right = c;
        for (int c = right + 1; c < gridCols; c++)
        {
            open[c, bottom] = true;
            onPath[c, bottom] = true;
            Link(c - 1, bottom, c, bottom);
        }
        for (int i = 0; i < ArenaCells; i++)
        {
            open[gridCols + i, bottom] = true;
            onPath[gridCols + i, bottom] = true;
        }
        Link(gridCols - 1, bottom, gridCols, bottom);
        Link(gridCols, bottom, gridCols + 1, bottom);

        // Боковые комнаты (в арену из них проходов нет: она только справа от нижнего ряда)
        var neighbours = new List<Vector2Int>();
        for (int r = 0; r < gridRows; r++)
            for (int c = 0; c < gridCols; c++)
            {
                if (open[c, r] || rng.NextDouble() >= sideRoomChance) continue;

                neighbours.Clear();
                if (c > 0 && open[c - 1, r]) neighbours.Add(new Vector2Int(c - 1, r));
                if (c < gridCols - 1 && open[c + 1, r]) neighbours.Add(new Vector2Int(c + 1, r));
                if (r > 0 && open[c, r - 1]) neighbours.Add(new Vector2Int(c, r - 1));
                if (r < gridRows - 1 && open[c, r + 1]) neighbours.Add(new Vector2Int(c, r + 1));
                if (neighbours.Count == 0) continue;

                var n = neighbours[rng.Next(neighbours.Count)];
                Link(c, r, n.x, n.y);
                open[c, r] = true;
            }

        ComputeGraph();
        AddLoops();
        ComputeGraph();
    }

    // Расстояния от старта и основной путь (кратчайший путь до арены)
    void ComputeGraph()
    {
        dist = new int[totalCols, gridRows];
        for (int c = 0; c < totalCols; c++)
            for (int r = 0; r < gridRows; r++) dist[c, r] = -1;
        var parent = new Vector2Int[totalCols, gridRows];
        var queue = new Queue<Vector2Int>();
        dist[startCell.x, startCell.y] = 0;
        queue.Enqueue(startCell);
        maxDist = 0;
        var nb = new List<Vector2Int>();
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            nb.Clear();
            if (linkRight[p.x, p.y]) nb.Add(new Vector2Int(p.x + 1, p.y));
            if (p.x > 0 && linkRight[p.x - 1, p.y]) nb.Add(new Vector2Int(p.x - 1, p.y));
            if (linkDown[p.x, p.y]) nb.Add(new Vector2Int(p.x, p.y + 1));
            if (p.y > 0 && linkDown[p.x, p.y - 1]) nb.Add(new Vector2Int(p.x, p.y - 1));
            foreach (var n in nb)
            {
                if (dist[n.x, n.y] >= 0) continue;
                dist[n.x, n.y] = dist[p.x, p.y] + 1;
                parent[n.x, n.y] = p;
                if (dist[n.x, n.y] > maxDist) maxDist = dist[n.x, n.y];
                queue.Enqueue(n);
            }
        }

        critical = new bool[totalCols, gridRows];
        criticalPath = new List<Vector2Int>();
        var cur = new Vector2Int(gridCols, gridRows - 1);
        if (dist[cur.x, cur.y] >= 0)
        {
            while (true)
            {
                critical[cur.x, cur.y] = true;
                criticalPath.Add(cur);
                if (cur.x == startCell.x && cur.y == startCell.y) break;
                cur = parent[cur.x, cur.y];
            }
            criticalPath.Reverse();
        }
    }

    // 1-2 дополнительные двери между соседними комнатами вне основного пути (петли)
    void AddLoops()
    {
        var cand = new List<Vector3Int>();
        for (int r = 0; r < gridRows; r++)
            for (int c = 0; c < gridCols; c++)
            {
                if (!open[c, r]) continue;
                if (c + 1 < gridCols && open[c + 1, r] && !linkRight[c, r] && !(critical[c, r] && critical[c + 1, r]))
                    cand.Add(new Vector3Int(c, r, 0));
                if (r + 1 < gridRows && open[c, r + 1] && !linkDown[c, r] && !(critical[c, r] && critical[c, r + 1]))
                    cand.Add(new Vector3Int(c, r, 1));
            }
        int n = rng.Next(Mathf.Min(extraDoors.x, extraDoors.y), Mathf.Max(extraDoors.x, extraDoors.y) + 1);
        for (int i = 0; i < n && cand.Count > 0; i++)
        {
            int idx = rng.Next(cand.Count);
            var p = cand[idx];
            cand.RemoveAt(idx);
            if (p.z == 0) Link(p.x, p.y, p.x + 1, p.y);
            else Link(p.x, p.y, p.x, p.y + 1);
        }
    }

    void Link(int c1, int r1, int c2, int r2)
    {
        if (r1 != r2) linkDown[c1, Mathf.Min(r1, r2)] = true;
        else linkRight[Mathf.Min(c1, c2), r1] = true;
    }

    // Группирует клетки в комнаты: соседние клетки иногда сливаются в широкий зал
    RoomInfo NewRoom(int c, int r, int span)
    {
        var rm = new RoomInfo();
        rm.c0 = c;
        rm.r = r;
        rm.span = span;
        rm.ox = c * roomW;
        rm.oy = (gridRows - 1 - r) * roomH;
        rm.w = span * roomW;
        rm.floorY = rm.oy + wall;
        rm.ceilY = rm.oy + roomH - wall - 1;
        for (int i = 0; i < span; i++)
        {
            int cc = c + i;
            roomOf[cc, r] = rm;
            if (linkDown[cc, r] || (r > 0 && linkDown[cc, r - 1])) rm.shafts.Add(cc * roomW + colShaftX[cc]);
        }
        return rm;
    }

    void AssignTheme(RoomInfo rm)
    {
        if (rm.type == RoomType.Treasure) rm.theme = Theme.Storage;
        else if (rm.type == RoomType.Start || rm.type == RoomType.Boss) rm.theme = Theme.Gallery;
        else if (rm.type == RoomType.Trap) rm.theme = rng.Next(2) == 0 ? Theme.Crypt : Theme.Prison;
        else rm.theme = (Theme)rng.Next(4);
    }

    // Группирует клетки в комнаты (соседние иногда сливаются в зал), добавляет арену и применяет правила типов
    void BuildRooms()
    {
        roomOf = new RoomInfo[totalCols, gridRows];
        roomList = new List<RoomInfo>();
        int bottom = gridRows - 1;

        for (int r = 0; r < gridRows; r++)
            for (int c = 0; c < gridCols; c++)
            {
                if (!open[c, r] || roomOf[c, r] != null) continue;

                int span = 1;
                if (!IsSpecial(c, r))
                    while (span < maxMergeSpan && c + span < gridCols && open[c + span, r]
                           && !IsSpecial(c + span, r) && linkRight[c + span - 1, r]
                           && rng.NextDouble() < mergeChance)
                        span++;

                var rm = NewRoom(c, r, span);
                float t = maxDist > 0 ? dist[c, r] / (float)maxDist : 0f;
                rm.type = IsSpecial(c, r) ? RoomType.Start : RollType(!onPath[c, r], span, t);
                roomList.Add(rm);
            }

        arenaRoom = NewRoom(gridCols, bottom, ArenaCells);
        arenaRoom.type = RoomType.Boss;
        roomList.Add(arenaRoom);
        startRoom = roomOf[startCell.x, startCell.y];

        // Перед ареной обязательна сокровищница (если в уровне не меньше 4 комнат)
        var pre = roomOf[gridCols - 1, bottom];
        if (roomList.Count >= 4 && pre != null && pre.type != RoomType.Start) pre.type = RoomType.Treasure;

        // Две комнаты ловушек подряд на основном пути запрещены
        RoomInfo prev = null;
        foreach (var cell in criticalPath)
        {
            var rm = roomOf[cell.x, cell.y];
            if (rm == prev) continue;
            if (rm.type == RoomType.Trap && prev != null && prev.type == RoomType.Trap) rm.type = RoomType.Normal;
            prev = rm;
        }

        // Сокровищниц не слишком много: не больше 1 + комнат/6 (обязательная перед ареной остаётся)
        int cap = 1 + roomList.Count / 6;
        int treasures = 0;
        foreach (var rm in roomList) if (rm.type == RoomType.Treasure) treasures++;
        for (int i = roomList.Count - 1; i >= 0 && treasures > cap; i--)
        {
            var rm = roomList[i];
            if (rm.type == RoomType.Treasure && rm != pre) { rm.type = RoomType.Normal; treasures--; }
        }

        foreach (var rm in roomList) AssignTheme(rm);
    }

    RoomType RollType(bool side, int span, float far)
    {
        float wTreasure = ChestsOn ? weightTreasure : 0f;
        float wTrap = TrapsOn ? weightTrap * (0.35f + trapGrowth * far) : 0f;   // дальше от старта ловушек больше
        float wHall = weightHall * (span > 1 ? 2.5f : 1f);

        if (side && ChestsOn && rng.NextDouble() < sideRoomTreasureChance) return RoomType.Treasure;

        float total = weightNormal + wTrap + wHall + (side ? 0f : wTreasure);
        if (total <= 0f) return RoomType.Normal;
        float v = (float)rng.NextDouble() * total;
        v -= weightNormal; if (v < 0f) return RoomType.Normal;
        v -= wTrap; if (v < 0f) return RoomType.Trap;
        v -= wHall; if (v < 0f) return RoomType.Hall;
        return side ? RoomType.Normal : RoomType.Treasure;
    }

    // ---------- Геометрия комнаты ----------

    int L(RoomInfo rm) { return rm.ox + wall; }
    int R(RoomInfo rm) { return rm.ox + rm.w - wall - 1; }
    int MinX(RoomInfo rm) { return L(rm) + 4; }
    int MaxX(RoomInfo rm) { return R(rm) - 4; }

    int FloorTop(RoomInfo rm, int x)
    {
        int i = x - rm.ox;
        if (rm.floorH == null || i < 0 || i >= rm.w) return rm.floorY;
        return rm.floorY + rm.floorH[i];
    }

    int CeilBottom(RoomInfo rm, int x)
    {
        int i = x - rm.ox;
        if (rm.ceilD == null || i < 0 || i >= rm.w) return rm.ceilY;
        return rm.ceilY - rm.ceilD[i];
    }

    int SpanFloorMax(RoomInfo rm, int x0, int x1)
    {
        int m = rm.floorY;
        for (int x = Mathf.Max(x0, L(rm)); x <= Mathf.Min(x1, R(rm)); x++) m = Mathf.Max(m, FloorTop(rm, x));
        return m;
    }

    int SpanCeilMin(RoomInfo rm, int x0, int x1)
    {
        int m = rm.ceilY;
        for (int x = Mathf.Max(x0, L(rm)); x <= Mathf.Min(x1, R(rm)); x++) m = Mathf.Min(m, CeilBottom(rm, x));
        return m;
    }

    bool Clash2(RoomInfo rm, int x0, int x1)
    {
        foreach (int s in rm.shafts) if (Clash(x0, x1, s)) return true;
        return false;
    }

    // ---------- Построение комнат ----------

    void BuildRoom(RoomInfo rm)
    {
        for (int x = L(rm); x <= R(rm); x++)
            for (int y = rm.floorY; y <= rm.ceilY; y++)
                Clear(x, y);

        bool special = rm.type == RoomType.Start || rm.type == RoomType.Boss;
        if (!special && rm.span == 1 && Has(roomPrefabs) && rng.NextDouble() < prefabChance &&
            StampPrefab(L(rm), rm.floorY, roomW - 2 * wall, roomH - 2 * wall))
        {
            rm.prefab = true;
            return;
        }

        ShapeRoom(rm);

        switch (rm.type)
        {
            case RoomType.Treasure: BuildTreasure(rm); break;
            case RoomType.Trap: BuildTrap(rm); break;
            case RoomType.Hall: BuildHall(rm); break;
            case RoomType.Normal: BuildNormal(rm); break;
            case RoomType.Boss: BuildBoss(rm); break;
            default: break;   // старт спокойный, без платформ
        }
    }

    // ---------- Форма комнаты (рельеф пола и потолка) ----------

    ShapeStyle WPick(ShapeStyle[] s, float[] w)
    {
        float t = 0f;
        for (int i = 0; i < w.Length; i++) t += w[i];
        float v = (float)rng.NextDouble() * t;
        for (int i = 0; i < w.Length; i++) { v -= w[i]; if (v < 0f) return s[i]; }
        return s[s.Length - 1];
    }

    ShapeStyle PickStyle(RoomInfo rm)
    {
        if (rm.span == 1 && rng.NextDouble() >= shapeVariety) return ShapeStyle.Plain;
        float arc = rm.span > 1 ? 4f : 2f;   // в широких залах чаще своды

        switch (rm.type)
        {
            case RoomType.Trap:
                return WPick(new[] { ShapeStyle.Plain, ShapeStyle.Vault, ShapeStyle.Tunnel, ShapeStyle.CaveCeil },
                             new[] { 2f, arc, 2f, 2f });
            case RoomType.Treasure:
                return WPick(new[] { ShapeStyle.Plain, ShapeStyle.Vault, ShapeStyle.CaveCeil },
                             new[] { 1f, 3f, 2f });
            case RoomType.Hall:
                return WPick(new[] { ShapeStyle.Vault, ShapeStyle.Cave, ShapeStyle.Hill, ShapeStyle.Rolling },
                             new[] { arc + 2f, 2f, 2f, 1f });
            case RoomType.Start:
            case RoomType.Boss:
                return WPick(new[] { ShapeStyle.Plain, ShapeStyle.Rolling, ShapeStyle.Vault },
                             new[] { 2f, 1f, 1f });
            default:
                return WPick(new[] { ShapeStyle.Rolling, ShapeStyle.Hill, ShapeStyle.Sunken, ShapeStyle.Cave, ShapeStyle.Vault, ShapeStyle.Tunnel },
                             new[] { 3f, 2f, 1f, 3f, arc, 1f });
        }
    }

    float[] ValueNoise(int n, int step)
    {
        int k = n / step + 3;
        var cp = new float[k];
        for (int i = 0; i < k; i++) cp[i] = (float)rng.NextDouble();
        var res = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / step;
            int i0 = (int)t;
            float f = t - i0;
            f = (1f - Mathf.Cos(f * Mathf.PI)) * 0.5f;
            res[i] = cp[i0] * (1f - f) + cp[i0 + 1] * f;
        }
        return res;
    }

    void ShapeRoom(RoomInfo rm)
    {
        int n = rm.w;
        rm.floorH = new int[n];
        rm.ceilD = new int[n];
        if (rm.type == RoomType.Boss) { ShapeBoss(rm); return; }
        rm.style = PickStyle(rm);
        if (rm.style == ShapeStyle.Plain) return;

        int hInt = roomH - 2 * wall;
        int i0 = wall, i1 = n - wall - 1;
        int minHead = Mathf.Min(6, hInt - 3);
        int maxFloor = Mathf.Min(3, hInt - minHead);
        bool flatFloor = rm.type == RoomType.Trap || rm.type == RoomType.Treasure;

        // Защищённые колонки: у дверей и вокруг шахт пол и потолок не трогаем
        var noFloor = new bool[n];
        var noCeil = new bool[n];
        for (int i = 0; i < n; i++)
            if (i < i0 + 4 || i > i1 - 4) noFloor[i] = true;
        foreach (int s in rm.shafts)
        {
            int a = s - rm.ox;
            for (int i = a - 3; i <= a + shaftWidth + 2; i++) if (i >= 0 && i < n) noFloor[i] = true;
            for (int i = a - 2; i <= a + shaftWidth + 1; i++) if (i >= 0 && i < n) noCeil[i] = true;
        }

        var fh = new int[n];
        var cd = new int[n];

        // 1. Сырой рельеф по стилю
        switch (rm.style)
        {
            case ShapeStyle.Rolling:
                {
                    float[] nz = ValueNoise(n, 5);
                    for (int i = i0; i <= i1; i++) fh[i] = Mathf.RoundToInt(nz[i] * 3.4f - 0.9f);
                    break;
                }
            case ShapeStyle.Hill:
                {
                    if (i1 - i0 > 12)
                    {
                        int cx = rng.Next(i0 + 6, i1 - 5);
                        int h = rng.Next(2, 4);
                        for (int i = i0; i <= i1; i++) fh[i] = Mathf.Max(0, h - Mathf.Abs(i - cx) / 3);
                    }
                    break;
                }
            case ShapeStyle.Sunken:
                {
                    int hw = rng.Next(3, 6);
                    int lo = i0 + hw + 3, hi = i1 - hw - 2;
                    while (hw > 3 && hi < lo) { hw--; lo = i0 + hw + 3; hi = i1 - hw - 2; }
                    if (hi >= lo)
                    {
                        int cx = rng.Next(lo, hi + 1);
                        for (int i = i0; i <= i1; i++) if (Mathf.Abs(i - cx) <= hw) fh[i] = -1;
                    }
                    break;
                }
            case ShapeStyle.Cave:
                {
                    float[] nz = ValueNoise(n, 4);
                    float[] nz2 = ValueNoise(n, 6);
                    for (int i = i0; i <= i1; i++)
                    {
                        fh[i] = Mathf.RoundToInt(nz[i] * 3.2f - 0.8f);
                        cd[i] = Mathf.RoundToInt(nz2[i] * 6.5f - 1f);
                    }
                    break;
                }
            case ShapeStyle.CaveCeil:
                {
                    float[] nz2 = ValueNoise(n, 6);
                    for (int i = i0; i <= i1; i++) cd[i] = Mathf.RoundToInt(nz2[i] * 6.5f - 1f);
                    break;
                }
            case ShapeStyle.Vault:
                {
                    float half = roomW * 0.5f;
                    for (int i = i0; i <= i1; i++)
                    {
                        float center = (i / roomW) * roomW + half;
                        float u = Mathf.Abs(i - center) / half;
                        cd[i] = u > 0.62f ? 4 : (u > 0.35f ? 2 : 0);
                    }
                    break;
                }
            case ShapeStyle.Tunnel:
                {
                    int free = rng.Next(6, 8);
                    int drop = Mathf.Max(0, hInt - free);
                    for (int i = i0; i <= i1; i++) cd[i] = drop;
                    if (rng.NextDouble() < 0.5)
                    {
                        float[] nz = ValueNoise(n, 6);
                        for (int i = i0; i <= i1; i++) fh[i] = Mathf.RoundToInt(nz[i] * 2.2f - 0.5f);
                    }
                    break;
                }
        }

        // 2. Пол: не выше 3, не ниже -1, ступени по 1, вокруг защищённых колонок плавно
        var dist = new int[n];
        for (int i = 0; i < n; i++) dist[i] = noFloor[i] ? 0 : 999;
        for (int i = 1; i < n; i++) dist[i] = Mathf.Min(dist[i], dist[i - 1] + 1);
        for (int i = n - 2; i >= 0; i--) dist[i] = Mathf.Min(dist[i], dist[i + 1] + 1);
        for (int i = i0; i <= i1; i++)
        {
            int v = fh[i];
            if (flatFloor || noFloor[i]) v = 0;
            if (wall < 2 && v < 0) v = 0;
            fh[i] = Mathf.Clamp(v, -Mathf.Min(1, dist[i]), Mathf.Min(maxFloor, dist[i]));
        }
        for (int pass = 0; pass < 2; pass++)
            for (int i = i0 + 1; i < i1; i++)
                if (!noFloor[i] && fh[i] != fh[i - 1] && fh[i - 1] == fh[i + 1]) fh[i] = fh[i - 1];
        for (int i = i0 + 1; i <= i1; i++) fh[i] = Mathf.Clamp(fh[i], fh[i - 1] - 1, fh[i - 1] + 1);
        for (int i = i1 - 1; i >= i0; i--) fh[i] = Mathf.Clamp(fh[i], fh[i + 1] - 1, fh[i + 1] + 1);
        for (int i = i0; i <= i1; i++) if (noFloor[i] || flatFloor) fh[i] = 0;

        // 3. Потолок: над шахтами не трогаем, всегда остаётся достаточно места над полом
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = i0; i <= i1; i++)
            {
                int v = noCeil[i] ? 0 : Mathf.Clamp(cd[i], 0, 6);
                cd[i] = Mathf.Max(0, Mathf.Min(v, hInt - fh[i] - minHead));
            }
            for (int i = i0 + 1; i < i1; i++)
                if (!noCeil[i] && cd[i] != cd[i - 1] && cd[i - 1] == cd[i + 1]) cd[i] = cd[i - 1];
        }

        // 4. Применить к миру
        for (int i = i0; i <= i1; i++)
        {
            int x = rm.ox + i;
            rm.floorH[i] = fh[i];
            rm.ceilD[i] = cd[i];
            for (int y = rm.floorY; y < rm.floorY + fh[i]; y++) Put(x, y, WALL, null);
            for (int y = rm.floorY + fh[i]; y < rm.floorY; y++) Clear(x, y);
            for (int y = rm.ceilY - cd[i] + 1; y <= rm.ceilY; y++) Put(x, y, WALL, null);
        }
    }

    // ---------- Типы комнат ----------

    void BuildNormal(RoomInfo rm)
    {
        int count = rng.Next(platformsPerRoom.x, platformsPerRoom.y + 1) * rm.span;
        for (int i = 0; i < count; i++) AddRandomPlatform(rm);
        MaybeChest(rm);
    }

    void BuildHall(RoomInfo rm)
    {
        int ledges = Mathf.Max(1, rm.span);
        for (int i = 0; i < ledges; i++) AddLedge(rm, rng.NextDouble() < 0.4, true);
        int p = rng.Next(1, 3) * rm.span;
        for (int i = 0; i < p; i++) AddRandomPlatform(rm);
        MaybeChest(rm);
    }

    void BuildTreasure(RoomInfo rm)
    {
        // 0 = постамент, 1 = алтарь, 2 = полка на ступенях, 3 = уступ с лестницей
        int variant = rng.Next(4);
        if (variant == 3 && !LaddersOn) variant = 2;

        bool done = false;
        for (int attempt = 0; attempt < 6 && !done; attempt++)
        {
            switch (variant)
            {
                case 0: done = Dais(rm); break;
                case 1: done = Altar(rm); break;
                case 2: done = AddLedge(rm, true, false); break;
                default: done = AddLedge(rm, true, true); break;
            }
            if (!done) variant = rng.Next(2);
        }

        int extra = rng.Next(chestsInTreasureRoom.x, chestsInTreasureRoom.y + 1) - 1;
        for (int i = 0; i < extra; i++)
            if (!AddLedge(rm, true, LaddersOn)) AddLedge(rm, true, false);

        if (rng.NextDouble() < 0.5) AddRandomPlatform(rm);
    }

    // Постамент 3 тайла шириной с сундуком
    bool Dais(RoomInfo rm)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int lo = MinX(rm) + 1, hi = MaxX(rm) - 1;
            if (hi < lo) return false;
            int cx = rng.Next(lo, hi + 1);
            if (Clash2(rm, cx - 1, cx + 1)) continue;
            if (!AreaFree(cx - 1, cx + 1, rm.floorY, rm.floorY + 1)) continue;

            for (int dx = -1; dx <= 1; dx++) Put(cx + dx, rm.floorY, WALL, null);
            PlaceChest(cx, rm.floorY + 1);
            DressChest(cx, rm.floorY + 1);
            Guard(rm, cx, 1);
            return true;
        }
        return false;
    }

    // Ступенчатый алтарь 5 тайлов шириной
    bool Altar(RoomInfo rm)
    {
        int[] hs = { 1, 2, 2, 2, 1 };
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int lo = MinX(rm) + 2, hi = MaxX(rm) - 2;
            if (hi < lo) return false;
            int cx = rng.Next(lo, hi + 1);
            if (Clash2(rm, cx - 2, cx + 2)) continue;
            if (!AreaFree(cx - 2, cx + 2, rm.floorY, rm.floorY + 2)) continue;

            for (int i = 0; i < 5; i++)
                for (int y = 0; y < hs[i]; y++)
                    Put(cx - 2 + i, rm.floorY + y, WALL, null);
            PlaceChest(cx, rm.floorY + 2);
            DressChest(cx, rm.floorY + 2);
            Guard(rm, cx, 2);
            return true;
        }
        return false;
    }

    // Шипы перед постаментом, чтобы сундук нужно было заслужить
    void Guard(RoomInfo rm, int cx, int half)
    {
        if (!SpikesOn) return;
        int side = rng.Next(2) == 0 ? -1 : 1;
        int gx = side < 0 ? cx - half - 4 : cx + half + 3;
        if (gx < MinX(rm) || gx + 1 > MaxX(rm) || Clash2(rm, gx, gx + 1)) return;
        if (!AreaFree(gx, gx + 1, rm.floorY, rm.floorY)) return;
        AddSpikePatch(rm.floorY, gx, 2);
    }

    void BuildTrap(RoomInfo rm)
    {
        int x = MinX(rm) + rng.Next(0, 3);
        int segs = 0;
        while (x <= MaxX(rm) && segs < 3 + rm.span)
        {
            if (!SpikesOn && !SawFloorOn) break;

            int type = rng.Next(3);   // 0 = яма с шипами, 1 = шипы на полу, 2 = пила
            int w = rng.Next(2, 4);
            if (type == 2 && !SawFloorOn) type = 1;
            if (type != 2 && !SpikesOn) type = 2;
            if (type == 0 && wall < 2) type = 1;
            if (type == 2) w = 3;

            if (x + w - 1 > MaxX(rm)) break;
            if (Clash2(rm, x, x + w - 1)) { x += w + 2; continue; }
            if (!AreaFree(x, x + w - 1, rm.floorY - 1, rm.floorY)) { x += w + 1; continue; }

            if (type == 0) AddSpikePit(rm.floorY, x, w);
            else if (type == 1) AddSpikePatch(rm.floorY, x, w);
            else AddFloorSaw(rm.floorY, x);

            // Обходная платформа над ловушкой
            int py = rm.floorY + 3;
            if (rng.NextDouble() < 0.4 && py + 2 <= SpanCeilMin(rm, x - 1, x + w) - 1 && AreaFree(x - 1, x + w, py, py))
                Platform(x - 1, py, w + 2);

            segs++;
            x += w + rng.Next(3, 6);
        }

        if (SawCeilOn && rng.NextDouble() < sawCeilChance) AddCeilingSaw(rm);
        if (rng.NextDouble() < 0.5) AddRandomPlatform(rm);
    }

    // ---------- Элементы комнат ----------

    void AddRandomPlatform(RoomInfo rm)
    {
        int len = rng.Next(platformLength.x, platformLength.y + 1);
        int lo = L(rm) + 2, hi = R(rm) - 1 - len;
        if (hi < lo) return;
        int px = rng.Next(lo, hi + 1);
        int lowY = SpanFloorMax(rm, px - 1, px + len) + 4;
        int highY = SpanCeilMin(rm, px, px + len - 1) - 2;
        if (highY < lowY) return;
        int py = rng.Next(lowY, highY + 1);
        if (Clash2(rm, px, px + len - 1)) return;
        if (!AreaFree(px, px + len - 1, py, py)) return;
        Platform(px, py, len);
    }

    // Высокий уступ. Подъём по лестнице, а без лестницы по ступенчатой платформе.
    bool AddLedge(RoomInfo rm, bool withChest, bool allowLadder)
    {
        int len = rng.Next(5, 8);
        bool ladder = allowLadder && LaddersOn;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            int lo = L(rm) + 6, hi = R(rm) - 5 - len;
            if (hi < lo) return false;
            int px = rng.Next(lo, hi + 1);
            int side = rng.Next(2) == 0 ? -1 : 1;
            int lx = side < 0 ? px - 1 : px + len;          // колонка лестницы
            int sx0 = side < 0 ? px - 4 : px + len + 1;     // ступень (без лестницы)
            int a0 = Mathf.Min(px, ladder ? lx : sx0);
            int a1 = Mathf.Max(px + len - 1, ladder ? lx : sx0 + 2);
            if (Clash2(rm, a0, a1)) continue;
            if (sx0 < L(rm) + 2 || sx0 + 2 > R(rm) - 2) { if (!ladder) continue; }

            int accessX = ladder ? lx : sx0 + 1;
            int baseY = FloorTop(rm, accessX);
            int ledgeY = baseY + 5 + rng.Next(0, 2);
            int cmin = SpanCeilMin(rm, a0, a1);
            if (ledgeY > cmin - 3) ledgeY = baseY + 5;
            if (ledgeY > cmin - 3) continue;
            if (ledgeY < SpanFloorMax(rm, px, px + len - 1) + 2) continue;
            if (!AreaFree(a0 - 1, a1 + 1, ledgeY, ledgeY)) continue;

            if (ladder)
            {
                if (!AreaFree(lx, lx, baseY, ledgeY + 3)) continue;
                Platform(px, ledgeY, len);
                for (int y = baseY; y <= ledgeY + 1; y++) PutLadder(lx, y, y == ledgeY + 1);
            }
            else
            {
                int sy = ledgeY - 3;
                if (sy < SpanFloorMax(rm, sx0, sx0 + 2) + 2) continue;
                if (!AreaFree(sx0, sx0 + 2, sy, sy)) continue;
                Platform(sx0, sy, 3);
                Platform(px, ledgeY, len);
            }

            if (withChest)
            {
                int cx = px + len / 2;
                PlaceChest(cx, ledgeY + 1);
                DressChest(cx, ledgeY + 1);
            }
            return true;
        }
        return false;
    }

    void MaybeChest(RoomInfo rm)
    {
        if (!ChestsOn || rng.NextDouble() >= chestChanceNormal) return;
        if (MaxX(rm) < MinX(rm)) return;
        int x = rng.Next(MinX(rm), MaxX(rm) + 1);
        if (Clash2(rm, x, x)) return;
        int y = FloorSlot(rm, x);
        if (y < 0) return;
        PlaceChest(x, y);
        DressChest(x, y);
    }

    void AddSpikePatch(int y, int x, int w)
    {
        for (int i = 0; i < w; i++)
        {
            hazardT[x + i, y] = Pick(spikeTiles);
            used[x + i, y] = true;
        }
    }

    void AddSpikePit(int y, int x, int w)
    {
        for (int i = 0; i < w; i++)
        {
            Clear(x + i, y - 1);
            hazardT[x + i, y - 1] = Pick(spikeTiles);
            used[x + i, y - 1] = true;
        }
    }

    void AddFloorSaw(int y, int x)
    {
        hazardT[x, y] = sawFloorL;
        hazardT[x + 1, y] = sawFloorM;
        hazardT[x + 2, y] = sawFloorR;
        used[x, y] = used[x + 1, y] = used[x + 2, y] = true;
    }

    void AddCeilingSaw(RoomInfo rm)
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            int lo = MinX(rm), hi = MaxX(rm) - 2;
            if (hi < lo) return;
            int x = rng.Next(lo, hi + 1);
            if (Clash2(rm, x, x + 2)) continue;
            int y = CeilBottom(rm, x);
            if (CeilBottom(rm, x + 1) != y || CeilBottom(rm, x + 2) != y) continue;
            if (!AreaFree(x, x + 2, y, y)) continue;
            hazardT[x, y] = sawCeilL;
            hazardT[x + 1, y] = sawCeilM;
            hazardT[x + 2, y] = sawCeilR;
            used[x, y] = used[x + 1, y] = used[x + 2, y] = true;
            return;
        }
    }

    void PlaceChest(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H || used[x, y]) return;
        if (K(x, y) != AIR || K(x, y - 1) == AIR) return;

        // Интерактивный сундук: свой префаб или объект из спрайта тайла
        if (Has(chestPrefabs) || SpriteOf(chestClosed) != null) chestCells.Add(new Vector3Int(x, y, 0));
        else if (decor != null && chestClosed != null) decorT[x, y] = chestClosed;
        else return;

        used[x, y] = true;
    }

    // Бочки, ящики, кувшины или кости по бокам от сундука
    void DressChest(int cx, int cy)
    {
        if (decor == null) return;
        for (int d = -1; d <= 1; d += 2)
        {
            if (rng.NextDouble() > 0.65) continue;
            int x = cx + d;
            if (!CellFree(x, cy) || K(x, cy - 1) == AIR) continue;
            TileBase t = RandomFurniture();
            if (t != null) PutDecor(x, cy, t);
        }
    }

    TileBase RandomFurniture()
    {
        int k = rng.Next(4);
        if (k == 0 && Has(crateTiles)) return Pick(crateTiles);
        if (k == 1 && Has(barrelTiles)) return Pick(barrelTiles);
        if (k == 2 && Has(potTiles)) return Pick(potTiles);
        if (Has(boneTiles)) return Pick(boneTiles);
        if (Has(potTiles)) return Pick(potTiles);
        return null;
    }

    void PutLadder(int x, int y, bool top)
    {
        bool had = ladderT[x, y] != null;   // стык двух шахт: лестница непрерывная
        ladderT[x, y] = (top && !had && ladderTopTile != null) ? ladderTopTile : ladderTile;
        used[x, y] = true;
        // Над верхом лестницы оставляем свободное место (никаких платформ и декора)
        if (top && !had)
            for (int k = 1; k <= 2; k++)
                if (y + k < H) used[x, y + k] = true;
    }

    // Тайл (0,0) префаба = левый нижний угол внутренней области комнаты
    bool StampPrefab(int ix, int iy, int iw, int ih)
    {
        var prefab = roomPrefabs[rng.Next(roomPrefabs.Length)];
        if (prefab == null) return false;
        var tm = prefab.GetComponentInChildren<Tilemap>();
        if (tm == null) return false;

        foreach (var pos in tm.cellBounds.allPositionsWithin)
        {
            var t = tm.GetTile(pos);
            if (t == null) continue;
            if (pos.x < 0 || pos.y < 0 || pos.x >= iw || pos.y >= ih) continue;
            Put(ix + pos.x, iy + pos.y, CUSTOM, t);
        }
        return true;
    }

    // ---------- Проходы между комнатами ----------

    void BuildLinks(int c, int r)
    {
        int ox = c * roomW;
        int oy = (gridRows - 1 - r) * roomH;

        // Дверь вправо (внутри одного зала стена не нужна, там уже свободно)
        if (linkRight[c, r] && roomOf[c, r] != roomOf[c + 1, r])
        {
            for (int x = ox + roomW - wall; x < ox + roomW + wall; x++)
                for (int y = oy + wall; y < oy + wall + doorHeight; y++)
                    Clear(x, y);
        }

        if (!linkDown[c, r]) return;

        int dx = ox + colShaftX[c];
        for (int x = dx; x < dx + shaftWidth; x++)
            for (int y = oy - wall; y < oy + wall; y++)
                Clear(x, y);

        int floorFree = oy - roomH + wall;   // пол нижней комнаты

        if (colLadder[c])
        {
            int lx = dx + shaftWidth / 2;
            int topY = oy + wall;
            for (int y = floorFree; y <= topY; y++) PutLadder(lx, y, y == topY);
            return;
        }

        // Зигзаг из деревянных платформ прямо в шахте
        int topLimit = oy + wall - 2;
        int plen = Mathf.Max(2, shaftWidth / 2);
        int lastTy = floorFree - 1;
        int k = 1;
        while (true)
        {
            int ty = lastTy + climbStep;
            if (ty > topLimit) ty = topLimit;
            if (ty <= lastTy) break;

            int x0 = (k % 2 == 1) ? dx : dx + shaftWidth - plen;
            Platform(x0, ty, plen);

            lastTy = ty;
            k++;
            if (ty == topLimit) break;
        }
    }

    // Убирает случайные «лишние блоки»: одиночные кубики и узкие тупиковые щели
    void Despeckle()
    {
        for (int pass = 0; pass < 3; pass++)
        {
            bool changed = false;
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                {
                    if (!inside[x, y]) continue;
                    int solid = (IsSolid(x - 1, y) ? 1 : 0) + (IsSolid(x + 1, y) ? 1 : 0)
                              + (IsSolid(x, y - 1) ? 1 : 0) + (IsSolid(x, y + 1) ? 1 : 0);
                    if (kind[x, y] == WALL && solid <= 1) { Clear(x, y); changed = true; }
                    else if (kind[x, y] == AIR && !used[x, y] && solid >= 3) { Put(x, y, WALL, null); changed = true; }
                }
            if (!changed) break;
        }
    }

    bool IsSolid(int x, int y)
    {
        byte k = K(x, y);
        return k == WALL || k == CUSTOM;
    }

    // ---------- Интерьер ----------

    int Cnt(RoomInfo rm, int a, int b)
    {
        float v = rng.Next(a, b + 1) * decorDensity * (1f + 0.6f * (rm.span - 1));
        return (int)(v + 0.5f);
    }

    void Furnish(RoomInfo rm)
    {
        if (decor == null) return;

        if (rm.type == RoomType.Start) PlaceDoor(rm.ox + wall + 1, rm.floorY);
        if (rm.type == RoomType.Boss) { FurnishBoss(rm); return; }

        int extraClusters = rm.type == RoomType.Treasure ? 2 : 0;

        switch (rm.theme)
        {
            case Theme.Storage:
                Repeat(Cnt(rm, 2, 4) + extraClusters, delegate { Cluster(rm); });
                Repeat(Cnt(rm, 0, 1), delegate { Sign(rm); });
                Repeat(Cnt(rm, 0, 1), delegate { Chain(rm); });
                Repeat(Cnt(rm, 0, 1), delegate { Window(rm, windowTL, windowTR, windowBL, windowBR); });
                if (rng.NextDouble() < 0.3) FenceRun(rm);
                Cobwebs(rm, Cnt(rm, 0, 1));
                break;
            case Theme.Prison:
                Repeat(Cnt(rm, 1, 2), delegate { Cage(rm); });
                Repeat(Cnt(rm, 2, 4), delegate { Chain(rm); });
                Repeat(Cnt(rm, 1, 2), delegate { FenceRun(rm); });
                Repeat(Cnt(rm, 1, 3), delegate { Bones(rm); });
                Cobwebs(rm, Cnt(rm, 1, 2));
                if (rng.NextDouble() < 0.3) InnerDoor(rm);
                break;
            case Theme.Crypt:
                Cobwebs(rm, Cnt(rm, 2, 3));
                Repeat(Cnt(rm, 2, 4), delegate { Bones(rm); });
                if (rng.NextDouble() < 0.5) Window(rm, eyesTL, eyesTR, eyesBL, eyesBR);
                Repeat(Cnt(rm, 0, 1), delegate { Arch(rm); });
                Repeat(Cnt(rm, 1, 2), delegate { Stalactite(rm); });
                Repeat(Cnt(rm, 0, 1), delegate { Chain(rm); });
                break;
            default:   // Gallery
                Repeat(Cnt(rm, 1, 2), delegate { Window(rm, windowTL, windowTR, windowBL, windowBR); });
                Repeat(Cnt(rm, 1, 2), delegate { Arch(rm); });
                Repeat(Cnt(rm, 0, 2), delegate { Garland(rm); });
                if (rng.NextDouble() < 0.4) Sign(rm);
                Repeat(Cnt(rm, 0, 1), delegate { Cluster(rm); });
                if (rng.NextDouble() < 0.3) InnerDoor(rm);
                Cobwebs(rm, Cnt(rm, 0, 1));
                break;
        }
    }

    static void Repeat(int n, System.Action a)
    {
        for (int i = 0; i < n; i++) a();
    }

    // Группа мебели на полу: ящики стопкой, бочки, кувшины
    void Cluster(RoomInfo rm)
    {
        int lo = L(rm) + 3, hi = R(rm) - 3;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = FloorSlot(rm, x);
            if (y < 0) continue;
            int width = rng.Next(1, 4);
            int placed = 0;
            for (int i = 0; i < width && x + i <= hi; i++)
            {
                int xx = x + i;
                if (FloorSlot(rm, xx) != y) break;
                int pick = rng.Next(10);
                if (pick < 5 && Has(crateTiles))
                {
                    PutDecor(xx, y, Pick(crateTiles));
                    if (rng.Next(3) == 0)
                    {
                        TileBase top = (rng.Next(2) == 0 && Has(potTiles)) ? Pick(potTiles) : Pick(crateTiles);
                        PutDecor(xx, y + 1, top);
                    }
                }
                else if (pick < 8 && Has(barrelTiles)) PutDecor(xx, y, Pick(barrelTiles));
                else if (Has(potTiles)) PutDecor(xx, y, Pick(potTiles));
                else if (Has(crateTiles)) PutDecor(xx, y, Pick(crateTiles));
                else break;
                placed++;
            }
            if (placed > 0) return;
        }
    }

    void Bones(RoomInfo rm)
    {
        if (!Has(boneTiles)) return;
        int lo = L(rm) + 2, hi = R(rm) - 2;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = FloorSlot(rm, x);
            if (y >= 0 && PutDecor(x, y, Pick(boneTiles))) return;
        }
    }

    void Sign(RoomInfo rm)
    {
        if (!Has(signTiles)) return;
        int lo = L(rm) + 3, hi = R(rm) - 3;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = FloorSlot(rm, x);
            if (y >= 0 && PutDecor(x, y, Pick(signTiles))) return;
        }
    }

    void FenceRun(RoomInfo rm)
    {
        if (!Has(fenceTiles)) return;
        int lo = L(rm) + 3, hi = R(rm) - 3;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int len = rng.Next(2, 5);
            if (hi - len + 1 < lo) return;
            int x0 = rng.Next(lo, hi - len + 2);
            int y = FloorSlot(rm, x0);
            if (y < 0) continue;
            bool ok = true;
            for (int i = 1; i < len; i++) if (FloorSlot(rm, x0 + i) != y) { ok = false; break; }
            if (!ok) continue;
            for (int i = 0; i < len; i++) PutDecor(x0 + i, y, Pick(fenceTiles));
            return;
        }
    }

    void Chain(RoomInfo rm)
    {
        if (!Has(chainTiles)) return;
        int lo = L(rm) + 2, hi = R(rm) - 2;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = CeilBottom(rm, x);
            if (CeilFree(x, y) && PutDecor(x, y, Pick(chainTiles))) return;
        }
    }

    void Cage(RoomInfo rm)
    {
        if (cageTop == null || cageBottom == null) return;
        int lo = L(rm) + 3, hi = R(rm) - 3;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = CeilBottom(rm, x);
            if (!CeilFree(x, y) || !CellFree(x, y - 1)) continue;
            if (y - 1 <= FloorTop(rm, x) + 1) continue;
            PutDecor(x, y, cageTop);
            PutDecor(x, y - 1, cageBottom);
            return;
        }
    }

    void Garland(RoomInfo rm)
    {
        if (garlandL == null || garlandM == null || garlandR == null) return;
        int lo = L(rm) + 3, hi = R(rm) - 5;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = CeilBottom(rm, x);
            if (CeilBottom(rm, x + 1) != y || CeilBottom(rm, x + 2) != y) continue;
            if (!CeilFree(x, y) || !CeilFree(x + 1, y) || !CeilFree(x + 2, y)) continue;
            PutDecor(x, y, garlandL);
            PutDecor(x + 1, y, garlandM);
            PutDecor(x + 2, y, garlandR);
            return;
        }
    }

    void Stalactite(RoomInfo rm)
    {
        if (stalactiteL == null || stalactiteR == null) return;
        int lo = L(rm) + 3, hi = R(rm) - 4;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = CeilBottom(rm, x);
            if (CeilBottom(rm, x + 1) != y) continue;
            if (!CeilFree(x, y) || !CeilFree(x + 1, y)) continue;
            PutDecor(x, y, stalactiteL);
            PutDecor(x + 1, y, stalactiteR);
            return;
        }
    }

    // Паутина в углах: там, где потолок встречается со стеной
    void Cobwebs(RoomInfo rm, int n)
    {
        if (n <= 0 || (cobwebLeft == null && cobwebRight == null)) return;
        var cand = new List<Vector3Int>();
        for (int x = L(rm); x <= R(rm); x++)
            for (int y = rm.floorY + 3; y <= rm.ceilY; y++)
            {
                if (!CellFree(x, y) || K(x, y + 1) != WALL) continue;
                if (cobwebLeft != null && K(x - 1, y) == WALL) cand.Add(new Vector3Int(x, y, 0));
                else if (cobwebRight != null && K(x + 1, y) == WALL) cand.Add(new Vector3Int(x, y, 1));
            }
        for (int i = 0; i < n && cand.Count > 0; i++)
        {
            int idx = rng.Next(cand.Count);
            var c = cand[idx];
            cand.RemoveAt(idx);
            PutDecor(c.x, c.y, c.z == 0 ? cobwebLeft : cobwebRight);
        }
    }

    // Окно или «глаза в темноте» (блок 2x2 на задней стене)
    void Window(RoomInfo rm, TileBase tl, TileBase tr, TileBase bl, TileBase br)
    {
        if (tl == null || tr == null || bl == null || br == null) return;
        int lo = L(rm) + 3, hi = R(rm) - 5;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int lowY = SpanFloorMax(rm, x, x + 1) + 2;
            int highY = SpanCeilMin(rm, x, x + 1) - 3;
            if (highY < lowY) continue;
            int y = rng.Next(lowY, highY + 1);
            if (!AreaFree(x, x + 1, y, y + 1)) continue;
            PutDecor(x, y + 1, tl); PutDecor(x + 1, y + 1, tr);
            PutDecor(x, y, bl); PutDecor(x + 1, y, br);
            return;
        }
    }

    // Каменная арка 2x3 у пола
    void Arch(RoomInfo rm)
    {
        if (!ArchOn) return;
        int lo = L(rm) + 4, hi = R(rm) - 5;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = FloorSlot(rm, x);
            if (y < 0 || FloorSlot(rm, x + 1) != y) continue;
            if (!AreaFree(x, x + 1, y, y + 2)) continue;
            PutDecor(x, y + 2, archTiles[0]); PutDecor(x + 1, y + 2, archTiles[1]);
            PutDecor(x, y + 1, archTiles[2]); PutDecor(x + 1, y + 1, archTiles[3]);
            PutDecor(x, y, archTiles[4]); PutDecor(x + 1, y, archTiles[5]);
            return;
        }
    }

    // Дверь-декорация на задней стене
    void InnerDoor(RoomInfo rm)
    {
        if (doorTop == null || doorBottom == null) return;
        int lo = L(rm) + 4, hi = R(rm) - 5;
        if (hi < lo) return;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int x = rng.Next(lo, hi + 1);
            int y = FloorSlot(rm, x);
            if (y < 0 || !CellFree(x, y + 1)) continue;
            PutDecor(x, y, doorBottom);
            PutDecor(x, y + 1, doorTop);
            return;
        }
    }

    void PlaceDoor(int x, int floorY)
    {
        if (doorTop == null || doorBottom == null) return;
        decorT[x, floorY] = doorBottom;
        decorT[x, floorY + 1] = doorTop;
        used[x, floorY] = used[x, floorY + 1] = true;
    }

    // ---------- Вспомогательное ----------

    bool Clash(int a0, int a1, int shaft)
    {
        if (shaft < 0) return false;
        return a1 >= shaft - 4 && a0 <= shaft + shaftWidth + 3;
    }

    byte K(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return WALL;
        return kind[x, y];
    }

    bool Open(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return false;
        return kind[x, y] == AIR || kind[x, y] == PLAT;
    }

    bool CellFree(int x, int y)
    {
        return x >= 0 && y >= 0 && x < W && y < H && kind[x, y] == AIR && !used[x, y];
    }

    bool CeilFree(int x, int y)
    {
        return CellFree(x, y) && K(x, y + 1) == WALL;
    }

    bool PutDecor(int x, int y, TileBase t)
    {
        if (t == null || !CellFree(x, y)) return false;
        decorT[x, y] = t;
        used[x, y] = true;
        return true;
    }

    bool AreaFree(int x0, int x1, int y0, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (!CellFree(x, y)) return false;
        return true;
    }

    // Свободная клетка на поверхности пола в колонке x (или -1, если занято)
    int FloorSlot(RoomInfo rm, int x)
    {
        int t = FloorTop(rm, x);
        return (CellFree(x, t) && K(x, t - 1) != AIR) ? t : -1;
    }

    // Первая свободная клетка воздуха над твёрдым (или платформой) в колонке x
    int FindFloorY(int x, int y0, int y1)
    {
        if (x < 0 || x >= W) return -1;
        for (int y = y0; y <= y1; y++)
        {
            if (y < 0 || y >= H) break;
            if (CellFree(x, y) && K(x, y - 1) != AIR) return y;
        }
        return -1;
    }

    Vector3 Center(int x, int y) { return ground.GetCellCenterWorld(new Vector3Int(x, y, 0)); }
    Vector3 HalfCell() { return Vector3.Scale(ground.cellSize, ground.transform.lossyScale) * 0.5f; }

    void Platform(int x, int y, int len)
    {
        for (int i = 0; i < len; i++)
        {
            TileBase t = platformMid;
            if (len > 1 && i == 0 && platformLeft != null) t = platformLeft;
            else if (len > 1 && i == len - 1 && platformRight != null) t = platformRight;
            Put(x + i, y, PLAT, t);
        }
    }

    void Clear(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        kind[x, y] = AIR;
        tile[x, y] = null;
        inside[x, y] = true;
    }

    void Put(int x, int y, byte k, TileBase t)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        kind[x, y] = k;
        tile[x, y] = t;
    }

    // ---------- Запись в Tilemap ----------

    TileBase BgTile()
    {
        if (backgroundPlain != null && (!Has(backgroundTiles) || rng.NextDouble() < backgroundPlainChance))
            return backgroundPlain;
        return Pick(backgroundTiles);
    }

    void Apply()
    {
        var gPos = new List<Vector3Int>();
        var gTiles = new List<TileBase>();
        var pPos = new List<Vector3Int>();
        var pTiles = new List<TileBase>();
        bool sep = platforms != null;
        bool hasFill = Has(wallFill);
        bool hasDeep = Has(wallDeepTiles);
        int[,] depth = hasDeep ? ComputeWallDepth() : null;
        TileBase[] slice = { wallTL, wallT, wallTR, wallL, wallC, wallR, wallBL, wallB, wallBR };

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                byte k = kind[x, y];
                if (k == AIR) continue;
                var pos = new Vector3Int(x, y, 0);

                if (k == WALL)
                {
                    bool up = Open(x, y + 1), down = Open(x, y - 1), left = Open(x - 1, y), right = Open(x + 1, y);
                    int row = up ? 0 : (down ? 2 : 1);
                    int col = left ? 0 : (right ? 2 : 1);
                    TileBase t = slice[row * 3 + col];
                    if ((row == 1 && col == 1) || t == null)
                    {
                        t = hasFill ? wallFill[rng.Next(wallFill.Length)] : wallC;
                        if (hasDeep)
                        {
                            // Чем глубже в массиве, тем темнее кладка
                            int d = depth[x, y] < 0 ? 99 : depth[x, y];
                            float pDeep = Mathf.Clamp((d - 2) / 2f, 0f, 1f);
                            if (pDeep > 0f && rng.NextDouble() < pDeep) t = Pick(wallDeepTiles);
                        }
                    }
                    gPos.Add(pos);
                    gTiles.Add(t);
                }
                else if (k == PLAT && sep)
                {
                    pPos.Add(pos);
                    pTiles.Add(tile[x, y]);
                }
                else
                {
                    gPos.Add(pos);
                    gTiles.Add(tile[x, y]);
                }
            }

        ground.ClearAllTiles();
        ground.SetTiles(gPos.ToArray(), gTiles.ToArray());

        if (sep)
        {
            platforms.ClearAllTiles();
            platforms.SetTiles(pPos.ToArray(), pTiles.ToArray());
        }

        if (background != null)
        {
            background.ClearAllTiles();
            if (Has(backgroundTiles) || backgroundPlain != null)
            {
                var bp = new List<Vector3Int>();
                var bt = new List<TileBase>();
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                        if (inside[x, y])
                        {
                            bp.Add(new Vector3Int(x, y, 0));
                            bt.Add(BgTile());
                        }
                background.SetTiles(bp.ToArray(), bt.ToArray());
            }
        }

        if (decor != null) WriteLayer(decor, decorT);
        if (hazards != null) WriteLayer(hazards, hazardT);
        if (ladders != null) WriteLayer(ladders, ladderT);
    }

    // Расстояние от каждой клетки стены до ближайшей свободной клетки (до 5, дальше -1)
    int[,] ComputeWallDepth()
    {
        var d = new int[W, H];
        var q = new Queue<int>();
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                if (kind[x, y] == AIR || kind[x, y] == PLAT) { d[x, y] = 0; q.Enqueue(y * W + x); }
                else d[x, y] = -1;
            }
        while (q.Count > 0)
        {
            int v = q.Dequeue();
            int x = v % W, y = v / W;
            if (d[x, y] >= 5) continue;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || d[nx, ny] != -1) continue;
                    d[nx, ny] = d[x, y] + 1;
                    q.Enqueue(ny * W + nx);
                }
        }
        return d;
    }

    void WriteLayer(Tilemap map, TileBase[,] src)
    {
        var pos = new List<Vector3Int>();
        var tiles = new List<TileBase>();
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
                if (src[x, y] != null)
                {
                    pos.Add(new Vector3Int(x, y, 0));
                    tiles.Add(src[x, y]);
                }
        map.ClearAllTiles();
        map.SetTiles(pos.ToArray(), tiles.ToArray());
    }

    // ---------- Объекты ----------

    void DestroySpawned()
    {
        var old = transform.Find("GeneratedObjects");
        if (old == null) return;
        if (Application.isPlaying) Destroy(old.gameObject);
        else DestroyImmediate(old.gameObject);
    }

    void SpawnObjects()
    {
        Vector3 half = HalfCell();

        foreach (var cell in chestCells)
        {
            if (Has(chestPrefabs))
            {
                GameObject chestObject = Instantiate(
                    Pick(chestPrefabs),
                    Center(cell.x, cell.y) - Vector3.up * half.y,
                    Quaternion.identity,
                    spawned);
                ConfigureChest(chestObject);
            }
            else
                MakeChest(cell);
        }

        MakeArenaMarkers(half);

        foreach (var rm in roomList)
        {
            if (rm.prefab) continue;
            SpawnProps(rm, half);
            SpawnEnemies(rm, half);
        }
    }

    void MakeChest(Vector3Int cell)
    {
        var go = new GameObject("Chest");
        go.transform.SetParent(spawned, false);
        go.transform.position = Center(cell.x, cell.y);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteOf(chestClosed);
        sr.sortingOrder = chestSortingOrder;

        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1.4f, 1f);

        var ch = go.AddComponent<DungeonChest>();
        ch.ConfigureLoot(
            chestLootPool,
            worldItemPrefab,
            chestLootCount.x,
            chestLootCount.y,
            chestLootKick,
            SpriteOf(chestOpen));
    }

    void ConfigureChest(GameObject chestObject)
    {
        if (!chestObject) return;

        if (!chestObject.GetComponentInChildren<Collider2D>())
        {
            var chestCollider = chestObject.AddComponent<BoxCollider2D>();
            chestCollider.isTrigger = true;
            chestCollider.size = new Vector2(1.4f, 1f);
        }

        var chest = chestObject.GetComponentInChildren<DungeonChest>();
        if (!chest)
            chest = chestObject.AddComponent<DungeonChest>();

        chest.ConfigureLoot(
            chestLootPool,
            worldItemPrefab,
            chestLootCount.x,
            chestLootCount.y,
            chestLootKick,
            SpriteOf(chestOpen));
    }

    void SpawnProps(RoomInfo rm, Vector3 half)
    {
        int n = rng.Next(propsPerRoom.x, propsPerRoom.y + 1);
        for (int i = 0; i < n; i++)
        {
            int cat = rng.Next(4);
            cat = cat < 2 ? 0 : cat - 1;   // 0 = пол, 1 = потолок, 2 = стена
            var arr = cat == 0 ? floorProps : (cat == 1 ? ceilingProps : wallProps);
            if (!Has(arr)) continue;
            var prefab = Pick(arr);
            if (prefab == null) continue;

            int x = rng.Next(L(rm) + 2, R(rm) - 1);
            if (Clash2(rm, x, x)) continue;

            Vector3 pos;
            if (cat == 0)
            {
                int y = FloorSlot(rm, x);
                if (y < 0) continue;
                pos = Center(x, y) - Vector3.up * half.y;
            }
            else if (cat == 1)
            {
                int y = CeilBottom(rm, x);
                if (!(K(x, y) == AIR && K(x, y + 1) == WALL && K(x, y - 1) == AIR && K(x, y - 2) == AIR)) continue;
                pos = Center(x, y) + Vector3.up * half.y;
            }
            else
            {
                int lowY = SpanFloorMax(rm, x - 1, x) + 3;
                int highY = SpanCeilMin(rm, x - 1, x) - 3;
                if (highY < lowY) continue;
                int y = rng.Next(lowY, highY + 1);
                if (K(x - 1, y - 1) != AIR || K(x, y - 1) != AIR || K(x - 1, y) != AIR || K(x, y) != AIR) continue;
                pos = Center(x, y) + new Vector3(-half.x, -half.y, 0f);
            }
            Instantiate(prefab, pos, Quaternion.identity, spawned);
        }
    }

    void SpawnEnemies(RoomInfo rm, Vector3 half)
    {
        if (!Has(enemyPrefabs)) return;
        if (rm.type == RoomType.Start || rm.type == RoomType.Boss) return;

        int n = rng.Next(enemiesPerRoom.x, enemiesPerRoom.y + 1) * rm.span;
        for (int i = 0; i < n; i++)
        {
            if (MaxX(rm) < MinX(rm)) return;
            int x = rng.Next(MinX(rm), MaxX(rm) + 1);
            int y = FloorSlot(rm, x);
            if (y < 0) continue;
            var prefab = Pick(enemyPrefabs);
            if (prefab == null) continue;
            Vector3 floorPosition = Center(x, y) - Vector3.up * half.y;
            GameObject enemy = Instantiate(prefab, floorPosition, Quaternion.identity, spawned);
            PlaceColliderBottomOnFloor(enemy, floorPosition.y);
        }
    }

    // Aligns an enemy's lowest solid collider point with the floor surface.
    // This supports prefabs whose root pivot is centered or whose colliders are offset.
    void PlaceColliderBottomOnFloor(GameObject enemy, float floorY)
    {
        Collider2D[] colliders = enemy.GetComponentsInChildren<Collider2D>();
        bool hasSolidCollider = false;
        float lowestY = float.PositiveInfinity;

        foreach (var col in colliders)
        {
            if (col == null || !col.enabled || col.isTrigger) continue;
            lowestY = Mathf.Min(lowestY, col.bounds.min.y);
            hasSolidCollider = true;
        }

        if (!hasSolidCollider) return;

        Vector3 position = enemy.transform.position;
        position.y += floorY - lowestY;
        enemy.transform.position = position;
    }

    void PlaceMarkers()
    {
        Vector3 half = HalfCell();
        if (player != null)
        {
            var cell = new Vector3Int(startRoom.ox + wall + 1, startRoom.floorY, 0);
            Vector3 pos = ground.GetCellCenterWorld(cell) + Vector3.up * half.y;
            player.position = pos;
            player.SendMessage("SetSpawn", pos, SendMessageOptions.DontRequireReceiver);
        }
        if (exitMarker != null)
        {
            var cell = new Vector3Int(R(arenaRoom) - 1, arenaRoom.floorY, 0);
            exitMarker.position = ground.GetCellCenterWorld(cell) - Vector3.up * half.y;
        }
    }

    // ---------- Арена босса ----------

    void ShapeBoss(RoomInfo rm)
    {
        rm.style = ShapeStyle.Vault;
        int n = rm.w;
        int hInt = roomH - 2 * wall;
        int minHead = Mathf.Min(6, hInt - 3);
        int i0 = wall, i1 = n - wall - 1;
        float mid = (i0 + i1) * 0.5f, half = (i1 - i0 + 1) * 0.5f;
        for (int i = i0; i <= i1; i++)
        {
            float u = Mathf.Abs(i - mid) / half;
            int cd = u > 0.86f ? 3 : (u > 0.7f ? 1 : 0);   // высокий свод, плоский пол, симметрия
            cd = Mathf.Max(0, Mathf.Min(cd, hInt - minHead));
            rm.ceilD[i] = cd;
            int x = rm.ox + i;
            for (int y = rm.ceilY - cd + 1; y <= rm.ceilY; y++) Put(x, y, WALL, null);
        }
    }

    // Симметричные деревянные платформы по бокам арены
    void BuildBoss(RoomInfo rm)
    {
        int l = L(rm), r = R(rm);
        int[,] defs = { { 6, 3, 5 }, { 14, 6, 4 } };   // отступ от края, высота над полом, длина
        for (int i = 0; i < defs.GetLength(0); i++)
        {
            int off = defs[i, 0], len = defs[i, 2];
            int y = rm.floorY + defs[i, 1];
            int xl = l + off, xr = r - off - len + 1;
            if (xl + len - 1 >= xr) continue;
            if (y + 2 > SpanCeilMin(rm, xl, xl + len - 1) || y + 2 > SpanCeilMin(rm, xr, xr + len - 1)) continue;
            if (!AreaFree(xl, xl + len - 1, y, y) || !AreaFree(xr, xr + len - 1, y, y)) continue;
            Platform(xl, y, len);
            Platform(xr, y, len);
        }
    }

    bool Place2x2(int x, int y, TileBase tl, TileBase tr, TileBase bl, TileBase br)
    {
        if (tl == null || tr == null || bl == null || br == null || !AreaFree(x, x + 1, y, y + 1)) return false;
        PutDecor(x, y + 1, tl); PutDecor(x + 1, y + 1, tr);
        PutDecor(x, y, bl); PutDecor(x + 1, y, br);
        return true;
    }

    void ChainAt(RoomInfo rm, int x)
    {
        if (!Has(chainTiles)) return;
        int y = CeilBottom(rm, x);
        if (CeilFree(x, y)) PutDecor(x, y, Pick(chainTiles));
    }

    void CageAt(RoomInfo rm, int x)
    {
        if (cageTop == null || cageBottom == null) return;
        int y = CeilBottom(rm, x);
        if (!CeilFree(x, y) || !CellFree(x, y - 1)) return;
        PutDecor(x, y, cageTop);
        PutDecor(x, y - 1, cageBottom);
    }

    void StalactiteAt(RoomInfo rm, int x)
    {
        if (stalactiteL == null || stalactiteR == null) return;
        int y = CeilBottom(rm, x);
        if (CeilBottom(rm, x + 1) != y || !CeilFree(x, y) || !CeilFree(x + 1, y)) return;
        PutDecor(x, y, stalactiteL);
        PutDecor(x + 1, y, stalactiteR);
    }

    void ArchAt(RoomInfo rm, int x)
    {
        if (!ArchOn) return;
        int y = FloorSlot(rm, x);
        if (y < 0 || FloorSlot(rm, x + 1) != y || !AreaFree(x, x + 1, y, y + 2)) return;
        PutDecor(x, y + 2, archTiles[0]); PutDecor(x + 1, y + 2, archTiles[1]);
        PutDecor(x, y + 1, archTiles[2]); PutDecor(x + 1, y + 1, archTiles[3]);
        PutDecor(x, y, archTiles[4]); PutDecor(x + 1, y, archTiles[5]);
    }

    // Интерьер арены: окна, арки, цепи, клетки. Всё зеркально относительно центра.
    void FurnishBoss(RoomInfo rm)
    {
        int l = L(rm), r = R(rm);
        PlaceDoor(r - 1, rm.floorY);   // дверь выхода за воротами

        int[] winOff = { 7, 15 };
        int[] winRise = { 5, 7, 4, 8 };
        foreach (int off in winOff)
            foreach (int rise in winRise)
            {
                int y = rm.floorY + rise;
                int xl = l + off, xr = r - off - 1;
                if (AreaFree(xl, xl + 1, y, y + 1) && AreaFree(xr, xr + 1, y, y + 1))
                {
                    Place2x2(xl, y, windowTL, windowTR, windowBL, windowBR);
                    Place2x2(xr, y, windowTL, windowTR, windowBL, windowBR);
                    break;
                }
            }

        ArchAt(rm, l + 11); ArchAt(rm, r - 11 - 1);
        foreach (int off in new[] { 5, 11, 17 }) { ChainAt(rm, l + off); ChainAt(rm, r - off); }
        CageAt(rm, l + 13); CageAt(rm, r - 13);
        StalactiteAt(rm, l + 9); StalactiteAt(rm, r - 9 - 1);

        if (garlandL != null && garlandM != null && garlandR != null)
        {
            int gx = (l + r) / 2 - 1;
            int gy = CeilBottom(rm, gx);
            if (CeilFree(gx, gy) && CeilFree(gx + 1, gy) && CeilFree(gx + 2, gy))
            {
                PutDecor(gx, gy, garlandL); PutDecor(gx + 1, gy, garlandM); PutDecor(gx + 2, gy, garlandR);
            }
        }
        Cobwebs(rm, 4);
    }

    Rect CellRect(int x0, int y0, int x1, int y1)
    {
        Vector3 a = Center(x0, y0), b = Center(x1, y1), h = HalfCell();
        return new Rect(a.x - h.x, a.y - h.y, (b.x - a.x) + 2f * h.x, (b.y - a.y) + 2f * h.y);
    }

    // Создаёт объект BossArena: зона входа, ворота (коллайдеры), границы боя, чекпоинт, босс
    void Marker(Transform parent, string markerName, Vector3 pos)
    {
        var t = new GameObject(markerName).transform;
        t.SetParent(parent, false);
        t.position = pos;
    }

    // Арена: пустые маркеры без логики (вход, чекпоинт, ворота, место босса) и границы в полях arena*
    void MakeArenaMarkers(Vector3 half)
    {
        var rm = arenaRoom;
        int l = L(rm), r = R(rm);
        arenaEntryZone = CellRect(l + 3, rm.floorY, l + 9, rm.ceilY);
        arenaFightBounds = CellRect(l + 1, rm.floorY, r - 6, rm.ceilY);
        arenaEntryGate = CellRect(rm.ox, rm.floorY, rm.ox + wall - 1, rm.floorY + doorHeight - 1);
        arenaExitGate = CellRect(r - 5, rm.floorY, r - 5, rm.ceilY);

        float floorSurface = Center(l, rm.floorY).y - half.y;
        var spawnPos = new Vector3(arenaFightBounds.center.x, floorSurface, 0f);
        var root = new GameObject("BossArena").transform;
        root.SetParent(spawned, false);
        Marker(root, "BossSpawn", spawnPos);
        Marker(root, "PlayerCheckpoint", Center(l + 1, rm.floorY) + Vector3.up * half.y);
        Marker(root, "EntryGate", new Vector3(arenaEntryGate.center.x, arenaEntryGate.center.y, 0f));
        Marker(root, "ExitGate", new Vector3(arenaExitGate.center.x, arenaExitGate.center.y, 0f));
        if (bossMarker != null) bossMarker.position = spawnPos;
    }
}
