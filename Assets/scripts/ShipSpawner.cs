using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShipSpawner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GameObject shipPrefab;
    public Canvas mainCanvas;
    public int maxShips; // Задай в инспекторе (например: 1 шт. для 4-палубного)

    private int currentShips = 0;
    private GameObject previewObject;
    private ShipDragDrop dragScript;
    private Button button; // Ссылка на компонент кнопки (чтобы делать серой)

    void Awake()
    {
        button = GetComponent<Button>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (currentShips >= maxShips) return; // Если лимит исчерпан, ничего не делаем

        currentShips++;
        UpdateVisuals();

        previewObject = Instantiate(shipPrefab, mainCanvas.transform);
        dragScript = previewObject.GetComponent<ShipDragDrop>();
        dragScript.spawner = this; // Передаем ссылку на спавнер (чтобы вернуть корабль, если его выкинут)

        dragScript.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (previewObject != null) previewObject.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (previewObject != null)
        {
            dragScript.OnEndDrag(eventData);
            previewObject = null;
        }
    }

    // Метод для возврата корабля, если игрок бросил его мимо сетки
    public void ReturnShip()
    {
        currentShips--;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        button.interactable = (currentShips < maxShips);
    }
}