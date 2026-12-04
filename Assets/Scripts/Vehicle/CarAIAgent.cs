using System.Threading.Tasks;
using TcpAiClient;
using Unity.VisualScripting;
using UnityEngine;


/*
 * STATE VECTOR (Length: 9)
 * ---------------------------------------------------------
 * [0..6] : Edge Raycasts (Clockwise) | 0.0: NO SIGHT, 1.0: COLLISION
 * [7]    : Normalized Forward Speed  | 0.0: Stopped,  1.0: Max Speed (-1.0 if reversing)
 * [8]    : Off-Track Wheel Ratio     | 0.0: All on track, 1.0: All 4 wheels off-track (count / 4f)
 *
 * (İleride rakip eklendiğinde)
 * [9]    : Nearest Opponent Rel. X   | -1.0: Left,   +1.0: Right
 * [10]   : Nearest Opponent Rel. Z   | -1.0: Behind, +1.0: Ahead
 */
public class CarAIAgent : MonoBehaviour
{
    private CarSensors _carSensors;

    [SerializeField] private Client _client;
    [SerializeField] private float _rayLength = 2.0f;
    [SerializeField] private float _scanLength = 5.0f;
    private float[] _states; public float[] States => _states;
    private int _statesLength = 11;

    private bool IsRequested = false;

    private int stepCounter = 0;
    private void Awake()
    {
        _states = new float[_statesLength];
    }
    private void Start()
    {
        _carSensors = GetComponent<CarSensors>();
    }

    private async void FixedUpdate()
    {
        if (_client == null || !_client.IsConnected || IsRequested) return;

        stepCounter++;
        if (stepCounter < 3) return;
        stepCounter = 0;

        UpdateStates();

        IsRequested = true;

        var packet = new ObservationPacket
        {
            obs = _states,
            reward = 0f,
            done = false

        };
        ActionPacket action = await _client.SendObservationAsync(packet);
        IsRequested = false;

        if (action != null)
        {
            //aksiyon araca verilecek
            Debug.Log(action.action);
        }

    }
    public void UpdateStates()
    {
        if (_carSensors == null) return;

        float[] edges = _carSensors.EdgeStates(_rayLength);
        for (int i = 0; i < edges.Length; i++)
        {
            _states[i] = edges[i]; // [0..6]
            Debug.Log("EDGE STATE " + i + ": " + _states[i]);
        }

        _states[7] = _carSensors.ForwardSpeedState();
        _states[8] = _carSensors.OffTrackWheelState();
        Debug.Log("FORWARDSPEED STATE " + 7 + ": " + _states[7]);
        Debug.Log("OFFTRACKWHEEL STATE " + 8 + ": " + _states[8]);

        float[] nearest = _carSensors.NearestVehicleDeltaState(_scanLength);
        _states[9] = nearest[0]; // Rel. X (-1: Sol, +1: Sağ)
        _states[10] = nearest[1]; // Rel. Z (-1: Arka, +1: Ön)
        Debug.Log("NEAREST X SENSOR " + 9 + ": " + _states[9]);
        Debug.Log("NEAREST Z SENSOR " + 10 + ": " + _states[10]);
    }

}
