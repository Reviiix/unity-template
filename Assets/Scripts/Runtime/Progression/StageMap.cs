using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityTemplate.Progression
{
    /// <summary>One area's map of stages for the stage selection screen: where each stage sits and which stages each one leads to. Paths can branch, dead-end and join up again; a stage unlocks once any stage leading to it is completed.</summary>
    [CreateAssetMenu(fileName = "StageMap", menuName = "Unity Template/Stage Map")]
    public class StageMap : ScriptableObject
    {
        private const float DefaultWidth = 1400f;
        [Tooltip("Shown as the stage selection title while this area is showing.")]
        [SerializeField] private string areaName;
        [Tooltip("Length of the map in canvas units from its first stage to its last: across the screen in landscape and down it in portrait. A map longer than the screen scrolls.")]
        [SerializeField] private float width = DefaultWidth;
        [Tooltip("The node whose stage opens the next area once completed; -1 means the last node in the list.")]
        [SerializeField] private int exitNode = -1;
        [SerializeField] private MapNode[] nodes = Array.Empty<MapNode>();

        public string AreaName => areaName;
        public float Width => width;
        public int NodeCount => nodes.Length;
        public int ExitNode => exitNode >= 0 && exitNode < nodes.Length ? exitNode : nodes.Length - 1;

        /// <summary>Creates a map with the stages in one left-to-right line, for areas without their own map.</summary>
        public static StageMap CreateStraightLine(string name, int stageCount)
        {
            var map = CreateInstance<StageMap>();
            map.areaName = name;
            map.nodes = new MapNode[stageCount];
            for (var i = 0; i < stageCount; i++)
            {
                var x = stageCount == 1 ? 0.5f : Mathf.Lerp(0.08f, 0.92f, i / (stageCount - 1f));
                var y = i % 2 == 0 ? 0.4f : 0.6f;
                map.nodes[i] = new MapNode(i, new Vector2(x, y), i + 1 < stageCount ? new[] { i + 1 } : Array.Empty<int>());
            }
            return map;
        }

        /// <summary>Returns the stage (its position in the catalogue group) shown at a node.</summary>
        public int GetStage(int node)
        {
            return nodes[node].stage;
        }

        /// <summary>Returns a node's position on the map, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
        public Vector2 GetPosition(int node)
        {
            return nodes[node].position;
        }

        /// <summary>Returns the nodes a node leads to.</summary>
        public IReadOnlyList<int> GetNext(int node)
        {
            return nodes[node].next ?? Array.Empty<int>();
        }

        /// <summary>Finds the node that shows a stage; returns false when the stage is not on this map.</summary>
        public bool TryGetNodeForStage(int stage, out int node)
        {
            for (node = 0; node < nodes.Length; node++)
            {
                if (nodes[node].stage == stage)
                {
                    return true;
                }
            }
            node = -1;
            return false;
        }

        /// <summary>True when no node leads to this one, i.e. it is where the area starts.</summary>
        public bool IsStartNode(int node)
        {
            for (var other = 0; other < nodes.Length; other++)
            {
                if (Leads(other, node))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>True for a start node (nothing leads to it) or a node that a completed node leads to; whether the area itself is open is up to ProgressService.</summary>
        public bool IsUnlocked(int node, Func<int, bool> isNodeCompleted)
        {
            var hasPredecessor = false;
            for (var other = 0; other < nodes.Length; other++)
            {
                if (!Leads(other, node))
                {
                    continue;
                }
                hasPredecessor = true;
                if (isNodeCompleted(other))
                {
                    return true;
                }
            }
            return !hasPredecessor;
        }

        /// <summary>Finds the shortest walk between two nodes along the map's paths (either direction), only through nodes the filter allows; returns the nodes after the start, or an empty list when there is no walk.</summary>
        public List<int> FindPath(int from, int to, Func<int, bool> isWalkable)
        {
            var previous = new int[nodes.Length];
            for (var i = 0; i < previous.Length; i++)
            {
                previous[i] = -1;
            }
            var queue = new Queue<int>();
            queue.Enqueue(from);
            previous[from] = from;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == to)
                {
                    break;
                }
                for (var neighbour = 0; neighbour < nodes.Length; neighbour++)
                {
                    if (previous[neighbour] != -1 || !(Leads(current, neighbour) || Leads(neighbour, current)) || (neighbour != to && !isWalkable(neighbour)))
                    {
                        continue;
                    }
                    previous[neighbour] = current;
                    queue.Enqueue(neighbour);
                }
            }
            var path = new List<int>();
            if (previous[to] == -1 || from == to)
            {
                return path;
            }
            for (var step = to; step != from; step = previous[step])
            {
                path.Insert(0, step);
            }
            return path;
        }

        /// <summary>True when one node has a path to another.</summary>
        private bool Leads(int from, int to)
        {
            var next = nodes[from].next;
            return next != null && Array.IndexOf(next, to) >= 0;
        }

        /// <summary>One stage on the map: which stage of the area it is, where it sits and which nodes it leads to.</summary>
        [Serializable]
        private struct MapNode
        {
            [Tooltip("The stage's position in its catalogue group (0 is the first).")]
            public int stage;
            [Tooltip("Where the stage sits: (0, 0) is the top left of the map, (1, 1) the bottom right.")]
            public Vector2 position;
            [Tooltip("The nodes (by their place in this list) this stage leads to.")]
            public int[] next;

            public MapNode(int stage, Vector2 position, int[] next)
            {
                this.stage = stage;
                this.position = position;
                this.next = next;
            }
        }
    }
}
