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

    public void Steer(float steerInput)
    {
        float angle = Mathf.Clamp(steerInput, -1f, 1f) * _maxSteerAngle * (2/_rb.linearVelocity.magnitude);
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
}