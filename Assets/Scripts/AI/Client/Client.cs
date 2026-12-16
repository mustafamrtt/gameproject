using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TcpAiClient
{
    public class Client : MonoBehaviour
    {
        [SerializeField] private string _hostname = "127.0.0.1";
        [SerializeField] private int _port = 7000;

        private TcpClient _client;
        private StreamReader _reader;
        private StreamWriter _writer;
        private CancellationTokenSource _cts;
        private readonly SemaphoreSlim _ioLock = new(1, 1);

        public bool IsConnected => _client != null && _client.Connected && _writer != null && _reader != null;

        public string getHostname() => _hostname;
        public int getPort() => _port;

        private void OnDestroy()
        {
            Disconnect();
            _ioLock.Dispose();
        }

        public async Task<bool> ConnectAsync(string hostname, int port)
        {
            try
            {
                Disconnect();

                _client = new TcpClient { NoDelay = true };
                await _client.ConnectAsync(hostname, port).ConfigureAwait(false);

                NetworkStream stream = _client.GetStream();
                UTF8Encoding utf8NoBom = new(false);

                _reader = new StreamReader(stream, utf8NoBom);
                _writer = new StreamWriter(stream, utf8NoBom) { AutoFlush = true, NewLine = "\n" };
                _cts = new CancellationTokenSource();

                Debug.Log($"[TcpAiClient] TCP bağlantısı kuruldu ({hostname}:{port}).");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[TcpAiClient] TCP bağlantı hatası ({hostname}:{port}): {e.Message}");
                Debug.LogException(e);
                Disconnect();
                return false;
            }
        }

        public async Task<bool> ConnectWithRetryAsync(string hostname, int port, float timeoutSeconds, CancellationToken token = default)
        {
            Stopwatch sw = Stopwatch.StartNew();
            long timeoutMs = (long)(Mathf.Max(1f, timeoutSeconds) * 1000f);

            while (!token.IsCancellationRequested)
            {
                if (await ConnectAsync(hostname, port).ConfigureAwait(false))
                    return true;

                if (sw.ElapsedMilliseconds >= timeoutMs)
                {
                    var timeoutEx = new TimeoutException($"TCP bağlantısı {timeoutSeconds}s içinde kurulamadı ({hostname}:{port}).");
                    Debug.LogException(timeoutEx);
                    return false;
                }

                try
                {
                    await Task.Delay(250, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException oce)
                {
                    Debug.LogError($"[TcpAiClient] Bağlantı denemesi iptal edildi ({hostname}:{port}).");
                    Debug.LogException(oce);
                    return false;
                }
            }

            Debug.LogError($"[TcpAiClient] CancellationToken iptal edildiği için bağlanılamadı ({hostname}:{port}).");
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
            if (!IsConnected)
            {
                Debug.LogError("[TcpAiClient] SendObservationAsync çağrıldı ancak TCP bağlantısı aktif değil!");
                return null;
            }

            await _ioLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!IsConnected)
                {
                    Debug.LogError("[TcpAiClient] Kilit sonrası TCP bağlantısı kopmuş durumda.");
                    return null;
                }

                string jsonOut = JsonUtility.ToJson(packet);
                await _writer.WriteLineAsync(jsonOut).ConfigureAwait(false);

                string response = await _reader.ReadLineAsync().ConfigureAwait(false);
                if (string.IsNullOrEmpty(response))
                {
                    var eofEx = new EndOfStreamException("Sunucu boş yanıt döndürdü veya bağlantıyı kapattı (ReadLineAsync null/empty).");
                    Debug.LogException(eofEx);
                    Disconnect();
                    return null;
                }

                return JsonUtility.FromJson<ActionPacket>(response);
            }
            catch (Exception e)
            {
                Debug.LogError($"[TcpAiClient] SendObservationAsync exception: {e.Message}");
                Debug.LogException(e);
                Disconnect();
                return null;
            }
            finally
            {
                _ioLock.Release();
            }
        }

        public async Task<BatchActionPacket> SendBatchObservationAsync(BatchObservationPacket packet)
        {
            if (!IsConnected)
            {
                Debug.LogError("[TcpAiClient] SendBatchObservationAsync çağrıldı ancak TCP bağlantısı aktif değil!");
                return null;
            }

            await _ioLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!IsConnected)
                {
                    Debug.LogError("[TcpAiClient] Kilit sonrası TCP bağlantısı kopmuş durumda.");
                    return null;
                }

                string jsonOut = JsonUtility.ToJson(packet);
                await _writer.WriteLineAsync(jsonOut).ConfigureAwait(false);

                string response = await _reader.ReadLineAsync().ConfigureAwait(false);
                if (string.IsNullOrEmpty(response))
                {
                    var eofEx = new EndOfStreamException("Sunucu batch isteğine boş yanıt döndürdü veya bağlantıyı kapattı.");
                    Debug.LogException(eofEx);
                    Disconnect();
                    return null;
                }

                return JsonUtility.FromJson<BatchActionPacket>(response);
            }
            catch (Exception e)
            {
                Debug.LogError($"[TcpAiClient] SendBatchObservationAsync exception: {e.Message}");
                Debug.LogException(e);
                Disconnect();
                return null;
            }
            finally
            {
                _ioLock.Release();
            }
        }
    }
}