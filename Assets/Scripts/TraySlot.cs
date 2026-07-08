using UnityEngine;

public class TraySlot : MonoBehaviour
{
    public int Index;
    public Pot CurrentPot;

    private SpriteRenderer slotRenderer;
    private static Sprite slotSprite;

    public void Init(int index)
    {
        Index = index;
        CreateVisuals();
    }

    private void CreateVisuals()
    {
        if (slotSprite == null)
        {
            // A rounded-corner style or dashed border texture
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            for (int px = 0; px < size; px++)
            {
                for (int py = 0; py < size; py++)
                {
                    // Draw a dashed-like border or simple corner marks
                    bool isBorder = px < 3 || px >= size - 3 || py < 3 || py >= size - 3;
                    bool isDash = (px / 6) % 2 == 0 || (py / 6) % 2 == 0;
                    if (isBorder && isDash)
                    {
                        tex.SetPixel(px, py, Color.white);
                    }
                    else
                    {
                        tex.SetPixel(px, py, new Color(1f, 1f, 1f, 0.02f));
                    }
                }
            }
            tex.Apply();
            slotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        GameObject visual = new GameObject("SlotVisual");
        visual.transform.SetParent(transform);
        visual.transform.localPosition = Vector3.zero;

        slotRenderer = visual.AddComponent<SpriteRenderer>();
        slotRenderer.sprite = slotSprite;
        slotRenderer.color = new Color(0.8f, 0.8f, 0.8f, 0.2f); // subtle dashed slot
        slotRenderer.sortingOrder = 0; // render behind pots
        
        visual.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
    }
}
