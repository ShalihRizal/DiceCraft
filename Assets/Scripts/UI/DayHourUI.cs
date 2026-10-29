using UnityEngine;
using TMPro;

public class DayHourUI : MonoBehaviour
{
    public TextMeshProUGUI dayHourText;

    void Update()
    {
        if (dayHourText == null) return;

        if (MapManager.Instance != null && MapManager.Instance.currentNode != null)
        {
            int plane = MapManager.Instance.currentPlane;
            int layer = MapManager.Instance.currentLayerIndex + 1;
            int totalLayers = MapManager.Instance.currentMap != null ? MapManager.Instance.currentMap.Count : 8;
            string nodeType = MapManager.Instance.currentNode.nodeType.ToString();
            dayHourText.text = $"Plane {plane}/{MapManager.MaxPlanes} | Stage {layer}/{totalLayers} ({nodeType})";
        }
        else if (GameManager.Instance != null)
        {
            int day = GameManager.Instance.currentDay;
            int hour = GameManager.Instance.currentHour;
            dayHourText.text = $"Day {day}, Hour {hour}";
        }
    }
}
