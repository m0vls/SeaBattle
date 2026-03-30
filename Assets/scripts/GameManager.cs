using UnityEngine;
using Mirror;
using System;

public enum GameState
{
    Menu,
    WaitingForPlayers,
    Placement,
    Battle,
    GameOver
}

public class GameManager : NetworkBehaviour
{
    public static GameManager instance;

    [SyncVar(hook = nameof(OnStateChanged))]
    public GameState currentState = GameState.Menu;

    [SyncVar(hook = nameof(OnTurnChanged))]
    public int currentTurnPlayerId = 1;

    [SyncVar] public int winnerPlayerId = 0;

    public static event Action<GameState> OnGameStateChanged;
    public static event Action<int> OnTurnChangedEvent;

    public readonly SyncList<BattleshipPlayer> players = new SyncList<BattleshipPlayer>();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("[GameManager] Дубликат! Уничтожаю лишний.");
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void Start()
    {
        Debug.Log($"[GameManager] Start вызван. Активен? {gameObject.activeInHierarchy} | На сервере? {isServer}");
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        Debug.Log("<color=green>[GameManager] OnStartServer — сервер готов</color>");

        // Защита от сброса в Menu
        if (currentState == GameState.Menu)
        {
            currentState = GameState.WaitingForPlayers;
            Debug.Log("<color=orange>Начальное состояние установлено → WaitingForPlayers</color>");
        }
    }

    void OnStateChanged(GameState oldState, GameState newState)
    {
        currentState = newState;
        OnGameStateChanged?.Invoke(newState);
        Debug.Log($"<color=cyan>[GameManager] State: {oldState} → {newState} (на {(isServer ? "ХОСТЕ" : "КЛИЕНТЕ")})</color>");
    }

    void OnTurnChanged(int oldTurn, int newTurn)
    {
        OnTurnChangedEvent?.Invoke(newTurn);
    }

    [Server]
    public void RegisterPlayer(BattleshipPlayer player)
    {
        if (players.Contains(player)) return;

        int newId = players.Count + 1;
        player.playerId = newId;
        players.Add(player);

        Debug.Log($"<color=yellow>[GameManager] Добавлен игрок #{newId}.</color>");

        if (players.Count == 1 && currentState == GameState.WaitingForPlayers)
        {
            Debug.Log("<color=orange>Первый игрок → ждём второго</color>");

            // Шпаргалка: Хост заспавнился и попал в список. 
            // Дергаем UI, чтобы он перепроверил Count и показал waitPanel.
            OnGameStateChanged?.Invoke(currentState);
        }

        if (players.Count == 2 && currentState == GameState.WaitingForPlayers)
        {
            currentState = GameState.Placement;
            Debug.Log("<color=green>★★★ СОСТОЯНИЕ ИЗМЕНЕНО → PLACEMENT! ★★★</color>");
        }
    }

    [Server]
    public void CheckAllReady()
    {
        // Если игроков меньше двух, даже не проверяем
        if (players.Count < 2) return;

        bool allReady = true;
        foreach (BattleshipPlayer p in players)
        {
            if (!p.isReady) allReady = false;
        }

        if (allReady)
        {
            currentState = GameState.Battle;
            currentTurnPlayerId = 1; // Хост начинает первым
        }
    }
}