
using System.Collections;
using UnityEngine;

public class NatureStormController : MonoBehaviour
{
    [Header("Nature Sound Objects")]
    public RandomNatureSounds[] natureSounds;

    [Header("Fade Settings")]
    public float fadeOutDuration = 4f;

    private bool stormStarted = false;

    public void StopNatureForStorm()
    {
        if (stormStarted)
            return;

        stormStarted = true;

        // Prevent all nature systems from
        // scheduling any more sounds.
        foreach (RandomNatureSounds nature in natureSounds)
        {
            if (nature != null)
                nature.StopAllCoroutines();
        }

        // Fade out sounds that are already playing.
        StartCoroutine(FadeOutNature());
    }

    private IEnumerator FadeOutNature()
    {
        AudioSource[] sources =
            new AudioSource[natureSounds.Length];

        float[] startingVolumes =
            new float[natureSounds.Length];

        for (int i = 0; i < natureSounds.Length; i++)
        {
            if (natureSounds[i] == null)
                continue;

            sources[i] =
                natureSounds[i].GetComponent<AudioSource>();

            if (sources[i] != null)
                startingVolumes[i] = sources[i].volume;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeOutDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null)
                {
                    sources[i].volume =
                        Mathf.Lerp(startingVolumes[i], 0f, t);
                }
            }

            yield return null;
        }

        foreach (AudioSource source in sources)
        {
            if (source != null)
            {
                source.volume = 0f;
                source.Stop();
            }
        }

        Debug.Log("Nature sounds stopped for storm.");
    }
}
