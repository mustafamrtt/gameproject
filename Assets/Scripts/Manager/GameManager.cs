using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

public class GameManager : MonoBehaviour
{
    #region Singleton_Var
    public static GameManager Instance { get; private set; }
    #endregion

    public Transform[] Vehicles;

    private List<BoxCollider> _checkpoints = new();

    [SerializeField] private SplineInstantiate _checkpointInstantiator;
    public List<BoxCollider> Checkpoints => _checkpoints;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        LoadVehicles();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _checkpoints.Clear();
        _checkpointInstantiator = null;
        LoadVehicles();

        if (FindObjectsByType<SplineInstantiate>(FindObjectsSortMode.None).Length > 0)
        {
            CollectCheckpoints();
        }
    }

    private void Start()
    {
        if (_checkpoints.Count == 0 && FindObjectsByType<SplineInstantiate>(FindObjectsSortMode.None).Length > 0)
        {
            CollectCheckpoints();
        }
    }

    public void LoadVehicles()
    {
        CarController[] controllers = FindObjectsByType<CarController>(FindObjectsSortMode.None);
        Vehicles = new Transform[controllers.Length];
        for (int i = 0; i < controllers.Length; i++)
        {
            Vehicles[i] = controllers[i].transform;
        }
    }

    private SplineInstantiate FindCheckpointInstantiator()
    {
        SplineInstantiate[] all = FindObjectsByType<SplineInstantiate>(FindObjectsSortMode.None);
        SplineInstantiate triggerFallback = null;

        foreach (var inst in all)
        {
            if (inst == null) continue;

            BoxCollider[] cols = inst.GetComponentsInChildren<BoxCollider>(false);
            if (cols.Length == 0)
            {
                inst.UpdateInstances();
                cols = inst.GetComponentsInChildren<BoxCollider>(false);
            }

            bool hasTrigger = false;
            bool hasCheckpointName = inst.name.IndexOf("Checkpoint", StringComparison.OrdinalIgnoreCase) >= 0;

            foreach (var col in cols)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy || !col.isTrigger)
                    continue;

                hasTrigger = true;
                if (col.name.IndexOf("Checkpoint", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasCheckpointName = true;
                    break;
                }
            }

            if (hasTrigger && hasCheckpointName)
                return inst;

            if (hasTrigger && triggerFallback == null)
                triggerFallback = inst;
        }

        return triggerFallback;
    }

    private void CollectCheckpoints()
    {
        _checkpoints.Clear();

        if (_checkpointInstantiator == null)
        {
            _checkpointInstantiator = FindCheckpointInstantiator();
            if (_checkpointInstantiator == null)
            {
                Debug.LogError("GameManager: Sahnede trigger BoxCollider üreten bir SplineInstantiate bulunamadı!", this);
                return;
            }
        }

        BoxCollider[] found = _checkpointInstantiator.GetComponentsInChildren<BoxCollider>(false);
        if (found.Length == 0)
        {
            _checkpointInstantiator.UpdateInstances();
            found = _checkpointInstantiator.GetComponentsInChildren<BoxCollider>(false);
        }

        SplineContainer splineContainer = _checkpointInstantiator.Container;
        if (splineContainer == null)
        {
            Debug.LogError("GameManager: SplineInstantiate üzerindeki Container boş!", _checkpointInstantiator);
            return;
        }

        List<(BoxCollider col, float t)> sorted = new(found.Length);

        foreach (BoxCollider col in found)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy || !col.isTrigger)
                continue;

            Vector3 worldCenter = col.transform.TransformPoint(col.center);
            Vector3 localPos = splineContainer.transform.InverseTransformPoint(worldCenter);
            SplineUtility.GetNearestPoint(splineContainer.Spline, localPos, out _, out float t);
            sorted.Add((col, t));
        }

        sorted.Sort((a, b) => a.t.CompareTo(b.t));

        for (int i = 0; i < sorted.Count; i++)
        {
            _checkpoints.Add(sorted[i].col);
        }

        Debug.Log($"[GameManager] '{_checkpointInstantiator.name}' üzerinden {_checkpoints.Count} checkpoint toplandı.");
    }
}