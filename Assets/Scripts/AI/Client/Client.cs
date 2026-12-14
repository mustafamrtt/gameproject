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
        int port = 7000;

        private TcpClient _client;

        private StreamReader _reader;

        private StreamWriter _writer;

        private CancellationTokenSource _cts;


        public bool IsConnected => _client != null && _client.Connected && _writer != null;


        public string getHostname()
        {
            return this.hostname;
        }
        public int getPort()
        {
            return this.port;
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();

            _writer?.Dispose();
            _reader?.Dispose();
            _client?.Close();
        }



        public async Task<bool> ConnectAsync(string hostname, int port)
        {
            try
            {
                Disconnect();

                _client = new TcpClient();
                _client.NoDelay = true;

                await _client.ConnectAsync(hostname, port);

                NetworkStream stream = _client.GetStream();

                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream);

                _cts = new CancellationTokenSource();
                _writer.AutoFlush = true;
                Debug.Log($"TCP bağlantısı kuruldu ({hostname}:{port}).");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"TCP bağlantı denemesi başarısız ({hostname}:{port}): {e.Message}");
                Disconnect();
                return false;
            }
        }

        public async Task<bool> ConnectWithRetryAsync(string hostname, int port, float timeoutSeconds, CancellationToken token = default)
        {
            float deadline = Time.realtimeSinceStartup + Mathf.Max(1f, timeoutSeconds);
            while (!token.IsCancellationRequested)
            {
                if (await ConnectAsync(hostname, port))
                {
                    return true;
                }

                if (Time.realtimeSinceStartup >= deadline)
                {
                    Debug.LogError($"TCP bağlantısı zaman aşımına uğradı ({hostname}:{port}).");
                    return false;
                }

                try
                {
                    await Task.Delay(250, token);
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
            }
            return false;
        }

        public void Disconnect()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            _writer?.Dispose();
            _writer = null;

            _reader?.Dispose();
            _reader = null;

            _client?.Close();
            _client = null;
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

        public async Task<BatchActionPacket> SendBatchObservationAsync(BatchObservationPacket packet)
        {
            if (!IsConnected) return null;

            try
            {
                await _writer.WriteLineAsync(JsonUtility.ToJson(packet));
                string response = await _reader.ReadLineAsync();
                if (string.IsNullOrEmpty(response))
                {
                    Disconnect();
                    return null;
                }
                return JsonUtility.FromJson<BatchActionPacket>(response);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"TCP veri alışverişi sonlandı: {e.Message}");
                Disconnect();
                return null;
            }
        }

    }
}