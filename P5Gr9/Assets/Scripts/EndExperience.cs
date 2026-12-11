using UnityEngine;

public class EndExperience : MonoBehaviour
{
    public GoggleFill goggleFill;

    public void FinishExperience()
    {
        Debug.Log("Experience finished!");

        if (goggleFill != null)
        {
            goggleFill.EndExperience(QuitApplication);
        }
        else
        {
            QuitApplication();
        }
    }

    void QuitApplication()
    {
#if UNITY_EDITOR
        // Stop Play Mode when testing in Unity.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Close the application in a standalone build.
        Application.Quit();
#endif
    }
}
