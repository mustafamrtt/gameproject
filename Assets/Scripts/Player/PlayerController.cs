using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private CarController _carController;
    private Rigidbody _rb;
    private PlayerInput _input;
    private InputAction _moveAction;

    private void Awake()
    {
        _input = GetComponent<PlayerInput>();
        _carController = GetComponent<CarController>();
        _rb = GetComponent<Rigidbody>();

        _moveAction = _input.actions["Move"];
    }

    private void Control()
    {
        Vector2 move = _moveAction.ReadValue<Vector2>();
        _carController.Steer(move.x);

        float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);

        bool isBraking = (move.y < -0.05f && forwardSpeed > 0.5f)
                  || (move.y > 0.05f && forwardSpeed < -0.5f);

        if (isBraking) _carController.Brake(1f);
        else _carController.Throttle(move.y);
    }

    private void FixedUpdate()
    {
        Control();
    }
}
