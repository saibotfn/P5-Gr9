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

        // The Timeline should wait for the goggles, not start by itself.
        if (introTimeline != null && introTimeline.playOnAwake)
        {
            Debug.LogWarning(
                "GoggleFill: turn off Play On Awake on the Intro Timeline, " +
                "otherwise it starts before the goggles have filled."
            );
        }

        Material mat = GetMaterial();

        // Initial liquid settings
        mat.SetFloat("_Fill", 0f);
        mat.SetFloat("_Liquid", 1f);
        mat.SetFloat("_Cloud", 0f);
        mat.SetFloat("_DstBlend", 0f);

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
        Material mat = GetMaterial();
        ShowSphere();

        // Liquid fills the goggles.
        for (float t = 0f; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);

            mat.SetFloat("_Fill", k);
            SetMuffle(k);

            yield return null;
        }

        mat.SetFloat("_Fill", 1f);
        SetMuffle(1f);

        // Begin revealing the virtual world.
        mat.SetFloat("_DstBlend", 10f);

        // Liquid gradually becomes transparent.
        for (float t = 0f; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);

            mat.SetFloat("_Liquid", 1f - k);

            yield return null;
        }

        mat.SetFloat("_Liquid", 0f);

        // Hide the liquid sphere. Only the renderer is switched off, not the
        // whole GameObject: if this script sits on the sphere, switching the
        // GameObject off would switch this script off too, and then the end
        // animation could never start.
        sphere.enabled = false;

        Debug.Log("Goggle fade-in completed!");
    }

    // Call this at the end of the experience.
    // runner: another script that can play the animation if this GameObject
    // has been switched off (for example by the Timeline).
    // EndExperience passes itself here.
    public void EndExperience(Action onComplete = null, MonoBehaviour runner = null)
    {
        // If the experience ends while the intro is still playing, stop the intro first.
        StopAllCoroutines();

        MonoBehaviour host = isActiveAndEnabled ? this : runner;

        if (host == null || !host.isActiveAndEnabled)
        {
            Debug.LogWarning(
                $"GoggleFill on '{name}' is switched off and nothing else " +
                "can play the end animation."
            );
            onComplete?.Invoke();
            return;
        }

        if (host != this)
        {
            Debug.Log(
                $"GoggleFill on '{name}' was switched off, so " +
                $"'{host.name}' plays the end animation instead."
            );
        }

        host.StartCoroutine(FillOut(onComplete));
    }

    private IEnumerator FillOut(Action onComplete)
    {
        if (sphere == null)
        {
            Debug.LogWarning(
                "GoggleFill: Sphere reference is missing, skipping the end animation."
            );
            onComplete?.Invoke();
            yield break;
        }

        Material mat = GetMaterial();
        ShowSphere();

        // Liquid becomes visible again.
        for (float t = 0f; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);

            mat.SetFloat("_Liquid", k);

            yield return null;
        }

        mat.SetFloat("_Liquid", 1f);

        // Hide the world behind the liquid.
        mat.SetFloat("_DstBlend", 0f);

        // Liquid drains away.
        for (float t = 0f; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);

            mat.SetFloat("_Fill", 1f - k);
            SetMuffle(1f - k);

            yield return null;
        }

        mat.SetFloat("_Fill", 0f);
        SetMuffle(0f);

        Debug.Log("Goggle fade-out completed!");

        onComplete?.Invoke();
    }

    // Gets the sphere's material, even if Start() never ran.
    private Material GetMaterial()
    {
        if (sphereMaterial == null)
            sphereMaterial = sphere.material;

        return sphereMaterial;
    }

    // Makes the sphere visible again, whichever way it was hidden.
    private void ShowSphere()
    {
        sphere.gameObject.SetActive(true);
        sphere.enabled = true;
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
