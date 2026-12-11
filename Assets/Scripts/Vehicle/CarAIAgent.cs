using System.Threading.Tasks;
using TcpAiClient;

using UnityEngine;



/*
 * STATE VECTOR (Length: 9)
 * ---------------------------------------------------------
 * [0..6] : Edge Raycasts (Clockwise) | 0.0: NO SIGHT, 1.0: COLLISION
 * [7]    : Normalized Forward Speed  | 0.0: Stopped,  1.0: Max Speed (-1.0 if reversing)
 * [8]    : Off-Track Wheel Ratio     | 0.0: All on track, 1.0: All 4 wheels off-track (count / 4f)
 *
 * [9]    : Nearest Opponent Rel. X   | -1.0: Left,   +1.0: Right
 * [10]   : Nearest Opponent Rel. Z   | -1.0: Behind, +1.0: Ahead
 * [11]   : Nearest Checkpoint Rel. X | -1.0: Far Left, +1.0: Far Right, 0.0: Trigger
 * [12]   : Nearest Checkpoint Rel. Z | -1.0: Far Left, +1.0: Far Right, 0.0: Trigger 
 */
public class CarAIAgent : MonoBehaviour
{
    private CarSensors _carSensors;

    public CarController _carController;

    private CheckpointTracker _checkpointTracker;
    [SerializeField] private float _rayLength = 2.0f;
    [SerializeField] private float _scanLength = 5.0f;
    private float[] _states; public float[] States => _states;
    private int _statesLength = 13;
    private float _pendingReward = 0; // Ödül havuzu



    private void Awake()
    {
        _states = new float[_statesLength];
    }
    private void Start()
    {
        _carSensors = GetComponent<CarSensors>();
        _carController = GetComponent<CarController>();

        _checkpointTracker = GetComponent<CheckpointTracker>();
        _checkpointTracker.OnCheckpointPassed += HandleCheckpointPassed;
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
        _states[9] = nearest[0]; // Rel. X (-1: Sol, +1: Sağ)
        _states[10] = nearest[1]; // Rel. Z (-1: Arka, +1: Ön)

        float[] closestCheckpoint = _checkpointTracker.GetClosestCheckpointPosition();
        _states[11] = closestCheckpoint[0];
        _states[12] = closestCheckpoint[1];
    }

    private void HandleCheckpointPassed()
    {
        _pendingReward += 1.0f;
    }
    // Modele aktarılacak ödül
    private float GetReward()
    {
        float reward = _pendingReward;
        _pendingReward = 0;
        return reward;
    }
    public void ApplyAction(ActionPacket packet)
    {


        if (_carController == null || packet == null || packet.action == null || packet.action.Length < 2) return;

        float steer = packet.action[0];
        float accel = packet.action[1];

        _carController.Steer(steer);

        if (accel > 0)
            _carController.Throttle(accel);

        else
            _carController.Throttle(-accel);

        if (_states[8] == 1.0)
        {
            _pendingReward -= 1.0f;


        }


    }




    private void OnDestroy()
    {
        if (_checkpointTracker != null)
            _checkpointTracker.OnCheckpointPassed -= HandleCheckpointPassed;
    }

}
