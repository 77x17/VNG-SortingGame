using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pot : MonoBehaviour
{
    public int[] Colors = new int[4]; // 0 = Empty, 1..N = Color index
    public int PlacementId = 0;
    public GridTile CurrentTile;
    public TraySlot CurrentSlot;

    private SpriteRenderer bgRenderer;
    private SpriteRenderer[] quadrantRenderers = new SpriteRenderer[4];
    private static Sprite whiteSprite;

    // Position offsets for the 4 quadrants (TL, TR, BR, BL)
    private static readonly Vector3[] quadrantOffsets = new Vector3[]
    {
        new Vector3(-0.28f, 0.28f, -0.1f),  // Top-Left
        new Vector3(0.28f, 0.28f, -0.1f),   // Top-Right
        new Vector3(0.28f, -0.28f, -0.1f),  // Bottom-Right
        new Vector3(-0.28f, -0.28f, -0.1f)  // Bottom-Left
    };

    public void Init(int[] initialColors)
    {
        for (int i = 0; i < 4; i++)
        {
            Colors[i] = initialColors[i];
        }
        CreateVisuals();
        RefreshVisuals();
    }

    private void CreateVisuals()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = new Texture2D(2, 2);
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f); // Set to 2f pixelsPerUnit so size is exactly 1x1 unit
        }

        // Create Background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(transform);
        bgObj.transform.localPosition = Vector3.zero;
        bgRenderer = bgObj.AddComponent<SpriteRenderer>();
        bgRenderer.sprite = whiteSprite;
        bgRenderer.color = new Color(0.15f, 0.15f, 0.15f, 1f); // Dark background
        bgRenderer.sortingOrder = 1;
        bgObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

        // Create Quadrants
        for (int i = 0; i < 4; i++)
        {
            GameObject quadObj = new GameObject($"Quadrant_{i}");
            quadObj.transform.SetParent(transform);
            quadObj.transform.localPosition = quadrantOffsets[i];
            quadrantRenderers[i] = quadObj.AddComponent<SpriteRenderer>();
            quadrantRenderers[i].sprite = whiteSprite;
            quadrantRenderers[i].sortingOrder = 2;
            quadObj.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
        }
    }

    public void RefreshVisuals()
    {
        if (GameManager.Instance == null) return;

        for (int i = 0; i < 4; i++)
        {
            int colorIdx = Colors[i];
            if (colorIdx == 0)
            {
                // Semi-transparent gray for empty slot
                quadrantRenderers[i].color = new Color(0.25f, 0.25f, 0.25f, 0.3f);
            }
            else
            {
                quadrantRenderers[i].color = GameManager.Instance.GetColor(colorIdx);
            }
        }
    }

    public int GetColorCount(int colorIdx)
    {
        int count = 0;
        for (int i = 0; i < 4; i++)
        {
            if (Colors[i] == colorIdx) count++;
        }
        return count;
    }

    public bool IsEmpty()
    {
        for (int i = 0; i < 4; i++)
        {
            if (Colors[i] != 0) return false;
        }
        return true;
    }

    public bool IsComplete()
    {
        int firstColor = Colors[0];
        if (firstColor == 0) return false;
        for (int i = 1; i < 4; i++)
        {
            if (Colors[i] != firstColor) return false;
        }
        return true;
    }

    public int GetFirstColorIndex(int colorIdx)
    {
        for (int i = 0; i < 4; i++)
        {
            if (Colors[i] == colorIdx) return i;
        }
        return -1;
    }

    public int GetFirstEmptyIndex()
    {
        for (int i = 0; i < 4; i++)
        {
            if (Colors[i] == 0) return i;
        }
        return -1;
    }

    public Vector3 GetQuadrantWorldPosition(int index)
    {
        return transform.TransformPoint(quadrantOffsets[index]);
    }

    // Animation to clear/disappear
    public IEnumerator AnimateDisappear()
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
