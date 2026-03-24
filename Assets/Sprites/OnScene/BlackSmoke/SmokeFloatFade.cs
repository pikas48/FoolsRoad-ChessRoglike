using UnityEngine;

public class SmokeFloatFade : MonoBehaviour
{
    [Header("Horizontal Movement")]
    public float moveDistance = 0.2f; // Left/right range
    public float moveSpeed = 1f;      // Movement speed

    [Header("Fade")]
    public float fadeSpeed = 1f;      // How fast it fades in/out
    public float minAlpha = 0.2f;     // Lowest opacity

    private Vector3 startPosition;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        startPosition = transform.localPosition;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // Left-right movement
        float xOffset = Mathf.Sin(Time.time * moveSpeed) * moveDistance;
        transform.localPosition = startPosition + new Vector3(xOffset, 0f, 0f);

        // Fade in and out
        float alpha = Mathf.Lerp(minAlpha, 0.5f, (Mathf.Sin(Time.time * fadeSpeed) + 1f) / 2f);
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
    }
}
