using UnityEngine;

public class RoadSlimeProjector : MonoBehaviour
{
    [Header("Road Detection")]
    [SerializeField] private string _roadTag = "Road";
    [SerializeField] private float _raycastDistance = 5f;
    [SerializeField] private float _surfaceOffset = 0.02f;

    [Header("Slime Projection Settings")]
    [SerializeField] private Vector2 _projectionSize = new(3.5f, 4.5f);
    [SerializeField] private int _textureResolution = 256;
    [SerializeField] private int _gridSubdivisions = 10;
    [SerializeField] private Color _slimeBaseColor = new(0.15f, 0.85f, 0.12f, 0.88f);
    [SerializeField] private Color _slimeCoreColor = new(0.45f, 1.0f, 0.25f, 0.95f);

    private Texture2D _slimeTexture;
    private Material _projectionMaterial;
    private Mesh _projectionMesh;

    private void Start()
    {
        ProjectOntoRoad();
    }

    public void ProjectOntoRoad()
    {
        if (!TryFindRoadSurface(out RaycastHit roadHit, out Collider roadCollider))
            return;

        Vector3 forwardOnRoad = Vector3.ProjectOnPlane(transform.forward, roadHit.normal);
        if (forwardOnRoad.sqrMagnitude < 0.001f)
            forwardOnRoad = Vector3.ProjectOnPlane(Vector3.forward, roadHit.normal);

        Quaternion surfaceRotation = Quaternion.LookRotation(forwardOnRoad.normalized, roadHit.normal);
        transform.SetPositionAndRotation(roadHit.point + roadHit.normal * _surfaceOffset, surfaceRotation);

        CleanupResources();

        _slimeTexture = GenerateCurvedSlimeTexture(_textureResolution);
        _projectionMesh = BuildProjectedMesh(roadCollider, roadHit.normal);

        GameObject projectionObj = new("SlimeRoadProjection");
        projectionObj.transform.SetParent(transform, false);

        MeshFilter meshFilter = projectionObj.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = projectionObj.AddComponent<MeshRenderer>();
        meshFilter.sharedMesh = _projectionMesh;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        _projectionMaterial = new Material(shader);
        _projectionMaterial.mainTexture = _slimeTexture;

        if (_projectionMaterial.HasProperty("_BaseMap"))
            _projectionMaterial.SetTexture("_BaseMap", _slimeTexture);
        if (_projectionMaterial.HasProperty("_BaseColor"))
            _projectionMaterial.SetColor("_BaseColor", Color.white);
        if (_projectionMaterial.HasProperty("_Surface"))
        {
            _projectionMaterial.SetFloat("_Surface", 1f);
            _projectionMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _projectionMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _projectionMaterial.SetInt("_ZWrite", 0);
            _projectionMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _projectionMaterial.renderQueue = 3000;
        }

        meshRenderer.sharedMaterial = _projectionMaterial;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    private bool TryFindRoadSurface(out RaycastHit roadHit, out Collider roadCollider)
    {
        roadHit = default;
        roadCollider = null;

        Vector3 origin = transform.position + Vector3.up * 1.5f;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, _raycastDistance, ~0, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;

            bool isRoad = (!string.IsNullOrEmpty(_roadTag) && col.CompareTag(_roadTag)) ||
                          col.gameObject.name.IndexOf("Road", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                          (col.transform.parent != null && col.transform.parent.name.IndexOf("Road", System.StringComparison.OrdinalIgnoreCase) >= 0);

            if (isRoad && hits[i].distance < closestDist)
            {
                closestDist = hits[i].distance;
                roadHit = hits[i];
                roadCollider = col;
            }
        }

        return roadCollider != null;
    }

    private Mesh BuildProjectedMesh(Collider roadCollider, Vector3 fallbackNormal)
    {
        int cols = Mathf.Max(2, _gridSubdivisions);
        int rows = Mathf.Max(2, _gridSubdivisions);

        Vector3[] vertices = new Vector3[(cols + 1) * (rows + 1)];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[cols * rows * 6];

        float halfW = _projectionSize.x * 0.5f;
        float halfL = _projectionSize.y * 0.5f;

        int v = 0;
        for (int z = 0; z <= rows; z++)
        {
            float tz = (float)z / rows;
            float localZ = Mathf.Lerp(-halfL, halfL, tz);

            for (int x = 0; x <= cols; x++)
            {
                float tx = (float)x / cols;
                float localX = Mathf.Lerp(-halfW, halfW, tx);

                Vector3 worldSample = transform.TransformPoint(new Vector3(localX, 0.5f, localZ));
                Ray ray = new(worldSample, -fallbackNormal);

                if (roadCollider.Raycast(ray, out RaycastHit hit, 2.0f))
                    vertices[v] = transform.InverseTransformPoint(hit.point + hit.normal * _surfaceOffset);
                else
                    vertices[v] = new Vector3(localX, 0f, localZ);

                uvs[v] = new Vector2(tx, tz);
                v++;
            }
        }

        int t = 0;
        for (int z = 0; z < rows; z++)
        {
            for (int x = 0; x < cols; x++)
            {
                int i0 = z * (cols + 1) + x;
                int i1 = i0 + 1;
                int i2 = i0 + (cols + 1);
                int i3 = i2 + 1;

                triangles[t++] = i0;
                triangles[t++] = i2;
                triangles[t++] = i1;

                triangles[t++] = i1;
                triangles[t++] = i2;
                triangles[t++] = i3;
            }
        }

        Mesh mesh = new() { name = "SlimeProjectionMesh" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private Texture2D GenerateCurvedSlimeTexture(int size)
    {
        Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];
        float seed = Random.Range(0f, 100f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;

                float curveOffset = Mathf.Sin(ny * 3.2f + seed) * 0.28f + Mathf.Cos(ny * 1.7f) * 0.12f;
                float dx = (nx - curveOffset) * 1.25f;
                float dy = ny * 0.92f;

                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                float wave = Mathf.Sin(angle * 3f + seed) * 0.14f
                           + Mathf.Cos(angle * 5f - ny * 4f) * 0.08f
                           + (Mathf.PerlinNoise(nx * 2.5f + seed, ny * 2.5f + seed) - 0.5f) * 0.22f;

                float radius = 0.62f + wave;

                if (dist > radius)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float edgeAlpha = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(radius - 0.09f, radius, dist));
                float coreRibbon = Mathf.Abs(Mathf.Sin((dist * 7f) + Mathf.Sin(ny * 4f + seed)));
                Color col = Color.Lerp(_slimeBaseColor, _slimeCoreColor, coreRibbon * 0.65f);
                col.a *= edgeAlpha;

                pixels[y * size + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private void CleanupResources()
    {
        if (_slimeTexture != null) Destroy(_slimeTexture);
        if (_projectionMaterial != null) Destroy(_projectionMaterial);
        if (_projectionMesh != null) Destroy(_projectionMesh);
    }

    private void OnDestroy()
    {
        CleanupResources();
    }
}