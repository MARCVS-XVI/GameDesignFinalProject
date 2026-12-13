using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class HitEffects : MonoBehaviour
{
    [Header("General")]
    [Tooltip("Where on the Knight effects appear, relative to his pivot.")]
    public Vector3 effectOffset = new Vector3(0f, 1.2f, 0f);
    
    [Tooltip("Optional. Leave empty to use the built-in Sprites/Default shader.")]
    public Material particleMaterial;

    [Header("Damage (blood)")]
    public int bloodParticles = 25;
    public Color bloodColorA = new Color(0.55f, 0f, 0f);
    public Color bloodColorB = new Color(0.9f, 0.05f, 0.05f);

    [Header("Damage screen flash (optional)")]
    [Tooltip("A full-screen red UI Image on your Canvas. Leave empty to skip.")]
    public Image damageFlash;
    public float flashAlpha = 0.35f;
    public float flashFadeTime = 0.35f;

    [Header("Heal (green +)")]
    public int plusCount = 4;
    public Color healColor = new Color(0.2f, 1f, 0.3f);
    public float plusSize = 6f;
    public float plusRiseSpeed = 1.2f;
    public float plusLifetime = 1.1f;
    public int sparkleParticles = 15;

    [Header("Sound Effects")]
    [Tooltip("One of these is picked at random each time the player takes damage.")]
    public AudioClip[] damageSounds;
    [Tooltip("One of these is picked at random each time the player heals.")]
    public AudioClip[] healSounds;
    [Range(0f, 1f)] public float damageVolume = 0.8f;
    [Range(0f, 1f)] public float healVolume = 0.6f;
    [Tooltip("Random pitch range so repeated sounds don't feel identical. Set both to 1 for no variation.")]
    public float minPitch = 0.95f;
    public float maxPitch = 1.05f;

    private Material mat;
    private ParticleSystem blood;
    private ParticleSystem sparkles;
    private Coroutine flashRoutine;
    private AudioSource sfxSource;

    private void Awake()
    {
        mat = particleMaterial;

        if (mat == null)
        {
            // always included in builds, so it won't turn pink in the web build
            Shader s = Shader.Find("Sprites/Default");
            if (s != null) mat = new Material(s);
        }

        // dedicated audio source for hit sounds, so it never fights with other audio
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;   // 2D sound, same volume no matter where the camera is

        blood = BuildSystem(
            "BloodFX",
            bloodColorA, bloodColorB,
            new Vector2(2f, 5f),      // speed
            new Vector2(0.08f, 0.22f),// size
            new Vector2(0.5f, 0.9f),  // lifetime
            2f,                       // gravity (falls down)
            0.2f                      // spawn radius
        );

        sparkles = BuildSystem(
            "HealSparkleFX",
            healColor, new Color(0.7f, 1f, 0.7f),
            new Vector2(0.3f, 1f),
            new Vector2(0.06f, 0.14f),
            new Vector2(0.7f, 1.2f),
            -0.25f,                   // negative gravity (floats up)
            0.5f
        );
    }

    private ParticleSystem BuildSystem(
        string objName, Color colorA, Color colorB,
        Vector2 speed, Vector2 size, Vector2 life,
        float gravity, float radius)
    {
        GameObject go = new GameObject(objName);
        go.SetActive(false);   // stops it auto-playing while we configure it
        go.transform.SetParent(transform, false);
        go.transform.localPosition = effectOffset;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.useUnscaledTime = true;   // still plays if the gear screen paused the game
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.enabled = false;   // we only Emit() on demand

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        // fade out toward the end of each particle's life
        var col = ps.colorOverLifetime;
        col.enabled = true;

        Gradient fade = new Gradient();
        fade.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = fade;

        ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
        if (mat != null) rend.material = mat;

        go.SetActive(true);
        ps.Play();

        return ps;
    }

    // ---------- Sound ----------

    // Picks a random clip from the array and plays it once
    private void PlayRandomSound(AudioClip[] clips, float volume)
    {
        if (sfxSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clip == null)
            return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, volume);
    }

    // ---------- Damage ----------

    public void PlayDamage()
    {
        if (blood != null) blood.Emit(bloodParticles);

        PlayRandomSound(damageSounds, damageVolume);

        if (damageFlash != null)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }
    }

    private IEnumerator FlashRoutine()
    {
        Color c = damageFlash.color;
        c.a = flashAlpha;
        damageFlash.color = c;

        float t = 0f;

        while (t < flashFadeTime)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(flashAlpha, 0f, t / flashFadeTime);
            damageFlash.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlash.color = c;
    }

    // ---------- Heal ----------

    public void PlayHeal()
    {
        if (sparkles != null) sparkles.Emit(sparkleParticles);

        PlayRandomSound(healSounds, healVolume);

        for (int i = 0; i < plusCount; i++)
        {
            StartCoroutine(PlusRoutine(i * 0.12f));
        }
    }

    private IEnumerator PlusRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        GameObject go = new GameObject("HealPlus");
        go.transform.position = transform.position + effectOffset + new Vector3(
            Random.Range(-0.5f, 0.5f),
            Random.Range(0f, 0.4f),
            Random.Range(-0.5f, 0.5f)
        );

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "+";
        tmp.fontSize = plusSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = healColor;

        float t = 0f;

        while (t < plusLifetime)
        {
            t += Time.unscaledDeltaTime;

            go.transform.position += Vector3.up * plusRiseSpeed * Time.unscaledDeltaTime;

            // always face the camera
            if (Camera.main != null)
                go.transform.rotation = Camera.main.transform.rotation;

            float k = t / plusLifetime;
            Color c = healColor;
            c.a = 1f - k * k;       // stays solid, then fades quickly at the end
            tmp.color = c;

            yield return null;
        }

        Destroy(go);
    }
}