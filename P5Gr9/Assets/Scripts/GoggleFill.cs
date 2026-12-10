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
    public float clearTime = 3f;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    IEnumerator Start()
    {
        var mat = sphere.material;
        mat.SetFloat("_Fill", 0f);
        mat.SetFloat("_Liquid", 1f);
        mat.SetFloat("_Cloud", 0f);
        mat.SetFloat("_DstBlend", 0f); // hide whatever is behind the liquid
        SetMuffle(0f);

        yield return new WaitForSeconds(startDelay);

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

        for (float t = 0; t < clearTime; t += Time.deltaTime)
        {
            float k = curve.Evaluate(t / clearTime);
            mat.SetFloat("_Liquid", 1f - k);
            yield return null;
        }
        mat.SetFloat("_Liquid", 0f);
        sphere.gameObject.SetActive(false);
    }

    void SetMuffle(float k)
    {
        if (mixer == null) return;
        // 600 Hz (muffled) to 22000 Hz (open), smooth on a log scale
        mixer.SetFloat("LowPassCutoff", 600f * Mathf.Pow(22000f / 600f, k));
    }
}