using System;
using UnityEngine;

public class CheckpointTracker : MonoBehaviour
{
    private int _currentCheckpointIndex, _currentLap;
    public int CurrentCheckpointIndex => _currentCheckpointIndex;
    public int CurrentLap => _currentLap;
    private bool _raceStarted = false; public bool raceStarted => _raceStarted;
    public event Action OnCheckpointPassed;
    public BoxCollider NextCheckpoint
    {
        get
        {
            var list = GameManager.Instance.Checkpoints;
            return (list != null && list.Count > 0) ? list[_currentCheckpointIndex] : null;
        }
    }
    // Checkpoint state
    public float[] GetClosestCheckpointPosition()
    {
        var checkpoints = GameManager.Instance.Checkpoints;
        if (checkpoints == null || checkpoints.Count == 0) return new float[2];
        int index = _currentCheckpointIndex % checkpoints.Count;
        BoxCollider checkpoint = checkpoints[index];
        int previousIndex = (index - 1 + checkpoints.Count) % checkpoints.Count;

        float maxDistance = (checkpoint.transform.position -
            checkpoints[previousIndex].transform.position).magnitude;
        if (maxDistance < 0.01f) maxDistance = 1f;

        Vector3 closest = checkpoint.ClosestPoint(transform.position);
        Vector3 delta = closest - transform.position;
        delta.y = 0f;

        float relX = Vector3.Dot(delta, transform.right);
        float relZ = Vector3.Dot(delta, transform.forward);

        float[] cp = new float[2];
        cp[0] = Mathf.Clamp(relX / maxDistance, -1f, 1f);
        cp[1] = Mathf.Clamp(relZ / maxDistance, -1f, 1f);
        return cp;
    }

    public void ResetTracker()
    {
        _currentCheckpointIndex = 0;
        _currentLap = 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        var list = GameManager.Instance.Checkpoints;
        if (list == null || list.Count == 0) return;
        if(!_raceStarted && other == list[0]) _raceStarted = true;

        if (other == list[_currentCheckpointIndex])
        {
            _currentCheckpointIndex++;
            OnCheckpointPassed?.Invoke();
            if (_currentCheckpointIndex >= list.Count)
            {
                _currentCheckpointIndex = 0;
                _currentLap++;
            }
        }
    }
}
