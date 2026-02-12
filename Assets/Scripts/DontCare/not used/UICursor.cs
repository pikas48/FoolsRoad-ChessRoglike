using UnityEngine;
using UnityEngine.UI;

public class UICursor : MonoBehaviour
{
    [Header("UI Image used as cursor")]
    public Image cursorImage;

    public Sprite idleSprite;
    public Sprite clickSprite;
    public Sprite dragSprite;

    void Start()
    {
        Cursor.visible = false;
        if (idleSprite) cursorImage.sprite = idleSprite;

        // keep it from blocking UI clicks if needed
        cursorImage.raycastTarget = false;
    }

    void Update()
    {
        cursorImage.rectTransform.position = Input.mousePosition;

        if (Input.GetMouseButtonDown(0) && clickSprite) cursorImage.sprite = clickSprite;
        else if (Input.GetMouseButton(0) && dragSprite) cursorImage.sprite = dragSprite;
        else if (Input.GetMouseButtonUp(0) && idleSprite) cursorImage.sprite = idleSprite;
    }
}
