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

        if (FindFirstObjectByType<SplineInstantiate>() != null)
        {
            CollectCheckpoints();
        }
    }

    private void Start()
    {
        if (_checkpoints.Count == 0 && FindFirstObjectByType<SplineInstantiate>() != null)
        {
            CollectCheckpoints();
        }
    }
    public void LoadVehicles()
    {
        // CarController her vehicle için ortaktır.
        CarController[] controllers = FindObjectsByType<CarController>(FindObjectsSortMode.None);
        Vehicles = new Transform[controllers.Length];
        for (int i = 0; i < controllers.Length; i++)
        {
            Vehicles[i] = controllers[i].transform;
        }
    }

    // GetNearestPoint içindeki "out f" spline üzerindeki checkpoint konumunu aktarır.
    // Böylelikle bu değere göre sıralayabiliriz.
    // İlgili diziye sıralı olarak dolduruluyor.
    private void CollectCheckpoints()
    {
        _checkpoints.Clear();

        if (_checkpointInstantiator == null)
        {
            _checkpointInstantiator = FindFirstObjectByType<SplineInstantiate>();
            if (_checkpointInstantiator == null)
            {
                Debug.LogError("GameManager: Sahnede SplineInstantiate bulunamadı!", this);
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
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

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
    }
}
