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
        cam = Camera.main;
        Cursor.visible = false; // hide OS cursor
        if (idleSprite) cursorRenderer.sprite = idleSprite;
    }

    void Update()
    {
        // Move sprite to mouse position in world space
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = Mathf.Abs(cam.transform.position.z); // distance from camera
        cursorRenderer.transform.position = cam.ScreenToWorldPoint(mousePos);

        // Change sprite based on input
        if (Input.GetMouseButtonDown(0) && clickSprite) cursorRenderer.sprite = clickSprite;
        else if (Input.GetMouseButton(0) && dragSprite) cursorRenderer.sprite = dragSprite;
        else if (Input.GetMouseButtonUp(0) && idleSprite) cursorRenderer.sprite = idleSprite;
    }
}
