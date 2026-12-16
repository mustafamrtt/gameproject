using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

public class SpawnManager : MonoBehaviour
{
    [Header("Spline & Vehicles")]
    [SerializeField] private SplineContainer _splineContainer;
    [SerializeField] private SimulationManager _simulationManager;
    [SerializeField] private GameObject _playerPrefab;
    [SerializeField] private GameObject _agentPrefab;
    [SerializeField, Min(0)] private int _agentCount = 10;
    [SerializeField, Min(1)] private int _gridColumns = 2;
    [SerializeField, Min(0f)] private float _startBackOffset = 5.0f;
    [SerializeField, Min(1f)] private float _rowSpacing = 6.0f;
    [SerializeField, Min(0f)] private float _columnOffset = 2.5f;
    [SerializeField] private float _carSpawnHeight = 0.5f;
    [SerializeField] private float _carLateralOffset = 3.5f;

    [Header("Skills")]
    [SerializeField] private GameObject[] _prefabs;
    [SerializeField, Range(0f, 1f)] private float _skillDensity = 0.25f;
    [SerializeField, Min(1)] private int _slotsPerCheckpoint = 3;
    [SerializeField] private float _roadWidth = 7.0f;
    [SerializeField] private float _edgeMargin = 1.0f;
    [SerializeField] private float _lateralOffset = 0.0f;
    [SerializeField] private float _spawnHeight = 1.0f;
    [SerializeField, Min(0f)] private float _initialSpawnDelay = 5.0f;
    [SerializeField, Min(0f)] private float _respawnCooldown = 5.0f;

    private readonly List<GameObject> _validPrefabs = new();
    private readonly List<Vector3> _debugCenters = new();
    private readonly List<Vector3> _debugSlots = new();

    private IEnumerator Start()
    {
        yield return new WaitUntil(() =>
            GameManager.Instance != null &&
            GameManager.Instance.Checkpoints != null &&
            GameManager.Instance.Checkpoints.Count > 0 &&
            GameManager.Instance.Checkpoints[0] != null);

        InitializeCars();

        _validPrefabs.Clear();
        if (_prefabs != null)
        {
            for (int i = 0; i < _prefabs.Length; i++)
            {
                if (_prefabs[i] != null)
                    _validPrefabs.Add(_prefabs[i]);
            }
        }

        if (_validPrefabs.Count == 0 || _skillDensity <= 0f) yield break;

        if (_initialSpawnDelay > 0f)
            yield return new WaitForSeconds(_initialSpawnDelay);

        SpawnAllSkills();
    }

    private void InitializeCars()
    {
        if (_splineContainer == null)
        {
            Debug.LogWarning("SpawnManager: _splineContainer atanmamış.");
            return;
        }

        var vehiclesToSpawn = new List<GameObject>(_agentCount + 1);
        if (_playerPrefab != null)
            vehiclesToSpawn.Add(_playerPrefab);

        if (_agentPrefab != null)
        {
            for (int i = 0; i < _agentCount; i++)
                vehiclesToSpawn.Add(_agentPrefab);
        }

        if (vehiclesToSpawn.Count == 0) return;

        for (int i = vehiclesToSpawn.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (vehiclesToSpawn[i], vehiclesToSpawn[j]) = (vehiclesToSpawn[j], vehiclesToSpawn[i]);
        }

        BoxCollider cp0 = GameManager.Instance.Checkpoints[0];
        if (cp0 == null) return;

        Vector3 cp0Center = cp0.transform.TransformPoint(cp0.center);
        float3 localCp0 = _splineContainer.transform.InverseTransformPoint(cp0Center);

        SplineUtility.GetNearestPoint(_splineContainer.Spline, localCp0, out _, out float startT);
        float splineLength = _splineContainer.CalculateLength();
        if (splineLength <= 0.001f) return;

        float halfSpan = (_gridColumns - 1) * 0.5f * _columnOffset;
        var spawnedAgents = new List<CarAIAgent>(_agentCount);

        for (int i = 0; i < vehiclesToSpawn.Count; i++)
        {
            int row = i / _gridColumns;
            int col = i % _gridColumns;

            float distBack = _startBackOffset + row * _rowSpacing;
            float rawT = startT - (distBack / splineLength);
            float t = _splineContainer.Spline.Closed ? Mathf.Repeat(rawT, 1f) : Mathf.Clamp01(rawT);

            Vector3 splinePos = _splineContainer.EvaluatePosition(t);
            Vector3 tangent = _splineContainer.EvaluateTangent(t);
            tangent.y = 0f;

            Quaternion rot = tangent.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(tangent.normalized, Vector3.up)
                : cp0.transform.rotation;

            Vector3 sideAxis = rot * Vector3.right;
            float colPos = -halfSpan + col * _columnOffset;
            Vector3 spawnPos = splinePos + sideAxis * (_carLateralOffset + colPos) + Vector3.up * _carSpawnHeight;

            GameObject spawned = Instantiate(vehiclesToSpawn[i], spawnPos, rot);
            CarAIAgent agent = spawned.GetComponentInChildren<CarAIAgent>();
            if (agent != null)
            {
                spawnedAgents.Add(agent);
            }
        }

        if (_simulationManager == null)
        {
            _simulationManager = FindFirstObjectByType<SimulationManager>();
        }

        if (_simulationManager != null && spawnedAgents.Count > 0)
        {
            _simulationManager.RegisterAgents(spawnedAgents);
        }

        GameManager.Instance?.LoadVehicles();
    }

    private void SpawnAllSkills()
    {
        var checkpoints = GameManager.Instance.Checkpoints;
        int total = checkpoints.Count;
        if (total < 2) return;

        int maxAllowed = total / 2;
        int spawnCount = Mathf.Clamp(Mathf.RoundToInt(total * _skillDensity), 1, maxAllowed);
        float exactStep = (float)total / spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            int index = Mathf.FloorToInt(i * exactStep) % total;
            SpawnRowAtCheckpoint(index);
        }
    }

    private void SpawnRowAtCheckpoint(int checkpointIndex)
    {
        var checkpoints = GameManager.Instance.Checkpoints;
        if (checkpointIndex < 0 || checkpointIndex >= checkpoints.Count) return;

        BoxCollider cp = checkpoints[checkpointIndex];
        if (cp == null) return;

        Vector3 center = cp.transform.TransformPoint(cp.center);

        Vector3 sideAxis = cp.transform.right;
        sideAxis.y = 0f;
        sideAxis.Normalize();

        Vector3 basePos = center + Vector3.up * _spawnHeight + sideAxis * _lateralOffset;
        _debugCenters.Add(basePos);

        float usableWidth = Mathf.Max(0f, _roadWidth - _edgeMargin * 2f);
        float spacing = _slotsPerCheckpoint > 1 ? usableWidth / (_slotsPerCheckpoint - 1) : 0f;
        float halfSpan = (_slotsPerCheckpoint - 1) * 0.5f * spacing;

        for (int i = 0; i < _slotsPerCheckpoint; i++)
        {
            float offset = -halfSpan + i * spacing;
            Vector3 slotPos = basePos + sideAxis * offset;
            _debugSlots.Add(slotPos);

            SpawnRandomAtSlot(slotPos, cp.transform.rotation);
        }
    }

    private void SpawnRandomAtSlot(Vector3 pos, Quaternion rot)
    {
        GameObject prefab = _validPrefabs[UnityEngine.Random.Range(0, _validPrefabs.Count)];
        GameObject instance = Instantiate(prefab, pos, rot, transform);

        SkillContainer container = instance.GetComponentInChildren<SkillContainer>();
        if (container != null)
        {
            container.OnCollected += () =>
            {
                if (isActiveAndEnabled)
                    StartCoroutine(RespawnRoutine(pos, rot));
            };
        }
    }

    private IEnumerator RespawnRoutine(Vector3 pos, Quaternion rot)
    {
        yield return new WaitForSeconds(_respawnCooldown);
        SpawnRandomAtSlot(pos, rot);
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.yellow;
        foreach (Vector3 c in _debugCenters)
            Gizmos.DrawSphere(c, 0.25f);

        Gizmos.color = Color.green;
        foreach (Vector3 s in _debugSlots)
            Gizmos.DrawSphere(s, 0.2f);
    }
}