using UnityEngine;

public class SmokeDrift : MonoBehaviour
{
    [Header("Rotation")]
    public float rotationSpeed = 10f; // Degrees per second

    [Header("Horizontal Drift")]
    public float driftDistance = 0.2f; // How far left/right it moves
    public float driftSpeed = 1f;      // How fast it moves back and forth

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.localPosition;
    }

    void Update()
    {
        // Rotate slowly
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        // Left-right drifting using sine wave
        float xOffset = Mathf.Sin(Time.time * driftSpeed) * driftDistance;
        transform.localPosition = startPosition + new Vector3(xOffset, 0f, 0f);
    }
}
