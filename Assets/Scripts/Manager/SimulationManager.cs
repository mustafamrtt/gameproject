using System.Threading.Tasks;
using TcpAiClient;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{

    [SerializeField] private CarAIAgent _agent;

    [SerializeField] private Client client;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async void Start()
    {
        Physics.simulationMode = SimulationMode.Script;
        await Loop();
    }

    // Update is called once per frame
    private async Task Loop()
    {
        while (!destroyCancellationToken.IsCancellationRequested)
        {
            if (client == null || _agent == null || !client.IsConnected)
            {
                await Task.Yield();
                continue;
            }


            _agent.UpdateStates();



            var packet = new ObservationPacket
            {
                obs = _agent.States,
                reward = 0f,
                done = false

            };
            ActionPacket action = await client.SendObservationAsync(packet);


            if (action != null)
            {
                //aksiyon araca verilecek
                Debug.Log(action.action);
            }
            else
            {
                await Task.Yield(); continue;
            }
            Physics.Simulate(Time.fixedDeltaTime);

            await Task.Yield();
        }



    }
}
