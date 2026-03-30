using Mirror;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuUI : MonoBehaviour
{
    [Header("Панели")]
    public GameObject menuPanel;
    public GameObject waitPanel;
    public GameObject placementPanel;
    public GameObject battlePanel;
    public GameObject EndPanel;
    public GameObject HelpPanel;
    public RectTransform turnArrow;

    public TMP_Text winnerText;

    public MyNetworkDiscovery networkDiscovery;
    readonly Dictionary<long, DiscoveryResponse> discoveredServers = new Dictionary<long, DiscoveryResponse>();

    void Start()
    {
        GameManager.OnGameStateChanged += UpdateUI;
        GameManager.OnTurnChangedEvent += UpdateTurnArrow;

        // Шпаргалка: При старте GameManager отключен Mirror'ом.
        // Поэтому просто жестко включаем меню, не спрашивая состояние.
        menuPanel.SetActive(true);
        waitPanel.SetActive(false);
        placementPanel.SetActive(false);
    }

    void OnDestroy()
    {
        GameManager.OnGameStateChanged -= UpdateUI;
        GameManager.OnTurnChangedEvent += UpdateTurnArrow;
    }

    void UpdateTurnArrow(int currentTurnPlayerId)
    {
        if (NetworkClient.localPlayer == null || turnArrow == null) return;

        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();

        if (localPlayer.playerId == currentTurnPlayerId)
        {
            // МОЙ ХОД -> Поворачиваем стрелку вниз (Z = 180)
            turnArrow.localEulerAngles = new Vector3(0, 0, 180);
            turnArrow.GetComponent<Image>().color = new Color(0.6f, 1f, 0.6f);
        }
        else
        {
            // ХОД ВРАГА -> Поворачиваем стрелку вверх (Z = 0)
            turnArrow.localEulerAngles = new Vector3(0, 0, 0);
            turnArrow.GetComponent<Image>().color = new Color(1f, 0.6f, 0.6f);
        }
    }

    void UpdateUI(GameState state)
    {
        if (GameManager.instance == null) return;

        menuPanel.SetActive(false);
        waitPanel.SetActive(false);
        placementPanel.SetActive(false);
        battlePanel.SetActive(false);
        EndPanel.SetActive(false);

        switch (state)
        {
            case GameState.Menu:
                menuPanel.SetActive(true);
                break;
            case GameState.WaitingForPlayers:
                if (GameManager.instance.players.Count > 0) waitPanel.SetActive(true);
                else menuPanel.SetActive(true);
                break;
            case GameState.Placement:
                placementPanel.SetActive(true);
                break;
            case GameState.Battle:
                battlePanel.SetActive(true);
                UpdateTurnArrow(GameManager.instance.currentTurnPlayerId);
                StartCoroutine(PrepareBattleScreenRoutine());
                break;
            case GameState.GameOver:
                EndPanel.SetActive(true);
                StartCoroutine(ShowWinnerRoutine());
                break;
        }
    }
    System.Collections.IEnumerator PrepareBattleScreenRoutine()
    {
        // Ждем конца кадра, чтобы GridGenerator.Start() успел отработать
        yield return new WaitForEndOfFrame();

        // 1. Чистим старые корабли
        ShipDragDrop[] leftovers = FindObjectsOfType<ShipDragDrop>();
        foreach (var ship in leftovers) Destroy(ship.gameObject);

        // 2. Красим клетки
        Debug.Log($"Красим корабли. В списке: {GridManager.instance.mySavedShipCoords.Count} палуб");

        foreach (Vector2Int coord in GridManager.instance.mySavedShipCoords)
        {
            CellData cell = GridManager.instance.playerBattleCells[coord.x, coord.y];
            if (cell != null)
            {
                cell.SetStatus("ship");
            }
            else
            {
                Debug.LogError($"Ячейка {coord} не найдена в playerBattleCells!");
            }
        }
    }

    public void CreateGame()
    {
        discoveredServers.Clear();
        NetworkManager.singleton.StartHost();
        networkDiscovery.AdvertiseServer();
    }

    public void JoinGame()
    {
        discoveredServers.Clear();
        networkDiscovery.StartDiscovery();
    }

    public void HelpButton()
    {
        HelpPanel.SetActive(!HelpPanel.activeSelf);
    }

    System.Collections.IEnumerator ShowWinnerRoutine()
    {
        // Ждем, пока ID победителя перестанет быть 0
        // (Даем Mirror несколько кадров, чтобы синхронизировать SyncVar)
        while (GameManager.instance.winnerPlayerId == 0)
        {
            yield return null;
        }

        // Теперь, когда данные точно пришли, проверяем
        if (NetworkClient.localPlayer == null) yield break;

        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();

        if (GameManager.instance.winnerPlayerId == localPlayer.playerId)
        {
            winnerText.text = "ВЫ ПОБЕДИЛИ!";
            winnerText.color = Color.green;
        }
        else
        {
            winnerText.text = "ПОРАЖЕНИЕ!";
            winnerText.color = Color.red;
        }
    }

    // ЭТОТ МЕТОД ПОВЕСЬ НА КНОПКУ "В ГЛАВНОЕ МЕНЮ" НА END PANEL
    public void DisconnectAndRestart()
    {
        // 1. Отключаем сеть
        if (NetworkServer.active && NetworkClient.isConnected)
        {
            NetworkManager.singleton.StopHost();
        }
        else if (NetworkClient.isConnected)
        {
            NetworkManager.singleton.StopClient();
        }

        // 2. Жестко перезагружаем текущую сцену. 
        // Это очистит все старые массивы GridManager, уничтожит остатки кораблей 
        // и вернет игру в первозданный вид для нового матча.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}