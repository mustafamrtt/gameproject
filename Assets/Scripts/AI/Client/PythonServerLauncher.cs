using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using TcpAiClient;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class PythonServerLauncher : MonoBehaviour
{
    [Header("Ayarlar")]
    [Tooltip("Sanal ortamdaki python.exe yolu veya paketlenmiş server.exe yolu")]
    [SerializeField] private string pythonPath = @"C:\...\venv\Scripts\python.exe";
    public float startupTimeoutSeconds = 15f;

    [SerializeField] private Client _client;

    private Process _pythonProcess;
    private bool _isStarting;

    private async void Start()
    {
        await StartServerAndConnect(ServerConfig.SelectedMode, ServerConfig.SelectedModel);
    }

    public async Task StartServerAndConnect(string mode, string model)
    {
        if (_isStarting) return;
        _isStarting = true;

        try
        {
<<<<<<< Updated upstream
            if (_client != null && !_client.IsConnected)
            {
                Debug.Log("Python sunucusu hazır. TCP bağlantısı başlatılıyor...");
                await _client.ConnectAsync(_client.getHostname(), _client.getPort());
=======
            bool isReady = await StartServerAsync(mode, model);

            if (isReady)
            {
                Debug.Log("Python sunucusu hazır. TCP bağlantısı başlatılıyor...");
                if (_client != null)
                {
                    await _client.ConnectAsync(_client.getHostname(), _client.getPort());
                }
            }
            else
            {
                Debug.LogError("Python sunucusu başlatılamadı veya zaman aşımına uğradı.");
                StopServer();
>>>>>>> Stashed changes
            }
        }
        finally
        {
            _isStarting = false;
        }
    }

    private async Task<bool> StartServerAsync(string mode, string model)
    {
        StopServer();

        string backendDir = Path.Combine(Application.streamingAssetsPath, "Backend");
        string exePath = Path.Combine(backendDir, "server.exe");
        var readyTcs = new TaskCompletionSource<bool>();

        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = $"--mode {mode} --model {model}",
            WorkingDirectory = backendDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        _pythonProcess = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        _pythonProcess.OutputDataReceived += (sender, e) =>
        {
            if (string.IsNullOrEmpty(e.Data)) return;

            Debug.Log($"[Python] {e.Data}");

            if (e.Data.Trim() == "SERVER_READY")
            {
                readyTcs.TrySetResult(true);
            }
        };

        _pythonProcess.ErrorDataReceived += (sender, e) =>
        {
            if (string.IsNullOrEmpty(e.Data)) return;

            if (e.Data.Contains("UserWarning") || e.Data.Contains("_conversion_method_template"))
            {
                Debug.LogWarning($"[Python Warning] {e.Data}");
            }
            else
            {
                Debug.LogError($"[Python Error] {e.Data}");
            }
        };

        _pythonProcess.Exited += (sender, e) =>
        {
            readyTcs.TrySetResult(false);
        };

        try
        {
            _pythonProcess.Start();
            _pythonProcess.BeginOutputReadLine();
            _pythonProcess.BeginErrorReadLine();
        }
        catch (Exception ex)
        {
            Debug.LogError($"Process başlatma hatası: {ex.Message}");
            return false;
        }

        Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(startupTimeoutSeconds));
        Task completedTask = await Task.WhenAny(readyTcs.Task, timeoutTask);

        return completedTask == readyTcs.Task && readyTcs.Task.Result;
    }

    public void StopServer()
    {
        if (_pythonProcess != null)
        {
            try
            {
                if (!_pythonProcess.HasExited)
                {
                    _pythonProcess.Kill();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Process kapatılırken hata: {ex.Message}");
            }
            finally
            {
                _pythonProcess.Dispose();
                _pythonProcess = null;
            }
        }
    }

    private void OnApplicationQuit()
    {
        StopServer();
    }

    private void OnDestroy()
    {
        StopServer();
    }
}