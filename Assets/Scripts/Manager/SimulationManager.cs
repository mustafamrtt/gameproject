using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TcpAiClient;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{

    [SerializeField] private CarAIAgent[] _agents;

    [SerializeField] private Client client;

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


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async void Start()
    {
        Physics.simulationMode = SimulationMode.Script;
        await Loop();
    }

    // Update is called once per frame
    private async Task Loop()
    {
        var token = destroyCancellationToken;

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
                if (client == null || agents == null || agents.Length == 0 || !client.IsConnected)
                {
                    await Awaitable.NextFrameAsync(token);
                    continue;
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

                    if (token.IsCancellationRequested) return;

                    if (batchResponse == null || batchResponse.actions == null || batchResponse.actions.Length != validAgents.Count)
                    {
                        break;
                    }

                    for (int k = 0; k < validAgents.Count; k++)
                    {
                        var agent = validAgents[k];
                        if (agent == null) continue;

                        if (isDoneFlags[k])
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
                                if (agent == null || isDoneFlags[k]) continue;
                                agent.ReapplyHeldMovement();
                            }
                        }

                        Physics.Simulate(Time.fixedDeltaTime);

                        bool anyAgentDone = false;
                        for (int k = 0; k < validAgents.Count; k++)
                        {
                            var agent = validAgents[k];
                            if (agent == null || isDoneFlags[k]) continue;

                            agent.StepPhysicsFeedback(Time.fixedDeltaTime);
                            if (agent.IsDone)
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
    }
}
