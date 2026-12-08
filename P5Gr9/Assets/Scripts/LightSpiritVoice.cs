
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LightSpiritVoice : MonoBehaviour
{
    [Header("Voice Clips")]
    public AudioClip[] voiceClips;

    [Header("Normal Voice")]
    public float minDelay = 8f;
    public float maxDelay = 20f;

    [Range(0f, 1f)]
    public float doubleCallChance = 0.35f;

    [Header("Panic Voice")]
    public float panicMinDelay = 1f;
    public float panicMaxDelay = 3f;

    [Range(0f, 1f)]
    public float panicDoubleCallChance = 0.8f;

    [Header("Double Calls")]
    public float minPauseBetweenCalls = 0.2f;
    public float maxPauseBetweenCalls = 0.8f;

    [Header("Voice Variation")]
    public float minPitch = 0.95f;
    public float maxPitch = 1.08f;

    [Header("Fade Settings")]
    public float fadeOutDuration = 0.6f;
    public float disappearanceFadeDuration = 3f;

    [Header("Voice Particles")]
    public ParticleSystem voiceParticles;
    public int particlesPerCall = 15;
    public int panicParticlesPerCall = 25;
    public bool particlesOnFinalCall = false;

    private AudioSource audioSource;
    private float originalVolume;

    private bool isPanicking = false;
    private bool disappeared = false;

    private Coroutine voiceRoutine;
    private Coroutine fadeRoutine;
    private Coroutine finalCallRoutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;

        originalVolume = audioSource.volume;
    }

    private void Start()
    {
        voiceRoutine = StartCoroutine(VoiceRoutine());
    }

    // Called by Timeline when the storm gets dangerous.
    public void BeginPanic()
    {
        if (disappeared)
            return;

        isPanicking = true;

        // Start using shorter delays immediately.
        if (voiceRoutine != null)
            StopCoroutine(voiceRoutine);

        audioSource.Stop();
        audioSource.volume = originalVolume;

        voiceRoutine = StartCoroutine(VoiceRoutine());

        Debug.Log("LightSpirit begins panicking!");
    }

    // Called by Timeline when LightSpirit disappears.
    public void Disappear()
    {
        if (disappeared)
            return;

        disappeared = true;
        isPanicking = false;

        // Stop scheduling random calls.
        if (voiceRoutine != null)
        {
            StopCoroutine(voiceRoutine);
            voiceRoutine = null;
        }

        // Fade out any call currently playing.
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(
            FadeToSilence(disappearanceFadeDuration)
        );

        Debug.Log("LightSpirit disappeared.");
    }

    // Called once near the end of the experience.
    public void FinalCall()
    {
        // Only allow this after the disappearance.
        if (!disappeared)
            return;

        if (voiceClips == null || voiceClips.Length == 0)
            return;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (finalCallRoutine != null)
            StopCoroutine(finalCallRoutine);

        audioSource.Stop();
        audioSource.volume = originalVolume;

        int index = Random.Range(0, voiceClips.Length);

        finalCallRoutine = StartCoroutine(
            PlayVoice(index, particlesOnFinalCall)
        );

        Debug.Log("LightSpirit makes its final call!");
    }

    private IEnumerator VoiceRoutine()
    {
        while (!disappeared)
        {
            float low = isPanicking ? panicMinDelay : minDelay;
            float high = isPanicking ? panicMaxDelay : maxDelay;

            yield return new WaitForSeconds(
                Random.Range(
                    Mathf.Max(0.1f, low),
                    Mathf.Max(0.1f, high, low)
                )
            );

            if (voiceClips == null || voiceClips.Length == 0)
                continue;

            int firstIndex = Random.Range(0, voiceClips.Length);

            yield return PlayVoice(firstIndex, true);

            float chance = isPanicking
                ? panicDoubleCallChance
                : doubleCallChance;

            if (Random.value < chance && !disappeared)
            {
                yield return new WaitForSeconds(
                    Random.Range(
                        minPauseBetweenCalls,
                        maxPauseBetweenCalls
                    )
                );

                int secondIndex = Random.Range(0, voiceClips.Length);

                if (voiceClips.Length > 1)
                {
                    while (secondIndex == firstIndex)
                    {
                        secondIndex = Random.Range(
                            0, voiceClips.Length
                        );
                    }
                }

                yield return PlayVoice(secondIndex, true);
            }
        }
    }

    private IEnumerator PlayVoice(int index, bool emitParticles)
    {
        AudioClip clip = voiceClips[index];

        if (clip == null)
            yield break;

        float pitch = Mathf.Max(
            0.01f,
            Random.Range(minPitch, maxPitch)
        );

        audioSource.pitch = pitch;
        audioSource.clip = clip;
        audioSource.volume = originalVolume;
        audioSource.Play();

        if (emitParticles && voiceParticles != null)
        {
            int amount = isPanicking
                ? panicParticlesPerCall
                : particlesPerCall;

            voiceParticles.Emit(Mathf.Max(0, amount));
        }

        float totalDuration = clip.length / pitch;
        float fadeDuration = Mathf.Clamp(
            fadeOutDuration, 0f, totalDuration
        );

        float normalDuration = totalDuration - fadeDuration;

        if (normalDuration > 0f)
            yield return new WaitForSeconds(normalDuration);

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, fadeDuration)
            );

            audioSource.volume = Mathf.Lerp(
                originalVolume, 0f, t
            );

            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = originalVolume;
    }

    private IEnumerator FadeToSilence(float duration)
    {
        float startVolume = audioSource.volume;
        float elapsed = 0f;

        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration && audioSource.isPlaying)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            audioSource.volume = Mathf.Lerp(
                startVolume, 0f, t
            );

            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = originalVolume;
        fadeRoutine = null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        voiceRoutine = null;
        fadeRoutine = null;
        finalCallRoutine = null;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = originalVolume;
        }
    }
}
