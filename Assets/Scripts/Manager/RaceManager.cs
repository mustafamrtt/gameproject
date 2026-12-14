using System;
using System.Collections.Generic;
using UnityEngine;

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

    private readonly List<VehicleEntry> _standings = new();
    public IReadOnlyList<VehicleEntry> Standings => _standings;

    private void Start() => RegisterVehicles();

    public void RegisterVehicles()
    {
        foreach (var entry in _standings)
        {
            if (entry.Tracker != null)
                entry.Tracker.OnCheckpointPassed -= entry.MarkCheckpoint;
        }

        _standings.Clear();
        foreach (var tracker in FindObjectsByType<CheckpointTracker>(FindObjectsSortMode.None))
        {
            var entry = new VehicleEntry(tracker);
            tracker.OnCheckpointPassed += entry.MarkCheckpoint;
            _standings.Add(entry);
        }
    }

    private void Update()
    {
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
    }

    private int CompareEntries(VehicleEntry a, VehicleEntry b)
    {
        int lapCmp = b.Lap.CompareTo(a.Lap);
        if (lapCmp != 0) return lapCmp;

        int cpCmp = b.Tracker.CurrentCheckpointIndex.CompareTo(a.Tracker.CurrentCheckpointIndex);
        if (cpCmp != 0) return cpCmp;

        float distA = GetDistanceToNextCheckpoint(a.Tracker);
        float distB = GetDistanceToNextCheckpoint(b.Tracker);
        return distA.CompareTo(distB);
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