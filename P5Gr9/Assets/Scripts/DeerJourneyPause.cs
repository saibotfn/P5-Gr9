
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.InputSystem;

public class DeerJourneyPause : MonoBehaviour
{
    [Header("Timeline")]
    public PlayableDirector journeyTimeline;

    private bool waitingForDeer = false;

    private void Update()
    {
        // Test på computer: P springer hjorteinteraktionen over.
        if (waitingForDeer &&
            Keyboard.current != null &&
            Keyboard.current.pKey.wasPressedThisFrame)
        {
            ResumeJourney();
        }
    }

    public void PauseJourney()
    {
        if (journeyTimeline == null || waitingForDeer)
            return;

        waitingForDeer = true;
        journeyTimeline.Pause();

        Debug.Log("Journey paused - waiting for deer.");
    }

    public void ResumeJourney()
    {
        if (journeyTimeline == null || !waitingForDeer)
            return;

        waitingForDeer = false;
        journeyTimeline.Resume();

        Debug.Log("Journey resumed!");
    }
}
