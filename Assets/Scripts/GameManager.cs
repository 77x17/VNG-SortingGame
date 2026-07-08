using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Configuration")]
    public int GridWidth = 4;
    public int GridHeight = 6;
    public float TileSpacing = 1.3f;
    public int NumColorsInPlay = 6;
    [Tooltip("Thời gian mảnh màu bay di chuyển (s). Tăng lên để bay chậm dễ quan sát, giảm đi để game mượt mà nhanh hơn.")]
    public float AnimationDuration = 0.4f;

    [Header("Color Palette")]
    public Color[] ColorPalette = new Color[]
    {
        new Color(0.9f, 0.25f, 0.25f), // Red
        new Color(0.25f, 0.8f, 0.3f),  // Green
        new Color(0.2f, 0.55f, 0.95f), // Blue
        new Color(0.95f, 0.8f, 0.15f), // Yellow
        new Color(0.9f, 0.5f, 0.15f),  // Orange
        new Color(0.6f, 0.2f, 0.85f),  // Purple
        new Color(0.9f, 0.3f, 0.6f),   // Pink
        new Color(0.15f, 0.8f, 0.8f)   // Cyan
    };

    public bool IsProcessing { get; private set; } = false;

    private GridTile[,] grid;
    private TraySlot[] tray;
    private int placementCounter = 0;

    private List<GridTile> allTilesList = new List<GridTile>();

    public UndoManager UndoMgr = new UndoManager();
    private Button undoButton;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        SetupCamera();
        GenerateGrid();
        GenerateTray();
        RefillTray();
        SetupUndoButton();
    }

    private void SetupUndoButton()
    {
        // Tạo Canvas nếu chưa có
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // THÊM: Tạo EventSystem nếu chưa có — bắt buộc để Button nhận input
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Tạo nút
        GameObject btnObj = new GameObject("UndoButton");
        btnObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -20f);
        rt.sizeDelta = new Vector2(140f, 60f);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);

        undoButton = btnObj.AddComponent<Button>();
        undoButton.onClick.AddListener(Undo);

        // Text label
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        Text label = textObj.AddComponent<Text>();
        label.text = "UNDO";
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 24;

        RefreshUndoButtonState();
    }

    private void RefreshUndoButtonState()
    {
        if (undoButton != null)
        {
            undoButton.interactable = !IsProcessing && UndoMgr.CanUndo;
        }
    }


    private void SetupCamera()
    {
        Camera mainCam = Camera.main;
        mainCam.orthographic = true;
        mainCam.backgroundColor = new Color(0.08f, 0.08f, 0.1f); // Sleek dark theme
        
        // Calculate camera size based on grid height and tray
        float totalHeight = (GridHeight + 2) * TileSpacing;
        mainCam.orthographicSize = totalHeight * 0.55f;
        mainCam.transform.position = new Vector3(0f, -0.6f, -10f);
    }

    private void GenerateGrid()
    {
        grid = new GridTile[GridWidth, GridHeight];
        
        float xOffset = (GridWidth - 1) * TileSpacing * 0.5f;
        float yOffset = (GridHeight - 1) * TileSpacing * 0.5f - 0.2f;

        GameObject gridContainer = new GameObject("Grid");

        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                GameObject tileObj = new GameObject($"Tile_{x}_{y}");
                tileObj.transform.SetParent(gridContainer.transform);
                
                Vector3 pos = new Vector3(x * TileSpacing - xOffset, y * TileSpacing - yOffset, 0f);
                tileObj.transform.position = pos;

                GridTile tile = tileObj.AddComponent<GridTile>();
                tile.Init(x, y);

                grid[x, y] = tile;
                allTilesList.Add(tile);
            }
        }
    }

    private void GenerateTray()
    {
        tray = new TraySlot[3];
        GameObject trayContainer = new GameObject("Tray");
        
        float slotSpacing = 1.6f;
        float trayY = -((GridHeight - 1) * TileSpacing * 0.5f) - 1.2f;

        for (int i = 0; i < 3; i++)
        {
            GameObject slotObj = new GameObject($"TraySlot_{i}");
            slotObj.transform.SetParent(trayContainer.transform);

            Vector3 pos = new Vector3((i - 1) * slotSpacing, trayY, 0f);
            slotObj.transform.position = pos;

            TraySlot slot = slotObj.AddComponent<TraySlot>();
            slot.Init(i);
            tray[i] = slot;
        }
    }

    public void RefillTray()
    {
        for (int i = 0; i < 3; i++)
        {
            if (tray[i].CurrentPot == null)
            {
                SpawnRandomPotInSlot(tray[i]);
            }
        }
    }

    private Pot CreatePotObject(Vector3 pos, int[] colors, int placementId)
    {
        GameObject potObj = new GameObject("Pot");
        potObj.transform.position = pos;
        Pot pot = potObj.AddComponent<Pot>();
        potObj.AddComponent<DragDetector>();
        pot.Init(colors);
        pot.PlacementId = placementId;
        return pot;
    }

    private GameSnapshot CaptureSnapshot()
    {
        var snap = new GameSnapshot
        {
            Grid = new PotSnapshot?[GridWidth, GridHeight],
            Tray = new PotSnapshot?[3],
            PlacementCounter = placementCounter
        };
        for (int x = 0; x < GridWidth; x++)
            for (int y = 0; y < GridHeight; y++)
            {
                var p = grid[x, y].PlacedPot;
                if (p != null)
                    snap.Grid[x, y] = new PotSnapshot { Colors = (int[])p.Colors.Clone(), PlacementId = p.PlacementId };
            }
        for (int i = 0; i < 3; i++)
        {
            var p = tray[i].CurrentPot;
            if (p != null)
                snap.Tray[i] = new PotSnapshot { Colors = (int[])p.Colors.Clone(), PlacementId = p.PlacementId };
        }
        return snap;
    }

    private void RestoreSnapshot(GameSnapshot snap)
    {
        for (int x = 0; x < GridWidth; x++)
            for (int y = 0; y < GridHeight; y++)
            {
                if (grid[x, y].PlacedPot != null) { Destroy(grid[x, y].PlacedPot.gameObject); grid[x, y].PlacedPot = null; }
                if (snap.Grid[x, y].HasValue)
                {
                    var s = snap.Grid[x, y].Value;
                    Pot pot = CreatePotObject(grid[x, y].transform.position, s.Colors, s.PlacementId);
                    pot.CurrentTile = grid[x, y];
                    grid[x, y].PlacedPot = pot;
                }
            }
        for (int i = 0; i < 3; i++)
        {
            if (tray[i].CurrentPot != null) { Destroy(tray[i].CurrentPot.gameObject); tray[i].CurrentPot = null; }
            if (snap.Tray[i].HasValue)
            {
                var s = snap.Tray[i].Value;
                Pot pot = CreatePotObject(tray[i].transform.position, s.Colors, s.PlacementId);
                pot.CurrentSlot = tray[i];
                tray[i].CurrentPot = pot;
            }
        }
        placementCounter = snap.PlacementCounter;
    }

    private void SpawnRandomPotInSlot(TraySlot slot)
    {
        GameObject potObj = new GameObject("Pot");
        potObj.transform.position = slot.transform.position;

        Pot pot = potObj.AddComponent<Pot>();
        potObj.AddComponent<DragDetector>();

        // Generate random quadrant colors (only 1 to 3 quadrants filled)
        int[] colors = new int[4];
        int filledCount = Random.Range(1, 4); // 1 to 3 filled quadrants
        int colorCount = Mathf.Clamp(NumColorsInPlay, 1, ColorPalette.Length);

        List<int> indices = new List<int> { 0, 1, 2, 3 };
        // Simple list shuffle
        for (int i = 0; i < indices.Count; i++)
        {
            int temp = indices[i];
            int randomIndex = Random.Range(i, indices.Count);
            indices[i] = indices[randomIndex];
            indices[randomIndex] = temp;
        }

        for (int i = 0; i < filledCount; i++)
        {
            colors[indices[i]] = Random.Range(1, colorCount + 1);
        }

        pot.Init(colors);
        pot.CurrentSlot = slot;
        slot.CurrentPot = pot;
    }

    public Color GetColor(int index)
    {
        if (index <= 0 || index > ColorPalette.Length) return Color.white;
        return ColorPalette[index - 1];
    }

    public GridTile GetClosestEmptyTile(Vector3 position, float maxDistance)
    {
        GridTile closestTile = null;
        float minDist = maxDistance;

        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                GridTile tile = grid[x, y];
                if (tile.PlacedPot != null) continue;

                float dist = Vector2.Distance(position, tile.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closestTile = tile;
                }
            }
        }

        return closestTile;
    }

    public void PlacePot(Pot pot, GridTile tile)
    {
        IsProcessing = true;
        GameSnapshot beforeSnap = CaptureSnapshot(); // THÊM DÒNG NÀY

        // Detach from tray slot
        if (pot.CurrentSlot != null)
        {
            pot.CurrentSlot.CurrentPot = null;
            pot.CurrentSlot = null;
        }

        // Attach to tile
        pot.CurrentTile = tile;
        tile.PlacedPot = pot;
        pot.transform.position = tile.transform.position;
        pot.PlacementId = ++placementCounter;

        StartCoroutine(ProcessSortingAndClearing(tile, beforeSnap));
    }

    private struct SlotInfo
    {
        public Pot Pot;
        public int Index;
        public int Color;
        public Vector3 Position;
    }

    private IEnumerator ProcessSortingAndClearing(GridTile pivotTile, GameSnapshot beforeSnap)
    {
        Pot pivotPot = pivotTile.PlacedPot;
        if (pivotPot == null)
        {
            IsProcessing = false;
            yield break;
        }

        // 1. Collect all local pots (pivot and its adjacent neighbors)
        List<Pot> localPots = new List<Pot>();
        localPots.Add(pivotPot);

        int px = pivotTile.X;
        int py = pivotTile.Y;
        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { -1, 1, 0, 0 };

        for (int d = 0; d < 4; d++)
        {
            int nx = px + dx[d];
            int ny = py + dy[d];
            if (nx >= 0 && nx < GridWidth && ny >= 0 && ny < GridHeight)
            {
                GridTile neighborTile = grid[nx, ny];
                if (neighborTile.PlacedPot != null)
                {
                    localPots.Add(neighborTile.PlacedPot);
                }
            }
        }

        // 2. Identify active colors initially present in pivotPot
        List<int> activeColors = new List<int>();
        for (int q = 0; q < 4; q++)
        {
            int col = pivotPot.Colors[q];
            if (col > 0 && !activeColors.Contains(col))
            {
                activeColors.Add(col);
            }
        }

        // 3. Initialize locked slots and free slots for layout calculation
        // Any slot containing an inactive color is locked.
        Dictionary<Pot, int[]> targetColors = new Dictionary<Pot, int[]>();
        Dictionary<Pot, bool[]> lockedSlots = new Dictionary<Pot, bool[]>();
        Dictionary<Pot, List<int>> freeSlotsAllocated = new Dictionary<Pot, List<int>>();

        foreach (Pot pot in localPots)
        {
            targetColors[pot] = new int[4];
            lockedSlots[pot] = new bool[4];
            freeSlotsAllocated[pot] = new List<int>();

            for (int q = 0; q < 4; q++)
            {
                int col = pot.Colors[q];
                if (col > 0 && !activeColors.Contains(col))
                {
                    // Locked inactive color
                    targetColors[pot][q] = col;
                    lockedSlots[pot][q] = true;
                }
            }
        }

        // 4. Collect active color segments from free slots
        List<int> activeSegments = new List<int>();
        foreach (Pot pot in localPots)
        {
            for (int q = 0; q < 4; q++)
            {
                if (!lockedSlots[pot][q])
                {
                    int col = pot.Colors[q];
                    if (col > 0)
                    {
                        activeSegments.Add(col);
                    }
                }
            }
        }

        // Count occurrences of each active color in the free pool
        Dictionary<int, int> activeColorCounts = new Dictionary<int, int>();
        foreach (int c in activeSegments)
        {
            if (!activeColorCounts.ContainsKey(c)) activeColorCounts[c] = 0;
            activeColorCounts[c]++;
        }


        // Đếm số pot cục bộ đang chứa mỗi màu active (ở slot không bị khóa)
        Dictionary<int, int> potsContainingColor = new Dictionary<int, int>();
        foreach (int c in activeColors)
        {
            int cnt = 0;
            foreach (Pot pot in localPots)
            {
                for (int q = 0; q < 4; q++)
                {
                    if (!lockedSlots[pot][q] && pot.Colors[q] == c) { cnt++; break; }
                }
            }
            potsContainingColor[c] = cnt;
        }

        // FIX: ưu tiên xử lý TRƯỚC các màu "độc quyền" (chỉ có ở 1 pot duy nhất).
        // Nếu để màu "linh hoạt" (có mặt ở nhiều pot, dễ dồn) xử lý trước, nó có thể
        // chiếm hết slot trống của pivot (kể cả slot đang chứa màu khác), khiến màu
        // độc quyền kia hết chỗ và bị đè/mất khi xử lý sau.
        activeColors.Sort((a, b) =>
        {
            int potsA = potsContainingColor[a];
            int potsB = potsContainingColor[b];
            if (potsA != potsB) return potsA.CompareTo(potsB); // ít pot chứa hơn -> xử lý trước

            int countA = 0, countB = 0;
            for (int q = 0; q < 4; q++)
            {
                if (pivotPot.Colors[q] == a) countA++;
                if (pivotPot.Colors[q] == b) countB++;
            }
            return countB.CompareTo(countA);
        });

        List<int> pendingSegments = new List<int>();
        HashSet<Pot> assignedPots = new HashSet<Pot>();

        // Bản sao "trạng thái sống" để cập nhật dần qua từng vòng màu,
        // tránh việc isMixed/countOrig đọc nhầm dữ liệu gốc đã lỗi thời.
        Dictionary<Pot, int[]> workingColors = new Dictionary<Pot, int[]>();
        foreach (Pot pot in localPots)
            workingColors[pot] = (int[])pot.Colors.Clone();

        // 5. Distribute active colors to priority pots (one unique color per pot where possible)
        for (int i = 0; i < activeColors.Count; i++)
        {
            int colorIdx = activeColors[i];
            int count = activeColorCounts.ContainsKey(colorIdx) ? activeColorCounts[colorIdx] : 0;

            // Calculate scores for each available pot for this color
            List<KeyValuePair<Pot, float>> potScores = new List<KeyValuePair<Pot, float>>();
            foreach (Pot pot in localPots)
            {
                if (assignedPots.Contains(pot)) continue;

                // Count free slots in this pot
                int freeSlotsCount = 0;
                for (int q = 0; q < 4; q++)
                {
                    if (!lockedSlots[pot][q]) freeSlotsCount++;
                }
                if (freeSlotsCount == 0) continue; // no space in this pot

                float score = 0f;
                int countOrig = 0;
                for (int q = 0; q < 4; q++)
                {
                    if (!lockedSlots[pot][q] && workingColors[pot][q] == colorIdx) countOrig++;
                }

                if (pot != pivotPot && countOrig == 0)
                {
                    continue;
                }

                score += countOrig * 1000f;

                if (pot == pivotPot)
                {
                    // Tính isMixed TRƯỚC để dùng cho cả 2 điều kiện bên dưới
                    bool isMixed = false;
                    for (int q = 0; q < 4; q++)
                    {
                        if (!lockedSlots[pivotPot][q] && workingColors[pivotPot][q] > 0 && workingColors[pivotPot][q] != colorIdx)
                        {
                            isMixed = true;
                            break;
                        }
                    }
                    /*
                     * HƯỚNG DẪN ĐỔI ĐỘ ƯU TIÊN DI CHUYỂN MÀU (PRIORITY CUSTOMIZATION):
                     * 
                     * Điểm (Score) càng cao thì màu sẽ càng ưu tiên dồn vào chậu đó.
                     * Bạn có thể điều chỉnh các hệ số (hằng số cộng/trừ dưới đây) để thay đổi luật dồn:
                     */

                    // 1. ƯU TIÊN CLEAR CHẬU MỚI (Clear newest pot priority):
                    // Nếu tổng số màu đủ để chậu mới (pivotPot) được lấp đầy 4 hạt và biến mất (Clear), 
                    // ta cộng một điểm thưởng rất lớn (+10000). 
                    // -> Để giảm ưu tiên này, hãy giảm giá trị 10000f xuống.
                    int pivotLockedCount = 0;
                    for (int q = 0; q < 4; q++)
                    {
                        if (lockedSlots[pivotPot][q]) pivotLockedCount++;
                    }
                    if (pivotLockedCount == 0 && count >= 4 && !isMixed)
                    {
                        score += 10000f;
                    }

                    // 2. ƯU TIÊN ĐƠN SẮC CHẬU (Purity/One Pot One Color priority):
                    // Nếu chậu mới không đủ màu để clear (tổng hạt < 4):
                    // - Nếu chậu bị lẫn màu (isMixed = true): Ta TRỪ điểm (-5000) để ưu tiên đẩy màu này RA chậu khác.
                    // - Nếu chậu đã thuần một màu (isMixed = false): Ta CỘNG điểm (+5000) để HÚT thêm màu này vào chậu.
                    // -> Để chậu mới chấp nhận chứa nhiều màu thoải mái, hãy đổi giá trị -5000f thành số dương hoặc bằng 0.
                    if (isMixed)
                    {
                        if (count < 4) score -= 5000f;
                    }
                    else
                    {
                        score += 5000f;
                    }


                    // 3. ƯU TIÊN GIỮ MÀU ĐỘC QUYỀN (Exclusive Color priority):
                    // Nếu xung quanh hoàn toàn không có chậu nào có màu này, chậu mới được giữ lại màu (+20000) để không bị đẩy ra ngoài vô lý.
                    bool neighborHasColor = false;
                    foreach (Pot n in localPots)
                    {
                        if (n != pivotPot)
                        {
                            for (int q = 0; q < 4; q++)
                            {
                                if (!lockedSlots[n][q] && workingColors[pivotPot][q] == colorIdx) neighborHasColor = true;
                            }
                        }
                    }
                    if (!neighborHasColor) score += 20000f;

                }
                else // pot != pivotPot
                {
                    // Xét TOÀN BỘ 4 slot (kể cả slot đã khóa/inactive), không chỉ slot active.
                    // Một pot có màu khác dù bị khóa (vd: vàng) vẫn không được tính là "thuần",
                    // để tránh nhồi thêm màu đang xét vào pot đã lẫn màu khác -> giữ tách màu rạch ròi.
                    bool neighborHasOtherColor = false;
                    for (int q = 0; q < 4; q++)
                    {
                        if (workingColors[pivotPot][q] > 0 && workingColors[pivotPot][q] != colorIdx)
                        {
                            neighborHasOtherColor = true;
                            break;
                        }
                    }

                    if (!neighborHasOtherColor)
                    {
                        score += 3000f; // pot hoàn toàn thuần màu (không chứa bất kỳ màu nào khác)
                    }
                    else
                    {
                        score -= 2000f; // pot có màu khác (dù bị khóa) -> giảm ưu tiên, tránh làm nó lẫn thêm
                    }

                    // 4. ƯU TIÊN CHẬU CŨ XUNG QUANH (Age tie-breaker)
                    score += (10000 - pot.PlacementId) * 0.01f;
                }

                potScores.Add(new KeyValuePair<Pot, float>(pot, score));
            }
            
            if (potScores.Count > 0)
            {
                potScores.Sort((a, b) => b.Value.CompareTo(a.Value));
                Pot bestPot = potScores[0].Key;
                assignedPots.Add(bestPot);

                int freeSlotsCount = 0;
                for (int q = 0; q < 4; q++)
                    if (!lockedSlots[bestPot][q]) freeSlotsCount++;

                int toFill = Mathf.Min(count, freeSlotsCount);
                for (int q = 0; q < toFill; q++)
                    freeSlotsAllocated[bestPot].Add(colorIdx);

                int remaining = count - toFill;

                // FIX: phần dư ưu tiên dồn tiếp cho các pot KHÁC vốn đã có sẵn màu này
                // (countOrig > 0), thay vì đẩy thẳng ra pendingSegments (chỉ pivotPot mới
                // nhận được ở bước 6) khiến các pot lân cận bị rỗng hoá oan và bi bị mất.
                if (remaining > 0)
                {
                    for (int k = 1; k < potScores.Count && remaining > 0; k++)
                    {
                        Pot otherPot = potScores[k].Key;
                        if (assignedPots.Contains(otherPot)) continue;

                        int countOrigOther = 0;
                        for (int q = 0; q < 4; q++)
                            if (!lockedSlots[otherPot][q] && otherPot.Colors[q] == colorIdx) countOrigOther++;

                        if (countOrigOther == 0) continue; // chỉ nhận pot vốn đã có màu này

                        int freeOther = 0;
                        for (int q = 0; q < 4; q++)
                            if (!lockedSlots[otherPot][q]) freeOther++;

                        int fillOther = Mathf.Min(remaining, freeOther);
                        if (fillOther <= 0) continue;

                        for (int q = 0; q < fillOther; q++)
                            freeSlotsAllocated[otherPot].Add(colorIdx);

                        assignedPots.Add(otherPot);
                        remaining -= fillOther;
                    }
                }

                for (int q = 0; q < remaining; q++)
                    pendingSegments.Add(colorIdx);
            }
            else
            {
                for (int q = 0; q < count; q++)
                {
                    pendingSegments.Add(colorIdx);
                }
            }

            foreach (Pot pot in localPots)
            {
                int keepCount = freeSlotsAllocated[pot].FindAll(c => c == colorIdx).Count;
                int cleared = 0;
                for (int q = 0; q < 4; q++)
                {
                    if (!lockedSlots[pot][q] && workingColors[pot][q] == colorIdx)
                    {
                        if (cleared < keepCount) { cleared++; }
                        else workingColors[pot][q] = 0;
                    }
                }
            }
        }

        // 6. Fill remaining empty free slots in assigned pots with pending segments (oldest first)
        List<Pot> oldestPots = new List<Pot>(localPots);
        oldestPots.Sort((a, b) => a.PlacementId.CompareTo(b.PlacementId));

        foreach (int colorIdx in pendingSegments)
        {
            Pot destPot = null;

            // Lượt 1: chỉ xét pivotPot hoặc các pot lân cận đã có sẵn màu colorIdx
            foreach (Pot pot in oldestPots)
            {
                bool eligible = (pot == pivotPot);
                if (!eligible)
                {
                    eligible = freeSlotsAllocated[pot].Count > 0
                            && freeSlotsAllocated[pot][0] == colorIdx;
                }
                if (!eligible) continue;

                int freeSlotsCount = 0;
                for (int q = 0; q < 4; q++)
                {
                    if (!lockedSlots[pot][q]) freeSlotsCount++;
                }
                if (freeSlotsAllocated[pot].Count < freeSlotsCount)
                {
                    destPot = pot;
                    break;
                }
            }

            // Lượt 2 (fallback): nếu không pot hợp lệ nào còn chỗ, cho phép dồn tạm
            // vào pot bất kỳ còn trống để tránh hạt màu bị biến mất.
            // if (destPot == null)
            // {
            //     foreach (Pot pot in oldestPots)
            //     {
            //         int freeSlotsCount = 0;
            //         for (int q = 0; q < 4; q++)
            //         {
            //             if (!lockedSlots[pot][q]) freeSlotsCount++;
            //         }
            //         if (freeSlotsAllocated[pot].Count < freeSlotsCount)
            //         {
            //             destPot = pot;
            //             break;
            //         }
            //     }
            // }
            if (destPot == null)
            {
                int freeSlotsCount = 0;
                for (int q = 0; q < 4; q++) if (!lockedSlots[pivotPot][q]) freeSlotsCount++;
                if (freeSlotsAllocated[pivotPot].Count < freeSlotsCount) destPot = pivotPot;
            }

            if (destPot != null)
            {
                freeSlotsAllocated[destPot].Add(colorIdx);
            }
        }

        // 7. Write allocated free slots back to targetColors
        foreach (Pot pot in localPots)
        {
            int allocatedIdx = 0;
            for (int q = 0; q < 4; q++)
            {
                if (!lockedSlots[pot][q])
                {
                    if (allocatedIdx < freeSlotsAllocated[pot].Count)
                    {
                        targetColors[pot][q] = freeSlotsAllocated[pot][allocatedIdx];
                        allocatedIdx++;
                    }
                    else
                    {
                        targetColors[pot][q] = 0; // empty
                    }
                }
            }
        }

        // 7. Track movement and pair flights

        List<SlotInfo> sources = new List<SlotInfo>();
        List<SlotInfo> destinations = new List<SlotInfo>();

        foreach (Pot pot in localPots)
        {
            for (int q = 0; q < 4; q++)
            {
                int oldCol = pot.Colors[q];
                int newCol = targetColors[pot][q];

                if (oldCol != newCol)
                {
                    if (oldCol > 0)
                    {
                        sources.Add(new SlotInfo { Pot = pot, Index = q, Color = oldCol, Position = pot.GetQuadrantWorldPosition(q) });
                    }
                    if (newCol > 0)
                    {
                        destinations.Add(new SlotInfo { Pot = pot, Index = q, Color = newCol, Position = pot.GetQuadrantWorldPosition(q) });
                    }
                }
            }
        }

        List<FlightRecord> flights = new List<FlightRecord>();
        // foreach (var s in sources) flights.Add(new FlightRecord { From = s.Position, To = s.Position, Color = s.Color }); 

        // 8. Execute fly animations if there are moves
        if (sources.Count > 0)
        {
            // Clear source visual data first
            foreach (var src in sources)
            {
                src.Pot.Colors[src.Index] = 0;
            }
            foreach (Pot pot in localPots)
            {
                pot.RefreshVisuals();
            }

            // Launch flying segments
            for (int c = 1; c <= NumColorsInPlay; c++)
            {
                List<SlotInfo> srcList = sources.FindAll(s => s.Color == c);
                List<SlotInfo> destList = destinations.FindAll(d => d.Color == c);
                int countToFly = Mathf.Min(srcList.Count, destList.Count);
                for (int j = 0; j < countToFly; j++)
                {
                    SlotInfo src = srcList[j];
                    SlotInfo dest = destList[j];
                    if (src.Pot != pivotPot && dest.Pot != pivotPot)
                    {
                        StartCoroutine(AnimateFlySegment(src.Position, dest.Position, GetColor(c), pivotPot.transform.position));
                    }
                    else
                    {
                        StartCoroutine(AnimateFlySegment(src.Position, dest.Position, GetColor(c), null));
                    }

                    flights.Add(new FlightRecord { From = src.Position, To = dest.Position, Color = c });
                }
            }

            // Wait for parallel flights to finish
            yield return new WaitForSeconds(AnimationDuration);
        }

        // 9. Apply final target color arrays
        foreach (Pot pot in localPots)
        {
            for (int q = 0; q < 4; q++)
            {
                pot.Colors[q] = targetColors[pot][q];
            }
            pot.RefreshVisuals();
        }

        // foreach (Pot pot in localPots)
        // {
        //     bool isEmpty = true;
        //     for (int q = 0; q < 4; q++) if (pot.Colors[q] > 0) { isEmpty = false; break; }
        //     if (isEmpty && pot != pivotPot)
        //     {
        //         // Tìm tile chứa pot này, set PlacedPot = null, destroy/return pot
        //         ReleaseEmptyPot(pot);
        //     }
        // }

        // 10. Check and clear completed pots, and clear empty pots
        yield return StartCoroutine(CheckAndClearCompletedPots());

        // Check if tray is empty, refill if so
        bool trayIsEmpty = true;
        for (int i = 0; i < 3; i++)
        {
            if (tray[i].CurrentPot != null) trayIsEmpty = false;
        }
        if (trayIsEmpty)
        {
            RefillTray();
        }

        // Game Over check: no empty tiles left and there are still pots in the tray
        int emptyTilesCount = 0;
        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                if (grid[x, y].PlacedPot == null) emptyTilesCount++;
            }
        }

        bool hasPotsInTray = false;
        for (int i = 0; i < 3; i++)
        {
            if (tray[i].CurrentPot != null) hasPotsInTray = true;
        }

        UndoMgr.Push(new PlacePotCommand { Before = beforeSnap, Flights = flights });
        // RefreshUndoButtonState();

        if (hasPotsInTray && emptyTilesCount == 0)
        {
            yield return StartCoroutine(RestartGameSequence());
        }
        else
        {
            IsProcessing = false;
            RefreshUndoButtonState();
        }
    }

    private IEnumerator AnimateFlySegment(Vector3 start, Vector3 end, Color col, Vector3? transit = null)
    {
        GameObject temp = new GameObject("FlySegment");
        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        
        Texture2D tex = new Texture2D(2, 2);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        sr.color = col;
        sr.sortingOrder = 15;
        temp.transform.localScale = new Vector3(0.56f, 0.56f, 1f);

        float elapsed = 0f;
        float duration = AnimationDuration;

        if (transit.HasValue)
        {
            float halfDuration = duration * 0.5f;
            // Stage 1: start -> transit
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                t = t * (2f - t);
                temp.transform.position = Vector3.Lerp(start, transit.Value, t);
                yield return null;
            }
            // Stage 2: transit -> end
            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                t = t * (2f - t);
                temp.transform.position = Vector3.Lerp(transit.Value, end, t);
                yield return null;
            }
        }
        else
        {
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = t * (2f - t);
                temp.transform.position = Vector3.Lerp(start, end, t);
                yield return null;
            }
        }

        Destroy(temp);
    }

    private IEnumerator CheckAndClearCompletedPots()
    {
        List<Pot> completed = new List<Pot>();
        List<Pot> emptied = new List<Pot>();

        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                Pot pot = grid[x, y].PlacedPot;
                if (pot != null)
                {
                    if (pot.IsComplete()) completed.Add(pot);
                    else if (pot.IsEmpty()) emptied.Add(pot);
                }
            }
        }

        // Clear completed pots
        if (completed.Count > 0)
        {
            // Sort completed pots by PlacementId ascending (oldest disappears first)
            completed.Sort((a, b) => a.PlacementId.CompareTo(b.PlacementId));

            foreach (Pot pot in completed)
            {
                // Remove from grid references before starting animation so adjacent tiles don't interact with it
                if (pot.CurrentTile != null)
                {
                    pot.CurrentTile.PlacedPot = null;
                }
                
                // Disappear animation
                yield return StartCoroutine(pot.AnimateDisappear());
            }
        }

        // Clear empty pots instantly
        foreach (Pot pot in emptied)
        {
            if (pot.CurrentTile != null)
            {
                pot.CurrentTile.PlacedPot = null;
            }
            Destroy(pot.gameObject);
        }
    }

    private IEnumerator RestartGameSequence()
    {
        Debug.Log("Game Over! Restarting in 1.5s...");
        yield return new WaitForSeconds(1.5f);

        // Clear grid pots
        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                if (grid[x, y].PlacedPot != null)
                {
                    Destroy(grid[x, y].PlacedPot.gameObject);
                    grid[x, y].PlacedPot = null;
                }
            }
        }

        // Clear tray pots
        for (int i = 0; i < 3; i++)
        {
            if (tray[i].CurrentPot != null)
            {
                Destroy(tray[i].CurrentPot.gameObject);
                tray[i].CurrentPot = null;
            }
        }

        placementCounter = 0;
        RefillTray();
        IsProcessing = false;
        RefreshUndoButtonState();
    }

    public void Undo()
    {
        if (IsProcessing || !UndoMgr.CanUndo) return;
        StartCoroutine(UndoLastCommand());
    }

    private IEnumerator UndoLastCommand()
    {
        IsProcessing = true;
        RefreshUndoButtonState();
        var cmd = UndoMgr.Pop();

        // Tua animation bay ngược (dest -> source)
        foreach (var f in cmd.Flights)
            StartCoroutine(AnimateFlySegment(f.To, f.From, GetColor(f.Color)));

        if (cmd.Flights.Count > 0)
            yield return new WaitForSeconds(AnimationDuration);

        RestoreSnapshot(cmd.Before);
        IsProcessing = false;
        RefreshUndoButtonState();
    }
}
