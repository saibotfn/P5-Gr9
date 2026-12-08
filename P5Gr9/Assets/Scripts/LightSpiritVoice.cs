
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LightSpiritVoice : MonoBehaviour
{
    [Header("Voice Clips")]
    public AudioClip[] voiceClips;

    [Header("Time Between Calls")]
    public float minDelay = 8f;
    public float maxDelay = 20f;

    [Header("Double Calls")]
    [Range(0f, 1f)]
    public float doubleCallChance = 0.35f;

    public float minPauseBetweenCalls = 0.2f;
    public float maxPauseBetweenCalls = 0.8f;

    [Header("Voice Variation")]
    public float minPitch = 0.95f;
    public float maxPitch = 1.08f;

    [Header("Fade Out")]
    [Min(0f)]
    public float fadeOutDuration = 0.6f;

    [Header("Voice Particles")]
    public ParticleSystem voiceParticles;
    public int particlesPerCall = 15;

    private AudioSource audioSource;
    private float originalVolume;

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
        StartCoroutine(VoiceRoutine());
    }

    private IEnumerator VoiceRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minDelay, maxDelay)
            );

            if (voiceClips == null || voiceClips.Length == 0)
                continue;

            int firstIndex = Random.Range(0, voiceClips.Length);
            yield return PlayVoice(firstIndex);

            if (Random.value < doubleCallChance)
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
                            0,
                            voiceClips.Length
                        );
                    }
                }

                yield return PlayVoice(secondIndex);
            }
        }
    }

    private IEnumerator PlayVoice(int index)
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

        // Emit particles when the call begins.
        if (voiceParticles != null)
        {
            voiceParticles.Emit(
                Mathf.Max(0, particlesPerCall)
            );
        }

        // Calculate actual playback duration.
        float totalDuration = clip.length / pitch;

        // Fade cannot be longer than the clip.
        float fadeDuration = Mathf.Clamp(
            fadeOutDuration, 0f, totalDuration
        );

        float normalDuration = totalDuration - fadeDuration;

        // Play normally until fade-out starts.
        if (normalDuration > 0f)
        {
            yield return new WaitForSeconds(normalDuration);
        }

        // Gradually lower the volume.
        if (fadeDuration > 0f)
        {
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / fadeDuration
                );

                audioSource.volume = Mathf.Lerp(
                    originalVolume, 0f, t
                );

                yield return null;
            }
        }

        audioSource.Stop();

        // Reset volume for the next call.
        audioSource.volume = originalVolume;
    }

    private void OnDisable()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = originalVolume;
        }
    }
}
