using UnityEngine;
using UnityEngine.EventSystems;

public class ShipDragDrop : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public int shipSize;
    public bool isVertical;
    public ShipSpawner spawner; // Ссылка на кнопку-родителя
    public CellData[] myCells; // Клетки, на которых мы стоим

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private bool isOnGrid = false; // Стоит ли корабль на поле прямо сейчас

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        if (myCells == null || myCells.Length != shipSize)
        {
            myCells = new CellData[shipSize];
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        canvasGroup.alpha = 0.6f;
        canvasGroup.blocksRaycasts = false;
        ClearCells(); // Снимаем корабль с поля при поднятии
    }

    public void OnDrag(PointerEventData eventData)
    {
        rectTransform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        GameObject target = eventData.pointerCurrentRaycast.gameObject;

        if (target != null && target.TryGetComponent(out CellData cell))
        {
            // Спрашиваем GridManager, можно ли сюда встать
            if (GridManager.instance.CanPlaceShip(cell.coords.x, cell.coords.y, shipSize, isVertical))
            {
                PlaceShip(cell);
                return;
            }
        }

        // Если нельзя поставить или бросили мимо — уничтожаем корабль и возвращаем лимит кнопке
        if (spawner != null) spawner.ReturnShip();
        Destroy(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging || !isOnGrid) return;

        if (myCells == null || myCells.Length == 0 || myCells[0] == null) return;

        CellData startCell = myCells[0];
        int startX = startCell.coords.x;
        int startY = startCell.coords.y;

        ClearCells();

        // Пробуем сменить ориентацию
        bool tryRotation = !isVertical;

        if (GridManager.instance.CanPlaceShip(startX, startY, shipSize, tryRotation))
        {
            // Если влез — сохраняем новый поворот
            isVertical = tryRotation;
        }
        // Если НЕ влез — оставляем старый isVertical

        // ВАЖНО: Принудительно обновляем визуал под текущий isVertical в любом случае
        ApplyVisualRotation();
        PlaceShip(startCell);
    }

    private void ApplyVisualRotation()
    {
        // 0 градусов для вертикали (растет вниз), -90 для горизонтали (растет вправо)
        // Подбери углы под свои спрайты, если они смотрят иначе
        rectTransform.localEulerAngles = new Vector3(0, 0, isVertical ? -90 : 0);
    }

    private void PlaceShip(CellData startCell)
    {
        rectTransform.position = startCell.transform.position;
        isOnGrid = true;

        int startX = startCell.coords.x;
        int startY = startCell.coords.y;

        // Очищаем массив перед заполнением, чтобы не было старых данных
        for (int j = 0; j < myCells.Length; j++) myCells[j] = null;

        for (int i = 0; i < shipSize; i++)
        {
            int x = isVertical ? startX : startX + i;
            int y = isVertical ? startY + i : startY;

            CellData cell = GridManager.instance.allCells[x, y];
            myCells[i] = cell; // Сохраняем ссылку в локальный массив корабля
            cell.isOccupied = true; // Помечаем ячейку на сетке занятой
        }

        GridManager.instance.RegisterShipPlacement();
        Debug.Log($"[Ship] Корабль выставлен. Всего на поле: {GridManager.instance.totalPlacedShips}");
    }

    private void ClearCells()
    {
        if (!isOnGrid) return;

        for (int i = 0; i < shipSize; i++)
        {
            if (myCells[i] != null)
            {
                myCells[i].isOccupied = false;
                myCells[i] = null;
            }
        }
        isOnGrid = false;
        GridManager.instance.UnregisterShipPlacement();
    }
}