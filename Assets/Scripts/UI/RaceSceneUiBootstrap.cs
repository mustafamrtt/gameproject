using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RaceSceneUiBootstrap
{
    private static bool _hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (!_hooked)
        {
            _hooked = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        EnsureRaceSceneUI(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureRaceSceneUI(scene);
    }

    private static void EnsureRaceSceneUI(Scene scene)
    {
        if (!scene.IsValid() || string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (UnityEngine.Object.FindFirstObjectByType<RaceManager>() == null)
        {
            var raceObj = new GameObject("RaceManager");
            raceObj.AddComponent<RaceManager>();
        }

        if (UnityEngine.Object.FindFirstObjectByType<PauseMenu>() == null)
        {
            var pauseObj = new GameObject("PauseMenu");
            pauseObj.AddComponent<PauseMenu>();
        }

        if (UnityEngine.Object.FindFirstObjectByType<RaceHudUI>() == null)
        {
            var hudObj = new GameObject("RaceHudUI");
            hudObj.AddComponent<RaceHudUI>();
        }
    }
}
