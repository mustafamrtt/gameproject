using System;
using System.Collections.Generic;
using UnityEngine;

public class CarController : MonoBehaviour
{
    [SerializeField] private WheelCollider _frontL, _frontR, _rearL, _rearR;
    [SerializeField] private float _maxSteerAngle = 30f;
    [SerializeField, Range(0.1f, 1f)] private float _minSteerFactor = 0.35f;
    [SerializeField] private float _steerFadeSpeed = 35f;
    [SerializeField] private float _maxMotorTorque = 1200f;
    [SerializeField] private float _maxBrakeTorque = 2500f;
    [SerializeField, Range(0f, 1f)] private float _frontBrakeRatio = 0.45f;
    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        GameObject container = GameObject.Find("SkillContainer");
        if (container != null)
            _skillContainer = container.transform;
    }

    #region Movement
    public void Steer(float steerInput)
    {
        float speed = _rb != null ? _rb.linearVelocity.magnitude : 0f;
        float t = Mathf.Clamp01(speed / Mathf.Max(_steerFadeSpeed, 0.1f));
        float speedFactor = Mathf.Lerp(1f, _minSteerFactor, t);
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
        float frontTorque = torque * _frontBrakeRatio;
        _frontL.brakeTorque = frontTorque;
        _frontR.brakeTorque = frontTorque;
        _rearL.brakeTorque = torque;
        _rearR.brakeTorque = torque;
    }
    #endregion

    #region Skills
    [SerializeField] private GameObject _laserPrefab, _bombPrefab, _oilPrefab;
    private Transform _skillContainer;

    [SerializeField] private Vector3 _firePoint = new Vector3(0f, 0f, 1f);
    [SerializeField] private float _bombHeight = 2.0f;
    [SerializeField] private float _fireWidth = 2.0f;

    #region cooldown
    private bool _overLaserInterval => Time.time > _fireTime + _laserInterval;
    private float _fireTime;
    [SerializeField] float _laserInterval = 1.0f;
    #endregion

    private int _laserCharges = 5, _currentCharges = 5;
    [SerializeField] float _scanRadius = 50.0f;

    private readonly Dictionary<string, bool> _skills = new()
    {
        { "Laser", false },
        { "Bomb", false },
        { "Oil", false }
    };

    public bool HasAnySkill => _skills.ContainsValue(true);
    public bool IsLaserReady => _skills["Laser"] && _overLaserInterval;
    public bool IsBombReady => _skills["Bomb"];
    public bool IsOilReady => _skills["Oil"];

    public bool TryAcquireSkill(string skillName)
    {
        if (!_skills.ContainsKey(skillName))
        {
            Debug.LogWarning($"Geçersiz skill adı: '{skillName}'");
            return false;
        }

        _skills["Laser"] = false;
        _skills["Bomb"] = false;
        _skills["Oil"] = false;

        _skills[skillName] = true;
        _currentCharges = skillName == "Laser" ? _laserCharges : 0;

        return true;
    }

    public void FireLaser()
    {
        if (!_overLaserInterval || !_skills["Laser"]) return;

        Vector3 fireOrigin = transform.position + transform.rotation * _firePoint;

        for (int i = -1; i <= 1; i += 2)
        {
            Transform laser = Instantiate(_laserPrefab, _skillContainer).transform;
            laser.position = fireOrigin + transform.right * (i * _fireWidth);
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            laser.rotation = Quaternion.LookRotation(flatForward, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            laser.GetComponent<LaserController>().projectiledFrom = gameObject;
        }

        if (Audio.Skill.Instance != null)
        {
            Audio.Skill.Instance.PlayLaser(transform.position);
        }

        _fireTime = Time.time;
        _currentCharges--;

        if (_currentCharges <= 0)
        {
            _skills["Laser"] = false;
        }
    }

    public void ThrowBomb()
    {
        if (!_skills["Bomb"]) return;

        Transform target = Scan();
        if (!target) return;

        Transform bomb = Instantiate(_bombPrefab, _skillContainer).transform;
        bomb.position = transform.position + transform.up * _bombHeight;

        BombController controller = bomb.GetComponent<BombController>();
        controller.target = target;
        controller.projectiledFrom = gameObject;
        _skills["Bomb"] = false;
    }

    public void DropOil()
    {
        if (!_skills["Oil"]) return;

        Transform oil = Instantiate(_oilPrefab, _skillContainer).transform;
        oil.position = transform.position - transform.forward * 2.0f;

        if (Audio.Skill.Instance != null)
        {
            Audio.Skill.Instance.PlayOilDrop(transform.position);
        }

        _skills["Oil"] = false;
    }

    private Transform Scan()
    {
        if (GameManager.Instance == null || GameManager.Instance.Vehicles == null) return null;

        Transform target = null;
        float minDistSqr = _scanRadius * _scanRadius;

        foreach (Transform v in GameManager.Instance.Vehicles)
        {
            if (v == null || v == transform) continue;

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