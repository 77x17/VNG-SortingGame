using UnityEngine;

public class GridTile : MonoBehaviour
{
    public int X;
    public int Y;
    public Pot PlacedPot;

    private SpriteRenderer tileRenderer;
    private static Sprite borderSprite;

    public void Init(int x, int y)
    {
        X = x;
        Y = y;
        CreateVisuals();
    }

    private void CreateVisuals()
    {
        if (borderSprite == null)
        {
            // Create a simple outline/border texture
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            for (int px = 0; px < size; px++)
            {
                for (int py = 0; py < size; py++)
                {
                    // 2-pixel wide border
                    if (px < 2 || px >= size - 2 || py < 2 || py >= size - 2)
                    {
                        tex.SetPixel(px, py, Color.white);
                    }
                    else
                    {
                        tex.SetPixel(px, py, new Color(1f, 1f, 1f, 0.05f)); // very transparent center
                    }
                }
            }
            tex.Apply();
            borderSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        GameObject visual = new GameObject("TileVisual");
        visual.transform.SetParent(transform);
        visual.transform.localPosition = Vector3.zero;
        
        tileRenderer = visual.AddComponent<SpriteRenderer>();
        tileRenderer.sprite = borderSprite;
        tileRenderer.color = new Color(1f, 1f, 1f, 0.15f); // subtle grid lines
        tileRenderer.sortingOrder = 0; // render behind everything
        
        // Scale to matches pot background dimensions
        visual.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
    }
}
