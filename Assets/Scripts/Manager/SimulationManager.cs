using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TcpAiClient;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{

    [SerializeField] private CarAIAgent[] _agents;

    [SerializeField] private Client client;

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
                var agents = _agents;
                if (client == null || agents == null || agents.Length == 0 || !client.IsConnected)
                {
                    await Awaitable.NextFrameAsync(token);
                    continue;
                }

                var validAgents = new List<CarAIAgent>(agents.Length);
                var isDoneFlags = new List<bool>(agents.Length);
                var observations = new List<ObservationPacket>(agents.Length);

                for (int i = 0; i < agents.Length; i++)
                {
                    var agent = agents[i];
                    if (agent == null) continue;

                    agent.UpdateStates();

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

                if (observations.Count == 0)
                {
                    await Awaitable.NextFrameAsync(token);
                    continue;
                }

                var batchPacket = new BatchObservationPacket
                {
                    agents = observations.ToArray()
                };

                BatchActionPacket batchResponse = await client.SendBatchObservationAsync(batchPacket);

                if (token.IsCancellationRequested)
                {
                    return;
                }

                if (batchResponse != null && batchResponse.actions != null && batchResponse.actions.Length == validAgents.Count)
                {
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

                    Physics.Simulate(Time.fixedDeltaTime);
                }

                await Awaitable.NextFrameAsync(token);
            }
        }
        catch (OperationCanceledException)
        {
            // Sahne kapanırken normal çıkış
        }
    }
}
