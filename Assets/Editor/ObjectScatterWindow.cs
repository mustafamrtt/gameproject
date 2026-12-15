using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

public class ObjectScatterWindow : EditorWindow
{
    private GameObject _ground;
    private GameObject _prefab;
    private Transform _environmentRoot;
    private SplineContainer _splineContainer;
    private float _splineClearance = 8f;

    private Vector2 _spacing = new(5f, 5f);
    private Vector2 _randomOffset = Vector2.zero;
    private bool _randomYRotation = true;
    private Vector2 _scaleRange = new(1f, 1f);
    private bool _alignToSurface = true;

    [MenuItem("Tools/Object Scatterer")]
    public static void ShowWindow()
    {
        GetWindow<ObjectScatterWindow>("Object Scatterer");
    }

    private void OnEnable()
    {
        if (_environmentRoot == null)
        {
            GameObject env = GameObject.Find("Environment");
            if (env != null)
                _environmentRoot = env.transform;
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("Zemin ve Obje Ayarları", EditorStyles.boldLabel);
        _ground = (GameObject)EditorGUILayout.ObjectField("Ground Objesi", _ground, typeof(GameObject), true);
        _prefab = (GameObject)EditorGUILayout.ObjectField("Yayılacak Prefab", _prefab, typeof(GameObject), false);
        _environmentRoot = (Transform)EditorGUILayout.ObjectField("Parent (Environment)", _environmentRoot, typeof(Transform), true);

        EditorGUILayout.Space(6);
        GUILayout.Label("Pist / Spline Koruması", EditorStyles.boldLabel);
        _splineContainer = (SplineContainer)EditorGUILayout.ObjectField("Pist Spline", _splineContainer, typeof(SplineContainer), true);
        _splineClearance = EditorGUILayout.FloatField("Spline Mesafe Sınırı (m)", _splineClearance);

        EditorGUILayout.Space(6);
        GUILayout.Label("Aralık ve Varyasyon", EditorStyles.boldLabel);
        _spacing = EditorGUILayout.Vector2Field("Aralık (X, Z)", _spacing);
        _randomOffset = EditorGUILayout.Vector2Field("Rastgele Sapma (X, Z)", _randomOffset);
        _randomYRotation = EditorGUILayout.Toggle("Rastgele Y Dönüşü", _randomYRotation);
        _scaleRange = EditorGUILayout.Vector2Field("Ölçek Aralığı (Min, Max)", _scaleRange);
        _alignToSurface = EditorGUILayout.Toggle("Yüzey Yüksekliğine Oturt", _alignToSurface);

        EditorGUILayout.Space(10);

        GUI.enabled = _ground != null && _prefab != null && _spacing.x > 0.05f && _spacing.y > 0.05f;
        if (GUILayout.Button("Zemine Yay", GUILayout.Height(32)))
        {
            ScatterObjects();
        }
        GUI.enabled = true;
    }

    private void ScatterObjects()
    {
        if (!TryGetGroundBounds(out Bounds bounds, out Collider groundCollider))
        {
            Debug.LogWarning("Ground objesinde Collider veya Renderer bulunamadı.");
            return;
        }

        Transform envParent = GetOrCreateEnvironmentRoot();

        GameObject groupParent = new($"{_prefab.name}_Scattered");
        Undo.RegisterCreatedObjectUndo(groupParent, "Scatter Objects");
        Undo.SetTransformParent(groupParent.transform, envParent, "Parent To Environment");

        int count = 0;
        for (float x = bounds.min.x; x <= bounds.max.x; x += _spacing.x)
        {
            for (float z = bounds.min.z; z <= bounds.max.z; z += _spacing.y)
            {
                float offsetX = UnityEngine.Random.Range(-_randomOffset.x, _randomOffset.x);
                float offsetZ = UnityEngine.Random.Range(-_randomOffset.y, _randomOffset.y);

                float posX = Mathf.Clamp(x + offsetX, bounds.min.x, bounds.max.x);
                float posZ = Mathf.Clamp(z + offsetZ, bounds.min.z, bounds.max.z);
                float posY = bounds.max.y;

                if (_alignToSurface && groundCollider != null)
                {
                    Ray ray = new(new Vector3(posX, bounds.max.y + 10f, posZ), Vector3.down);
                    if (groundCollider.Raycast(ray, out RaycastHit hit, bounds.size.y + 20f))
                    {
                        posY = hit.point.y;
                    }
                    else
                    {
                        continue;
                    }
                }

                Vector3 spawnPos = new(posX, posY, posZ);

                if (IsNearSpline(spawnPos))
                    continue;

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, groupParent.transform);
                instance.transform.position = spawnPos;

                if (_randomYRotation)
                {
                    instance.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
                }

                float scale = UnityEngine.Random.Range(_scaleRange.x, _scaleRange.y);
                instance.transform.localScale = Vector3.one * scale;

                count++;
            }
        }

        Selection.activeGameObject = groupParent;
        Debug.Log($"{count} adet {_prefab.name} Environment altında yerleştirildi.");
    }

    private Transform GetOrCreateEnvironmentRoot()
    {
        if (_environmentRoot != null)
            return _environmentRoot;

        GameObject existing = GameObject.Find("Environment");
        if (existing != null)
        {
            _environmentRoot = existing.transform;
            return _environmentRoot;
        }

        GameObject created = new("Environment");
        Undo.RegisterCreatedObjectUndo(created, "Create Environment Root");
        _environmentRoot = created.transform;
        return _environmentRoot;
    }

    private bool IsNearSpline(Vector3 worldPos)
    {
        if (_splineContainer == null || _splineClearance <= 0f)
            return false;

        float3 localPoint = _splineContainer.transform.InverseTransformPoint(worldPos);
        float clearanceSq = _splineClearance * _splineClearance;

        foreach (var spline in _splineContainer.Splines)
        {
            SplineUtility.GetNearestPoint(spline, localPoint, out float3 nearestLocal, out _);
            Vector3 nearestWorld = _splineContainer.transform.TransformPoint((Vector3)nearestLocal);

            float dx = worldPos.x - nearestWorld.x;
            float dz = worldPos.z - nearestWorld.z;
            if ((dx * dx + dz * dz) <= clearanceSq)
                return true;
        }

        return false;
    }

    private bool TryGetGroundBounds(out Bounds bounds, out Collider col)
    {
        col = _ground.GetComponentInChildren<Collider>();
        if (col != null)
        {
            bounds = col.bounds;
            return true;
        }

        Renderer rend = _ground.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            bounds = rend.bounds;
            return true;
        }

        bounds = default;
        return false;
    }
}