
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

    [Header("Voice Particles")]
    public ParticleSystem voiceParticles;
    public int particlesPerCall = 15;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;
    }

    private void Start()
    {
        StartCoroutine(VoiceRoutine());
    }

    private IEnumerator VoiceRoutine()
    {
        while (true)
        {
            // Wait before the next call.
            yield return new WaitForSeconds(
                Random.Range(minDelay, maxDelay)
            );

            if (voiceClips == null || voiceClips.Length == 0)
                continue;

            // Play a random voice clip.
            int firstIndex = Random.Range(0, voiceClips.Length);
            yield return PlayVoice(firstIndex);

            // Sometimes play a second voice clip.
            if (Random.value < doubleCallChance)
            {
                yield return new WaitForSeconds(
                    Random.Range(
                        minPauseBetweenCalls,
                        maxPauseBetweenCalls
                    )
                );

                int secondIndex = Random.Range(0, voiceClips.Length);

                // Avoid repeating the same clip if possible.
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

        // Randomize the pitch slightly.
        float pitch = Random.Range(minPitch, maxPitch);

        audioSource.pitch = pitch;
        audioSource.clip = clip;

        // Play the voice.
        audioSource.Play();

        // Emit particles at the same moment.
        if (voiceParticles != null)
        {
            voiceParticles.Emit(
                Mathf.Max(0, particlesPerCall)
            );
        }

        // Wait until the voice clip finishes.
        yield return new WaitForSeconds(
            clip.length / Mathf.Max(0.01f, pitch)
        );
    }
}
