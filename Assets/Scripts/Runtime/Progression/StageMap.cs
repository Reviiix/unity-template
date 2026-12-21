using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityTemplate.Progression
{
    /// <summary>One area's map of stages for the stage selection screen: where each stage sits and which stages each one leads to. Paths can branch, dead-end, bend and join up again. A path opens once its stage is finished through the path's exit (normal, or secret for the secret paths); a stage unlocks once any path into it is open.</summary>
    [CreateAssetMenu(fileName = "StageMap", menuName = "Unity Template/Stage Map")]
    public class StageMap : ScriptableObject
    {
        private const float DefaultWidth = 1400f;
        [Tooltip("The Game string table key of the area's name (e.g. Area.GreenHills), shown as the stage selection title while this area is showing; empty shows STAGE SELECTION.")]
        [FormerlySerializedAs("areaName")] [SerializeField] private string areaNameKey;
        [Tooltip("Length of the map in canvas units from its first stage to its last: across the screen in landscape and down it in portrait. A map longer than the screen scrolls.")]
        [SerializeField] private float width = DefaultWidth;
        [Tooltip("The node whose stage opens the next area once completed; -1 means the last node in the list.")]
        [SerializeField] private int exitNode = -1;
        [Tooltip("Hide stages and paths until they unlock, so the map reveals itself as the player goes. Off shows the whole map with locked stages faded.")]
        [SerializeField] private bool hideLockedStages = true;
        [SerializeField] private MapNode[] nodes = Array.Empty<MapNode>();
        [Tooltip("Optional corners for paths, so a path can turn instead of running straight between its two stages.")]
        [SerializeField] private PathBend[] bends = Array.Empty<PathBend>();

        public string AreaNameKey => areaNameKey;
        public float Width => width;
        public int NodeCount => nodes.Length;
        public int ExitNode => exitNode >= 0 && exitNode < nodes.Length ? exitNode : nodes.Length - 1;
        public bool HideLockedStages => hideLockedStages;
        public int BendCount => bends.Length;

        /// <summary>Creates a map with the stages in one left-to-right line, for areas without their own map; nameKey is the Game table key of its title, or empty.</summary>
        public static StageMap CreateStraightLine(string nameKey, int stageCount)
        {
            var map = CreateInstance<StageMap>();
            map.areaNameKey = nameKey;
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

        /// <summary>Returns the nodes a node leads to when its stage is finished normally.</summary>
        public IReadOnlyList<int> GetNext(int node)
        {
            return nodes[node].next ?? Array.Empty<int>();
        }

        /// <summary>Returns the nodes a node leads to through the given exit.</summary>
        public IReadOnlyList<int> GetNext(int node, StageExit exit)
        {
            var next = exit == StageExit.Secret ? nodes[node].secretNext : nodes[node].next;
            return next ?? Array.Empty<int>();
        }

        /// <summary>Returns the corners of the path from one node to another, in order from the first node; empty for a straight path.</summary>
        public IReadOnlyList<Vector2> GetBends(int from, int to)
        {
            foreach (var bend in bends)
            {
                if (bend.from == from && bend.to == to)
                {
                    return bend.points ?? Array.Empty<Vector2>();
                }
            }
            return Array.Empty<Vector2>();
        }

        /// <summary>Returns the two nodes a bend entry belongs to, for validating the asset.</summary>
        public (int From, int To) GetBendEnds(int bend)
        {
            return (bends[bend].from, bends[bend].to);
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

        /// <summary>Returns the first node nothing leads to, where the area starts (0 if every node has a way in).</summary>
        public int FindStartNode()
        {
            for (var node = 0; node < nodes.Length; node++)
            {
                if (IsStartNode(node))
                {
                    return node;
                }
            }
            return 0;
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

        /// <summary>True for a start node (nothing leads to it) or a node with an open path into it; whether the area itself is open is up to ProgressService.</summary>
        /// <param name="hasTakenExit">Whether a node's stage has been finished through an exit.</param>
        public bool IsUnlocked(int node, Func<int, StageExit, bool> hasTakenExit)
        {
            var hasPredecessor = false;
            for (var other = 0; other < nodes.Length; other++)
            {
                if (!Leads(other, node))
                {
                    continue;
                }
                hasPredecessor = true;
                if (IsPathOpen(other, node, hasTakenExit))
                {
                    return true;
                }
            }
            return !hasPredecessor;
        }

        /// <summary>True when the path from one node to another is open: the first node's stage was finished through an exit that leads there.</summary>
        public bool IsPathOpen(int from, int to, Func<int, StageExit, bool> hasTakenExit)
        {
            return (Leads(nodes[from].next, to) && hasTakenExit(from, StageExit.Normal))
                || (Leads(nodes[from].secretNext, to) && hasTakenExit(from, StageExit.Secret));
        }

        /// <summary>Finds the shortest walk between two nodes along the map's paths (either direction), only through nodes the filter allows; returns the nodes after the start, or an empty list when there is no walk.</summary>
        public List<int> FindPath(int from, int to, Func<int, bool> isWalkable)
        {
            return FindWalk(from, to, (_, next) => next == to || isWalkable(next));
        }

        /// <summary>Finds the shortest walk between two nodes along the map's paths (either direction), only across paths the filter allows (it is given the path's two nodes in the map's direction, first node first); returns the nodes after the start, or an empty list when there is no walk.</summary>
        public List<int> FindPath(int from, int to, Func<int, int, bool> canCross)
        {
            return FindWalk(from, to, (current, next) => (Leads(current, next) && canCross(current, next)) || (Leads(next, current) && canCross(next, current)));
        }

        /// <summary>Breadth-first search over the paths in both directions; canStep is given each step in walking order.</summary>
        private List<int> FindWalk(int from, int to, Func<int, int, bool> canStep)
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
                    if (previous[neighbour] != -1 || !(Leads(current, neighbour) || Leads(neighbour, current)) || !canStep(current, neighbour))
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

        /// <summary>True when one node has a path to another, through either exit.</summary>
        public bool Leads(int from, int to)
        {
            return Leads(nodes[from].next, to) || Leads(nodes[from].secretNext, to);
        }

        /// <summary>True when a list of next nodes contains the node.</summary>
        private static bool Leads(int[] next, int to)
        {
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
            [Tooltip("The nodes (by their place in this list) this stage leads to when finished normally.")]
            public int[] next;
            [Tooltip("The nodes this stage leads to through its secret exit. Leave empty for a stage without one.")]
            public int[] secretNext;

            public MapNode(int stage, Vector2 position, int[] next)
            {
                this.stage = stage;
                this.position = position;
                this.next = next;
                secretNext = Array.Empty<int>();
            }
        }

        /// <summary>The corners of one path, so it can turn on its way between two stages.</summary>
        [Serializable]
        private struct PathBend
        {
            [Tooltip("The node the path starts at (its place in the node list).")]
            public int from;
            [Tooltip("The node the path ends at.")]
            public int to;
            [Tooltip("Corners in order from the start node, in the same 0 to 1 map space as node positions.")]
            public Vector2[] points;
        }
    }
}
