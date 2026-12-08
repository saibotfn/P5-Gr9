using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

// Runs the storm:
// - the sun, sky, ambient light and clouds get darker and fog rolls in
// - the wind picks up (through the WindController, so trees and wind sound match)
// - thunder rumbles in the distance and moves around the player
// - a big lightning strike lights up the landscape, followed by a loud crack
// - the glowing creature speeds up and later flies into the clouds
//
// Start it with a StormTrigger zone on the chair's path.
// In the editor you can test with T (storm), L (lightning), C (creature) and Y (end storm).
public class StormManager : MonoBehaviour
{
    [Header("Scene References")]
    public Light sunLight;

    [Tooltip("Handles the wind sway AND the wind sound. Put the WindAudio source in its Wind Audio slot.")]
    [SerializeField] private WindController windController;

    [Tooltip("The parent of the cloud particle systems (StormClouds). They get darker with the storm and light up with lightning.")]
    public Transform stormClouds;

    [Tooltip("The glowing creature. It speeds up when the storm starts and flies into the clouds later.")]
    public Aben creature;

    [Tooltip("Optional. Only used to send the thunder to the same Audio Mixer Group as this source.")]
    public AudioSource thunderAudio;

    [Header("Storm Atmosphere")]
    [Min(0.1f)] public float transitionDuration = 8f;
    [Range(0f, 1f)] public float stormLightMultiplier = 0.35f;
    public Color stormSunColor = new Color(0.70f, 0.76f, 0.88f);
    [Range(0f, 1f)] public float stormAmbientMultiplier = 0.4f;
    [Range(0f, 1f)] public float stormSkyMultiplier = 0.35f;
    [Range(0f, 1f)] public float stormCloudBrightness = 0.45f;
    public Color stormFogColor = new Color(0.20f, 0.25f, 0.32f);
    [Min(0f)] public float stormFogDensity = 0.006f;

    [Header("Wind")]
    [Range(0f, 1f)] public float stormWindStrength = 1f;
    [Range(0f, 1f)] public float stormGustAmount = 0.6f;

    [Header("Thunder")]
    [Tooltip("Loud, close thunder cracks.")]
    [FormerlySerializedAs("thunderClips")]
    public AudioClip[] closeThunderClips;

    [Tooltip("Optional deep, far-away rumbles. If empty, the close clips are played deeper and muffled instead.")]
    public AudioClip[] distantRumbleClips;

    [Range(0f, 1f)] public float thunderVolume = 1f;
    [Min(0f)] public float firstRumbleDelay = 2f;
    [Min(1f)] public float minimumThunderInterval = 6f;
    [Min(1f)] public float maximumThunderInterval = 12f;

    [Tooltip("How far (in degrees) a rumble travels around the player while it plays.")]
    public float thunderSweepDegrees = 90f;

    [Header("Lightning")]
    public bool enableLightningFlashes = true;
    public Color lightningColor = new Color(0.85f, 0.9f, 1f);

    [Tooltip("How bright a full flash is compared to normal daylight. Lower it if the flashes feel too strong in the headset.")]
    [Range(0f, 3f)] public float lightningBrightness = 1.2f;

    [Header("Story Timing")]
    [Tooltip("Seconds after the storm starts until the big lightning strike. -1 = only from a trigger zone. Until then there's only distant thunder.")]
    public float bigLightningTime = 14f;

    [Tooltip("Seconds after the storm starts until the creature flies into the clouds. -1 = only from a trigger zone.")]
    public float creatureEscapeTime = 18f;

    [Header("Testing in the editor: T = storm, L = lightning, C = creature, Y = end")]
    public bool enableKeyboardTesting = true;

    static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    const int ThunderVoiceCount = 4;
    const float ThunderDistance = 40f;

    // Storm state
    bool stormActive;     // between BeginStorm and EndStorm
    bool sceneChanged;    // true while we've changed the lighting, fog etc.
    float stormLevel;     // 0 = clear, 1 = full storm
    float stormTarget;
    float flashAmount;    // current lightning brightness, 0..1
    bool bigStrikeDone;

    Coroutine thunderRoutine;
    Coroutine storyRoutine;
    Coroutine flashRoutine;

    // The scene as it was before the storm
    float origSunIntensity;
    Color origSunColor;
    bool origFogEnabled;
    FogMode origFogMode;
    Color origFogColor;
    float origFogDensity;
    float fogStartDensity;
    SphericalHarmonicsL2 origAmbient;
    Material origSkybox;
    Material skyboxCopy;
    float origSkyExposure;
    float origWindStrength;
    float origGustAmount;

    class CloudMaterial
    {
        public Renderer renderer;
        public Material original;
        public Material copy;
        public int colorId;
        public Color color;
    }

    readonly List<CloudMaterial> clouds = new List<CloudMaterial>();

    // Thunder sounds (3D, so you can hear where they come from)
    AudioSource[] thunderVoices;
    AudioLowPassFilter[] thunderFilters;
    Coroutine[] thunderSweeps;
    int nextVoice;
    Transform listener;

    void Awake()
    {
        CreateThunderVoices();
    }

    void Update()
    {
        HandleKeyboard();

        if (!sceneChanged)
            return;

        stormLevel = Mathf.MoveTowards(stormLevel, stormTarget, Time.deltaTime / transitionDuration);
        ApplyAtmosphere(Mathf.SmoothStep(0f, 1f, stormLevel), flashAmount);

        // The storm has fully cleared again
        if (!stormActive && stormLevel <= 0f && flashAmount <= 0f)
        {
            RestoreScene();
            Debug.Log("Storm ended!");
        }
    }

    void HandleKeyboard()
    {
        if (!enableKeyboardTesting)
            return;

        // Uses Unity's NEW Input System. There's no keyboard on the Quest, so this does nothing there.
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.tKey.wasPressedThisFrame) BeginStorm();
        if (keyboard.lKey.wasPressedThisFrame) BigLightningStrike();
        if (keyboard.cKey.wasPressedThisFrame) CreatureFliesIntoClouds();
        if (keyboard.yKey.wasPressedThisFrame) EndStorm();
    }

    // =====================================
    // PUBLIC CONTROLS (used by StormTrigger)
    // =====================================

    public void BeginStorm()
    {
        if (stormActive)
            return;

        if (!sceneChanged)
            SaveOriginals();

        sceneChanged = true;
        stormActive = true;
        stormTarget = 1f;
        bigStrikeDone = false;

        RenderSettings.fog = true;

        StopRoutine(ref thunderRoutine);
        StopRoutine(ref storyRoutine);
        thunderRoutine = StartCoroutine(ThunderLoop());
        storyRoutine = StartCoroutine(StoryTimeline());

        if (creature != null)
            creature.StartFleeing();

        Debug.Log("Storm started!");
    }

    public void EndStorm()
    {
        if (!stormActive)
            return;

        stormActive = false;
        stormTarget = 0f;

        StopRoutine(ref thunderRoutine);
        StopRoutine(ref storyRoutine);
        StopRoutine(ref flashRoutine);
        flashAmount = 0f;

        Debug.Log("Storm ending!");
    }

    public void BigLightningStrike()
    {
        if (!stormActive)
            return;

        bigStrikeDone = true;
        StartCoroutine(BigStrike());
    }

    public void CreatureFliesIntoClouds()
    {
        if (creature != null)
            creature.FlyIntoClouds();
    }

    // =====================================
    // STORY
    // =====================================

    IEnumerator StoryTimeline()
    {
        float time = 0f;
        bool creatureSent = false;

        while (true)
        {
            time += Time.deltaTime;

            if (!bigStrikeDone && bigLightningTime >= 0f && time >= bigLightningTime)
                BigLightningStrike();

            if (!creatureSent && creatureEscapeTime >= 0f && time >= creatureEscapeTime)
            {
                creatureSent = true;
                CreatureFliesIntoClouds();
            }

            bool lightningDone = bigStrikeDone || bigLightningTime < 0f;
            bool creatureDone = creatureSent || creatureEscapeTime < 0f;
            if (lightningDone && creatureDone)
            {
                storyRoutine = null;
                yield break;
            }

            yield return null;
        }
    }

    IEnumerator BigStrike()
    {
        if (enableLightningFlashes)
            StartFlash(1f);

        // The crack comes just after the flash (light travels faster than sound).
        yield return new WaitForSeconds(0.6f);

        PlayThunder(close: true, volume: 1f, angle: InFrontOfPlayer(), sweep: 15f);
    }

    // =====================================
    // ATMOSPHERE
    // =====================================

    void SaveOriginals()
    {
        if (sunLight != null)
        {
            origSunIntensity = sunLight.intensity;
            origSunColor = sunLight.color;
        }

        origFogEnabled = RenderSettings.fog;
        origFogMode = RenderSettings.fogMode;
        origFogColor = RenderSettings.fogColor;
        origFogDensity = RenderSettings.fogDensity;

        // If fog was off, start from no fog instead of popping in at the old density.
        fogStartDensity = origFogEnabled ? origFogDensity : 0f;

        if (!origFogEnabled)
            RenderSettings.fogMode = FogMode.ExponentialSquared;
        else if (origFogMode == FogMode.Linear)
            Debug.LogWarning("StormManager: Fog Mode is Linear, so Storm Fog Density does nothing. Set Fog Mode to Exponential Squared in the Lighting window.");

        origAmbient = RenderSettings.ambientProbe;

        // Work on a copy of the skybox, so the real material asset isn't changed.
        origSkybox = RenderSettings.skybox;
        if (origSkybox != null && origSkybox.HasProperty(ExposureId))
        {
            skyboxCopy = new Material(origSkybox);
            origSkyExposure = origSkybox.GetFloat(ExposureId);
            RenderSettings.skybox = skyboxCopy;
        }

        if (windController != null)
        {
            origWindStrength = windController.windStrength;
            origGustAmount = windController.gustAmount;
        }

        // Same for the cloud materials. They're Unlit, so they ignore the light
        // and have to be darkened by hand.
        clouds.Clear();
        if (stormClouds != null)
        {
            foreach (ParticleSystemRenderer r in stormClouds.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                Material mat = r.sharedMaterial;
                if (mat == null)
                    continue;

                int id = mat.HasProperty(BaseColorId) ? BaseColorId
                       : mat.HasProperty(ColorId) ? ColorId
                       : -1;
                if (id == -1)
                    continue;

                var cloud = new CloudMaterial
                {
                    renderer = r,
                    original = mat,
                    copy = new Material(mat),
                    colorId = id,
                    color = mat.GetColor(id)
                };

                r.sharedMaterial = cloud.copy;
                clouds.Add(cloud);
            }
        }
    }

    // storm: 0 = clear, 1 = full storm. flash: 0 = none, 1 = full lightning flash.
    void ApplyAtmosphere(float storm, float flash)
    {
        float lightningBoost = flash * lightningBrightness;

        if (sunLight != null)
        {
            sunLight.intensity = origSunIntensity * (Mathf.Lerp(1f, stormLightMultiplier, storm) + lightningBoost);
            Color sunColor = Color.Lerp(origSunColor, stormSunColor, storm);
            sunLight.color = Color.Lerp(sunColor, lightningColor, flash);
        }

        RenderSettings.ambientProbe = origAmbient * (Mathf.Lerp(1f, stormAmbientMultiplier, storm) + lightningBoost);

        if (skyboxCopy != null)
        {
            float sky = Mathf.Lerp(1f, stormSkyMultiplier, storm) + lightningBoost * 0.5f;
            skyboxCopy.SetFloat(ExposureId, origSkyExposure * sky);
        }

        Color fogColor = Color.Lerp(origFogColor, stormFogColor, storm);
        RenderSettings.fogColor = Color.Lerp(fogColor, lightningColor, flash * 0.5f);
        RenderSettings.fogDensity = Mathf.Lerp(fogStartDensity, stormFogDensity, storm);

        float cloudLight = Mathf.Lerp(1f, stormCloudBrightness, storm) + lightningBoost;
        foreach (CloudMaterial cloud in clouds)
        {
            Color c = cloud.color * cloudLight;
            c.a = cloud.color.a;
            cloud.copy.SetColor(cloud.colorId, c);
        }

        if (windController != null)
        {
            windController.windStrength = Mathf.Lerp(origWindStrength, stormWindStrength, storm);
            windController.gustAmount = Mathf.Lerp(origGustAmount, stormGustAmount, storm);
        }
    }

    void RestoreScene()
    {
        if (!sceneChanged)
            return;

        sceneChanged = false;
        stormLevel = 0f;
        stormTarget = 0f;
        flashAmount = 0f;

        if (sunLight != null)
        {
            sunLight.intensity = origSunIntensity;
            sunLight.color = origSunColor;
        }

        RenderSettings.fog = origFogEnabled;
        RenderSettings.fogMode = origFogMode;
        RenderSettings.fogColor = origFogColor;
        RenderSettings.fogDensity = origFogDensity;
        RenderSettings.ambientProbe = origAmbient;

        if (skyboxCopy != null)
        {
            RenderSettings.skybox = origSkybox;
            Destroy(skyboxCopy);
            skyboxCopy = null;
        }

        foreach (CloudMaterial cloud in clouds)
        {
            if (cloud.renderer != null)
                cloud.renderer.sharedMaterial = cloud.original;
            Destroy(cloud.copy);
        }
        clouds.Clear();

        if (windController != null)
        {
            windController.windStrength = origWindStrength;
            windController.gustAmount = origGustAmount;
        }
    }

    // =====================================
    // LIGHTNING
    // =====================================

    void StartFlash(float strength)
    {
        StopRoutine(ref flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(strength));
    }

    IEnumerator FlashRoutine(float strength)
    {
        // Real lightning flickers once or twice before the main flash.
        int flickers = Random.Range(1, 3);
        for (int i = 0; i < flickers; i++)
        {
            flashAmount = strength * Random.Range(0.5f, 0.8f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.07f));
            flashAmount = 0f;
            yield return new WaitForSeconds(Random.Range(0.05f, 0.12f));
        }

        // Main flash, then a quick fade out.
        const float fadeTime = 0.4f;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            float k = 1f - t / fadeTime;
            flashAmount = strength * k * k;
            yield return null;
        }

        flashAmount = 0f;
        flashRoutine = null;
    }

    // =====================================
    // THUNDER
    // =====================================

    IEnumerator ThunderLoop()
    {
        // A deep rumble in the distance while the sky starts to darken.
        yield return new WaitForSeconds(firstRumbleDelay);
        PlayThunder(close: false, volume: 0.6f, angle: RandomAngle(), sweep: thunderSweepDegrees);

        while (true)
        {
            yield return new WaitForSeconds(Random.Range(
                minimumThunderInterval,
                Mathf.Max(minimumThunderInterval, maximumThunderInterval)));

            // Until the big strike, the thunder stays in the distance,
            // so the big strike is the first lightning the player sees.
            if (!bigStrikeDone)
            {
                PlayThunder(close: false, volume: Random.Range(0.5f, 0.8f), angle: RandomAngle(), sweep: thunderSweepDegrees);
                continue;
            }

            // Lightning somewhere around the player. The closer it is, the brighter
            // the flash, the louder the thunder and the shorter the wait for it.
            float closeness = Random.value;

            if (enableLightningFlashes)
                StartFlash(Mathf.Lerp(0.2f, 0.6f, closeness));

            yield return new WaitForSeconds(Mathf.Lerp(3f, 0.7f, closeness));

            PlayThunder(
                close: closeness > 0.4f,
                volume: Mathf.Lerp(0.5f, 0.9f, closeness),
                angle: RandomAngle(),
                sweep: Mathf.Lerp(thunderSweepDegrees, thunderSweepDegrees * 0.3f, closeness));
        }
    }

    void CreateThunderVoices()
    {
        thunderVoices = new AudioSource[ThunderVoiceCount];
        thunderFilters = new AudioLowPassFilter[ThunderVoiceCount];
        thunderSweeps = new Coroutine[ThunderVoiceCount];

        for (int i = 0; i < ThunderVoiceCount; i++)
        {
            var go = new GameObject("Thunder Voice " + (i + 1));
            go.transform.SetParent(transform, false);

            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;      // 3D, so you can hear where it comes from
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.maxDistance = 1000f;
            source.minDistance = 500f;     // no fading with distance, the volume is set by hand
            source.dopplerLevel = 0f;      // it moves while playing, so no pitch wobble
            source.spread = 60f;           // thunder is big, not a single point

            if (thunderAudio != null)
                source.outputAudioMixerGroup = thunderAudio.outputAudioMixerGroup;

            AudioLowPassFilter filter = go.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 22000f;

            thunderVoices[i] = source;
            thunderFilters[i] = filter;
        }
    }

    void PlayThunder(bool close, float volume, float angle, float sweep)
    {
        AudioClip[] clips = close ? closeThunderClips : distantRumbleClips;
        bool rumbleFromCloseClips = false;

        if (!HasClips(clips))
        {
            clips = close ? distantRumbleClips : closeThunderClips;
            rumbleFromCloseClips = !close;
        }

        AudioClip clip = PickClip(clips);
        if (clip == null)
            return;

        int i = nextVoice;
        nextVoice = (nextVoice + 1) % thunderVoices.Length;

        AudioSource source = thunderVoices[i];
        if (thunderSweeps[i] != null)
            StopCoroutine(thunderSweeps[i]);
        source.Stop();

        if (close)
        {
            thunderFilters[i].cutoffFrequency = 22000f;
            source.pitch = Random.Range(0.95f, 1.05f);
        }
        else
        {
            // Far-away thunder is muffled (high sounds don't travel far) and deeper.
            thunderFilters[i].cutoffFrequency = Random.Range(600f, 1200f);
            source.pitch = rumbleFromCloseClips ? Random.Range(0.75f, 0.88f) : Random.Range(0.95f, 1.05f);
        }

        source.clip = clip;
        source.volume = thunderVolume * volume;

        float duration = clip.length / source.pitch;
        float direction = Random.value < 0.5f ? -1f : 1f;
        float height = close ? 25f : 15f;

        thunderSweeps[i] = StartCoroutine(SweepAround(source, angle, angle + sweep * direction, duration, height));
        source.Play();
    }

    // Moves a thunder sound around the player while it plays.
    IEnumerator SweepAround(AudioSource source, float fromAngle, float toAngle, float duration, float height)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float angle = Mathf.Lerp(fromAngle, toAngle, t / duration);
            Transform center = GetListener();
            source.transform.position = center.position
                + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ThunderDistance
                + Vector3.up * height;
            yield return null;
        }
    }

    static bool HasClips(AudioClip[] clips)
    {
        if (clips == null)
            return false;

        foreach (AudioClip c in clips)
            if (c != null)
                return true;

        return false;
    }

    static AudioClip PickClip(AudioClip[] clips)
    {
        if (!HasClips(clips))
            return null;

        for (int tries = 0; tries < 10; tries++)
        {
            AudioClip c = clips[Random.Range(0, clips.Length)];
            if (c != null)
                return c;
        }

        foreach (AudioClip c in clips)
            if (c != null)
                return c;

        return null;
    }

    Transform GetListener()
    {
        if (listener != null)
            return listener;

        // In VR the Main Camera is the player's head.
        Camera cam = Camera.main;
        if (cam != null)
        {
            listener = cam.transform;
            return listener;
        }

        return transform;
    }

    float RandomAngle()
    {
        return Random.Range(0f, 360f);
    }

    float InFrontOfPlayer()
    {
        return GetListener().eulerAngles.y + Random.Range(-40f, 40f);
    }

    void StopRoutine(ref Coroutine routine)
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
    }

    // =====================================
    // CLEANUP
    // =====================================

    void OnDisable()
    {
        StopAllCoroutines();
        thunderRoutine = null;
        storyRoutine = null;
        flashRoutine = null;
        stormActive = false;

        if (thunderVoices != null)
        {
            for (int i = 0; i < thunderVoices.Length; i++)
            {
                if (thunderVoices[i] != null)
                    thunderVoices[i].Stop();
                thunderSweeps[i] = null;
            }
        }

        RestoreScene();
    }
}
