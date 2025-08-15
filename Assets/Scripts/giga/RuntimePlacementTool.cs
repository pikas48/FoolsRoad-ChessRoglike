using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Drop this on a GameObject in your test scene and wire the public fields in the inspector.
// Gives a simple runtime “editor” so testers can spawn, move and delete pieces.
public class RuntimePlacementTool : MonoBehaviour
{
    public enum Side { White, Black }

    [Header("Scene Refs")] 
    public GameController game;                     // Your existing GameController
    public Transform board;                         // Optional; if null will use game.Board
    public Transform whiteRoot;                     // Parent container for white pieces
    public Transform blackRoot;                     // Parent container for black pieces
    public Camera worldCamera;                      // If null, will use Camera.main

    [Header("UI Refs")] 
    public RectTransform paletteContent;            // Panel/Content (RectTransform) for piece buttons (Scroll View Content or simple Panel)
    public Button pieceButtonPrefab;                // Simple Button with a Text or TMP_Text child
    public Toggle whiteTab;                         // Toggle to show White list
    public Toggle blackTab;                         // Toggle to show Black list
    public Toggle editModeToggle;                   // Turns placement mode on/off
    public TMP_Text hintText;                       // (Optional) shows controls help

    [Header("UI Options")]
    public bool blockPlacementOverAllUI = false;    // If true, any UI under the cursor blocks placement; if false, only the palette/toggles block

    [Header("Options")]  
    public float ghostAlpha = 0.5f;                 // Transparency of the preview ghost
    public KeyCode deleteKey = KeyCode.Delete;      // Delete key
    public KeyCode cancelKey = KeyCode.Escape;      // Cancel current ghost
    public bool allowMoveExisting = true;           // Click-drag existing pieces

    // --- runtime state ---
    public Side currentSide = Side.White;
    public GameObject currentPrefab;               // the selected prefab from the palette
    public GameObject ghost;                       // preview instance that follows the mouse
    public GameObject pickedPiece;                 // when moving an existing piece
    public Vector3 pickedOriginalPos;

    // Cache: easy accessors
    public Camera Cam => worldCamera ? worldCamera : Camera.main;
    public Transform WhiteRoot => whiteRoot ? whiteRoot : (game ? game.WhitePieces.transform : null);
    public Transform BlackRoot => blackRoot ? blackRoot : (game ? game.BlackPieces.transform : null);
    public Transform BoardRoot => board ? board : (game ? game.Board.transform : null);
    void Awake()
    {
        if (hintText)
            hintText.text = "Edit Mode: ON/OFF\nLeft Click: Place / pick up\nRight Click: Delete or cancel\nDel: Delete under cursor\nEsc: Cancel current piece";

        if (whiteTab)
            whiteTab.onValueChanged.AddListener(on => { if (on) { currentSide = Side.White; RebuildPalette(); } });
        if (blackTab)
            blackTab.onValueChanged.AddListener(on => { if (on) { currentSide = Side.Black; RebuildPalette(); } });
        if (editModeToggle)
            editModeToggle.onValueChanged.AddListener(SetEditMode);
    }
    void OnEnable()
    {
        EnsureEventSystem();
        // Default wiring fallbacks
        if (!worldCamera) worldCamera = Camera.main;
        if (!board && game) board = game.Board.transform;
        if (!whiteRoot && game) whiteRoot = game.WhitePieces.transform;
        if (!blackRoot && game) blackRoot = game.BlackPieces.transform;

        // Default tabs
        if (whiteTab && blackTab)
        {
            if (!whiteTab.isOn && !blackTab.isOn) whiteTab.isOn = true;
        }
        RebuildPalette();
        SetEditMode(editModeToggle ? editModeToggle.isOn : true);
        Debug.Log("[RPT] OnEnable complete.");
    }
    void OnDisable()
    {
        DestroyGhost();
        pickedPiece = null;
    }
    void EnsureSingleKing(Transform sideRoot)
    {
        // Remove any existing King of this side before placing the new one
        for (int i = sideRoot.childCount - 1; i >= 0; i--)
        {
            var t = sideRoot.GetChild(i);
            if (t && CleanName(t.name).Contains("King"))
                Destroy(t.gameObject);
        }
    }
    public void SetEditMode(bool on)
    {
        Debug.Log($"[RPT] Edit mode => {(on ? "ON" : "OFF")}");
        if (game) game.IsInShopPhase = on; // your SelectPiece() already early-returns in this phase
        if (!on)
        {
            DestroyGhost();
            pickedPiece = null;
        }
    }
    public void RebuildPalette()
    {
        if (!paletteContent || !pieceButtonPrefab || !game)
        {
            Debug.LogWarning("[RPT] Missing references. Palette not built.");
            return;
        }

        // Clear old
        for (int i = paletteContent.childCount - 1; i >= 0; i--)
            Destroy(paletteContent.GetChild(i).gameObject);

        List<GameObject> list = currentSide == Side.White ? game.WhitePiecePrefabs : game.BlackPrefabs;
        if (list == null)
        {
            Debug.LogWarning("[RPT] Prefab list is null on GameController.");
            return;
        }

        var seen = new HashSet<string>();
        int count = 0;
        foreach (var pf in list)
        {
            if (!pf) continue;
            string nice = CleanName(pf.name);
            if (!seen.Add(nice)) continue; // skip duplicate-named entries

            var btn = Instantiate(pieceButtonPrefab, paletteContent);

            // Label (supports either TextMeshPro or legacy Text)
            var tmp = btn.GetComponentInChildren<TMP_Text>();
            if (tmp) tmp.text = nice;
            var legacy = btn.GetComponentInChildren<Text>();
            if (legacy) legacy.text = nice;

            // Optional: set the button image to the prefab sprite if available
            var img = btn.GetComponent<Image>();
            if (img)
            {
                var sr = pf.GetComponentInChildren<SpriteRenderer>();
                if (sr)
                {
                    img.sprite = sr.sprite;
                    img.color = sr.color;      // ← add this
                    img.preserveAspect = true; // nice to have
                }
            }

            var localPf = pf; // capture for lambda
            btn.onClick.AddListener(() => BeginGhost(localPf));
            count++;
        }
        Debug.Log($"[RPT] Palette built: {count} unique buttons for {currentSide}.");
    }
    void Update()
    {
        if (editModeToggle && !editModeToggle.isOn) return; // edit mode off
        if (!Cam || !BoardRoot || !WhiteRoot || !BlackRoot) return;
        if (EventSystem.current && IsPointerBlocking())
        {
            // don’t place while mouse over UI (palette/toggles), but still allow cancel/delete hotkeys
            HandleHotkeys();
            return;
        }
        

        // Delete hotkeys always available in edit mode
        HandleHotkeys();

        // Moving existing piece
        if (allowMoveExisting && pickedPiece)
        {
            FollowMouseSnap(pickedPiece);

            if (Input.GetMouseButtonUp(0))
            {
                // Try to drop
                Vector3 target = GetSnappedWorldUnderMouse(-0.0f);
                var occupant = GetPieceOnPositionLocal(target.x, target.y);
                if (occupant == null || occupant == pickedPiece)
                {
                    pickedPiece.transform.position = new Vector3(target.x, target.y, 0f);
                }
                else
                {
                    // Invalid spot, revert
                    pickedPiece.transform.position = pickedOriginalPos;
                }
                pickedPiece = null;
            }
            return;
        }

        // Ghost follow + placement
        // Ghost follow + placement
        if (ghost)
        {
            bool valid = FollowMouseGhost();

            if (Input.GetMouseButtonDown(0))
            {
                Debug.Log($"[RPT] Click: valid={valid}, blocking={IsPointerBlocking()}");
                if (valid || Input.GetKey(KeyCode.LeftShift))   // hold Shift to bypass occupancy while testing
                    PlaceAtGhost();
                else
                    Debug.Log("[RPT] Click ignored (invalid tile)");
            }
            else if (Input.GetMouseButtonDown(1))
            {
                DestroyGhost();
            }
            return;
        }

        // No ghost and not moving something: allow picking a piece to move
        if (allowMoveExisting && Input.GetMouseButtonDown(0))
        {
            var piece = GetPieceUnderMouse();
            if (piece)
            {
                pickedPiece = piece;
                pickedOriginalPos = pickedPiece.transform.position;
                // bring to front slightly while dragging
                var p = pickedPiece.transform.position;
                pickedPiece.transform.position = new Vector3(p.x, p.y, -0.2f);
            }
        }

        // Right-click delete under cursor when no ghost
        if (Input.GetMouseButtonDown(1))
        {
            TryDeleteUnderMouse();
        }
    }
    public void BeginGhost(GameObject prefab)
    {
        if (!prefab)
        {
            Debug.LogWarning("[RPT] BeginGhost called with null prefab.");
            return;
        }
        Debug.Log($"[RPT] BeginGhost for {prefab.name}");
        currentPrefab = prefab;
        DestroyGhost();

        // Create a lightweight preview using the prefab's primary SpriteRenderer
        var sr = prefab ? prefab.GetComponentInChildren<SpriteRenderer>() : null;
        if (sr)
        {
            ghost = new GameObject($"{CleanName(prefab.name)}_ghost");
            var gsr = ghost.AddComponent<SpriteRenderer>();
            gsr.sprite = sr.sprite;
            gsr.material = sr.sharedMaterial; // keep same shader/outline/etc.
            gsr.color = new Color(sr.color.r, sr.color.g, sr.color.b, ghostAlpha);
            gsr.sortingLayerID = sr.sortingLayerID;
            gsr.sortingOrder = sr.sortingOrder + 10; // ensure on top
            ghost.transform.localScale = sr.transform.lossyScale;
        }
        else
        {
            // Fallback: spawn a disabled real instance as a ghost
            ghost = Instantiate(prefab);
            foreach (var b in ghost.GetComponentsInChildren<Behaviour>()) b.enabled = false;
            var gsr = ghost.GetComponentInChildren<SpriteRenderer>();
            if (gsr) gsr.color = new Color(1f, 1f, 1f, ghostAlpha);
        }

        FollowMouseGhost();
    }
    public void DestroyGhost()
    {
        if (ghost) Debug.Log("[RPT] DestroyGhost");
        if (ghost) Destroy(ghost);
        ghost = null;
    }
    public bool FollowMouseGhost()
    {
        if (!ghost) return false;
        if (!Cam)
        {
            Debug.LogWarning("[RPT] No camera set; cannot follow mouse.");
            return false;
        }
        Vector3 target = GetSnappedWorldUnderMouse(-0.1f);
        ghost.transform.position = target;

        bool valid = IsValidPlacement(target);
        // tint red when invalid, white when valid
        var gsr = ghost.GetComponentInChildren<SpriteRenderer>();
        if (gsr)
        {
            var baseCol = gsr.color;                 // already has your tint & alpha
            baseCol.a = ghostAlpha;
            gsr.color = valid ? baseCol : new Color(1f, 0.4f, 0.4f, ghostAlpha);
        }
        return valid;
    }
    public void PlaceAtGhost()
    {
        if (!currentPrefab || !ghost) return;

        var target = ghost.transform.position;
        if (!IsValidPlacement(target))
        {
            Debug.Log("[RPT] Invalid placement (tile occupied or out of board).");
            return;
        }

        // parent can be null → scene root
        Transform parent = currentSide == Side.White ? WhiteRoot : BlackRoot;

        try
        {
            // Keep only one King for this side (before we place the new one)
            bool isKing =
                CleanName(currentPrefab.name).IndexOf("King", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isKing) EnsureSingleKing(parent);

            var placed = Instantiate(currentPrefab, parent);
            placed.transform.position = new Vector3(target.x, target.y, 0f);

            // Tag (safe even if tags aren't defined)
            try
            {
                placed.tag = (currentSide == Side.White) ? "White" : "Black";
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[RPT] Tag not defined in Project Settings → skipping tag set: {e.Message}");
            }

            // Preserve prefab visuals (do NOT force white)
            // var sr = placed.GetComponentInChildren<SpriteRenderer>();
            // if (sr) sr.color = Color.white;

            Debug.Log($"[RPT] Placed {placed.name} at {target}.");

            // Optional: keep placing same piece, or uncomment to one-shot:
            // DestroyGhost();

            // Tell GameController to recompute any UI/state that depends on kings.
            // Uses SendMessage so it won't throw if the method doesn't exist.
            if (game) game.SendMessage("RefreshKingDrivenUI", SendMessageOptions.DontRequireReceiver);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[RPT] PlaceAtGhost exception: {ex}");
        }
    }

    public void HandleHotkeys()
    {
        if (Input.GetKeyDown(cancelKey)) DestroyGhost();
        if (Input.GetKeyDown(deleteKey)) TryDeleteUnderMouse();
    }
    public string CleanName(string n)
    {
        if (string.IsNullOrEmpty(n)) return n;
        n = n.Replace("(Clone)", "").Trim();
        int i = n.IndexOf('(');
        return (i >= 0 ? n.Substring(0, i) : n).Trim();
        }
    public void EnsureEventSystem()
    {
        if (EventSystem.current == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(go);
            Debug.Log("[RPT] Created EventSystem at runtime.");
        }

        // Make sure Canvas has a GraphicRaycaster
        var canvas = FindObjectOfType<Canvas>();
        if (canvas && !canvas.GetComponent<GraphicRaycaster>())
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    public bool IsPointerBlocking()
    {
        if (blockPlacementOverAllUI)
        {
            return EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        }

        // Only block when over our palette/toggles
        if (!EventSystem.current) return false;
        var canvas = paletteContent ? paletteContent.GetComponentInParent<Canvas>() : null;
        var gr = canvas ? canvas.GetComponent<GraphicRaycaster>() : null;
        if (!gr) return false;

        var ped = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        gr.Raycast(ped, results);
        for (int i = 0; i < results.Count; i++)
        {
            var go = results[i].gameObject;
            if (!go) continue;
            if (paletteContent && go.transform.IsChildOf(paletteContent)) return true;
            if (whiteTab && go.transform.IsChildOf(whiteTab.transform)) return true;
            if (blackTab && go.transform.IsChildOf(blackTab.transform)) return true;
            if (editModeToggle && go.transform.IsChildOf(editModeToggle.transform)) return true;
        }
        return false;
    }
    public Vector3 GetSnappedWorldUnderMouse(float z)
    {
        float planeZ = BoardRoot ? BoardRoot.position.z : 0f;
        var mp = Input.mousePosition;
        mp.z = Mathf.Abs(Cam.transform.position.z - planeZ); // distance to board plane
        var w = Cam.ScreenToWorldPoint(mp);                  // project onto that plane

        // snap using your ChessUtils
        Vector2Int coord = ChessUtils.WorldToCoord(new Vector3(w.x, w.y, planeZ));
        coord.x = Mathf.Clamp(coord.x, 0, 7);
        coord.y = Mathf.Clamp(coord.y, 0, 7);
        return ChessUtils.CoordToWorld(coord, z);
    }
    public bool IsValidPlacement(Vector3 world)
    {
        // Only allow inside the 8x8 grid and on an empty tile
        Vector2Int c = ChessUtils.WorldToCoord(world);
        if (c.x < 0 || c.x > 7 || c.y < 0 || c.y > 7) return false;
        var occupant = GetPieceOnPositionLocal(world.x, world.y);
        return occupant == null;
    }
    public GameObject GetPieceUnderMouse()
    {
        Vector3 target = GetSnappedWorldUnderMouse(0f);
        return GetPieceOnPositionLocal(target.x, target.y);
    }
    public GameObject GetPieceOnPositionLocal(float x, float y)
    {
        if (!WhiteRoot || !BlackRoot) return null;
        Vector2Int targetCoord = ChessUtils.WorldToCoord(new Vector3(x, y, 0));

        foreach (Transform t in WhiteRoot)
        {
            if (!t.gameObject.activeSelf) continue;
            if (ChessUtils.WorldToCoord(t.position) == targetCoord) return t.gameObject;
        }
        foreach (Transform t in BlackRoot)
        {
            if (!t.gameObject.activeSelf) continue;
            if (ChessUtils.WorldToCoord(t.position) == targetCoord) return t.gameObject;
        }
        return null;
    }
    public void FollowMouseSnap(GameObject go)
    {
        Vector3 target = GetSnappedWorldUnderMouse(-0.2f);
        go.transform.position = target;
    }
    public void TryDeleteUnderMouse()
    {
        var piece = GetPieceUnderMouse();
        if (!piece || (ghost && piece == ghost) || (pickedPiece && piece == pickedPiece)) return;

        bool wasKing = CleanName(piece.name).Contains("King");
        Destroy(piece);

        if (wasKing && game) game.RefreshKingDrivenUI();
    }
}
