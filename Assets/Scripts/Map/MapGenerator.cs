using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class MapGenerator : MonoBehaviour
{
    public MapConfig config;

    public List<List<MapNode>> GenerateMap(int planeIndex = 1)
    {
        if (config == null)
        {
            Debug.LogError("MapConfig is missing!");
            return null;
        }

        // Ensure sensible minimum map dimensions even if asset was misconfigured
        int totalLayers = Mathf.Max(config.layers, 6);
        int gridHeight = Mathf.Max(config.maxNodesPerLayer, 3);
        float spacingX = Mathf.Max(config.nodeSpacingX, 160f);
        float spacingY = Mathf.Max(config.nodeSpacingY, 130f);

        List<List<MapNode>> map = new List<List<MapNode>>();

        float totalMapHeight = (gridHeight - 1) * spacingY;
        float nodeProbability = 0.8f;
        int center = gridHeight / 2;

        for (int i = 0; i < totalLayers; i++)
        {
            List<MapNode> layerNodes = new List<MapNode>();
            
            for (int row = 0; row < gridHeight; row++)
            {
                // Start and Boss layers have a single centered node
                if (i == 0 || i == totalLayers - 1)
                {
                    if (row != center) continue;
                }
                else if (i == 1)
                {
                    // Ensure Layer 1 has neighbors for Start Node
                    if (row != center && row != Mathf.Max(0, center - 1))
                    {
                        if (Random.value > nodeProbability) continue;
                    }
                }
                else if (i == totalLayers - 2)
                {
                    // Ensure penultimate layer has neighbors for Boss Node
                    if (row < center - 1 || row > center + 1)
                    {
                        if (Random.value > nodeProbability) continue;
                    }
                }
                else
                {
                    if (Random.value > nodeProbability) continue;
                }

                NodeType type = GetRandomNodeType(i);
                if (i == totalLayers - 1)
                {
                    type = NodeType.Boss;
                }
                else if (i == 0)
                {
                    type = (planeIndex > 1) ? NodeType.Shop : NodeType.Combat;
                }
                else if (i == totalLayers - 2 && row == center)
                {
                    // Guarantee a Shop or Rest option before the Boss
                    type = NodeType.Shop;
                }

                MapNode node = new MapNode(type, i, layerNodes.Count); 
                node.rowIndex = row; 
                
                // Hex Grid Position Logic
                float x = i * spacingX;
                float y = (row * spacingY) + ((i % 2) * spacingY * 0.5f) - (totalMapHeight * 0.5f);

                node.position = new Vector2(x, y);
                layerNodes.Add(node);
            }

            // Ensure every layer has at least one node
            if (layerNodes.Count == 0)
            {
                NodeType fallbackType = (i == totalLayers - 1) ? NodeType.Boss : GetRandomNodeType(i);
                MapNode fallbackNode = new MapNode(fallbackType, i, 0);
                fallbackNode.rowIndex = center;
                float x = i * spacingX;
                float y = (center * spacingY) + ((i % 2) * spacingY * 0.5f) - (totalMapHeight * 0.5f);
                fallbackNode.position = new Vector2(x, y);
                layerNodes.Add(fallbackNode);
            }

            map.Add(layerNodes);
        }

        // 2. Connect Nodes (Hex Adjacency + Fallback so no dead-ends occur)
        ConnectLayersHex(map);
        
        // 3. Prune Unreachable Nodes (Flood Fill)
        PruneUnreachableNodes(map);

        return map;
    }

    public void RecalculatePositions(List<List<MapNode>> map)
    {
        if (config == null || map == null) return;

        int gridHeight = Mathf.Max(config.maxNodesPerLayer, 3);
        float spacingX = Mathf.Max(config.nodeSpacingX, 160f);
        float spacingY = Mathf.Max(config.nodeSpacingY, 130f);
        float totalMapHeight = (gridHeight - 1) * spacingY;

        for (int i = 0; i < map.Count; i++)
        {
            foreach (var node in map[i])
            {
                float x = i * spacingX;
                float y = (node.rowIndex * spacingY) + ((i % 2) * spacingY * 0.5f) - (totalMapHeight * 0.5f);
                
                node.position = new Vector2(x, y);
            }
        }
    }

    private void ConnectLayersHex(List<List<MapNode>> map)
    {
        for (int i = 0; i < map.Count - 1; i++)
        {
            List<MapNode> currentLayer = map[i];
            List<MapNode> nextLayer = map[i + 1];

            foreach (var node in currentLayer)
            {
                List<int> targetRows = new List<int> { node.rowIndex };
                
                if (i % 2 == 0) // Even Layer -> Odd Layer
                {
                    targetRows.Add(node.rowIndex - 1);
                }
                else // Odd Layer -> Even Layer
                {
                    targetRows.Add(node.rowIndex + 1);
                }

                foreach (var targetRow in targetRows)
                {
                    var targetNode = nextLayer.Find(n => n.rowIndex == targetRow);
                    if (targetNode != null)
                    {
                        ConnectNodes(node, targetNode);
                    }
                }

                // Fallback: if no strict hex neighbor existed in nextLayer, connect to the closest node in nextLayer
                if (node.outgoingConnections.Count == 0 && nextLayer.Count > 0)
                {
                    MapNode closest = nextLayer.OrderBy(n => Mathf.Abs(n.rowIndex - node.rowIndex)).First();
                    ConnectNodes(node, closest);
                }
            }

            // Ensure every node in nextLayer has at least one incoming connection from currentLayer
            if (currentLayer.Count > 0)
            {
                foreach (var nextNode in nextLayer)
                {
                    if (nextNode.incomingConnections.Count == 0)
                    {
                        MapNode closestPrev = currentLayer.OrderBy(n => Mathf.Abs(n.rowIndex - nextNode.rowIndex)).First();
                        ConnectNodes(closestPrev, nextNode);
                    }
                }
            }
        }
    }
    
    private void PruneUnreachableNodes(List<List<MapNode>> map)
    {
        if (map.Count == 0 || map[0].Count == 0) return;
        
        // 1. Forward BFS (Reachable from Start)
        HashSet<MapNode> forwardReachable = new HashSet<MapNode>();
        Queue<MapNode> queue = new Queue<MapNode>();
        
        foreach (var node in map[0])
        {
            forwardReachable.Add(node);
            queue.Enqueue(node);
        }
        
        while (queue.Count > 0)
        {
            MapNode current = queue.Dequeue();
            foreach (var connection in current.outgoingConnections)
            {
                if (connection.targetLayer < map.Count)
                {
                    var nextLayer = map[connection.targetLayer];
                    if (connection.targetIndex < nextLayer.Count)
                    {
                        MapNode target = nextLayer[connection.targetIndex];
                        if (!forwardReachable.Contains(target))
                        {
                            forwardReachable.Add(target);
                            queue.Enqueue(target);
                        }
                    }
                }
            }
        }

        // 2. Backward BFS (Can Reach End)
        HashSet<MapNode> backwardReachable = new HashSet<MapNode>();
        queue.Clear();
        
        foreach (var node in map[map.Count - 1])
        {
            backwardReachable.Add(node);
            queue.Enqueue(node);
        }
        
        while (queue.Count > 0)
        {
            MapNode current = queue.Dequeue();
            foreach (var connection in current.incomingConnections)
            {
                if (connection.targetLayer >= 0 && connection.targetLayer < map.Count)
                {
                    var prevLayer = map[connection.targetLayer];
                    if (connection.targetIndex < prevLayer.Count)
                    {
                        MapNode source = prevLayer[connection.targetIndex];
                        if (!backwardReachable.Contains(source))
                        {
                            backwardReachable.Add(source);
                            queue.Enqueue(source);
                        }
                    }
                }
            }
        }
        
        // 3. Intersect: Node must be in BOTH sets
        foreach (var layer in map)
        {
            for (int j = layer.Count - 1; j >= 0; j--)
            {
                MapNode node = layer[j];
                if (!forwardReachable.Contains(node) || !backwardReachable.Contains(node))
                {
                    if (layer.Count > 1) // Never remove the last remaining node in a layer
                        layer.RemoveAt(j);
                }
            }
            
            // Re-assign list indices after removal
            for (int j = 0; j < layer.Count; j++)
            {
                layer[j].nodeIndex = j;
            }
        }
        
        // 4. Re-Connect Everything cleanly with updated indices
        foreach (var layer in map)
        {
            foreach (var node in layer)
            {
                node.outgoingConnections.Clear();
                node.incomingConnections.Clear();
            }
        }
        ConnectLayersHex(map);
    }

    private void ConnectNodes(MapNode source, MapNode target)
    {
        if (!source.outgoingConnections.Exists(c => c.targetLayer == target.layerIndex && c.targetIndex == target.nodeIndex))
        {
            source.outgoingConnections.Add(new NodeConnection(target.layerIndex, target.nodeIndex));
        }
        if (!target.incomingConnections.Exists(c => c.targetLayer == source.layerIndex && c.targetIndex == source.nodeIndex))
        {
            target.incomingConnections.Add(new NodeConnection(source.layerIndex, source.nodeIndex));
        }
    }

    private NodeType GetRandomNodeType(int layerIndex)
    {
        if (config.nodeWeights == null || config.nodeWeights.Count == 0)
            return NodeType.Combat;

        int totalWeight = 0;
        foreach (var w in config.nodeWeights) totalWeight += w.weight;
        if (totalWeight <= 0) return NodeType.Combat;

        int rnd = Random.Range(0, totalWeight);
        int currentWeight = 0;

        foreach (var w in config.nodeWeights)
        {
            currentWeight += w.weight;
            if (rnd < currentWeight) return w.type;
        }

        return NodeType.Combat;
    }
}
