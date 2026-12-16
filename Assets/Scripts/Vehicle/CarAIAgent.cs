using System;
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

    [SerializeField] private float _rayLength = 10.0f;
    [SerializeField] private float _scanLength = 5.0f;
    [SerializeField] private int[] _frontSensorIndices = { 2, 3, 4 };
    [SerializeField] private float _checkpointTimeout = 8f;
    [SerializeField] private float _reverseTimeout = 3.0f;
    [SerializeField] private float _offTrackTimeout = 5.0f;
    [SerializeField] private float _stuckTimeout = 6.0f;
    [SerializeField] private bool _allowOffTrackRecoveryInTraining = false;
    [SerializeField] private bool _randomizeSpawnOnReset = false;
    [SerializeField, Range(0f, 1f)] private float _offTrackSpawnChance = 0.25f;
    [SerializeField] private float _offTrackSpawnMinOffset = 2.0f;
    [SerializeField] private float _offTrackSpawnMaxOffset = 3.0f;
    [SerializeField] private bool _drawTargetCheckpointLine = true;
    [SerializeField] private LayerMask _pickupLayer;
    [SerializeField] private LayerMask _oilHazardLayer;

    private float[] _states;
    public float[] States => _states;
    private int _statesLength = 20;
    private float _pendingReward = 0f;
    private float _timeSinceLastCheckpoint = 0f;
    private float _reverseTimer = 0f;
    private float _offTrackTimer = 0f;
    private float _stuckTimer = 0f;
    private bool _wasFullyOffTrack = false;
    private float _prevCheckpointDistance = -1f;
    private float _lastSteer = 0f;
    private float _currentSteer = 0f;
    private float _currentAccel = 0f;
    private int _lastTrackedLap = 0;

    private Vector3 _startPosition;
    private Quaternion _startRotation;
    public event Action<CarAIAgent> OnAgentReset;

    public bool IsDone { get; private set; }
    public string LastDoneReason { get; private set; } = "";
    public int EpisodeCheckpointsPassed { get; private set; }
    public int EpisodeLapsCompleted { get; private set; }
    public int CurrentCheckpointIndex => _checkpointTracker != null ? _checkpointTracker.CurrentCheckpointIndex : -1;
    public int CurrentLap => _checkpointTracker != null ? _checkpointTracker.CurrentLap : 0;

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
            _prevCheckpointDistance = _checkpointTracker.GetDistanceToNextCheckpoint();
        }
    }

    private void Update()
    {
        if (_drawTargetCheckpointLine && _checkpointTracker != null &&
            _checkpointTracker.TryGetCurrentTargetPosition(out Vector3 targetPos))
        {
            Debug.DrawLine(
                transform.position + Vector3.up * 0.5f,
                targetPos + Vector3.up * 0.5f,
                Color.cyan
            );
        }
    }

    public void RefreshStates()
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
    }

    public void StepPhysicsFeedback(float dt)
    {
        if (_carSensors == null) return;
        RefreshStates();
        CalculateStepReward(dt);
    }

    public void UpdateStates(float stepDeltaTime = -1f)
    {
        float dt = stepDeltaTime > 0f ? stepDeltaTime : Time.fixedDeltaTime;
        StepPhysicsFeedback(dt);
    }

    private void CalculateStepReward(float dt)
    {
        if (IsDone) return;

        // 1. Küçük zaman cezası (beklemeyi önler)
        _pendingReward -= 0.005f;

        // 2. Direksiyon ani değişim cezası (zig-zag azaltma)
        float steerDelta = Mathf.Abs(_currentSteer - _lastSteer);
        _pendingReward -= steerDelta * 0.01f;
        _lastSteer = _currentSteer;

        float offTrackRatio = _states[8];
        float forwardSpeed = _states[7];
        float cpRelZ = _states[12];
        bool isTrainingMode = ServerConfig.SelectedMode == "train";
        bool useStrictOffTrack = isTrainingMode && !_allowOffTrackRecoveryInTraining;

        // 3. Checkpoint'e yaklaşma / uzaklaşma
        float currDist = _checkpointTracker != null ? _checkpointTracker.GetDistanceToNextCheckpoint() : -1f;
        if (currDist >= 0f)
        {
            if (_prevCheckpointDistance >= 0f)
            {
                float deltaDist = Mathf.Clamp(_prevCheckpointDistance - currDist, -5f, 5f);
                if (deltaDist > 0f)
                {
                    if (offTrackRatio < 0.5f)
                    {
                        _pendingReward += deltaDist * 0.12f;
                    }
                    else if (!useStrictOffTrack)
                    {
                        _pendingReward += deltaDist * 0.08f;
                    }
                }
                else if (deltaDist < 0f)
                {
                    _pendingReward += deltaDist * 0.20f;
                }
            }
            _prevCheckpointDistance = currDist;
        }

        // 4. Pist içi + checkpoint doğrultusunda hız ödülü; keskin virajda yüksek hız cezası
        float turnSharpness = Mathf.Max(Mathf.Abs(_currentSteer), Mathf.Clamp01(Mathf.Abs(_states[11]) * 1.5f));
        if (forwardSpeed > 0f)
        {
            if (offTrackRatio <= 0.01f && cpRelZ > 0.1f)
            {
                float speedRewardScale = Mathf.Lerp(1f, 0.15f, turnSharpness);
                _pendingReward += forwardSpeed * Mathf.Clamp01(cpRelZ) * 0.015f * speedRewardScale;
            }

            if (turnSharpness > 0.5f && forwardSpeed > 0.6f)
            {
                _pendingReward -= (turnSharpness - 0.5f) * (forwardSpeed - 0.6f) * 0.18f;
            }
        }
        else if (forwardSpeed < -0.05f)
        {
            _pendingReward += forwardSpeed * 0.08f;
        }

        // Yanlış yöne (checkpoint arkada) sürüş cezası
        if (cpRelZ < -0.2f)
        {
            _pendingReward -= 0.02f;
        }

        // 5. Ön sensör yakınlığı + yüksek hız cezası ve kenar yakınlığı uyarısı
        float maxEdgeProximity = 0f;
        for (int i = 0; i < 7; i++)
        {
            float absEdge = Mathf.Abs(_states[i]);
            if (absEdge > maxEdgeProximity) maxEdgeProximity = absEdge;
        }

        float frontProximity = 0f;
        if (_frontSensorIndices != null)
        {
            for (int i = 0; i < _frontSensorIndices.Length; i++)
            {
                int idx = _frontSensorIndices[i];
                if (idx >= 0 && idx < 7)
                {
                    float absFront = Mathf.Abs(_states[idx]);
                    if (absFront > frontProximity) frontProximity = absFront;
                }
            }
        }

        if (frontProximity > 0.35f && forwardSpeed > 0.5f)
        {
            _pendingReward -= (frontProximity - 0.35f) * forwardSpeed * 0.25f;
        }
        else if (maxEdgeProximity > 0.70f)
        {
            _pendingReward -= (maxEdgeProximity - 0.70f) * 0.12f;
        }

        // 6. Kısmi pist dışı uyarısı ve tam pist dışı kurtarma mekaniği
        if (offTrackRatio > 0f && offTrackRatio < 1.0f)
        {
            _pendingReward -= offTrackRatio * 0.12f;
        }

        if (!useStrictOffTrack)
        {
            if (offTrackRatio >= 1.0f)
            {
                if (!_wasFullyOffTrack)
                {
                    _wasFullyOffTrack = true;
                    _pendingReward -= 2.0f;
                }
                _pendingReward -= 0.08f;
                _offTrackTimer += dt;
            }
            else if (offTrackRatio <= 0.25f)
            {
                if (_wasFullyOffTrack)
                {
                    _pendingReward += 1.0f;
                    _wasFullyOffTrack = false;
                }
                _offTrackTimer = 0f;
            }
        }

        if (forwardSpeed < -0.05f)
        {
            _reverseTimer += dt;
        }
        else
        {
            _reverseTimer = 0f;
        }

        _timeSinceLastCheckpoint += dt;

        if (isTrainingMode)
        {
            // 7. Eğitimde terminal cezalar (Aşama 1: anında OffTrack reset; Aşama 2: _offTrackTimeout kurtarma süresi)
            if (useStrictOffTrack && offTrackRatio >= 1.0f)
            {
                _pendingReward -= 5.0f;
                IsDone = true;
                LastDoneReason = "OffTrack";
                Debug.Log($"[CarAIAgent:{name}] Reset sebebi: OffTrack (wheels={offTrackRatio:F2}, cpIdx={CurrentCheckpointIndex})");
            }
            else if (!useStrictOffTrack && _offTrackTimer >= _offTrackTimeout)
            {
                _pendingReward -= 5.0f;
                IsDone = true;
                LastDoneReason = "OffTrackTimeout";
                Debug.Log($"[CarAIAgent:{name}] Reset sebebi: OffTrackTimeout (t={_offTrackTimer:F1}s, cpIdx={CurrentCheckpointIndex})");
            }
            else if (_reverseTimer >= _reverseTimeout)
            {
                _pendingReward -= 5.0f;
                IsDone = true;
                LastDoneReason = "ReverseTimeout";
                Debug.Log($"[CarAIAgent:{name}] Reset sebebi: ReverseTimeout (speed={forwardSpeed:F2}, cpIdx={CurrentCheckpointIndex})");
            }
            else if (_timeSinceLastCheckpoint >= _checkpointTimeout)
            {
                _pendingReward -= 4.0f;
                IsDone = true;
                LastDoneReason = "CheckpointTimeout";
                Debug.Log($"[CarAIAgent:{name}] Reset sebebi: CheckpointTimeout (t={_timeSinceLastCheckpoint:F1}s, cpIdx={CurrentCheckpointIndex}, speed={forwardSpeed:F2}, cpRelZ={cpRelZ:F2})");
            }
        }
        else
        {
            // Oyun (test) modunda ResetAgent çalışmaz; sadece araç gerçekten sıkışır/devrilirse son checkpoint'e yumuşakça alınır
            bool isFlipped = Vector3.Dot(transform.up, Vector3.up) < 0.35f;
            bool isBarelyMoving = Mathf.Abs(forwardSpeed) < 0.03f;
            if (isFlipped || isBarelyMoving || _offTrackTimer >= _stuckTimeout)
            {
                _stuckTimer += dt;
            }
            else
            {
                _stuckTimer = 0f;
            }

            if (_stuckTimer >= _stuckTimeout)
            {
                RecoverToTrack();
            }
        }
    }

    public void RecoverToTrack()
    {
        _stuckTimer = 0f;
        _offTrackTimer = 0f;
        _reverseTimer = 0f;
        _timeSinceLastCheckpoint = 0f;
        _wasFullyOffTrack = false;

        Vector3 targetPos = _startPosition;
        Quaternion targetRot = _startRotation;

        if (_checkpointTracker != null &&
            _checkpointTracker.TryGetNearestSafeRecoveryPose(_startPosition.y, out Vector3 cpPos, out Quaternion cpRot))
        {
            targetPos = cpPos;
            targetRot = cpRot;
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
            _rb.position = targetPos;
            _rb.rotation = targetRot;
        }

        transform.SetPositionAndRotation(targetPos, targetRot);
        Physics.SyncTransforms();

        _prevCheckpointDistance = _checkpointTracker != null
            ? _checkpointTracker.GetDistanceToNextCheckpoint()
            : -1f;

        Debug.Log($"[CarAIAgent:{name}] Unstuck: son geçilen checkpoint'e geri alındı (cpIdx={CurrentCheckpointIndex}, lap={CurrentLap}).");
    }

    private void HandleCheckpointPassed()
    {
        _pendingReward += 2.0f;
        EpisodeCheckpointsPassed++;
        _timeSinceLastCheckpoint = 0f;
        _reverseTimer = 0f;

        if (_checkpointTracker != null)
        {
            int currentLap = _checkpointTracker.CurrentLap;
            if (currentLap > _lastTrackedLap)
            {
                int lapsGained = currentLap - _lastTrackedLap;
                _lastTrackedLap = currentLap;
                EpisodeLapsCompleted += lapsGained;
                _pendingReward += 10.0f * lapsGained;
                Debug.Log($"[CarAIAgent:{name}] Tam tur tamamlandı! Laps={EpisodeLapsCompleted}, Checkpoints={EpisodeCheckpointsPassed}");
            }

            _prevCheckpointDistance = _checkpointTracker.GetDistanceToNextCheckpoint();
        }
        else
        {
            _prevCheckpointDistance = -1f;
        }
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

        _currentSteer = packet.action[0];
        _currentAccel = packet.action[1];

        ApplyMovement(_currentSteer, _currentAccel);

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

    public void ReapplyHeldMovement()
    {
        if (_carController == null) return;
        ApplyMovement(_currentSteer, _currentAccel);
    }

    private void ApplyMovement(float steer, float accel)
    {
        _carController.Steer(steer);

        if (accel < -0.05f)
        {
            _carController.Brake(Mathf.Abs(accel));
        }
        else
        {
            _carController.Throttle(accel);
        }
    }

    public void ResetAgent()
    {
        _pendingReward = 0f;
        IsDone = false;
        LastDoneReason = "";
        EpisodeCheckpointsPassed = 0;
        EpisodeLapsCompleted = 0;
        _lastTrackedLap = 0;
        _timeSinceLastCheckpoint = 0f;
        _reverseTimer = 0f;
        _offTrackTimer = 0f;
        _stuckTimer = 0f;
        _wasFullyOffTrack = false;
        _lastSteer = 0f;
        _currentSteer = 0f;
        _currentAccel = 0f;

        Vector3 targetPos = _startPosition;
        Quaternion targetRot = _startRotation;

        float offTrackChance = (ServerConfig.SelectedMode == "train" && _allowOffTrackRecoveryInTraining)
            ? _offTrackSpawnChance
            : 0f;

        if (_randomizeSpawnOnReset && _checkpointTracker != null &&
            _checkpointTracker.ResetToRandomCheckpoint(
                _startPosition.y,
                offTrackChance,
                _offTrackSpawnMinOffset,
                _offTrackSpawnMaxOffset,
                out Vector3 randomPos,
                out Quaternion randomRot))
        {
            targetPos = randomPos;
            targetRot = randomRot;
        }
        else if (_checkpointTracker != null &&
                 (_checkpointTracker.CurrentCheckpointIndex > 0 || _checkpointTracker.CurrentLap > 0) &&
                 _checkpointTracker.TryGetNearestSafeRecoveryPose(_startPosition.y, out Vector3 lastCpPos, out Quaternion lastCpRot))
        {
            targetPos = lastCpPos;
            targetRot = lastCpRot;
        }
        else if (_checkpointTracker != null)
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
            _rb.position = targetPos;
            _rb.rotation = targetRot;
        }

        transform.SetPositionAndRotation(targetPos, targetRot);
        Physics.SyncTransforms();

        _prevCheckpointDistance = _checkpointTracker != null
            ? _checkpointTracker.GetDistanceToNextCheckpoint()
            : -1f;

        OnAgentReset?.Invoke(this);
    }

    private void OnDestroy()
    {
        if (_checkpointTracker != null)
            _checkpointTracker.OnCheckpointPassed -= HandleCheckpointPassed;
    }
}