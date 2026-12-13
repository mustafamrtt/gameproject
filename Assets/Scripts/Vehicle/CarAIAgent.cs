using TcpAiClient;
using UnityEngine;

/*
- STATE VECTOR (Length: 20)
- ---------------------------------------------------------
- [0..6] : Edge Raycasts (Clockwise)   | 0.0: NO SIGHT, 1.0: COLLISION
- [7]    : Normalized Forward Speed    | 0.0: Stopped,  1.0: Max Speed (-1.0 if reversing)
- [8]    : Off-Track Wheel Ratio       | 0.0: All on track, 1.0: All 4 wheels off-track (count / 4f)
 *
- [9]    : Nearest Opponent Rel. X     | -1.0: Left,   +1.0: Right
- [10]   : Nearest Opponent Rel. Z     | -1.0: Behind, +1.0: Ahead
- [11]   : Nearest Checkpoint Rel. X   | -1.0: Far Left, +1.0: Far Right, 0.0: Trigger
- [12]   : Nearest Checkpoint Rel. Z   | -1.0: Far Left, +1.0: Far Right, 0.0: Trigger
 *
- [13]   : Laser Skill Ready           | 0.0: Not Ready, 1.0: Ready
- [14]   : Bomb Skill Ready            | 0.0: Not Ready, 1.0: Ready
- [15]   : Oil Skill Ready             | 0.0: Not Ready, 1.0: Ready
 *
- [16]   : Nearest Pickup Rel. X       | -1.0: Left,   +1.0: Right (0.0 if holding skill)
- [17]   : Nearest Pickup Rel. Z       | -1.0: Behind, +1.0: Ahead (0.0 if holding skill)
- [18]   : Nearest Oil Hazard Rel. X   | -1.0: Left,   +1.0: Right
- [19]   : Nearest Oil Hazard Rel. Z   | -1.0: Behind, +1.0: Ahead
 */
public class CarAIAgent : MonoBehaviour
{
    private CarSensors _carSensors;
    public CarController _carController;
    private CheckpointTracker _checkpointTracker;
    private Rigidbody _rb;

    [SerializeField] private float _rayLength = 2.0f;
    [SerializeField] private float _scanLength = 5.0f;
    [SerializeField] private float _checkpointTimeout = 10f;
    [SerializeField] private LayerMask _pickupLayer;
    [SerializeField] private LayerMask _oilHazardLayer;

    private float[] _states;
    public float[] States => _states;
    private int _statesLength = 20;
    private float _pendingReward = 0f;
    private float _timeSinceLastCheckpoint = 0f;

    private Vector3 _startPosition;
    private Quaternion _startRotation;

    public bool IsDone { get; private set; }

    private void Awake()
    {
        _states = new float[_statesLength];
        _startPosition = transform.position;
        _startRotation = transform.rotation;

        _rb = GetComponent<Rigidbody>();
        _carSensors = GetComponent<CarSensors>();
        _carController = GetComponent<CarController>();
        _checkpointTracker = GetComponent<CheckpointTracker>();
    }

    private void Start()
    {
        if (_checkpointTracker != null)
        {
            _checkpointTracker.OnCheckpointPassed += HandleCheckpointPassed;
        }
    }

    public void UpdateStates()
    {
        if (_carSensors == null) return;

        float[] edges = _carSensors.EdgeStates(_rayLength);
        for (int i = 0; i < edges.Length; i++)
        {
            _states[i] = edges[i]; // [0..6]
        }

        _states[7] = _carSensors.ForwardSpeedState();
        _states[8] = _carSensors.OffTrackWheelState();

        float[] nearest = _carSensors.NearestVehicleDeltaState(_scanLength);
        _states[9] = nearest[0];  // Rel. X (-1: Sol, +1: Sağ)
        _states[10] = nearest[1]; // Rel. Z (-1: Arka, +1: Ön)

        if (_checkpointTracker != null)
        {
            float[] closestCheckpoint = _checkpointTracker.GetClosestCheckpointPosition();
            _states[11] = closestCheckpoint[0];
            _states[12] = closestCheckpoint[1];
        }
        else
        {
            _states[11] = 0f;
            _states[12] = 0f;
        }

        _states[13] = (_carController != null && _carController.IsLaserReady) ? 1.0f : 0.0f;
        _states[14] = (_carController != null && _carController.IsBombReady) ? 1.0f : 0.0f;
        _states[15] = (_carController != null && _carController.IsOilReady) ? 1.0f : 0.0f;

        bool hasAnySkill = _states[13] > 0.5f || _states[14] > 0.5f || _states[15] > 0.5f;

        if (!hasAnySkill)
        {
            float[] nearestPickup = _carSensors.NearestTargetDeltaState(_scanLength, _pickupLayer);
            _states[16] = nearestPickup[0];
            _states[17] = nearestPickup[1];
        }
        else
        {
            _states[16] = 0f;
            _states[17] = 0f;
        }

        float[] nearestOil = _carSensors.NearestTargetDeltaState(_scanLength, _oilHazardLayer);
        _states[18] = nearestOil[0];
        _states[19] = nearestOil[1];

        CalculateStepReward();
    }

    private void CalculateStepReward()
    {
        _pendingReward -= 0.005f;

        if (_states[7] > 0f)
        {
            _pendingReward += _states[7] * 0.01f;
        }

        _timeSinceLastCheckpoint += Time.fixedDeltaTime;

        if (_states[8] >= 1.0f)
        {
            _pendingReward -= 1.0f;
            IsDone = true;
        }
        else if (_timeSinceLastCheckpoint >= _checkpointTimeout)
        {
            _pendingReward -= 1.0f;
            IsDone = true;
        }
    }

    private void HandleCheckpointPassed()
    {
        _pendingReward += 1.0f;
        _timeSinceLastCheckpoint = 0f;
    }

    public void NotifySkillCollected()
    {
        _pendingReward += 0.25f;
    }

    public void NotifyOilHit()
    {
        _pendingReward -= 0.4f;
    }

    public float GetReward()
    {
        float reward = _pendingReward;
        _pendingReward = 0f;
        return reward;
    }

    public void ApplyAction(ActionPacket packet)
    {
        if (_carController == null || packet == null || packet.action == null || packet.action.Length < 2) return;

        float steer = packet.action[0];
        float accel = packet.action[1];

        _carController.Steer(steer);
        _carController.Throttle(accel);

        if (packet.action.Length >= 3)
        {
            int skillId = Mathf.RoundToInt(packet.action[2]);
            switch (skillId)
            {
                case 1:
                    _carController.FireLaser();
                    break;
                case 2:
                    _carController.ThrowBomb();
                    break;
                case 3:
                    _carController.DropOil();
                    break;
            }
        }
    }

    public void ResetAgent()
    {
        _pendingReward = 0f;
        IsDone = false;
        _timeSinceLastCheckpoint = 0f;

        if (_checkpointTracker != null)
        {
            _checkpointTracker.ResetTracker();
        }

        if (_carController != null)
        {
            _carController.Steer(0f);
            _carController.Throttle(0f);
        }

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.position = _startPosition;
            _rb.rotation = _startRotation;
        }

        transform.SetPositionAndRotation(_startPosition, _startRotation);
        Physics.SyncTransforms();
    }

    private void OnDestroy()
    {
        if (_checkpointTracker != null)
            _checkpointTracker.OnCheckpointPassed -= HandleCheckpointPassed;
    }
}