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

    [Header("Storm Cloud Movement")]
    [Tooltip("Storm_Start: where the cloud formation begins, ideally outside the player's view.")]
    public Transform stormStart;

    [Tooltip("Storm_End: where the cloud formation should arrive, over/around the island.")]
    public Transform stormEnd;

    [Tooltip("Hide StormClouds until BeginStorm is called.")]
    public bool hideCloudsUntilStorm = true;

    [Min(0.1f)]
    [Tooltip("Seconds for the whole cloud formation to move from Storm_Start to Storm_End.")]
    public float cloudTravelDuration = 18f;

    [Tooltip("Slowly accelerates and decelerates the clouds rather than moving at a constant speed.")]
    public bool smoothCloudMovement = true;

    [Tooltip("The glowing creature. It speeds up when the storm starts and flies into the clouds later.")]
    public Aben creature;

    [Tooltip("Optional. Only used to send the thunder to the same Audio Mixer Group as this source.")]
    public AudioSource thunderAudio;

    [Header("Storm Atmosphere")]
    [Min(0.1f)] public float transitionDuration = 8f;

    [Header("Fog Timing (Independent From Lighting)")]
    [Min(0f)] public float fogStartDelay = 10f;
    [Min(0.1f)] public float fogTransitionDuration = 45f;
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

    [Header("Haptics (controller vibration)")]
    public bool enableHaptics = true;

    [Tooltip("How hard the controllers vibrate for close thunder and the big strike (0-1).")]
    [Range(0f, 1f)] public float closeHapticStrength = 1f;

    [Tooltip("How hard they vibrate for distant rumbles (0-1). Set to 0 to only vibrate on close thunder.")]
    [Range(0f, 1f)] public float distantHapticStrength = 0.35f;

    [Tooltip("How strongly the vibration reacts to the thunder sound. Raise it if the rumble after the crack feels too weak.")]
    [Range(1f, 10f)] public float hapticSensitivity = 4f;

    [Tooltip("Holds the vibration back (seconds) so it lands with the sound. Raise it if it still comes before you hear the thunder.")]
    [Range(0f, 0.5f)] public float hapticDelay = 0.05f;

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
    float fogLevel;
    float fogDelayElapsed;
    float flashAmount;    // current lightning brightness, 0..1
    bool bigStrikeDone;

    Coroutine thunderRoutine;
    Coroutine storyRoutine;
    Coroutine flashRoutine;
    Coroutine cloudMovementRoutine;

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

    void Start()
    {
        // StormClouds is inactive before the storm, so players cannot see it early.
        // Keep the StormManager itself active.
        if (hideCloudsUntilStorm && stormClouds != null)
            stormClouds.gameObject.SetActive(false);
    }

    void Update()
    {
        HandleKeyboard();
        UpdateHaptics();

        if (!sceneChanged)
            return;

        stormLevel = Mathf.MoveTowards(stormLevel, stormTarget, Time.deltaTime / Mathf.Max(0.1f, transitionDuration));

        // Fog has independent timing, allowing the world to darken before visibility drops.
        if (stormActive)
        {
            fogDelayElapsed += Time.deltaTime;
            if (fogDelayElapsed >= fogStartDelay)
                fogLevel = Mathf.MoveTowards(fogLevel, 1f, Time.deltaTime / Mathf.Max(0.1f, fogTransitionDuration));
        }
        else
        {
            fogLevel = Mathf.MoveTowards(fogLevel, 0f, Time.deltaTime / Mathf.Max(0.1f, fogTransitionDuration));
        }

        ApplyAtmosphere(Mathf.SmoothStep(0f, 1f, stormLevel),
                        Mathf.SmoothStep(0f, 1f, fogLevel), flashAmount);

        // The storm has fully cleared again
        if (!stormActive && stormLevel <= 0f && fogLevel <= 0f && flashAmount <= 0f)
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
        fogDelayElapsed = 0f;
        bigStrikeDone = false;

        RenderSettings.fog = true;

        // The cloud parent is still available while inactive: SaveOriginals() above
        // has already found and cached the child particle materials.
        StartCloudJourney();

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
        StopRoutine(ref cloudMovementRoutine);
        flashAmount = 0f;

        // Cloud formation remains visible while the atmosphere transitions back.
        // RestoreScene() hides it once the clear-weather transition is complete.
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
    // STORM CLOUD MOVEMENT
    // =====================================

    void StartCloudJourney()
    {
        if (stormClouds == null)
        {
            Debug.LogWarning("StormManager: assign StormClouds in Scene References.");
            return;
        }

        StopRoutine(ref cloudMovementRoutine);

        // Assigning the start and end transforms makes the storm cloud wall move
        // towards the island instead of remaining static in the distance.
        if (stormStart != null)
            stormClouds.position = stormStart.position;

        stormClouds.gameObject.SetActive(true);

        // Make sure particle systems start emitting when the parent is enabled.
        // Local simulation space is recommended on each cloud Particle System.
        foreach (ParticleSystem ps in stormClouds.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps.gameObject.activeInHierarchy && !ps.isPlaying)
                ps.Play();
        }

        if (stormStart == null || stormEnd == null)
        {
            Debug.LogWarning(
                "StormManager: Storm_Start / Storm_End references are missing. " +
                "Clouds are visible but will not move.");
            return;
        }

        cloudMovementRoutine = StartCoroutine(MoveClouds(stormStart.position, stormEnd.position));
    }

    IEnumerator MoveClouds(Vector3 from, Vector3 to)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, cloudTravelDuration);

        while (elapsed < duration && stormActive && stormClouds != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (smoothCloudMovement)
                t = Mathf.SmoothStep(0f, 1f, t);

            stormClouds.position = Vector3.LerpUnclamped(from, to, t);
            yield return null;
        }

        if (stormActive && stormClouds != null)
            stormClouds.position = to;

        cloudMovementRoutine = null;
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

    // storm controls lighting/wind/cloud brightness; fog controls fog independently.
    void ApplyAtmosphere(float storm, float fog, float flash)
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

        Color fogColor = Color.Lerp(origFogColor, stormFogColor, fog);
        RenderSettings.fogColor = Color.Lerp(fogColor, lightningColor, flash * 0.5f);
        RenderSettings.fogDensity = Mathf.Lerp(fogStartDensity, stormFogDensity, fog);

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
        fogLevel = 0f;
        fogDelayElapsed = 0f;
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

        // Once clear weather has returned, the next journey starts with no
        // visible cloud formation on the edge of the island.
        if (hideCloudsUntilStorm && stormClouds != null)
            stormClouds.gameObject.SetActive(false);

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
        voiceHapticStrength = new float[ThunderVoiceCount];
        voiceSlowLevel = new float[ThunderVoiceCount];
        voiceKickTimer = new float[ThunderVoiceCount];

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

        // Let this voice drive the controller vibration (see HAPTICS below).
        voiceHapticStrength[i] = close ? closeHapticStrength : distantHapticStrength;
        voiceSlowLevel[i] = 0f;
        voiceKickTimer[i] = 0f;
    }

    // =====================================
    // HAPTICS
    // =====================================

    // The vibration follows the thunder sound itself: every frame it measures how
    // loud each thunder voice is right now and vibrates the controllers that hard.
    // So the crack is felt when it's heard, even if a clip starts quietly.

    struct HapticFrame
    {
        public float time;
        public float left;
        public float right;
    }

    readonly List<UnityEngine.XR.InputDevice> hapticDevices = new List<UnityEngine.XR.InputDevice>();
    readonly Queue<HapticFrame> hapticQueue = new Queue<HapticFrame>();
    readonly float[] hapticSamples = new float[256];

    float[] voiceHapticStrength;   // how hard each thunder voice may vibrate (0 = not at all)
    float[] voiceSlowLevel;        // smoothed loudness, used to spot sudden cracks
    float[] voiceKickTimer;        // time left of a full-strength jolt

    const float CrackJoltTime = 0.12f;
    const float CrackThreshold = 0.3f;
    const float MinFeltAmplitude = 0.2f;   // the controllers barely register anything weaker

    void UpdateHaptics()
    {
        if (!enableHaptics || thunderVoices == null)
            return;

        Transform head = GetListener();
        Vector3 flatRight = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;

        float left = 0f;
        float right = 0f;

        for (int i = 0; i < thunderVoices.Length; i++)
        {
            AudioSource source = thunderVoices[i];
            if (voiceHapticStrength[i] <= 0f || source == null || !source.isPlaying)
                continue;

            // How loud this thunder is right now.
            source.GetOutputData(hapticSamples, 0);
            float sum = 0f;
            for (int s = 0; s < hapticSamples.Length; s++)
                sum += hapticSamples[s] * hapticSamples[s];
            float loudness = Mathf.Clamp01(Mathf.Sqrt(sum / hapticSamples.Length) * hapticSensitivity);

            // A sudden jump in loudness is a crack: give it a short full-strength jolt.
            if (loudness - voiceSlowLevel[i] > CrackThreshold)
                voiceKickTimer[i] = CrackJoltTime;
            voiceSlowLevel[i] = Mathf.Lerp(voiceSlowLevel[i], loudness, 1f - Mathf.Exp(-4f * Time.deltaTime));

            float amount = Mathf.Pow(loudness, 0.7f);   // lifts the quieter rumble so it's felt
            if (voiceKickTimer[i] > 0f)
            {
                amount = 1f;
                voiceKickTimer[i] -= Time.deltaTime;
            }
            amount *= voiceHapticStrength[i];

            // The hand on the side the thunder is coming from vibrates harder.
            Vector3 toSound = Vector3.ProjectOnPlane(source.transform.position - head.position, Vector3.up).normalized;
            float side = Vector3.Dot(flatRight, toSound);   // -1 = left, 1 = right

            left += amount * Mathf.Lerp(1f, 0.4f, Mathf.Max(0f, side));
            right += amount * Mathf.Lerp(1f, 0.4f, Mathf.Max(0f, -side));
        }

        // Hold the values back by hapticDelay, so the vibration lands together with the sound.
        hapticQueue.Enqueue(new HapticFrame { time = Time.time, left = left, right = right });

        bool due = false;
        HapticFrame frame = default;
        while (hapticQueue.Count > 0 && hapticQueue.Peek().time <= Time.time - hapticDelay)
        {
            frame = hapticQueue.Dequeue();
            due = true;
        }

        if (due)
            SendHaptics(ToFelt(frame.left), ToFelt(frame.right), 0.1f);
    }

    // Lifts anything worth feeling above the level where the motors start to buzz.
    static float ToFelt(float amplitude)
    {
        amplitude = Mathf.Clamp01(amplitude);
        return amplitude < 0.03f ? 0f : Mathf.Lerp(MinFeltAmplitude, 1f, amplitude);
    }

    void SendHaptics(float left, float right, float duration)
    {
        hapticDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Controller, hapticDevices);

        foreach (UnityEngine.XR.InputDevice device in hapticDevices)
        {
            bool isLeft = (device.characteristics & UnityEngine.XR.InputDeviceCharacteristics.Left) != 0;
            float amplitude = Mathf.Clamp01(isLeft ? left : right);
            if (amplitude < 0.01f)
                continue;

            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                device.SendHapticImpulse(0, amplitude, duration);
        }
    }

    void StopHaptics()
    {
        hapticQueue.Clear();
        hapticDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Controller, hapticDevices);

        foreach (UnityEngine.XR.InputDevice device in hapticDevices)
            device.StopHaptics();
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
        cloudMovementRoutine = null;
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

        StopHaptics();
        RestoreScene();
    }
}