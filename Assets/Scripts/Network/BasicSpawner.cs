using Fusion;
using Fusion.Sockets;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BasicSpawner : MonoBehaviour, INetworkRunnerCallbacks
{
    private Dictionary<PlayerRef, NetworkObject> _spawnedCharacters = new Dictionary<PlayerRef, NetworkObject>();

    [Header("Gameplay")]
    [SerializeField] private ClientCardUI clientUI;
    [SerializeField] private BattleManager battleManagerPrefab;

    [Header("UI")]
    [SerializeField] private LoadingUI loadingUI;
    [SerializeField] private PlayerCounter playerCounter;

    private BotPlayer _botPlayer;

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) 
    {
        Debug.Log($"player {player.PlayerId} joined.");
    }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) 
    {
        Debug.Log($"player {player.PlayerId} left.");
    }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) 
    {
        loadingUI.DisconnectButton(false);
        loadingUI.ShowButtons();
        playerCounter.gameObject.SetActive(false);

        SimpleEventBus.Instance.LeftGame?.Invoke();

        if (shutdownReason != ShutdownReason.Ok)
        {
            loadingUI.ShowError($"{shutdownReason}");
            Debug.Log($"Shutdown: {shutdownReason}");
        }

        if (_botPlayer != null)
        {
            Destroy(_botPlayer.gameObject);
            _botPlayer = null;
        }

        Debug.Log("Отключены от сессии");
    }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

    private NetworkRunner _runner;

    public void InitializeNetworkElements()
    {
        var battleManager = Instantiate(battleManagerPrefab);

        clientUI.Initialize(battleManager);

        playerCounter.gameObject.SetActive(true);

        if (_runner.GameMode == GameMode.Single)
        {
            GameObject newBot = new GameObject("Bot Player");

            // Добавляем на него скрипт BotPlayer
            _botPlayer = newBot.AddComponent<BotPlayer>();

            _botPlayer.Initialize(battleManager);

            playerCounter.gameObject.SetActive(false);
        }
    }

    public async void StartGame(GameMode mode)
    {
        var container = new GameObject("networkRunner");
        container.transform.SetParent(transform);

        // Create the Fusion runner and let it know that we will be providing user input
        _runner = container.AddComponent<NetworkRunner>();
        _runner.ProvideInput = true;

        //чтоб калбеки работали, если скрипт не висит на объекте с Runner'ом. 
        _runner.AddCallbacks(this);

        // Create the NetworkSceneInfo from the current scene
        var scene = SceneRef.FromIndex(/*1*/SceneManager.GetActiveScene().buildIndex);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid)
        {
            sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);
        }

        loadingUI.Show("Запуск сессии...");
        loadingUI.HideButtons();

        // Start or join (depends on gamemode) a session with a specific name
        StartGameResult result = await _runner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = "TestRoom",
            PlayerCount = 2,
            Scene = scene, // сюда sceneInfo если надо грузить дополнительно сцену 
            SceneManager = container.AddComponent<NetworkSceneManagerDefault>()
        });

        if (!result.Ok)
        {
            loadingUI.ShowError($"Не удалось запустить игру:\n{result.ShutdownReason}");
            loadingUI.ShowButtons();
            return;
        }

        InitializeNetworkElements();
        StartCoroutine(WaitForRunnerReady());
    }

    private IEnumerator WaitForRunnerReady()
    {

        while (!_runner || !_runner.IsRunning)
        {
            yield return null;
        }

        while (_runner.SceneManager == null || _runner.SceneManager.IsBusy)
        {
            yield return null;
        }

        // Небольшая задержка на спавн объектов (на всякий случай)
        yield return null;

        loadingUI.Hide(); // Убираем "Загрузка..."
        loadingUI.DisconnectButton(true);
    }

    [ContextMenu("Disconnect")]
    public async void Disconnect()
    {
        if (_runner == null || !_runner.IsRunning)
        {
            Debug.Log("Уже отключены или Runner не запущен");
            return;
        }

        // Опционально: покажем "Загрузка..." или "Отключение..."

        // Правильное отключение сессии в Fusion 2
        await _runner.Shutdown(destroyGameObject: true);
    }

    private IEnumerator UnloadGameScene()
    {
        int sceneIndex = 1;

        Scene gameScene = SceneManager.GetSceneByBuildIndex(sceneIndex);

        if (gameScene.IsValid() && gameScene.isLoaded)
        {
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(gameScene);
            if (unloadOp != null)
            {
                while (!unloadOp.isDone)
                {
                    yield return null;
                }
            }

            Debug.Log($"Сцена {sceneIndex} выгружена");
        }
        else
        {
            Debug.Log("Игровая сцена уже выгружена или не найдена");
        }
    }

    public void Host() => StartGame(GameMode.Host);

    public void Join() => StartGame(GameMode.Client);

    public void Single() => StartGame(GameMode.Single);
}
