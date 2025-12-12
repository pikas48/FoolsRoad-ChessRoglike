using UnityEngine;

public class SpriteRendererCursor : MonoBehaviour
{
    public SpriteRenderer cursorRenderer;   // reference to SpriteRenderer
    public Sprite idleSprite;
    public Sprite clickSprite;
    public Sprite dragSprite;
    private Camera cam;

    void Start()
    {
        cursorRenderer.sortingLayerName = "UI";   // Create a "UI" sorting layer in Tags & Layers
        cursorRenderer.sortingOrder = 9999;
        cam = Camera.main;
        Cursor.visible = false;
        if (idleSprite) cursorRenderer.sprite = idleSprite;
    }
    void Update()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = Mathf.Abs(cam.transform.position.z); // distance from camera
        cursorRenderer.transform.position = cam.ScreenToWorldPoint(mousePos);
        if (Input.GetMouseButtonDown(0) && clickSprite) cursorRenderer.sprite = clickSprite;
        else if (Input.GetMouseButton(0) && dragSprite) cursorRenderer.sprite = dragSprite;
        else if (Input.GetMouseButtonUp(0) && idleSprite) cursorRenderer.sprite = idleSprite;
    }
}
