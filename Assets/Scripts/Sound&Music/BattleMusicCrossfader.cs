using System.Collections;
using UnityEngine;

public class BattleMusicCrossfader : MonoBehaviour
{
    [System.Serializable]
    public struct BattleState
    {
        public bool valid;
        public int clipIndex;
        public float clipTime;
    }

    [Header("Battle Clips (size 12, order = 1..12)")]
    public AudioClip[] battleClips = new AudioClip[12];

    [Header("Timing")]
    [Min(0f)] public float gapBetweenTracks = 0f;
    [Min(0.05f)] public float crossfadeDuration = 2f;

    [Header("Audio Sources (2D, not looping)")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    // Internal multipliers for each source
    float _aMul = 0f;
    float _bMul = 0f;

    // External global multiplier (director uses this to fade battle vs shop)
    float _globalMul = 1f;

    Coroutine _routine;
    bool _running;

    // Track which clip index each source is playing (helps snapshot)
    int _aIndex = -1;
    int _bIndex = -1;
    [Header("Begin Randomization")]
    public bool randomizeStartOnBegin = true;

    // 0-based indices for 1st, 4th, 7th, 10th:
    public int[] beginStartIndices = new int[] { 0, 3, 6, 9 };


    void Awake()
    {
        EnsureSources();
        SetupSource(sourceA);
        SetupSource(sourceB);
    }

    void EnsureSources()
    {
        if (sourceA != null && sourceB != null) return;

        var sources = GetComponents<AudioSource>();
        if (sources.Length >= 2)
        {
            sourceA = sources[0];
            sourceB = sources[1];
        }
        else
        {
            if (sources.Length == 1) sourceA = sources[0];
            if (sourceA == null) sourceA = gameObject.AddComponent<AudioSource>();
            sourceB = gameObject.AddComponent<AudioSource>();
        }
    }

    void SetupSource(AudioSource s)
    {
        if (!s) return;
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0f; // 2D
    }

    // Director calls this every frame (or when values change)
    public void ApplyVolumes(float userVolume01, float baseVolume)
    {
        float v = Mathf.Clamp01(userVolume01) * Mathf.Clamp01(baseVolume) * _globalMul;
        if (sourceA) sourceA.volume = v * _aMul;
        if (sourceB) sourceB.volume = v * _bMul;
    }

    public void SetGlobalMultiplier(float m01) => _globalMul = Mathf.Clamp01(m01);
    public float GetGlobalMultiplier() => _globalMul;

    public bool IsRunning => _running;

    public void StartFromBeginning()
    {
        int startIndex = 0;

        if (randomizeStartOnBegin && beginStartIndices != null && beginStartIndices.Length > 0)
        {
            // Pick one of {0,3,6,9} (or whatever you set in inspector)
            int pick = beginStartIndices[Random.Range(0, beginStartIndices.Length)];

            // Validate against array length
            if (battleClips != null && battleClips.Length > 0)
                startIndex = Mod(pick, battleClips.Length);
        }

        StartFromState(new BattleState
        {
            valid = true,
            clipIndex = startIndex,
            clipTime = 0f
        });
    }

    public void StartFromState(BattleState state)
    {
        StopImmediate();

        if (!state.valid) return;
        if (battleClips == null || battleClips.Length == 0) return;

        state.clipIndex = Mod(state.clipIndex, battleClips.Length);

        // Start current clip on A
        PlayOn(sourceA, state.clipIndex, state.clipTime);
        _aMul = 1f;
        _bMul = 0f;

        // Stop B
        if (sourceB) sourceB.Stop();
        _bIndex = -1;

        _running = true;
        _routine = StartCoroutine(SequenceRoutine(state.clipIndex));
    }

    public BattleState CaptureState()
    {
        // Prefer whichever source is "louder"
        bool aActive = sourceA && sourceA.isPlaying && _aMul > 0.001f;
        bool bActive = sourceB && sourceB.isPlaying && _bMul > 0.001f;

        // If both active (mid-crossfade), pick the louder one
        if (aActive && bActive)
        {
            if (_aMul >= _bMul) return MakeState(_aIndex, sourceA.time);
            return MakeState(_bIndex, sourceB.time);
        }

        if (aActive) return MakeState(_aIndex, sourceA.time);
        if (bActive) return MakeState(_bIndex, sourceB.time);

        // Fallback: if something is playing but mul is ~0 (rare), still capture
        if (sourceA && sourceA.isPlaying) return MakeState(_aIndex, sourceA.time);
        if (sourceB && sourceB.isPlaying) return MakeState(_bIndex, sourceB.time);

        return new BattleState { valid = false, clipIndex = 0, clipTime = 0f };
    }

    BattleState MakeState(int idx, float time)
    {
        if (idx < 0) idx = 0;
        if (battleClips == null || battleClips.Length == 0) return new BattleState { valid = false };
        idx = Mod(idx, battleClips.Length);

        var clip = battleClips[idx];
        if (clip == null) return new BattleState { valid = false };

        // Clamp time to clip length
        time = Mathf.Clamp(time, 0f, Mathf.Max(0f, clip.length - 0.01f));

        return new BattleState { valid = true, clipIndex = idx, clipTime = time };
    }

    public void StopImmediate()
    {
        _running = false;

        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        if (sourceA) sourceA.Stop();
        if (sourceB) sourceB.Stop();

        _aMul = 0f; _bMul = 0f;
        _aIndex = -1; _bIndex = -1;
    }

    IEnumerator SequenceRoutine(int currentIndex)
    {
        AudioSource current = sourceA;
        AudioSource next = sourceB;
        bool currentIsA = true;

        while (_running)
        {
            AudioClip curClip = current.clip;
            if (curClip == null)
                yield break;

            // Start crossfade at: (clipLength + gap - crossfadeDuration)
            float lead = Mathf.Max(0f, curClip.length + gapBetweenTracks - crossfadeDuration);

            float t = 0f;
            while (t < lead && _running)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!_running) yield break;

            int nextIndex = Mod(currentIndex + 1, battleClips.Length);
            AudioClip nextClip = battleClips[nextIndex];
            if (nextClip == null)
            {
                // If missing clip, just stop sequence
                yield break;
            }

            // Start next clip silent
            PlayOn(next, nextIndex, 0f);
            SetMul(!currentIsA, 0f);

            float cf = Mathf.Max(0.05f, crossfadeDuration);
            float cft = 0f;
            while (cft < cf && _running)
            {
                cft += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(cft / cf);

                SetMul(currentIsA, 1f - a);
                SetMul(!currentIsA, a);

                yield return null;
            }
            if (!_running) yield break;

            // Finalize
            SetMul(currentIsA, 0f);
            SetMul(!currentIsA, 1f);

            current.Stop();

            // Swap roles
            (current, next) = (next, current);
            currentIsA = !currentIsA;
            currentIndex = nextIndex;
        }
    }

    void PlayOn(AudioSource src, int clipIndex, float startTime)
    {
        if (!src) return;
        if (battleClips == null || clipIndex < 0 || clipIndex >= battleClips.Length) return;

        var clip = battleClips[clipIndex];
        if (clip == null) return;

        src.clip = clip;
        src.time = Mathf.Clamp(startTime, 0f, Mathf.Max(0f, clip.length - 0.01f));
        src.Play();

        if (src == sourceA) _aIndex = clipIndex;
        if (src == sourceB) _bIndex = clipIndex;
    }

    void SetMul(bool isA, float v)
    {
        if (isA) _aMul = v;
        else _bMul = v;
    }

    int Mod(int x, int m) => (x % m + m) % m;
}
