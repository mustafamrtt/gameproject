using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TcpAiClient;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{
    [SerializeField] private CarAIAgent[] _agents;
    [SerializeField] private Client client;

    [Header("Connection")]
    [SerializeField] private bool _autoConnectOnStart = true;
    [SerializeField, Min(1f)] private float _connectTimeoutSeconds = 15f;

    [Header("Simulation Speed")]
    [SerializeField] private bool _fastSimulation = false;
    [SerializeField, Min(1)] private int _actionRepeat = 4;
    [SerializeField, Min(1)] private int _trainingStepsPerFrame = 4;

    public void RegisterAgents(IList<CarAIAgent> newAgents)
    {
        if (newAgents == null || newAgents.Count == 0) return;

        var combined = new List<CarAIAgent>();
        if (_agents != null)
        {
            for (int i = 0; i < _agents.Length; i++)
            {
                if (_agents[i] != null && !combined.Contains(_agents[i]))
                {
                    combined.Add(_agents[i]);
                }
            }
        }

        for (int i = 0; i < newAgents.Count; i++)
        {
            if (newAgents[i] != null && !combined.Contains(newAgents[i]))
            {
                combined.Add(newAgents[i]);
            }
        }

        _agents = combined.ToArray();
    }

    private async void Start()
    {
        // Bağlantı kurulana kadar normal fizik aktif kalsın (araçlar havada asılı kalmaz)
        Physics.simulationMode = SimulationMode.FixedUpdate;

        var token = destroyCancellationToken;

        if (client == null)
        {
            client = FindFirstObjectByType<Client>();
        }

        if (client == null)
        {
            Debug.LogError("[SimulationManager] Sahnede TcpAiClient.Client bileşeni bulunamadı!");
            return;
        }

        var launcher = FindFirstObjectByType<PythonServerLauncher>();
        bool launcherHandlesConnection = launcher != null && launcher.isActiveAndEnabled;

        if (_autoConnectOnStart && !launcherHandlesConnection && !client.IsConnected)
        {
            bool connected = await client.ConnectWithRetryAsync(
                client.getHostname(),
                client.getPort(),
                _connectTimeoutSeconds,
                token);

            await Awaitable.MainThreadAsync();

            if (!connected)
            {
                Debug.LogError("[SimulationManager] Python AI sunucusuna bağlanılamadı. Normal fizik modunda devam ediliyor.");
                return;
            }
        }

        await Loop(token);
    }

    private void OnDestroy()
    {
        // Sahne değişiminde fiziği varsayılan moda geri döndür
        Physics.simulationMode = SimulationMode.FixedUpdate;
    }

    private async Task Loop(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (PauseMenu.IsPaused || Time.timeScale <= 0f)
                {
                    await Awaitable.NextFrameAsync(token);
                    continue;
                }

                var agents = _agents;
                if (client == null || !client.IsConnected || agents == null || agents.Length == 0)
                {
                    if (Physics.simulationMode != SimulationMode.FixedUpdate)
                    {
                        Physics.simulationMode = SimulationMode.FixedUpdate;
                    }
                    await Awaitable.NextFrameAsync(token);
                    continue;
                }

                // Bağlantı ve ajanlar hazırken manuel fizik adımına geç
                if (Physics.simulationMode != SimulationMode.Script)
                {
                    Physics.simulationMode = SimulationMode.Script;
                }

                bool isFastMode = _fastSimulation;
                int decisionStepsThisFrame = isFastMode ? _trainingStepsPerFrame : 1;

                for (int step = 0; step < decisionStepsThisFrame; step++)
                {
                    if (token.IsCancellationRequested) return;

                    agents = _agents;
                    if (agents == null || agents.Length == 0 || !client.IsConnected) break;

                    var validAgents = new List<CarAIAgent>(agents.Length);
                    var isDoneFlags = new List<bool>(agents.Length);
                    var observations = new List<ObservationPacket>(agents.Length);

                    for (int i = 0; i < agents.Length; i++)
                    {
                        var agent = agents[i];
                        if (agent == null) continue;

                        agent.RefreshStates();

                        bool isDone = agent.IsDone;
                        validAgents.Add(agent);
                        isDoneFlags.Add(isDone);
                        observations.Add(new ObservationPacket
                        {
                            agent_id = i,
                            obs = agent.States,
                            reward = agent.GetReward(),
                            done = isDone
                        });
                    }

                    if (observations.Count == 0) break;

                    var batchPacket = new BatchObservationPacket
                    {
                        agents = observations.ToArray()
                    };

                    BatchActionPacket batchResponse = await client.SendBatchObservationAsync(batchPacket);
                    await Awaitable.MainThreadAsync();

                    if (token.IsCancellationRequested) return;

                    if (batchResponse == null || batchResponse.actions == null || batchResponse.actions.Length != validAgents.Count)
                    {
                        Debug.LogError($"[SimulationManager] Geçersiz veya eksik BatchActionPacket yanıtı alındı. Beklenen ajan: {validAgents.Count}, Gelen: {batchResponse?.actions?.Length ?? -1}");
                        break;
                    }

                    bool isTrainingMode = ServerConfig.SelectedMode == "train";

                    for (int k = 0; k < validAgents.Count; k++)
                    {
                        var agent = validAgents[k];
                        if (agent == null) continue;

                        if (isTrainingMode && isDoneFlags[k])
                        {
                            agent.ResetAgent();
                        }
                        else
                        {
                            agent.ApplyAction(batchResponse.actions[k]);
                        }
                    }

                    for (int p = 0; p < _actionRepeat; p++)
                    {
                        if (p > 0)
                        {
                            for (int k = 0; k < validAgents.Count; k++)
                            {
                                var agent = validAgents[k];
                                if (agent == null || (isTrainingMode && isDoneFlags[k])) continue;
                                agent.ReapplyHeldMovement();
                            }
                        }

                        Physics.Simulate(Time.fixedDeltaTime);

                        bool anyAgentDone = false;
                        for (int k = 0; k < validAgents.Count; k++)
                        {
                            var agent = validAgents[k];
                            if (agent == null || (isTrainingMode && isDoneFlags[k])) continue;

                            agent.StepPhysicsFeedback(Time.fixedDeltaTime);
                            if (isTrainingMode && agent.IsDone)
                            {
                                anyAgentDone = true;
                            }
                        }

                        if (!isFastMode)
                        {
                            await Awaitable.FixedUpdateAsync(token);
                        }

                        if (anyAgentDone)
                        {
                            break;
                        }
                    }
                }

                if (isFastMode)
                {
                    await Awaitable.NextFrameAsync(token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Sahne kapanırken normal çıkış
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Physics.simulationMode = SimulationMode.FixedUpdate;
        }
    }
}