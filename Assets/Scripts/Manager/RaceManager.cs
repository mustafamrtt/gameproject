using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    [Serializable]
    public class VehicleEntry
    {
        public CheckpointTracker Tracker { get; }
        public string DisplayName { get; }
        public int Lap => Tracker != null ? Tracker.CurrentLap : 0;
        public float Time { get; private set; }
        public float LastCheckpointTimestamp { get; private set; }

        public VehicleEntry(CheckpointTracker tracker)
        {
            Tracker = tracker;
            DisplayName = tracker != null ? tracker.gameObject.name.Replace("(Clone)", "").Trim() : "CAR";
        }

        public void AddTime(float dt) => Time += dt;
        public void MarkCheckpoint() => LastCheckpointTimestamp = Time;
    }

    [Header("Race Settings")]
    [SerializeField, Min(1)] private int _maxLap = 3;
    [SerializeField] private bool _ignoreInTrainingMode = true;
    [SerializeField] private string _mainMenuSceneName = "MainMenu";
    [SerializeField, Min(0f)] private float _returnToMenuDelay = 0f;

    private readonly List<VehicleEntry> _standings = new();
    public IReadOnlyList<VehicleEntry> Standings => _standings;

    public int MaxLap => _maxLap;
    public bool IsGameOver { get; private set; }
    public VehicleEntry Winner { get; private set; }
    public event Action<VehicleEntry> OnRaceFinished;

    private void Start()
    {
        IsGameOver = false;
        Winner = null;
        RegisterVehicles();
    }

    public void RegisterVehicles()
    {
        foreach (var existing in _standings)
        {
            if (existing.Tracker != null)
                existing.Tracker.OnCheckpointPassed -= existing.MarkCheckpoint;
        }

        _standings.Clear();

        bool isTrainingMode = _ignoreInTrainingMode &&
            string.Equals(ServerConfig.SelectedMode?.Trim(), "train", StringComparison.OrdinalIgnoreCase);

        var trackers = FindObjectsByType<CheckpointTracker>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var tracker in trackers)
        {
            if (tracker == null) continue;

            // Eğitim modunda kapalı olan Player aracını listeye alma
            if (isTrainingMode && tracker.CompareTag("Player"))
                continue;

            // Diğer pasif objeleri atla (Player hariç)
            if (!tracker.gameObject.activeInHierarchy && !tracker.CompareTag("Player"))
                continue;

            var entry = new VehicleEntry(tracker);
            tracker.OnCheckpointPassed += entry.MarkCheckpoint;
            _standings.Add(entry);
        }
    }

    private void Update()
    {
        if (IsGameOver) return;

        if (_standings.Count == 0)
        {
            RegisterVehicles();
            if (_standings.Count == 0) return;
        }

        for (int i = 0; i < _standings.Count; i++)
        {
            var entry = _standings[i];
            if (entry.Tracker != null && entry.Tracker.raceStarted)
                entry.AddTime(Time.deltaTime);
        }

        _standings.Sort(CompareEntries);

        bool isTrainingMode = _ignoreInTrainingMode &&
            string.Equals(ServerConfig.SelectedMode?.Trim(), "train", StringComparison.OrdinalIgnoreCase);

        if (!isTrainingMode && _standings.Count > 0 && _standings[0].Lap >= _maxLap)
        {
            FinishRace(_standings[0]);
        }
    }

    private void FinishRace(VehicleEntry winner)
    {
        if (IsGameOver) return;

        IsGameOver = true;
        Winner = winner;
        Time.timeScale = 0f;
        OnRaceFinished?.Invoke(winner);

        if (_returnToMenuDelay > 0f)
        {
            StartCoroutine(ReturnToMainMenuAfterDelay());
        }
        else
        {
            ReturnToMainMenu();
        }
    }

    private IEnumerator ReturnToMainMenuAfterDelay()
    {
        yield return new WaitForSecondsRealtime(_returnToMenuDelay);
        ReturnToMainMenu();
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        var launcher = FindFirstObjectByType<PythonServerLauncher>();
        if (launcher != null)
        {
            launcher.StopServer();
        }

        if (!string.IsNullOrWhiteSpace(_mainMenuSceneName))
        {
            SceneManager.LoadScene(_mainMenuSceneName);
        }
    }

    private int CompareEntries(VehicleEntry a, VehicleEntry b)
    {
        int lapCmp = b.Lap.CompareTo(a.Lap);
        if (cpCmpIsZero(lapCmp, out int result)) return result;

        int cpCmp = b.Tracker.CurrentCheckpointIndex.CompareTo(a.Tracker.CurrentCheckpointIndex);
        if (cpCmp != 0) return cpCmp;

        float distA = GetDistanceToNextCheckpoint(a.Tracker);
        float distB = GetDistanceToNextCheckpoint(b.Tracker);
        return distA.CompareTo(distB);
    }

    private static bool cpCmpIsZero(int cmp, out int result)
    {
        result = cmp;
        return cmp != 0;
    }

    private float GetDistanceToNextCheckpoint(CheckpointTracker tracker)
    {
        if (tracker == null || GameManager.Instance == null || GameManager.Instance.Checkpoints == null)
            return float.MaxValue;

        var checkpoints = GameManager.Instance.Checkpoints;
        if (checkpoints.Count == 0) return float.MaxValue;

        int nextIdx = tracker.CurrentCheckpointIndex % checkpoints.Count;
        BoxCollider cp = checkpoints[nextIdx];
        if (cp == null) return float.MaxValue;

        Vector3 target = cp.enabled ? cp.bounds.center : cp.transform.TransformPoint(cp.center);
        return Vector3.Distance(tracker.transform.position, target);
    }

    public int GetLap(CheckpointTracker tracker) => _standings.Find(e => e.Tracker == tracker)?.Lap ?? 0;
    public float GetTime(CheckpointTracker tracker) => _standings.Find(e => e.Tracker == tracker)?.Time ?? 0f;

    private void OnDestroy()
    {
        foreach (var entry in _standings)
        {
            if (entry.Tracker != null)
                entry.Tracker.OnCheckpointPassed -= entry.MarkCheckpoint;
        }
    }
}