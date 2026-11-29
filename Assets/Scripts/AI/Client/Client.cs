using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;



namespace TcpAiClient
{

    public class Client : MonoBehaviour
    {


        string hostname = "127.0.0.1";
        int port = 4343;

        private TcpClient _client;

        private StreamReader _reader;

        private StreamWriter _writer;

        private CancellationTokenSource _cts;

        float[] obs = new float[] { 1f, 2f, 3f };

        private bool isRequestInFlight = false;

        private int stepcounter = 3;

        private async void Start()
        {
            await ConnectAsync();

        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();

            _writer?.Dispose();
            _reader?.Dispose();
            _client?.Close();
        }

        private async void FixedUpdate()
        {
            if (!(isRequestInFlight || _client == null || !_client.Connected || _writer == null))
            {
                if (stepcounter == 3)
                {
                    stepcounter = 0;
                    await Response();
                }
                stepcounter++;


            }

        }

        private async Task ConnectAsync()
        {
            try
            {
                _client = new TcpClient();

                await _client.ConnectAsync(hostname, port);

                NetworkStream stream = _client.GetStream();

                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream);

                _cts = new CancellationTokenSource();
                _writer.AutoFlush = true;


            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }

        }
        private async Task Response()
        {
            try
            {
                isRequestInFlight = true;
                await _writer.WriteLineAsync(JsonUtility.ToJson(new ObservationPacket { obs = obs, reward = 0f, done = false }));

                string response = await _reader.ReadLineAsync();
                if (string.IsNullOrEmpty(response)) return;
                ActionPacket actionPacket = JsonUtility.FromJson<ActionPacket>(response);
                Debug.Log(actionPacket.action);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
            finally
            {
                isRequestInFlight = false;
            }
        }

    }
}