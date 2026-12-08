
using UnityEngine;

public class EndExperience : MonoBehaviour
{
    public void FinishExperience()
    {
        Debug.Log("Experience finished!");

#if UNITY_EDITOR
        // Stop Play Mode when testing in Unity.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Close the application in a standalone build.
        Application.Quit();
#endif
    }
}
