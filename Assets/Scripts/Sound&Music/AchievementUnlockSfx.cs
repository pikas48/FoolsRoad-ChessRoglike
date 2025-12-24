using UnityEngine;

public class AchievementUnlockSfx : MonoBehaviour
{
    [Header("Unlock SFX (pick 1 or random pool)")]
    [SerializeField] private AudioClip[] unlockClips;

    [Header("Audio")]
    [SerializeField] private AudioSource source;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private bool avoidRepeats = true;

    private int _last = -1;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (source == null)
            source = GetComponent<AudioSource>();

        if (source == null)
            source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // 2D
    }

    private void OnEnable()
    {
        AchievementManager.OnAchievementUnlocked += HandleUnlocked;
    }

    private void OnDisable()
    {
        AchievementManager.OnAchievementUnlocked -= HandleUnlocked;
    }

    private void HandleUnlocked(string id)
    {
        // If you want: filter specific IDs here (optional)
        PlayRandom();
    }

    private void PlayRandom()
    {
        if (unlockClips == null || unlockClips.Length == 0) return;

        int idx = Random.Range(0, unlockClips.Length);

        if (avoidRepeats && unlockClips.Length > 1 && idx == _last)
            idx = (idx + 1) % unlockClips.Length;

        _last = idx;

        source.volume = volume;
        source.PlayOneShot(unlockClips[idx]);
    }
}
