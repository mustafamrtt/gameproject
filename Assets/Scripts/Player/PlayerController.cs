using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private CarController _carController;
    private Rigidbody _rb;
    private PlayerInput _input;
    private InputAction _moveAction, _fireAction, _throwAction, _dropAction;
    private void Awake()
    {
        _input = GetComponent<PlayerInput>();
        _carController = GetComponent<CarController>();
        _rb = GetComponent<Rigidbody>();

        _moveAction = _input.actions["Move"];
        _fireAction = _input.actions["Fire"];
        _throwAction = _input.actions["Throw"];
        _dropAction = _input.actions["Drop"];
    }

    private void Start()
    {
        if(string.Equals(ServerConfig.SelectedMode?.Trim(), "train", StringComparison.OrdinalIgnoreCase))
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Camera c in cameras)
            {
                if (c.gameObject.name == "TrainCamera")
                {
                    c.gameObject.SetActive(true);
                    break;
                }
            }
            gameObject.SetActive(false);
        }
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
    private void Act(InputAction input, Action action)
    {
        bool isAct = input.ReadValue<float>() > 0.1f;
        if(!isAct) return;
        action.Invoke();
    }

    private void FixedUpdate()
    {
        Control();
        Act(_fireAction, _carController.FireLaser);
        Act(_throwAction, _carController.ThrowBomb);
        Act(_dropAction, _carController.DropOil);
    }
}
