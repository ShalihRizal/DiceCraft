using UnityEngine;
using TMPro;

public class DayHourUI : MonoBehaviour
{
    public TextMeshProUGUI dayHourText;

    private int _lastPlane = -1;
    private int _lastLayer = -1;
    private int _lastTotalLayers = -1;
    private string _lastNodeType = null;
    private int _lastDay = -1;
    private int _lastHour = -1;
    private bool _lastHadMapNode = false;

    void Update()
    {
        if (dayHourText == null) return;

        bool hasMapNode = MapManager.Instance != null && MapManager.Instance.currentNode != null;

        if (hasMapNode)
        {
            int plane = MapManager.Instance.currentPlane;
            int layer = MapManager.Instance.currentLayerIndex + 1;
            int totalLayers = MapManager.Instance.currentMap != null ? MapManager.Instance.currentMap.Count : 8;
            string nodeType = MapManager.Instance.currentNode.nodeType.ToString();

            if (!_lastHadMapNode || plane != _lastPlane || layer != _lastLayer || totalLayers != _lastTotalLayers || nodeType != _lastNodeType)
            {
                _lastHadMapNode = true;
                _lastPlane = plane;
                _lastLayer = layer;
                _lastTotalLayers = totalLayers;
                _lastNodeType = nodeType;
                dayHourText.text = $"Plane {plane}/{MapManager.MaxPlanes} | Stage {layer}/{totalLayers} ({nodeType})";
            }
        }
        else if (GameManager.Instance != null)
        {
            int day = GameManager.Instance.currentDay;
            int hour = GameManager.Instance.currentHour;

            if (_lastHadMapNode || day != _lastDay || hour != _lastHour)
            {
                _lastHadMapNode = false;
                _lastDay = day;
                _lastHour = hour;
                dayHourText.text = $"Day {day}, Hour {hour}";
            }
        }
    }
}
