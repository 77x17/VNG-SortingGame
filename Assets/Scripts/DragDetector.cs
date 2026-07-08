using UnityEngine;

public class DragDetector : MonoBehaviour
{
    private Pot pot;
    private Vector3 startPos;
    private bool isDragging = false;
    private BoxCollider2D col;

    private void Start()
    {
        pot = GetComponent<Pot>();
        // Add collider dynamically to detect mouse input
        col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.15f, 1.15f);
    }

    private void OnMouseDown()
    {
        // Don't drag if placed on grid, or if game is sorting, or if this pot is empty
        if (pot.CurrentTile != null || GameManager.Instance.IsProcessing || pot.IsEmpty())
            return;

        isDragging = true;
        startPos = transform.position;
        
        // Visual feedback: Scale up slightly and lift Z depth
        transform.localScale = new Vector3(1.1f, 1.1f, 1f);
        SetRenderSortingOrder(10); // Bring to front
    }

    private void OnMouseDrag()
    {
        if (!isDragging) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Vector3 mouseWorldPos = ray.GetPoint(10);
        mouseWorldPos.z = -2f; // Keep in front of grid
        transform.position = mouseWorldPos;
    }

    private void OnMouseUp()
    {
        if (!isDragging) return;
        isDragging = false;
        
        transform.localScale = Vector3.one;
        SetRenderSortingOrder(0); // Reset sorting layer

        GridTile targetTile = GameManager.Instance.GetClosestEmptyTile(transform.position, 0.8f);
        if (targetTile != null)
        {
            // Place pot on tile
            GameManager.Instance.PlacePot(pot, targetTile);
        }
        else
        {
            // Return to slot
            transform.position = startPos;
        }
    }

    private void SetRenderSortingOrder(int order)
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
        {
            r.sortingOrder = order + (r.gameObject.name.Contains("Quadrant") ? 1 : 0);
        }
    }
}
