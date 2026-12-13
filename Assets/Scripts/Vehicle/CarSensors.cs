using Unity.Burst.Intrinsics;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

public class CarSensors : MonoBehaviour
{
    // SENSOR ORDER: CLOCKWISE
    [SerializeField] private Transform[] _sensors;
    // WHEEL ORDER: [0: FL], [1: FR], [2, RL], [3, RR] 
    [SerializeField] private WheelCollider[] _wheels;
    // Raycast sadece kenar çarpışmaları için.
    [SerializeField] private LayerMask _edgeLayer;
    [SerializeField] private SplineContainer _trackSpline;
    private Rigidbody _rb;
    private float[] _edgeStates;
    private float[] _nearestDelta = new float[2];
    private float _temp_max_speed = 35f; // Daha sonra scriptable object içerisine taşınacak

    private void Awake()
    {
        _edgeStates = new float[_sensors.Length];
        _rb = GetComponent<Rigidbody>();
        if (_trackSpline == null)
        {
            _trackSpline = FindFirstObjectByType<SplineContainer>();
        }
    }

    // [0: NO SIGHT], [1: COLLISION]
    public float[] EdgeStates(float maxDistance)
    {
        for (int i = 0; i < _sensors.Length; i++)
        {
            Vector3 origin = _sensors[i].position;
            Vector3 dir = _sensors[i].forward;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, _edgeLayer))
            {
                float sign = 1f;
                if (_trackSpline != null)
                {
                    Vector3 localHit = _trackSpline.transform.InverseTransformPoint(hit.point);
                    SplineUtility.GetNearestPoint(_trackSpline.Spline, localHit, out float3 nearestLocal, out _);
                    Vector3 nearestWorld = _trackSpline.transform.TransformPoint(nearestLocal);
                    sign = Vector3.Dot(hit.normal, nearestWorld - hit.point) >= 0f ? 1f : -1f;
                }
                _edgeStates[i] = sign * (1f - (hit.distance / maxDistance));

                Debug.DrawRay(origin, dir * hit.distance, sign > 0f ? Color.red : Color.yellow);
            }
            else
            {
                Debug.DrawRay(origin, dir * maxDistance, Color.green);
                _edgeStates[i] = 0f;
            }
        }

        return _edgeStates;
    }
    public float ForwardSpeedState()
    {
        float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
        return Mathf.Clamp(forwardSpeed / _temp_max_speed, -1f, 1f);
    }
    public float OffTrackWheelState()
    {
        int outCount = 0;
        foreach(WheelCollider w in _wheels)
        {
            if(w.GetGroundHit(out WheelHit hit))
            {
                GameObject go = hit.collider.gameObject;
                if(go.CompareTag("Road")) continue;
                if(go.CompareTag("Ground")) outCount++;
            }
        }
        return outCount*1.0f/4;
    }
    public float[] NearestVehicleDeltaState(float maxRange)
    {
        float minSqr = maxRange * maxRange;
        Vector3 bestDelta = Vector3.zero;
        bool found = false;

        if (GameManager.Instance == null || GameManager.Instance.Vehicles == null)
        {
            _nearestDelta[0] = 0f;
            _nearestDelta[1] = 1f;
            return _nearestDelta;
        }

        foreach (Transform v in GameManager.Instance.Vehicles)
        {
            if (v == null || v == transform) continue;

            Vector3 delta = v.position - transform.position;
            float sqrMag = delta.sqrMagnitude;
            if (sqrMag < minSqr)
            {
                minSqr = sqrMag;
                bestDelta = delta;
                found = true;
            }
        }

        if (!found)
        {
            _nearestDelta[0] = 0f;
            _nearestDelta[1] = 1f;
            return _nearestDelta;
        }

        _nearestDelta[0] = Mathf.Clamp(Vector3.Dot(bestDelta, transform.right) / maxRange, -1f, 1f);
        _nearestDelta[1] = Mathf.Clamp(Vector3.Dot(bestDelta, transform.forward) / maxRange, -1f, 1f);
        return _nearestDelta;
    }
    public float[] NearestTargetDeltaState(float scanLength, LayerMask targetLayer)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, scanLength, targetLayer, QueryTriggerInteraction.Collide);

        float minDistSq = scanLength * scanLength;
        Vector3 closestLocal = Vector3.zero;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null || !col.gameObject.activeInHierarchy) continue;

            Vector3 delta = col.bounds.center - transform.position;
            delta.y = 0f;

            float distSq = delta.sqrMagnitude;
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                closestLocal = transform.InverseTransformDirection(delta);
                found = true;
            }
        }

        if (!found)
            return new float[] { 0f, 0f };

        return new float[]
        {
            Mathf.Clamp(closestLocal.x / scanLength, -1f, 1f),
            Mathf.Clamp(closestLocal.z / scanLength, -1f, 1f)
        };
    }
}