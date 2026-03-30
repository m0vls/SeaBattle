using Mirror;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    public static GridManager instance;
    public CellData[,] allCells = new CellData[10, 10];
    public CellData[,] playerBattleCells = new CellData[10, 10];
    public CellData[,] enemyBattleCells = new CellData[10, 10];

    // Сюда сохраним наши координаты перед боем
    public List<Vector2Int> mySavedShipCoords = new List<Vector2Int>();

    public Button readyButton; // Перетащи сюда кнопку "В бой!"
    public int totalPlacedShips = 0; // Всего должно быть 10

    void Awake()
    {
        instance = this;
        readyButton.interactable = false; // Отключаем кнопку на старте
    }

    public void OnReadyClicked()
    {
        readyButton.interactable = false;

        // Находим все корабли на сцене
        ShipDragDrop[] ships = FindObjectsOfType<ShipDragDrop>();
        List<ShipData> shipsData = new List<ShipData>();

        mySavedShipCoords.Clear();

        foreach (var ship in ships)
        {
            ShipData sd = new ShipData();
            sd.cells = new Vector2Int[ship.shipSize];

            for (int i = 0; i < ship.shipSize; i++)
            {
                sd.cells[i] = ship.myCells[i].coords;
                mySavedShipCoords.Add(sd.cells[i]); // Сохраняем для нашей боевой панели
            }
            shipsData.Add(sd); // Добавляем готовый корабль в список на отправку
        }

        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();
        if (localPlayer != null)
        {
            localPlayer.CmdSetReady(shipsData.ToArray()); // Отправляем структуру!
        }
    }


    // Шпаргалка: Универсальная проверка (Границы + Зазор)
    public bool CanPlaceShip(int startX, int startY, int size, bool isVertical)
    {
        // Проходим по каждой палубе будущего корабля
        for (int i = 0; i < size; i++)
        {
            // Вычисляем координаты текущей палубы
            int currX = isVertical ? startX : startX + i;
            int currY = isVertical ? startY + i : startY;

            // 1. Проверка: не вышли ли за границы поля 10х10
            if (currX < 0 || currX >= 10 || currY < 0 || currY >= 10) return false;

            // 2. Проверка: свободны ли сама клетка и ВСЕ клетки вокруг неё (3х3)
            for (int x = currX - 1; x <= currX + 1; x++)
            {
                for (int y = currY - 1; y <= currY + 1; y++)
                {
                    // Если проверяемая точка внутри поля
                    if (x >= 0 && x < 10 && y >= 0 && y < 10)
                    {
                        // Если там уже кто-то стоит — место занято
                        if (allCells[x, y].isOccupied) return false;
                    }
                }
            }
        }
        return true;
    }

    public void RegisterShipPlacement()
    {
        totalPlacedShips++;
        // Проверь, сколько кораблей ты реально выставляешь. 
        // Обычно это: 1 (4-пал) + 2 (3-пал) + 3 (2-пал) + 4 (1-пал) = 10 штук.
        if (totalPlacedShips >= 10)
        {
            readyButton.interactable = true;
            Debug.Log("<color=green>Все корабли расставлены! Кнопка активна.</color>");
        }
    }

    public void OnEnemyCellClick(Vector2Int coords)
    {
        // Проверяем, наш ли ход
        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();
        if (localPlayer != null && GameManager.instance.currentTurnPlayerId == localPlayer.playerId)
        {
            // Стреляем!
            localPlayer.CmdFire(coords);
        }
    }

    public void UnregisterShipPlacement()
    {
        totalPlacedShips--;
        readyButton.interactable = false;
    }
}