using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicManager : MonoBehaviour
{
    [Serializable]
    public class SceneMusic
    {
        public string sceneName;
        public AudioSource audio;
    }

    public static MusicManager Instance { get; private set; }

    [SerializeField] private float maxVolume = 0.5f;
    [SerializeField] private float fadeTime = 1f;
    [SerializeField] private SceneMusic[] tracks;

    private AudioSource current;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Start everything silent and stopped
        foreach (var t in tracks)
        {
            if (t.audio == null) continue;
            t.audio.playOnAwake = false;
            t.audio.loop = true;
            t.audio.volume = 0f;
            t.audio.Stop();
        }

        SceneManager.sceneLoaded += OnSceneLoaded;

        // Handle the scene we started in
        PlayForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayForScene(scene.name);
    }

    private void PlayForScene(string sceneName)
    {
        foreach (var t in tracks)
        {
            if (t.sceneName != sceneName || t.audio == null) continue;

            // Already the active track? Leave it alone.
            if (t.audio == current) return;

            current = t.audio;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Crossfade(t.audio));
            return;
        }
        // No entry for this scene: keep whatever is playing
    }

    private IEnumerator Crossfade(AudioSource target)
    {
        // Remember where every source is right now (handles interrupted fades)
        float[] startVolumes = new float[tracks.Length];
        for (int i = 0; i < tracks.Length; i++)
            startVolumes[i] = tracks[i].audio != null ? tracks[i].audio.volume : 0f;

        if (!target.isPlaying) target.Play();

        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            for (int i = 0; i < tracks.Length; i++)
            {
                var a = tracks[i].audio;
                if (a == null) continue;

                a.volume = (a == target)
                    ? Mathf.Lerp(startVolumes[i], maxVolume, k)
                    : Mathf.Lerp(startVolumes[i], 0f, k);
            }
            yield return null;
        }

        foreach (var t in tracks)
        {
            if (t.audio == null) continue;
            if (t.audio == target) { t.audio.volume = maxVolume; }
            else { t.audio.volume = 0f; t.audio.Stop(); }
        }
    }
}