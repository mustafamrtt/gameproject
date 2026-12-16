using System;
using UnityEngine;

public class CheckpointTracker : MonoBehaviour
{
    private int _currentCheckpointIndex, _currentLap;
    public int CurrentCheckpointIndex => _currentCheckpointIndex;
    public int CurrentLap => _currentLap;
    private bool _raceStarted = false; public bool raceStarted => _raceStarted;
    public event Action OnCheckpointPassed;
    public BoxCollider NextCheckpoint => GetValidCurrentCheckpoint(false);

    private BoxCollider GetValidCurrentCheckpoint(bool warnOnNull)
    {
        var list = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (list == null || list.Count == 0) return null;

        int count = list.Count;
        int startIndex = ((_currentCheckpointIndex % count) + count) % count;

        for (int offset = 0; offset < count; offset++)
        {
            int candidateIndex = (startIndex + offset) % count;
            BoxCollider cp = list[candidateIndex];
            if (cp != null && cp.enabled && cp.gameObject.activeInHierarchy)
            {
                if (offset > 0)
                {
                    if (warnOnNull)
                    {
                        Debug.LogWarning($"[CheckpointTracker:{name}] Checkpoint[{startIndex}] null/pasif; bir sonraki geçerli checkpoint'e (index={candidateIndex}) geçildi.");
                    }
                    _currentCheckpointIndex = candidateIndex;
                }
                else
                {
                    _currentCheckpointIndex = startIndex;
                }
                return cp;
            }
        }

        if (warnOnNull)
        {
            Debug.LogWarning($"[CheckpointTracker:{name}] Listede geçerli (null olmayan) checkpoint bulunamadı!");
        }
        return null;
    }

    // Checkpoint state
    public float[] GetClosestCheckpointPosition()
    {
        TryAdvanceIfPassedByPlane();

        var checkpoints = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (checkpoints == null || checkpoints.Count == 0) return new float[2];

        BoxCollider checkpoint = GetValidCurrentCheckpoint(true);
        if (checkpoint == null) return new float[2];

        int count = checkpoints.Count;
        int index = _currentCheckpointIndex;
        BoxCollider prevCheckpoint = null;
        for (int step = 1; step <= count; step++)
        {
            int prevIdx = (index - step + count) % count;
            if (checkpoints[prevIdx] != null && checkpoints[prevIdx].enabled && checkpoints[prevIdx].gameObject.activeInHierarchy)
            {
                prevCheckpoint = checkpoints[prevIdx];
                break;
            }
        }

        Vector3 cpWorldPos = checkpoint.transform.TransformPoint(checkpoint.center);
        float maxDistance = prevCheckpoint != null
            ? (cpWorldPos - prevCheckpoint.transform.TransformPoint(prevCheckpoint.center)).magnitude
            : 1f;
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

    public float GetDistanceToNextCheckpoint()
    {
        BoxCollider cp = GetValidCurrentCheckpoint(false);
        if (cp == null) return -1f;

        Vector3 closest = cp.ClosestPoint(transform.position);
        Vector3 delta = closest - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    public bool TryGetCurrentTargetPosition(out Vector3 targetPos)
    {
        TryAdvanceIfPassedByPlane();

        BoxCollider cp = GetValidCurrentCheckpoint(true);
        if (cp == null)
        {
            targetPos = Vector3.zero;
            return false;
        }

        targetPos = cp.transform.TransformPoint(cp.center);
        return true;
    }

    public void ResetTracker()
    {
        _currentCheckpointIndex = 0;
        _currentLap = 0;
    }

    public void SetCheckpointIndex(int index)
    {
        var list = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (list == null || list.Count == 0)
        {
            _currentCheckpointIndex = 0;
        }
        else
        {
            _currentCheckpointIndex = ((index % list.Count) + list.Count) % list.Count;
        }
        _currentLap = 0;
    }

    public bool ResetToRandomCheckpoint(out Vector3 spawnPos, out Quaternion spawnRot)
    {
        return ResetToRandomCheckpoint(float.NaN, out spawnPos, out spawnRot);
    }

    public bool ResetToRandomCheckpoint(float spawnY, out Vector3 spawnPos, out Quaternion spawnRot)
    {
        return ResetToRandomCheckpoint(spawnY, 0f, 2.0f, 3.0f, out spawnPos, out spawnRot);
    }

    public bool ResetToRandomCheckpoint(
        float spawnY,
        float offTrackSpawnChance,
        float offTrackMinOffset,
        float offTrackMaxOffset,
        out Vector3 spawnPos,
        out Quaternion spawnRot)
    {
        var checkpoints = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (checkpoints == null || checkpoints.Count < 2)
        {
            ResetTracker();
            spawnPos = transform.position;
            spawnRot = transform.rotation;
            return false;
        }

        int count = checkpoints.Count;
        int startCp = UnityEngine.Random.Range(0, count);
        int cpIndex = -1;
        for (int offset = 0; offset < count; offset++)
        {
            int idx = (startCp + offset) % count;
            if (checkpoints[idx] != null && checkpoints[idx].enabled && checkpoints[idx].gameObject.activeInHierarchy)
            {
                cpIndex = idx;
                break;
            }
        }

        if (cpIndex < 0)
        {
            ResetTracker();
            spawnPos = transform.position;
            spawnRot = transform.rotation;
            return false;
        }

        int nextIndex = (cpIndex + 1) % count;
        for (int offset = 1; offset <= count; offset++)
        {
            int idx = (cpIndex + offset) % count;
            if (checkpoints[idx] != null && checkpoints[idx].enabled && checkpoints[idx].gameObject.activeInHierarchy)
            {
                nextIndex = idx;
                break;
            }
        }

        BoxCollider cp = checkpoints[cpIndex];
        BoxCollider nextCp = checkpoints[nextIndex];

        Vector3 cpCenter = cp.transform.TransformPoint(cp.center);
        Vector3 nextCenter = nextCp.transform.TransformPoint(nextCp.center);

        Vector3 forward = nextCenter - cpCenter;
        forward.y = 0f;

        spawnRot = forward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : cp.transform.rotation;

        Vector3 right = spawnRot * Vector3.right;
        bool spawnOffTrack = offTrackSpawnChance > 0f && UnityEngine.Random.value < offTrackSpawnChance;
        float lateralOffset;
        if (spawnOffTrack)
        {
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            float dist = UnityEngine.Random.Range(Mathf.Min(offTrackMinOffset, offTrackMaxOffset), Mathf.Max(offTrackMinOffset, offTrackMaxOffset));
            lateralOffset = side * dist;
            float yawJitter = UnityEngine.Random.Range(-15f, 15f);
            spawnRot *= Quaternion.Euler(0f, yawJitter, 0f);
        }
        else
        {
            lateralOffset = UnityEngine.Random.Range(-0.6f, 0.6f);
        }

        float y = float.IsNaN(spawnY) ? cpCenter.y + 0.5f : spawnY;
        spawnPos = new Vector3(cpCenter.x, y, cpCenter.z) + right * lateralOffset;

        _currentCheckpointIndex = nextIndex;
        _currentLap = 0;
        return true;
    }

    public bool TryGetLastPassedCheckpointPose(float spawnY, out Vector3 pos, out Quaternion rot)
    {
        var checkpoints = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (checkpoints == null || checkpoints.Count == 0)
        {
            pos = transform.position;
            rot = transform.rotation;
            return false;
        }

        int count = checkpoints.Count;
        BoxCollider targetCp = GetValidCurrentCheckpoint(false);
        if (targetCp == null)
        {
            pos = transform.position;
            rot = transform.rotation;
            return false;
        }

        int targetIdx = _currentCheckpointIndex;
        BoxCollider prevCp = targetCp;
        for (int step = 1; step <= count; step++)
        {
            int prevIdx = (targetIdx - step + count) % count;
            if (checkpoints[prevIdx] != null && checkpoints[prevIdx].enabled && checkpoints[prevIdx].gameObject.activeInHierarchy)
            {
                prevCp = checkpoints[prevIdx];
                break;
            }
        }

        Vector3 prevCenter = prevCp.transform.TransformPoint(prevCp.center);
        Vector3 targetCenter = targetCp.transform.TransformPoint(targetCp.center);
        Vector3 forward = targetCenter - prevCenter;
        forward.y = 0f;

        rot = forward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : prevCp.transform.rotation;

        float y = float.IsNaN(spawnY) ? prevCenter.y + 0.5f : spawnY;
        pos = new Vector3(prevCenter.x, y, prevCenter.z);
        return true;
    }

    public bool TryGetNearestSafeRecoveryPose(float spawnY, out Vector3 pos, out Quaternion rot)
    {
        var checkpoints = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (checkpoints == null || checkpoints.Count == 0)
        {
            pos = transform.position;
            rot = transform.rotation;
            return false;
        }

        int count = checkpoints.Count;
        BoxCollider targetCp = GetValidCurrentCheckpoint(false);
        if (targetCp == null)
        {
            pos = transform.position;
            rot = transform.rotation;
            return false;
        }

        int targetIdx = _currentCheckpointIndex;
        BoxCollider prevCp = targetCp;
        for (int step = 1; step <= count; step++)
        {
            int prevIdx = (targetIdx - step + count) % count;
            if (checkpoints[prevIdx] != null && checkpoints[prevIdx].enabled && checkpoints[prevIdx].gameObject.activeInHierarchy)
            {
                prevCp = checkpoints[prevIdx];
                break;
            }
        }

        Vector3 prevCenter = prevCp.transform.TransformPoint(prevCp.center);
        Vector3 targetCenter = targetCp.transform.TransformPoint(targetCp.center);
        Vector3 segment = targetCenter - prevCenter;
        segment.y = 0f;
        float segLen = segment.magnitude;
        Vector3 forward = segLen > 0.001f ? segment / segLen : prevCp.transform.forward;

        rot = forward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : prevCp.transform.rotation;

        Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
        float distToPrev = Vector3.Distance(flatPos, new Vector3(prevCenter.x, 0f, prevCenter.z));
        float distToTarget = Vector3.Distance(flatPos, new Vector3(targetCenter.x, 0f, targetCenter.z));

        Vector3 chosenPoint;
        if (distToTarget < distToPrev && segLen > 4f)
        {
            float backOffset = Mathf.Min(3.5f, segLen * 0.35f);
            chosenPoint = targetCenter - forward * backOffset;
        }
        else
        {
            chosenPoint = prevCenter;
        }

        float y = float.IsNaN(spawnY) ? chosenPoint.y + 0.5f : spawnY;
        pos = new Vector3(chosenPoint.x, y, chosenPoint.z);
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        var list = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (list == null || list.Count == 0) return;
        if (!_raceStarted && other == list[0]) _raceStarted = true;

        BoxCollider current = GetValidCurrentCheckpoint(false);
        if (current == null) return;

        int count = list.Count;
        int currentIdx = _currentCheckpointIndex;
        int maxForwardWindow = Mathf.Min(8, Mathf.Max(1, count / 3));

        for (int offset = 0; offset <= maxForwardWindow; offset++)
        {
            int idx = (currentIdx + offset) % count;
            BoxCollider candidate = list[idx];
            if (candidate != null && candidate.enabled && candidate.gameObject.activeInHierarchy && other == candidate)
            {
                AdvanceCheckpoint(offset + 1, count);
                return;
            }
        }
        OnCheckpointPassed?.Invoke();
    }

    private void TryAdvanceIfPassedByPlane()
    {
        var list = GameManager.Instance != null ? GameManager.Instance.Checkpoints : null;
        if (list == null || list.Count < 2) return;

        // Tek çağrıda en fazla 2 checkpoint ilerle (tur atlama/hileyi önler)
        for (int attempt = 0; attempt < 2; attempt++)
        {
            BoxCollider current = GetValidCurrentCheckpoint(false);
            if (current == null) return;

            int count = list.Count;
            int currIdx = _currentCheckpointIndex;
            BoxCollider next = null;
            for (int step = 1; step <= count; step++)
            {
                int idx = (currIdx + step) % count;
                if (list[idx] != null && list[idx].enabled && list[idx].gameObject.activeInHierarchy)
                {
                    next = list[idx];
                    break;
                }
            }
            if (next == null || next == current) return;

            Vector3 currPos = current.transform.TransformPoint(current.center);
            Vector3 nextPos = next.transform.TransformPoint(next.center);
            Vector3 seg = nextPos - currPos;
            seg.y = 0f;
            float segLen = seg.magnitude;
            if (segLen < 0.5f) return;

            Vector3 forward = seg / segLen;
            Vector3 toCar = transform.position - currPos;
            toCar.y = 0f;

            float along = Vector3.Dot(toCar, forward);
            float lateral = (toCar - forward * along).magnitude;

            // Araç mevcut checkpoint düzlemini ileri yönde geçtiyse ve pist koridoru içindeyse (kenardan/çimden geçse bile) ilerlet
            if (along > 1.5f && along < segLen + 8f && lateral <= 20f)
            {
                if (!_raceStarted && currIdx == 0) _raceStarted = true;
                AdvanceCheckpoint(1, count);
            }
            else
            {
                break;
            }
        }
    }

    private void AdvanceCheckpoint(int steps, int count)
    {
        if (!_raceStarted)
            _raceStarted = true;

        _currentCheckpointIndex += steps;
        while (_currentCheckpointIndex >= count)
        {
            _currentCheckpointIndex -= count;
            _currentLap++;
        }
        OnCheckpointPassed?.Invoke();
    }
    private void FixedUpdate()
    {
        TryAdvanceIfPassedByPlane();
    }
}
