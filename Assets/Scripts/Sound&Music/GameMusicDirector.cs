using System.Collections;
using UnityEngine;

public class GameMusicDirector : MonoBehaviour
{
    [Header("References")]
    public BattleMusicCrossfader battle;
    public SeamlessShopLooper shopLooper;

    [Header("Shop Clip")]
    public AudioClip shopLoop;

    [Header("Shared Volume (GameMenuOverlay pref)")]
    public string musicVolumePrefKey = "opt_music_vol";
    [Range(0f, 1f)] public float baseMusicVolume = 1f;

    [Header("Lose Music")]
    public AudioSource loseSource;
    public AudioClip loseClip;
    public bool loseLoops = true;
    [Min(0.05f)] public float toLoseCrossfade = 1.0f;
    float _loseMul = 0f;



    [Header("Mode Crossfades")]
    [Min(0.05f)] public float toShopCrossfade = 1.0f;
    [Min(0.05f)] public float toBattleCrossfade = 1.0f;

    Coroutine _modeRoutine;

    BattleMusicCrossfader.BattleState _resumeState;
    bool _resumeStateValid;

    // If true, leaving shop should start battle from beginning (Continue flow)
    bool _continueFlow;
    bool _battleEverStarted;

    void Awake()
    {
        if (loseSource != null)
        {
            loseSource.playOnAwake = false;
            loseSource.spatialBlend = 0f; // 2D
            loseSource.loop = loseLoops;
        }
    }
    void Update()
    {
        float user = Mathf.Clamp01(PlayerPrefs.GetFloat(musicVolumePrefKey, 1f));

        // Battle volumes
        if (battle != null)
            battle.ApplyVolumes(user, baseMusicVolume);

        // Shop volumes (seamless looper)
        if (shopLooper != null)
            shopLooper.ApplyVolumes(user, baseMusicVolume);
            
        // Lose volume
        if (loseSource != null)
        {
            loseSource.volume = user * baseMusicVolume * _loseMul;
        }
    }

    // ---- Public API you call from OpeningSequenceController ----

    // Called when player clicks Start Battle after selecting class
    public void StartBattleFromBeginning()
    {
        if (_battleEverStarted)
        return;

        _battleEverStarted = true;
    
        _continueFlow = false;
        _resumeStateValid = false;
        SwitchToBattle(resume: false);
    }

    // Called when player hits Continue (go straight to shop)
    public void StartShopFromContinue()
    {
        _continueFlow = true;
        _resumeStateValid = false;

        // Go to shop music immediately (fade in)
        SwitchToShop(captureBattleForResume: false);
    }

    // Called when battle ends and you go to shop (WIN button)
    public void EnterShopFromBattle()
    {
        // Capture battle so we can resume on leaving shop
        SwitchToShop(captureBattleForResume: true);
    }

    // Called when leaving shop ("Next Battle")
    public void LeaveShopToNextBattle()
    {
        // If Continue flow, restart battle from 1
        bool resume = !_continueFlow && _resumeStateValid;
        SwitchToBattle(resume);
    }

    // ---- Internals ----

    void SwitchToShop(bool captureBattleForResume)
    {
        if (_modeRoutine != null) StopCoroutine(_modeRoutine);
        _modeRoutine = StartCoroutine(ToShopRoutine(captureBattleForResume));
    }
    public void EnterLose()
    {
        if (_modeRoutine != null) StopCoroutine(_modeRoutine);
        _modeRoutine = StartCoroutine(ToLoseRoutine());
    }

    void SwitchToBattle(bool resume)
    {
        if (_modeRoutine != null) StopCoroutine(_modeRoutine);
        _modeRoutine = StartCoroutine(ToBattleRoutine(resume));
    }
    public void ResetBattlePlaylistForNewRun()
    {
        _battleEverStarted = false;
    }
    IEnumerator ToLoseRoutine()
    {
        // Start lose music silent
        if (loseSource != null && loseClip != null)
        {
            loseSource.clip = loseClip;
            loseSource.loop = loseLoops;
            loseSource.time = 0f;
            if (!loseSource.isPlaying) loseSource.Play();
        }

        float dur = Mathf.Max(0.05f, toLoseCrossfade);
        float t = 0f;

        float battleStart = battle ? battle.GetGlobalMultiplier() : 0f;
        float shopStart = shopLooper ? shopLooper.GetGlobalMultiplier() : 0f;
        float loseStart = _loseMul;

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);

            // Battle + Shop fade out
            if (battle != null) battle.SetGlobalMultiplier(Mathf.Lerp(battleStart, 0f, a));
            if (shopLooper != null) shopLooper.SetGlobalMultiplier(Mathf.Lerp(shopStart, 0f, a));

            // Lose fades in
            _loseMul = Mathf.Lerp(loseStart, 1f, a);

            yield return null;
        }

        if (battle != null) battle.SetGlobalMultiplier(0f);
        if (shopLooper != null) shopLooper.SetGlobalMultiplier(0f);
        _loseMul = 1f;

        // Stop other modes after fade
        if (battle != null) battle.StopImmediate();
        if (shopLooper != null) shopLooper.StopImmediate();

        _modeRoutine = null;
    }
    IEnumerator ToShopRoutine(bool captureBattleForResume)
    {
        if (battle != null && captureBattleForResume)
        {
            _resumeState = battle.CaptureState();
            _resumeStateValid = _resumeState.valid;
        }

        if (shopLooper != null)
        {
            if (shopLoop != null) shopLooper.clip = shopLoop;

            // Start it if not running
            shopLooper.Play();
        }

        float dur = Mathf.Max(0.05f, toShopCrossfade);
        float t = 0f;

        float battleStart = battle ? battle.GetGlobalMultiplier() : 0f;
        float shopStart = shopLooper ? shopLooper.GetGlobalMultiplier() : 0f;

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);

            // battle -> 0, shop -> 1
            if (battle != null) battle.SetGlobalMultiplier(Mathf.Lerp(battleStart, 0f, a));
            if (shopLooper != null) shopLooper.SetGlobalMultiplier(Mathf.Lerp(shopStart, 1f, a));

            yield return null;
        }

        if (battle != null) battle.SetGlobalMultiplier(0f);
        if (shopLooper != null) shopLooper.SetGlobalMultiplier(1f);

        // Stop battle sources after fade (keeps resume state stored in director)
        if (battle != null) battle.StopImmediate();

        _modeRoutine = null;
    }

    IEnumerator ToBattleRoutine(bool resume)
    {
        _battleEverStarted = true;
        // Start battle silent
        if (battle != null)
        {
            battle.SetGlobalMultiplier(0f);

            if (resume)
                battle.StartFromState(_resumeState);
            else
                battle.StartFromBeginning();
        }

        float dur = Mathf.Max(0.05f, toBattleCrossfade);
        float t = 0f;

        float shopStart = shopLooper ? shopLooper.GetGlobalMultiplier() : 0f;

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);

            // shop -> 0, battle -> 1
            if (shopLooper != null) shopLooper.SetGlobalMultiplier(Mathf.Lerp(shopStart, 0f, a));
            if (battle != null) battle.SetGlobalMultiplier(a);

            yield return null;
        }

        if (shopLooper != null) shopLooper.SetGlobalMultiplier(0f);
        if (battle != null) battle.SetGlobalMultiplier(1f);

        // Stop shop after fade
        if (shopLooper != null) shopLooper.StopImmediate();

        // Once we've left shop, Continue flow should no longer force restart next time
        // (but your design says Continue always starts shop first; leaving it starts battle from 1 once)
        _continueFlow = false;
        _resumeStateValid = false;

        _modeRoutine = null;
    }
}
