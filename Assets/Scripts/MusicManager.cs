using UnityEngine;

public class MusicManager : MonoBehaviour
{
    [Header("Timeline")]
    [SerializeField] private TimelineController timeline;

    [Header("Music Tracks (Stage 1 to Stage 5)")]
    [SerializeField] private AudioClip[] musicTracks = new AudioClip[5];

    [Header("Crossfade")]
    [SerializeField] private float crossfadeDuration = 10f;

    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 1f;

    // each track gets its own AudioSource so we can fade between them.
    private AudioSource[] musicSources;

    // keeps track of which stage's music should currently be playing.
    private int currentIndex = -1;

    private void Awake()
    {
        // set up an AudioSource for each of the five stages.
        musicSources = new AudioSource[5];

        for (int i = 0; i < musicSources.Length; i++)
        {
            musicSources[i] = gameObject.AddComponent<AudioSource>();
            musicSources[i].playOnAwake = false;
            musicSources[i].loop = true;
            musicSources[i].volume = 0f;
        }
    }

    private void Start()
    {
        // we need the timeline to know when the player reaches another stage.
        if (timeline == null)
        {
            Debug.LogWarning("MusicManager: No TimelineController assigned.");
            return;
        }

        // listen for changes to the timeline.
        timeline.OnValueChanged += HandleTimelineChanged;

        // start all five tracks at once. tracks that aren't active stay muted.
        for (int i = 0; i < musicTracks.Length; i++)
        {
            if (musicTracks[i] == null)
            {
                Debug.LogWarning($"MusicManager: Stage {i + 1} has no music track assigned.");
                continue;
            }

            musicSources[i].clip = musicTracks[i];
            musicSources[i].Play();
        }

        // set the starting music based on the timeline's current value.
        HandleTimelineChanged(timeline.Value);
    }

    private void OnDestroy()
    {
        // stop listening when this object is destroyed.
        if (timeline != null)
            timeline.OnValueChanged -= HandleTimelineChanged;
    }

    private void HandleTimelineChanged(float value)
    {
        // use the same stage calculation as BackgroundSwapper.
        // this keeps the music and background changes in sync.
        int nextIndex = Mathf.Clamp(
            Mathf.FloorToInt((1f - Mathf.Clamp01(value)) * 5),
            0,
            4
        );

        // no need to change anything if we're already on this stage.
        if (nextIndex == currentIndex)
            return;

        currentIndex = nextIndex;
    }

    private void Update()
    {
        // wait until we've received the starting stage from the timeline.
        if (currentIndex < 0)
            return;

        // fade the current track in and the other tracks out.
        for (int i = 0; i < musicSources.Length; i++)
        {
            float targetVolume = i == currentIndex ? musicVolume : 0f;

            // calculate how quickly the volume should change.
            float fadeSpeed = crossfadeDuration > 0f
                ? musicVolume / crossfadeDuration
                : musicVolume;

            musicSources[i].volume = Mathf.MoveTowards(
                musicSources[i].volume,
                targetVolume,
                fadeSpeed * Time.deltaTime
            );
        }
    }
}
