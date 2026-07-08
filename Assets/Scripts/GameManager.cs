using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Configuration")]
    public int GridWidth = 4;
    public int GridHeight = 6;
    public float TileSpacing = 1.3f;
    public int NumColorsInPlay = 4;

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

    private void SpawnRandomPotInSlot(TraySlot slot)
    {
        GameObject potObj = new GameObject("Pot");
        potObj.transform.position = slot.transform.position;

        Pot pot = potObj.AddComponent<Pot>();
        potObj.AddComponent<DragDetector>();

        // Generate random quadrant colors, ensuring not all 4 are identical to avoid instant clear
        int[] colors = new int[4];
        bool allSame = true;
        
        int colorCount = Mathf.Clamp(NumColorsInPlay, 1, ColorPalette.Length);
        
        for (int i = 0; i < 4; i++)
        {
            colors[i] = Random.Range(1, colorCount + 1);
            if (i > 0 && colors[i] != colors[0])
            {
                allSame = false;
            }
        }

        if (allSame)
        {
            // Alter one color
            int original = colors[0];
            int altered = original;
            while (altered == original && colorCount > 1)
            {
                altered = Random.Range(1, colorCount + 1);
            }
            colors[Random.Range(0, 4)] = altered;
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

        StartCoroutine(ProcessSortingAndClearing(tile));
    }

    private struct TransferCandidate
    {
        public Pot Src;
        public Pot Dest;
        public int ColorIdx;
        public int DestCount;
        public int Distance;
        public int DestPlacementId;
    }

    private IEnumerator ProcessSortingAndClearing(GridTile pivotTile)
    {
        bool hasChanges = true;

        while (hasChanges)
        {
            hasChanges = false;
            List<TransferCandidate> candidates = new List<TransferCandidate>();

            // Find all valid transfer candidates
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    GridTile tile = grid[x, y];
                    Pot srcPot = tile.PlacedPot;
                    if (srcPot == null || srcPot.IsEmpty()) continue;

                    // Check neighbors
                    int[] dx = { 0, 0, -1, 1 };
                    int[] dy = { -1, 1, 0, 0 };

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d];
                        int ny = y + dy[d];

                        if (nx >= 0 && nx < GridWidth && ny >= 0 && ny < GridHeight)
                        {
                            Pot destPot = grid[nx, ny].PlacedPot;
                            if (destPot == null) continue;

                            // Check all active colors
                            for (int c = 1; c <= NumColorsInPlay; c++)
                            {
                                if (CanTransfer(srcPot, destPot, c))
                                {
                                    int distDest = Mathf.Abs(destPot.CurrentTile.X - pivotTile.X) + Mathf.Abs(destPot.CurrentTile.Y - pivotTile.Y);
                                    int distSrc = Mathf.Abs(srcPot.CurrentTile.X - pivotTile.X) + Mathf.Abs(srcPot.CurrentTile.Y - pivotTile.Y);

                                    // Advantage conditions:
                                    // 1. dest has more C than src
                                    // 2. counts are equal but dest is closer to pivot than src
                                    // 3. counts & distance are equal, but dest is older
                                    int countDest = destPot.GetColorCount(c);
                                    int countSrc = srcPot.GetColorCount(c);

                                    bool isAdvantageous = false;
                                    if (countDest > countSrc) isAdvantageous = true;
                                    else if (countDest == countSrc)
                                    {
                                        if (distDest < distSrc) isAdvantageous = true;
                                        else if (distDest == distSrc)
                                        {
                                            if (destPot.PlacementId < srcPot.PlacementId) isAdvantageous = true;
                                        }
                                    }

                                    if (isAdvantageous)
                                    {
                                        candidates.Add(new TransferCandidate
                                        {
                                            Src = srcPot,
                                            Dest = destPot,
                                            ColorIdx = c,
                                            DestCount = countDest,
                                            Distance = distDest,
                                            DestPlacementId = destPot.PlacementId
                                        });
                                    }
                                }
                            }
                        }
                    }
                }
            }

            if (candidates.Count > 0)
            {
                // Sort candidates to find the best transfer:
                // - Highest destination count first
                // - Smallest distance to pivot tile
                // - Oldest destination pot (smaller placement ID)
                candidates.Sort((a, b) =>
                {
                    if (a.DestCount != b.DestCount)
                        return b.DestCount.CompareTo(a.DestCount);
                    if (a.Distance != b.Distance)
                        return a.Distance.CompareTo(b.Distance);
                    return a.DestPlacementId.CompareTo(b.DestPlacementId);
                });

                TransferCandidate best = candidates[0];

                // Execute single transfer
                int srcIdx = best.Src.GetFirstColorIndex(best.ColorIdx);
                int destIdx = best.Dest.GetFirstEmptyIndex();

                if (srcIdx != -1 && destIdx != -1)
                {
                    Vector3 startPos = best.Src.GetQuadrantWorldPosition(srcIdx);
                    Vector3 endPos = best.Dest.GetQuadrantWorldPosition(destIdx);

                    // Update values
                    best.Src.Colors[srcIdx] = 0;
                    best.Dest.Colors[destIdx] = best.ColorIdx;

                    // Refresh src visual immediately so the quadrant looks empty during flight
                    best.Src.RefreshVisuals();

                    // Animate the flying segment
                    yield return StartCoroutine(AnimateFlySegment(startPos, endPos, GetColor(best.ColorIdx)));

                    // Refresh dest visual now that it has arrived
                    best.Dest.RefreshVisuals();

                    hasChanges = true;
                }
            }

            // If we did a transfer, check for completed pots immediately so they disappear before next transfers
            if (hasChanges)
            {
                yield return StartCoroutine(CheckAndClearCompletedPots());
            }
        }

        // Final check for complete pots in case any exist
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

        IsProcessing = false;
    }

    private bool CanTransfer(Pot src, Pot dest, int colorIdx)
    {
        // Source must have colorIdx, Dest must have space
        if (src.GetColorCount(colorIdx) == 0) return false;
        if (dest.GetFirstEmptyIndex() == -1) return false;

        // Dest must either already have colorIdx OR be completely empty
        return dest.GetColorCount(colorIdx) > 0 || dest.IsEmpty();
    }

    private IEnumerator AnimateFlySegment(Vector3 start, Vector3 end, Color col)
    {
        GameObject temp = new GameObject("FlySegment");
        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        
        // Retrieve sprite from Pot
        Texture2D tex = new Texture2D(2, 2);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        sr.color = col;
        temp.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        float elapsed = 0f;
        float duration = 0.22f; // Fast, punchy animation
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Smooth ease out lerp
            t = t * (2f - t); 
            temp.transform.position = Vector3.Lerp(start, end, t);
            yield return null;
        }

        Destroy(temp);
    }

    private IEnumerator CheckAndClearCompletedPots()
    {
        List<Pot> completed = new List<Pot>();
        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                Pot pot = grid[x, y].PlacedPot;
                if (pot != null && pot.IsComplete())
                {
                    completed.Add(pot);
                }
            }
        }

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
    }
}
