using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TooltipController : MonoBehaviour
{
    [Tooltip("Drag your TooltipText UI element here")]
    public TextMeshProUGUI tooltipText;
    [Tooltip("Usually your main camera")]
    public Camera mainCamera;

    // small offset so mouse pointer doesn’t overlap text
    public Vector2 screenOffset = new Vector2(10, -10);
    [Tooltip("How far in world units your canvas is from the camera")]
    public float canvasPlaneDistance = 10f;

    void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
        tooltipText.gameObject.SetActive(false);
    }

    void Update()
    {
        // 1) pick up mouse world position
        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mouse2D = new Vector2(mouseWorld.x, mouseWorld.y);

        // 2) see if any 2D collider (i.e. piece) is under the cursor
        Collider2D hit = Physics2D.OverlapPoint(mouse2D);
        if (hit != null)
        {
            var pc = hit.GetComponentInParent<PieceController>();
            if (pc != null)
            {
                // strip "(Clone)" if present
                string name = pc.gameObject.name.Replace("(Clone)", "");
                tooltipText.text = name;

                // 3) position in world space
                Vector3 screenPos = Input.mousePosition + (Vector3)screenOffset;
                screenPos.z = canvasPlaneDistance;
                Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
                tooltipText.transform.position = new Vector3(worldPos.x, worldPos.y, tooltipText.transform.position.z);

                tooltipText.gameObject.SetActive(true);
                return;
            }
        }

        // nothing hit → hide
        tooltipText.gameObject.SetActive(false);
    }

}
