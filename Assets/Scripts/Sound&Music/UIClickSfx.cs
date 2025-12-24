using UnityEngine;

public class UIClickSfx : MonoBehaviour
{
    public static UIClickSfx Instance { get; private set; }

    [Header("uGUI Click Clips")]
    [SerializeField] private AudioClip[] uGuiClips;

    [Header("IMGUI Click Clips")]
    [SerializeField] private AudioClip[] imguiClips;

    [Header("Audio")]
    [SerializeField] private AudioSource source;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private bool avoidRepeats = true;
    [Header("Empty Click Clips")]
    [SerializeField] private AudioClip[] emptyClickClips;
     [Header("NextBattleButton Clips (special)")]
    [SerializeField] private AudioClip[] nextBattleClips;
    private int _lastNextBattle = -1;

    private int _lastUGui = -1;
    private int _lastImgui = -1;
    private int _lastEmpty = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (source == null) source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // 2D UI sound
    }

    // ===== uGUI =====
    public void PlayUGui()
    {
        PlayFromPool(uGuiClips, ref _lastUGui);
    }

    // ===== IMGUI =====
    public void PlayImgui()
    {
        PlayFromPool(imguiClips, ref _lastImgui);
    }
    // ===== Empty Click =====
    public void PlayEmpty()
    {
        PlayFromPool(emptyClickClips, ref _lastEmpty);
    }
    public void PlayNextBattle() => PlayFromPool(nextBattleClips, ref _lastNextBattle);
    
    private void PlayFromPool(AudioClip[] pool, ref int lastIndex)
    {
        if (pool == null || pool.Length == 0) return;

        int idx = Random.Range(0, pool.Length);

        if (avoidRepeats && pool.Length > 1 && idx == lastIndex)
            idx = (idx + 1) % pool.Length;

        lastIndex = idx;

        source.volume = volume;
        source.PlayOneShot(pool[idx]);
    }
}
