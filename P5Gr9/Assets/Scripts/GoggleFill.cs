
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;

public class GoggleFill : MonoBehaviour
{
    [Header("References")]
    public Renderer sphere;
    public AudioMixer mixer;

    [Header("Timeline")]
    public PlayableDirector introTimeline;

    [Header("Timing (seconds)")]
    public float startDelay = 3f;
    public float fillTime = 7f;
    public float clearTime = 8f;

    public AnimationCurve curve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    private Material sphereMaterial;

    private IEnumerator Start()
    {
        if (sphere == null)
        {
            Debug.LogError(
                "GoggleFill: Sphere reference is missing!"
            );
            yield break;
        }

        sphereMaterial = sphere.material;

        // Initial liquid settings
        sphereMaterial.SetFloat("_Fill", 0f);
        sphereMaterial.SetFloat("_Liquid", 1f);
        sphereMaterial.SetFloat("_Cloud", 0f);
        sphereMaterial.SetFloat("_DstBlend", 0f);

        SetMuffle(0f);

        // Wait before starting the transition.
        yield return new WaitForSeconds(startDelay);

        // Play the entire opening liquid transition.
        yield return FillIn();

        // Start Timeline only when the transition is finished.
        if (introTimeline != null)
        {
            introTimeline.time = 0;
            introTimeline.Play();

            Debug.Log(
                "Goggle transition finished. Timeline started!"
            );
        }
        else
        {
            Debug.LogWarning(
                "GoggleFill: Intro Timeline is not assigned!"
            );
        }
    }

    private IEnumerator FillIn()
    {
        sphere.gameObject.SetActive(true);

        // Liquid fills the goggles.
        for (float t = 0f; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);

            sphereMaterial.SetFloat("_Fill", k);
            SetMuffle(k);

            yield return null;
        }

        sphereMaterial.SetFloat("_Fill", 1f);
        SetMuffle(1f);

        // Begin revealing the virtual world.
        sphereMaterial.SetFloat("_DstBlend", 10f);

        // Liquid gradually becomes transparent.
        for (float t = 0f; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);

            sphereMaterial.SetFloat("_Liquid", 1f - k);

            yield return null;
        }

        sphereMaterial.SetFloat("_Liquid", 0f);

        // Hide the liquid sphere completely.
        sphere.gameObject.SetActive(false);

        Debug.Log("Goggle fade-in completed!");
    }

    // Call this at the end of the experience.
    public void EndExperience(Action onComplete = null)
    {
        StartCoroutine(FillOut(onComplete));
    }

    private IEnumerator FillOut(Action onComplete)
    {
        if (sphereMaterial == null)
        {
            Debug.LogWarning(
                "GoggleFill: Material is not initialized!"
            );
            yield break;
        }

        sphere.gameObject.SetActive(true);

        // Liquid becomes visible again.
        for (float t = 0f; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);

            sphereMaterial.SetFloat("_Liquid", k);

            yield return null;
        }

        sphereMaterial.SetFloat("_Liquid", 1f);

        // Hide the world behind the liquid.
        sphereMaterial.SetFloat("_DstBlend", 0f);

        // Liquid drains away.
        for (float t = 0f; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);

            sphereMaterial.SetFloat("_Fill", 1f - k);
            SetMuffle(1f - k);

            yield return null;
        }

        sphereMaterial.SetFloat("_Fill", 0f);
        SetMuffle(0f);

        Debug.Log("Goggle fade-out completed!");

        onComplete?.Invoke();
    }

    private void SetMuffle(float k)
    {
        if (mixer == null)
            return;

        // Smooth logarithmic audio filter.
        float cutoff =
            600f * Mathf.Pow(22000f / 600f, k);

        mixer.SetFloat("LowPassCutoff", cutoff);
    }
}
