
using UnityEngine;
using Unity.Services.Analytics;
using System;
using UnityEngine.SceneManagement;

public class LevelAnalytics : MonoBehaviour
{
    private float segmentStartTime;
    private string levelName;
    private bool trackingStarted = false;
    private bool isQuitting = false;

    private const float checkpointInterval = 10f;
    private float nextRetryTime = 0f;

    async void Start()
    {
        try
        {
            await FinalCoat.AnalyticsSetup.InitializationTask;

            levelName = SceneManager.GetActiveScene().name;
            segmentStartTime = Time.realtimeSinceStartup;
            trackingStarted = true;

            Debug.Log("Started tracking: " + levelName);
        }
        catch (Exception e)
        {
            Debug.LogError("Level tracking could not start: " + e);
        }
    }

    private void Update()
    {
        if (!trackingStarted || isQuitting)
            return;

        float elapsed = Time.realtimeSinceStartup - segmentStartTime;

        if (elapsed >= checkpointInterval &&
            Time.realtimeSinceStartup >= nextRetryTime)
        {
            RecordLevelTime();
        }
    }

    private void RecordLevelTime()
    {
        if (!trackingStarted || isQuitting)
            return;

        float currentTime = Time.realtimeSinceStartup;
        float timeSpent = currentTime - segmentStartTime;

        if (timeSpent <= 0)
            return;

        try
        {
            CustomEvent levelEvent = new CustomEvent("level_time")
            {
                { "level_name", levelName },
                { "time_spent_seconds", timeSpent }
            };

            AnalyticsService.Instance.RecordEvent(levelEvent);

            // Start measuring the next segment
            segmentStartTime = currentTime;
            nextRetryTime = 0f;

            Debug.Log("Recorded " + levelName + " checkpoint: " +
                timeSpent + " seconds");

            // Upload the recorded event immediately
            try
            {
                AnalyticsService.Instance.Flush();
                Debug.Log("Analytics checkpoint flushed");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Analytics flush failed: " + e.Message);
            }
        }
        catch (Exception e)
        {
            nextRetryTime = currentTime + 5f;
            Debug.LogError("Could not record " + levelName + ": " + e.Message);
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        // Record remaining time when changing scenes.
        // Do not access Analytics during application shutdown.
        if (!isQuitting)
        {
            RecordLevelTime();
        }
    }
}
