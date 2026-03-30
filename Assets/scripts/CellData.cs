using UnityEngine;
using UnityEngine.UI;

public class CellData : MonoBehaviour
{
    public Vector2Int coords;
    public Image image; // Перетащите сюда Image ячейки в инспекторе

    public Sprite cellCross;
    public Sprite cellPoint;

    public bool isOccupied = false;
    public bool wasShot = false;

    public void SetStatus(string status)
    {
        switch (status)
        {
            case "empty": image.color = Color.white; break;
            case "ship": image.color = Color.gray; break;
            case "hit":
                image.color = Color.gray;
                image.sprite = cellCross;
                wasShot = true;
                break;
            case "miss":
                //image.color = Color.blue;
                image.sprite = cellPoint;
                wasShot = true;
                break;
        }
    }

    public void OnCellClicked()
    {
        if (wasShot) return;

        // Если это ячейка на вражеском поле — стреляем
        GridGenerator parentGrid = GetComponentInParent<GridGenerator>();
        if (parentGrid != null && parentGrid.gridType == GridType.EnemyBattle)
        {
            GridManager.instance.OnEnemyCellClick(coords);
        }
    }
}