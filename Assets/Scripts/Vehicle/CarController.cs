using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
    [SerializeField] private WheelCollider _frontL, _frontR, _rearL, _rearR;
    [SerializeField] private float _maxSteerAngle = 30f;
    [SerializeField] private float _maxMotorTorque = 1200f;
    [SerializeField] private float _maxBrakeTorque = 2500f;
    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

#region Movement
    public void Steer(float steerInput)
    {
        float speedFactor = Mathf.Clamp01(2f / Mathf.Max(_rb.linearVelocity.magnitude, 0.1f));
        float angle = Mathf.Clamp(steerInput, -1f, 1f) * _maxSteerAngle * speedFactor;
        _frontL.steerAngle = angle;
        _frontR.steerAngle = angle;
    }

    public void Throttle(float throttleInput)
    {
        SetBrake(0f);
        float torque = Mathf.Clamp(throttleInput, -1f, 1f) * _maxMotorTorque;
        _rearL.motorTorque = torque;
        _rearR.motorTorque = torque;
    }

    public void Brake(float brakeInput)
    {
        _rearL.motorTorque = 0f;
        _rearR.motorTorque = 0f;
        SetBrake(Mathf.Clamp01(brakeInput) * _maxBrakeTorque);
    }

    private void SetBrake(float torque)
    {
        _frontL.brakeTorque = torque;
        _frontR.brakeTorque = torque;
        _rearL.brakeTorque = torque;
        _rearR.brakeTorque = torque;
    }
#endregion

#region Skills
    [SerializeField] private GameObject _laserPrefab, _bombPrefab, _oilPrefab;
    [SerializeField] private Transform _laserContainer, _bombContainer, _oilContainer;

    [SerializeField] private Transform _firePoint;
    [SerializeField] private float _bombHeight = 2.0f;
    [SerializeField] private float _fireWidth = 2.0f;

    #region cooldown
    private bool _canLaser => Time.time > _fireTime + _laserCooldown;
    private bool _canBomb => Time.time > _bombTime + _bombCooldown;
    private bool _canOil => Time.time > _oilTime + _oilCooldown;
    private float _fireTime; private float _bombTime; private float _oilTime;
    [SerializeField] float _laserCooldown = 1.0f, _bombCooldown = 5.0f,  _oilCooldown = 5.0f;
    [SerializeField] float _scanRadius = 50.0f;
    #endregion

    public void FireLaser()
    {
        if (!_canLaser) return;

        for (int i = -1; i <= 1; i += 2)
        {
            Transform laser = Instantiate(_laserPrefab, _laserContainer).transform;
            laser.position = _firePoint.position + transform.right * (i * _fireWidth);
            laser.rotation = Quaternion.Euler(
                laser.eulerAngles.x,
                transform.eulerAngles.y,
                laser.eulerAngles.z
            );
            laser.GetComponent<LaserController>().projectiledFrom = gameObject;
        }

        _fireTime = Time.time;
    }
    public void ThrowBomb()
    {
        if (!_canBomb) return;

        Transform target = Scan();
        if (!target) return;

        Transform bomb = Instantiate(_bombPrefab, _bombContainer).transform;
        bomb.position = transform.position + transform.up * _bombHeight;

        BombController controller = bomb.GetComponent<BombController>();
        controller.target = target;
        controller.projectiledFrom = gameObject;

        _bombTime = Time.time;
    }
    
    public void DropOil()
    {
        if(!_canOil) return;
        
        Transform oil = Instantiate(_oilPrefab, _oilContainer).transform;
        oil.position = transform.position - transform.forward*2.0f;
        _oilTime = Time.time;
    }

    private Transform Scan()
    {
        Transform target = null;
        float minDistSqr = _scanRadius * _scanRadius;

        foreach (Transform v in GameManager.Instance.Vehicles)
        {
            if (v == transform) continue;

            Vector3 offset = v.position - transform.position;
            float distSqr = offset.sqrMagnitude;
            if (distSqr >= minDistSqr) continue;

            float dot = Vector3.Dot(offset.normalized, transform.forward);
            if (dot > 0.0f)
            {
                minDistSqr = distSqr;
                target = v;
            }
        }
        return target;
    }


    #endregion

}