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


        public bool IsConnected => _client != null && _client.Connected && _writer != null;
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
        public async Task<ActionPacket> SendObservationAsync(ObservationPacket packet)
        {
            if (!IsConnected) return null;

            try
            {
                await _writer.WriteLineAsync(JsonUtility.ToJson(packet));
                string response = await _reader.ReadLineAsync();
                if (string.IsNullOrEmpty(response)) return null;
                Debug.Log(response);
                return JsonUtility.FromJson<ActionPacket>(response);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                return null;
            }
        }

    }
}