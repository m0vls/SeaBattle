using UnityEngine;

public enum GridType { Placement, PlayerBattle, EnemyBattle }

public class GridGenerator : MonoBehaviour
{
    public GameObject cellPrefab;
    public GridType gridType; // ВЫБИРАЕМ В ИНСПЕКТОРЕ!

    void Start()
    {
        GenerateGrid();
    }

    void GenerateGrid()
    {
        for (int y = 0; y < 10; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                GameObject newCell = Instantiate(cellPrefab, transform);
                CellData data = newCell.GetComponent<CellData>();
                data.coords = new Vector2Int(x, y);

                if (GridManager.instance != null)
                {
                    // Распределяем ячейки по разным массивам в зависимости от типа сетки
                    if (gridType == GridType.Placement) GridManager.instance.allCells[x, y] = data;
                    else if (gridType == GridType.PlayerBattle) GridManager.instance.playerBattleCells[x, y] = data;
                    else if (gridType == GridType.EnemyBattle) GridManager.instance.enemyBattleCells[x, y] = data;
                }

                newCell.name = $"{gridType}_Cell_{x}_{y}";
            }
        }
    }
}