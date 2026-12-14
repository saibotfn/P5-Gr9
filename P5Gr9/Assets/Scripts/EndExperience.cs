using UnityEngine;
using UnityEngine.Playables;

public class EndExperience : MonoBehaviour
{
    public GoggleFill goggleFill;

    [Tooltip("Optional. Drag in the PlayableDirector of your Timeline, and the experience finishes by itself " +
             "when the Timeline reaches its end (works with Wrap Mode None and Hold). Then you don't need a Signal for it.")]
    public PlayableDirector timeline;

    bool finished;

    void OnEnable()
    {
        if (timeline != null)
            timeline.stopped += OnTimelineStopped;
    }

    void OnDisable()
    {
        if (timeline != null)
            timeline.stopped -= OnTimelineStopped;
    }

    void Update()
    {
        // With Wrap Mode "Hold" the Timeline never sends "stopped",
        // so also check whether it has reached the end.
        if (!finished && timeline != null && timeline.state == PlayState.Playing &&
            timeline.duration > 0 && timeline.time >= timeline.duration - 0.05)
        {
            FinishExperience();
        }
    }

    void OnTimelineStopped(PlayableDirector director)
    {
        FinishExperience();
    }

    public void FinishExperience()
    {
        // Only once, even if both a Signal and the Timeline call it.
        if (finished)
            return;
        finished = true;

        Debug.Log("Experience finished!");

        if (goggleFill != null)
        {
            // Passing "this" lets the end animation run here, even if the goggles' object is switched off.
            goggleFill.EndExperience(QuitApplication, this);
        }
        else
        {
            Debug.LogWarning("EndExperience: Goggle Fill is empty, so it quits without the end animation.");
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
