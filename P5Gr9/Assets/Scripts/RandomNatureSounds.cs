
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class RandomNatureSounds : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Nature Sounds")]
    public AudioClip[] sounds;

    [Header("Time Between Sounds")]
    public float minDelay = 5f;
    public float maxDelay = 15f;

    [Header("Distance From Player")]
    public float minDistance = 8f;
    public float maxDistance = 25f;

    [Header("Height Relative To Player")]
    public float minHeight = 2f;
    public float maxHeight = 8f;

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
        StartCoroutine(PlayNatureSounds());
    }

    private IEnumerator PlayNatureSounds()
    {
        if (player == null || sounds == null || sounds.Length == 0)
        {
            Debug.LogWarning("RandomNatureSounds: Missing player or sounds.");
            yield break;
        }

        while (true)
        {
            // Wait before playing the next sound.
            float delay = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(delay);

            // Choose a random sound.
            AudioClip clip = sounds[Random.Range(0, sounds.Length)];

            if (clip == null)
                continue;

            // Choose a random direction and distance.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minDistance, maxDistance);
            float height = Random.Range(minHeight, maxHeight);

            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * distance,
                height,
                Mathf.Sin(angle) * distance
            );

            // Move the sound source near the player.
            transform.position = player.position + offset;

            // Play the sound from this position.
            audioSource.PlayOneShot(clip);

            // Do not move the source while the clip is playing.
            yield return new WaitForSeconds(clip.length);
        }
    }
}
