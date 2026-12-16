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
    [SerializeField] string pythonPath = @"C:\...\venv\Scripts\python.exe";
    public float startupTimeoutSeconds = 15f;

    [SerializeField] Client _client;

    private Process _pythonProcess;


    private async void Start()
    {
        await StartServerAndConnect(ServerConfig.SelectedMode, ServerConfig.SelectedModel);
    }
    // GUI butonlarından veya Start() içinden çağırabilirsin
    public async Task StartServerAndConnect(string mode, string model)
    {
        bool isReady = await StartServerAsync(mode, model);

        if (isReady)
        {
            if (_client != null && !_client.IsConnected)
            {
                Debug.Log("Python sunucusu hazır. TCP bağlantısı başlatılıyor...");
                await _client.ConnectAsync(_client.getHostname(), _client.getPort());
            }
        }
        else
        {
            Debug.LogError("Python sunucusu başlatılamadı veya zaman aşımına uğradı.");
            StopServer();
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

        // Python stdout satırlarını dinle
        _pythonProcess.OutputDataReceived += (sender, e) =>
        {
            if (string.IsNullOrEmpty(e.Data)) return;

            Debug.Log($"[Python] {e.Data}");

            if (e.Data.Trim() == "SERVER_READY")
            {
                readyTcs.TrySetResult(true);
            }
        };

        // Python hatalarını Unity Console'a yaz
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

        // Sunucu hazır olmadan çökerse timeout beklemeden çık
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

        // SERVER_READY sinyali ile timeout arasında yarış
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