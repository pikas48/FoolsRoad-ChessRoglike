using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>
/// Keeps a World Space UI menu the same on-screen size across different Cinemachine cams / zoom levels
/// and toggles it with Esc or a dedicated "Menu(Esc)" button. 
/// 
/// No layout groups or panels needed—everything can be positioned by hand.
/// Attach this to a GameObject in your scene (for convenience, the same GameObject as your world-space Canvas).
/// </summary>
public class WorldSpacePauseMenu : MonoBehaviour
{
    [Header("References (assign in Inspector)")]
    [Tooltip("Your existing World Space Canvas that holds the menu.")]
    public Canvas menuCanvas;

    [Tooltip("Root Transform of the menu (a RectTransform that contains your background sprite + buttons). Enable/disable this to show/hide the menu.")]
    public RectTransform menuRoot;

    [Tooltip("Transparent black Image that dims the scene. Set its color alpha to what you like.")]
    public Image sceneDimmer;

    [Tooltip("Menu background Image (your background sprite). Optional, can be null.")]
    public Image menuBackground;

    [Header("Behaviour")]
    [Tooltip("Open/Close key.")]
    public KeyCode toggleKey = KeyCode.Escape;

    [Tooltip("Pause the game when the menu is open (Time.timeScale = 0).")]
    public bool pauseOnOpen = false;

    [Tooltip("If true, the canvas will be parented under the main camera at runtime to always stay in front of it.")]
    public bool followCamera = true;

    [Tooltip("Forward distance from the camera when followCamera = true.")]
    public float distanceFromCamera = 2f;

    [Header("Size Consistency Settings")]
    [Tooltip("Baseline scale used at the reference FOV/Ortho size.")]
    public float referenceScale = 0.0015f; // tune to taste for your canvas units

    [Tooltip("Reference perspective FOV (degrees) at which referenceScale looks right.")]
    public float referenceFOV = 60f;

    [Tooltip("Reference orthographic size at which referenceScale looks right.")]
    public float referenceOrthoSize = 5f;

    [Tooltip("Optional minimum and maximum scale clamps (0 = no clamp). Useful to avoid extreme sizes.")]
    public float minScale = 0f;
    public float maxScale = 0f;

    private bool _isOpen;

    void Reset()
    {
        menuCanvas = GetComponent<Canvas>();
        if (menuCanvas == null)
        {
            Debug.LogWarning("WorldSpacePauseMenu: No Canvas found on this GameObject. Assign your world-space Canvas in the inspector.");
        }
    }

    void Awake()
    {
        if (menuCanvas == null)
        {
            Debug.LogError("WorldSpacePauseMenu: menuCanvas is not assigned.");
            enabled = false;
            return;
        }

        menuCanvas.renderMode = RenderMode.WorldSpace; // ensure world space as requested
        if (menuCanvas.worldCamera == null && Camera.main != null)
            menuCanvas.worldCamera = Camera.main; // helps with correct scaling and event raycasts

        if (sceneDimmer != null)
            sceneDimmer.raycastTarget = true; // so clicks don't hit the world behind when menu is open

        CloseMenu(); // start closed by default
        ApplyScaleNow();
    }

    void Start()
    {
        // Keep the menu in front of the active camera if desired
        if (followCamera && Camera.main != null)
        {
            var t = menuCanvas.transform;
            t.SetParent(Camera.main.transform, worldPositionStays: false);
            t.localPosition = new Vector3(0f, 0f, distanceFromCamera);
            t.localRotation = Quaternion.identity;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleMenu();
        }

        // Continuously maintain screen-size consistency as FOV/OrthoSize changes
        ApplyScaleNow();
    }

    /// <summary>
    /// Called by your "Menu(Esc)" button OnClick as well.
    /// </summary>
    public void ToggleMenu()
    {
        if (_isOpen) CloseMenu(); else OpenMenu();
    }

    public void OpenMenu()
    {
        _isOpen = true;
        if (menuRoot != null) menuRoot.gameObject.SetActive(true);
        if (sceneDimmer != null) sceneDimmer.gameObject.SetActive(true);

        if (pauseOnOpen)
        {
            Time.timeScale = 0f;
        }
    }

    public void CloseMenu()
    {
        _isOpen = false;
        if (menuRoot != null) menuRoot.gameObject.SetActive(false);
        if (sceneDimmer != null) sceneDimmer.gameObject.SetActive(false);

        if (pauseOnOpen)
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Ensures the world-space canvas appears the same on-screen size regardless of camera FOV/orthographic size.
    /// Works with Cinemachine since it ultimately drives Camera.main.
    /// </summary>
    private void ApplyScaleNow()
    {
        Camera cam = menuCanvas != null ? (menuCanvas.worldCamera ?? Camera.main) : Camera.main;
        if (cam == null) return;

        float scaleFactor;
        if (cam.orthographic)
        {
            // Ortho: apparent size scales with orthographicSize, so invert relative to a reference size
            float ortho = Mathf.Max(0.0001f, cam.orthographicSize);
            scaleFactor = referenceOrthoSize / ortho;
        }
        else
        {
            // Perspective: apparent height ~ tan(FOV/2); invert relative to a reference FOV
            float refTan = Mathf.Tan(0.5f * referenceFOV * Mathf.Deg2Rad);
            float curTan = Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad);
            curTan = Mathf.Max(0.0001f, curTan);
            scaleFactor = refTan / curTan;
        }

        float finalScale = referenceScale * scaleFactor;
        if (minScale > 0f) finalScale = Mathf.Max(minScale, finalScale);
        if (maxScale > 0f) finalScale = Mathf.Min(maxScale, finalScale);

        // Uniform scale so the canvas keeps proportion
        menuCanvas.transform.localScale = Vector3.one * finalScale;
    }
}
