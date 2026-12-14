using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class GoggleFill : MonoBehaviour
{
    [Header("References")]
    public Renderer sphere;                 // the water sphere on the camera
    public AudioMixer mixer;                // optional, needs an exposed LowPassCutoff

    [Header("Timing (seconds)")]
    public float startDelay = 3f;
    public float fillTime = 7f;
    public float clearTime = 8f;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    IEnumerator Start()
    {
        var mat = sphere.material;
        mat.SetFloat("_Fill", 0f);
        mat.SetFloat("_Liquid", 1f);
        mat.SetFloat("_Cloud", 0f);
        mat.SetFloat("_DstBlend", 0f); // hide whatever is behind the liquid (starts fully black)
        SetMuffle(0f);

        yield return new WaitForSeconds(startDelay);

        yield return FillIn();
    }

    IEnumerator FillIn()
    {
        var mat = sphere.material;
        ShowSphere();

        // liquid rises, fully opaque the whole time so you can't see through it
        for (float t = 0; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);
            mat.SetFloat("_Fill", k);
            SetMuffle(k);
            yield return null;
        }
        mat.SetFloat("_Fill", 1f);
        SetMuffle(1f);

        mat.SetFloat("_DstBlend", 10f); // start blending the world in behind the liquid

        // now slowly fade the liquid's alpha down, revealing the world underneath
        for (float t = 0; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);
            mat.SetFloat("_Liquid", 1f - k);
            yield return null;
        }
        mat.SetFloat("_Liquid", 0f);

        // Only hide the sphere's renderer, not its whole GameObject. If this script sits
        // on the sphere, switching the GameObject off would switch this script off too,
        // and then EndExperience() could never start the end animation.
        sphere.enabled = false;
    }

    // Call this when the experience ends to play the whole thing in reverse:
    // the world fades back out behind the liquid, then the liquid drains to black.
    // onComplete is invoked once the reverse animation has fully finished.
    // runner: another script that can run the animation if this GameObject has been
    // switched off (for example by the Timeline). EndExperience passes itself here.
    public void EndExperience(Action onComplete = null, MonoBehaviour runner = null)
    {
        // If the experience ends while the intro is still playing, stop the intro first.
        StopAllCoroutines();

        MonoBehaviour host = isActiveAndEnabled ? this : runner;
        if (host == null || !host.isActiveAndEnabled)
        {
            Debug.LogWarning($"GoggleFill on '{name}' is switched off and nothing else can run the end animation.");
            onComplete?.Invoke();
            return;
        }

        if (host != this)
            Debug.Log($"GoggleFill on '{name}' was switched off, so '{host.name}' plays the end animation instead.");

        host.StartCoroutine(FillOut(onComplete));
    }

    IEnumerator FillOut(Action onComplete)
    {
        var mat = sphere.material;
        ShowSphere();

        // fade the liquid's alpha back up, hiding the world again
        for (float t = 0; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);
            mat.SetFloat("_Liquid", k);
            yield return null;
        }
        mat.SetFloat("_Liquid", 1f);

        mat.SetFloat("_DstBlend", 0f); // hide whatever is behind the liquid again

        // liquid drains back down to empty
        for (float t = 0; t < fillTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / fillTime);
            mat.SetFloat("_Fill", 1f - k);
            SetMuffle(1f - k);
            yield return null;
        }
        mat.SetFloat("_Fill", 0f);
        SetMuffle(0f);

        onComplete?.Invoke();
    }

    void ShowSphere()
    {
        sphere.gameObject.SetActive(true);
        sphere.enabled = true;
    }

    void SetMuffle(float k)
    {
        if (mixer == null) return;
        // 600 Hz (muffled) to 22000 Hz (open), smooth on a log scale
        mixer.SetFloat("LowPassCutoff", 600f * Mathf.Pow(22000f / 600f, k));
    }
}
