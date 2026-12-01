using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Clips")]
    [SerializeField] private AudioClip plantSound;
    [SerializeField] private AudioClip rainSound;
    [SerializeField] private AudioClip burningSound;
    [SerializeField] private AudioClip fanSound;

    [Header("Volumes")]
    [Range(0f, 1f)] [SerializeField] private float plantVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float rainVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float burningVolume = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float fanVolume = 0.8f;

    [Header("Burning Fade")]
    [Tooltip("How long the burning loop takes to fade in/out when fire starts/stops.")]
    [SerializeField] private float burningFadeTime = 0.4f;

    [Header("Fan")]
    [Tooltip("How long after the last fan before the fan sound fades out.")]
    [SerializeField] private float fanTailTime = 1.0f;
    [Tooltip("How long the fan sound takes to fade out once the tail time expires.")]
    [SerializeField] private float fanFadeOutTime = 0.6f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private AudioSource oneShotSource;
    private AudioSource burningSource;
    private AudioSource fanSource;
    private AudioSource rainSource;

    private bool burningActive;
    private float burningCurrentVol;

    private float lastFanTime = -999f;
    private float fanCurrentVol;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        oneShotSource = gameObject.AddComponent<AudioSource>();
        oneShotSource.playOnAwake = false;

        burningSource = gameObject.AddComponent<AudioSource>();
        burningSource.playOnAwake = false;
        burningSource.loop = true;
        burningSource.volume = 0f;

        fanSource = gameObject.AddComponent<AudioSource>();
        fanSource.playOnAwake = false;
        fanSource.loop = true;   // loops if the 5s clip runs out while fans continue
        fanSource.volume = 0f;

        rainSource = gameObject.AddComponent<AudioSource>();
        rainSource.playOnAwake = false;
        rainSource.loop = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        UpdateBurning();
        UpdateFan();
    }

    private void UpdateBurning()
    {
        bool shouldBurn = TreeManager.Instance != null && TreeManager.Instance.FireCount > 0;

        if (shouldBurn != burningActive)
        {
            burningActive = shouldBurn;

            if (shouldBurn)
            {
                if (burningSound != null && !burningSource.isPlaying)
                {
                    burningSource.clip = burningSound;
                    burningSource.volume = 0f;
                    burningSource.Play();
                }
                if (debugLogs) Debug.Log("[Audio] Burning loop ON");
            }
            else
            {
                if (debugLogs) Debug.Log("[Audio] Burning loop OFF");
            }
        }

        float targetVol = burningActive ? burningVolume : 0f;
        float rate = burningFadeTime > 0f ? Time.deltaTime / burningFadeTime : 1f;
        burningCurrentVol = Mathf.MoveTowards(burningCurrentVol, targetVol, rate * burningVolume);
        burningSource.volume = burningCurrentVol;

        if (!burningActive && burningSource.isPlaying && burningCurrentVol <= 0.001f)
            burningSource.Stop();
    }

    private void UpdateFan()
    {
        if (!fanSource.isPlaying) return;

        bool fanning = (Time.time - lastFanTime) < fanTailTime;

        if (fanning)
        {
            // Recently fanned — hold the volume at full.
            fanCurrentVol = Mathf.MoveTowards(fanCurrentVol, fanVolume, Time.deltaTime * fanVolume);
        }
        else
        {
            // Tail expired — fade out.
            float rate = fanFadeOutTime > 0f ? Time.deltaTime / fanFadeOutTime : 1f;
            fanCurrentVol = Mathf.MoveTowards(fanCurrentVol, 0f, rate * fanVolume);
        }

        fanSource.volume = fanCurrentVol;

        if (!fanning && fanCurrentVol <= 0.001f)
        {
            fanSource.Stop();
            fanCurrentVol = 0f;
            if (debugLogs) Debug.Log("[Audio] Fan sound stopped");
        }
    }

    // --- Public API ---

    public void PlayPlant()
    {
        PlayOneShot(plantSound, plantVolume);
    }

    public void PlayRain()
    {
        if (rainSound == null)
        {
            if (debugLogs) Debug.LogWarning("[Audio] Missing rain clip.");
            return;
        }

        if (rainSource.isPlaying) return;

        rainSource.clip = rainSound;
        rainSource.volume = rainVolume;
        rainSource.Play();
    }

    public void StopRain()
    {
        if (rainSource.isPlaying)
            rainSource.Stop();
    }

    /// <summary>
    /// Play (or extend) the fan sound. If already playing, just resets the fade timer.
    /// If it stopped, starts from the beginning. Loops while fans keep coming.
    /// </summary>
    public void PlayFan()
    {
        if (fanSound == null)
        {
            if (debugLogs) Debug.LogWarning("[Audio] Missing fan clip.");
            return;
        }

        lastFanTime = Time.time;

        if (!fanSource.isPlaying)
        {
            fanSource.clip = fanSound;
            fanSource.volume = 0f;
            fanSource.time = 0f;
            fanSource.Play();
            fanCurrentVol = 0f;
            if (debugLogs) Debug.Log("[Audio] Fan sound started");
        }
        else if (debugLogs)
        {
            Debug.Log("[Audio] Fan sound extended");
        }
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            if (debugLogs) Debug.LogWarning("[Audio] Missing clip — not playing.");
            return;
        }
        oneShotSource.PlayOneShot(clip, volume);
        if (debugLogs) Debug.Log($"[Audio] Played {clip.name}");
    }

    private void Start()
    {
        if (SmokeManager.Instance != null)
            SmokeManager.Instance.OnFanAccepted += HandleFanAccepted;
    }

    private void OnDisable()
    {
        if (SmokeManager.Instance != null)
            SmokeManager.Instance.OnFanAccepted -= HandleFanAccepted;
    }

    private void HandleFanAccepted(float _)
    {
        PlayFan();
    }
}