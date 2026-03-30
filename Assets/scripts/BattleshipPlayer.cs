using UnityEngine;
using Mirror;
using System.Collections.Generic; // Нужно для List

public class BattleshipPlayer : NetworkBehaviour
{
    [SyncVar] public int playerId;
    [SyncVar] public bool isReady;

    // Секретный список координат кораблей (существует и заполняется только на сервере)
    public List<ServerShip> serverShips = new List<ServerShip>();
    public List<Vector2Int> receivedShots = new List<Vector2Int>();

    public override void OnStartServer()
    {
        base.OnStartServer();
        if (GameManager.instance == null) return;
        GameManager.instance.RegisterPlayer(this);
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
        Debug.Log($"[BattleshipPlayer] Я зашел! Мой ID: {playerId}");
    }

    // Шпаргалка: Command выполняется ТОЛЬКО на сервере, но вызывается клиентом
    [Command]
    public void CmdSetReady(ShipData[] ships)
    {
        serverShips.Clear();
        foreach (var ship in ships)
        {
            ServerShip ss = new ServerShip();
            ss.allCells.AddRange(ship.cells);
            ss.intactCells.AddRange(ship.cells); // Изначально все палубы целы
            serverShips.Add(ss);
        }
        isReady = true;
        GameManager.instance.CheckAllReady();
    }

    [Command]
    public void CmdFire(Vector2Int targetPos)
    {
        if (GameManager.instance.currentState != GameState.Battle) return;
        if (GameManager.instance.currentTurnPlayerId != playerId) return;

        BattleshipPlayer opponent = null;
        foreach (var p in GameManager.instance.players) if (p != this) opponent = p;
        if (opponent == null) return;

        // Защита от повторного выстрела на сервере
        if (opponent.receivedShots.Contains(targetPos)) return;
        opponent.receivedShots.Add(targetPos);

        ServerShip hitShip = null;
        // Ищем, в какой корабль попали
        foreach (var ship in opponent.serverShips)
        {
            if (ship.intactCells.Contains(targetPos))
            {
                hitShip = ship;
                break;
            }
        }

        if (hitShip != null)
        {
            hitShip.intactCells.Remove(targetPos);
            RpcShowResult(targetPos, true, opponent.playerId); // Попал!

            if (hitShip.intactCells.Count == 0)
            {
                // КОРАБЛЬ УБИТ! Вызываем метод закраски ореола
                RpcShipDestroyed(hitShip.allCells.ToArray(), opponent.playerId);

                // Проверяем победу
                bool allDead = true;
                foreach (var s in opponent.serverShips)
                    if (s.intactCells.Count > 0) allDead = false;

                if (allDead)
                {
                    // Тот, кто сейчас стрелял (playerId), объявляется победителем
                    GameManager.instance.winnerPlayerId = playerId;

                    GameManager.instance.currentState = GameState.GameOver;
                    Debug.Log("ПОБЕДА!");
                }
            }
        }
        else
        {
            RpcShowResult(targetPos, false, opponent.playerId); // Мимо
            GameManager.instance.currentTurnPlayerId = opponent.playerId; // Передача хода
        }
    }

    [ClientRpc]
    public void RpcShowResult(Vector2Int pos, bool hit, int victimId)
    {
        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();
        if (localPlayer.playerId == victimId)
            GridManager.instance.playerBattleCells[pos.x, pos.y].SetStatus(hit ? "hit" : "miss");
        else
            GridManager.instance.enemyBattleCells[pos.x, pos.y].SetStatus(hit ? "hit" : "miss");
    }

    // НОВЫЙ МЕТОД: Закрашивает воду вокруг убитого корабля
    [ClientRpc]
    public void RpcShipDestroyed(Vector2Int[] shipCells, int victimId)
    {
        BattleshipPlayer localPlayer = NetworkClient.localPlayer.GetComponent<BattleshipPlayer>();
        bool isMyBoard = (localPlayer.playerId == victimId);

        CellData[,] targetBoard = isMyBoard ? GridManager.instance.playerBattleCells : GridManager.instance.enemyBattleCells;

        // Проходимся по каждой палубе убитого корабля
        foreach (Vector2Int cell in shipCells)
        {
            // Обходим квадрат 3х3 вокруг каждой палубы
            for (int x = cell.x - 1; x <= cell.x + 1; x++)
            {
                for (int y = cell.y - 1; y <= cell.y + 1; y++)
                {
                    // Если не вышли за края поля
                    if (x >= 0 && x < 10 && y >= 0 && y < 10)
                    {
                        // Проверяем, не является ли эта клетка частью САМОГО корабля
                        bool isShipPart = false;
                        foreach (Vector2Int c in shipCells) if (c.x == x && c.y == y) isShipPart = true;

                        // Если это вода (или пустая клетка), ставим "miss" (синий крестик)
                        if (!isShipPart)
                        {
                            targetBoard[x, y].SetStatus("miss");
                        }
                    }
                }
            }
        }
    }
}

[System.Serializable]
public struct ShipData
{
    public Vector2Int[] cells;
}

// Класс для сервера, чтобы знать, какие палубы еще целы
public class ServerShip
{
    public List<Vector2Int> allCells = new List<Vector2Int>();
    public List<Vector2Int> intactCells = new List<Vector2Int>();
}