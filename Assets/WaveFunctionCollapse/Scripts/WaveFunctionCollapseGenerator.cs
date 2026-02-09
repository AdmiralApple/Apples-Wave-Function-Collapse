using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace WaveFunctionCollapse
{
    public class WaveFunctionCollapseGenerator : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] private TileSet tileSet;
        [SerializeField, Min(1)] public int width = 10;
        [SerializeField, Min(1)] public int height = 10;
        [SerializeField] private float tileSpacing = 1f;
        [SerializeField] private Vector3 origin = Vector3.zero;
        [SerializeField] private Transform parentForTiles;

        [Header("Generation")]
        [SerializeField] private bool autoGenerateOnStart = true;
        [SerializeField] private bool clearPrevious = true;
        [SerializeField] private bool useSeed;
        [SerializeField] private int seed;

        [Header("Path Rules")]
        [SerializeField] private bool avoidPath2x2 = true;
        [SerializeField] private string pathTileId = "Path";
        [SerializeField, Range(1, 10)] private int maxAttempts = 3;

        [ShowInInspector, ReadOnly]
        private string[,] currentBoard;

        [ShowInInspector, ReadOnly]
        private readonly List<string> boardPreviewRows = new List<string>();

        public string[,] CurrentBoard => currentBoard;

        private readonly List<GameObject> spawnedTiles = new List<GameObject>();

        private void Start()
        {
            if (autoGenerateOnStart)
            {
                TryGenerate();
            }
        }

        [Button("Regenerate", ButtonSizes.Large), DisableInEditorMode, GUIColor(0.3f, 0.8f, 1f)]
        private void RegenerateButton()
        {
            TryGenerate();
        }

        [ContextMenu("Generate Wave Function Collapse")]
        public void GenerateFromContextMenu()
        {
            TryGenerate();
        }

        public bool TryGenerate()
        {
            ClearSpawned();
            ClearBoardState();

            if (!TryBuildRuleBook(out var rules, out var error))
            {
                Debug.LogError($"Wave Function Collapse setup failed: {error}", this);
                return false;
            }

            int pathTileIndex = GetTileIndex(rules, pathTileId);
            bool checkPathClusters = avoidPath2x2 && pathTileIndex >= 0;

            for (int attempt = 0; attempt < Mathf.Max(1, maxAttempts); attempt++)
            {
                int attemptSeed = useSeed ? seed + attempt : Environment.TickCount ^ Guid.NewGuid().GetHashCode();
                var random = new System.Random(attemptSeed);

                if (!RunCollapse(rules, random, out var collapsed))
                {
                    continue;
                }

                if (checkPathClusters && HasPath2x2(collapsed, pathTileIndex))
                {
                    // Retry with a new seed to try to avoid blocky path patches.
                    continue;
                }

                SpawnResult(rules, collapsed);
                SetBoardState(rules, collapsed);
                return true;
            }

            Debug.LogError("Wave Function Collapse could not find a valid solution" +
                           (checkPathClusters ? " without 2x2 path clusters." : "."),
                this);
            return false;
        }

        private bool TryBuildRuleBook(out List<TileRule> rules, out string error)
        {
            rules = new List<TileRule>();
            error = null;

            if (tileSet == null)
            {
                error = "TileSet reference is missing.";
                return false;
            }

            var definitions = tileSet.tiles ?? new List<TileDefinition>();
            if (definitions.Count == 0)
            {
                error = "TileSet has no tile definitions.";
                return false;
            }

            var idToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < definitions.Count; i++)
            {
                var def = definitions[i];
                if (string.IsNullOrWhiteSpace(def.id))
                {
                    error = $"Tile #{i} is missing an id.";
                    return false;
                }

                if (idToIndex.ContainsKey(def.id))
                {
                    error = $"Duplicate tile id '{def.id}'.";
                    return false;
                }

                idToIndex.Add(def.id, i);
            }

            for (int i = 0; i < definitions.Count; i++)
            {
                var def = definitions[i];
                var rule = new TileRule
                {
                    id = def.id,
                    prefab = def.prefab,
                    weight = Mathf.Max(0.0001f, def.weight),
                };

                for (int d = 0; d < 4; d++)
                {
                    var allowed = ResolveNeighbors(def.neighbors.GetForDirection((Direction)d), idToIndex, definitions.Count, out var neighborError);
                    if (allowed == null)
                    {
                        error = $"Tile '{def.id}' {((Direction)d)} neighbors: {neighborError}";
                        return false;
                    }

                    rule.allowed[d] = allowed;
                }

                rules.Add(rule);
            }

            return true;
        }

        private HashSet<int> ResolveNeighbors(List<string> neighborIds, Dictionary<string, int> idLookup, int totalTiles, out string error)
        {
            error = null;
            var allowed = new HashSet<int>();

            if (neighborIds == null || neighborIds.Count == 0)
            {
                for (int i = 0; i < totalTiles; i++)
                {
                    allowed.Add(i);
                }

                return allowed;
            }

            foreach (var id in neighborIds)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                if (!idLookup.TryGetValue(id, out var index))
                {
                    error = $"Unknown tile id '{id}'.";
                    return null;
                }

                allowed.Add(index);
            }

            if (allowed.Count == 0)
            {
                error = "No valid neighbor ids defined.";
                return null;
            }

            return allowed;
        }

        private bool RunCollapse(IReadOnlyList<TileRule> rules, System.Random random, out int[] collapsed)
        {
            collapsed = Array.Empty<int>();
            int totalCells = width * height;
            var cellOptions = new List<int>[totalCells];
            var allTiles = Enumerable.Range(0, rules.Count).ToList();
            var queue = new Queue<int>();

            for (int i = 0; i < totalCells; i++)
            {
                cellOptions[i] = new List<int>(allTiles);
            }

            while (true)
            {
                int target = FindLowestEntropyCell(cellOptions, random);
                if (target == -1)
                {
                    break;
                }

                CollapseCell(target, cellOptions, rules, random);
                queue.Enqueue(target);

                if (!Propagate(cellOptions, rules, queue))
                {
                    return false;
                }
            }

            collapsed = cellOptions.Select(options => options[0]).ToArray();
            return true;
        }

        private int FindLowestEntropyCell(IReadOnlyList<List<int>> grid, System.Random random)
        {
            int bestIndex = -1;
            int bestCount = int.MaxValue;
            var ties = new List<int>();

            for (int i = 0; i < grid.Count; i++)
            {
                int optionCount = grid[i].Count;
                if (optionCount <= 1)
                {
                    continue;
                }

                if (optionCount < bestCount)
                {
                    bestCount = optionCount;
                    ties.Clear();
                    ties.Add(i);
                }
                else if (optionCount == bestCount)
                {
                    ties.Add(i);
                }
            }

            if (ties.Count == 0)
            {
                return -1;
            }

            return ties[random.Next(ties.Count)];
        }

        private void CollapseCell(int index, IList<List<int>> grid, IReadOnlyList<TileRule> rules, System.Random random)
        {
            var options = grid[index];
            double totalWeight = options.Sum(opt => rules[opt].weight);
            double roll = random.NextDouble() * totalWeight;

            int chosen = options[options.Count - 1];
            for (int i = 0; i < options.Count; i++)
            {
                roll -= rules[options[i]].weight;
                if (roll <= 0)
                {
                    chosen = options[i];
                    break;
                }
            }

            grid[index] = new List<int> { chosen };
        }

        private bool Propagate(IList<List<int>> grid, IReadOnlyList<TileRule> rules, Queue<int> queue)
        {
            while (queue.Count > 0)
            {
                int currentIndex = queue.Dequeue();
                var currentOptions = grid[currentIndex];
                var currentCoord = IndexToCoord(currentIndex);

                foreach (Direction direction in Enum.GetValues(typeof(Direction)))
                {
                    var offset = direction.ToOffset();
                    var neighborCoord = currentCoord + offset;
                    if (!IsInside(neighborCoord))
                    {
                        continue;
                    }

                    int neighborIndex = CoordToIndex(neighborCoord);
                    var neighborOptions = grid[neighborIndex];
                    int before = neighborOptions.Count;
                    var filtered = FilterNeighborOptions(currentOptions, neighborOptions, direction, rules);

                    if (filtered.Count == 0)
                    {
                        return false;
                    }

                    if (filtered.Count < before)
                    {
                        grid[neighborIndex] = filtered;
                        queue.Enqueue(neighborIndex);
                    }
                }
            }

            return true;
        }

        private List<int> FilterNeighborOptions(IEnumerable<int> sourceOptions, IEnumerable<int> neighborOptions, Direction direction, IReadOnlyList<TileRule> rules)
        {
            var filtered = new List<int>();

            foreach (var neighbor in neighborOptions)
            {
                bool supported = false;
                foreach (var source in sourceOptions)
                {
                    if (rules[source].allowed[(int)direction].Contains(neighbor))
                    {
                        supported = true;
                        break;
                    }
                }

                if (supported)
                {
                    filtered.Add(neighbor);
                }
            }

            return filtered;
        }

        private void SpawnResult(IReadOnlyList<TileRule> rules, IReadOnlyList<int> collapsed)
        {
            var parent = parentForTiles != null ? parentForTiles : transform;
            var start = transform.position + origin;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = collapsed[CoordToIndex(new Vector2Int(x, y))];
                    var rule = rules[index];
                    var position = start + new Vector3(x * tileSpacing, 0f, y * tileSpacing);
                    GameObject instance;

                    if (rule.prefab != null)
                    {
                        instance = Instantiate(rule.prefab, position, Quaternion.identity, parent);
                    }
                    else
                    {
                        instance = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        instance.transform.SetParent(parent, true);
                        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
                        instance.transform.localScale = Vector3.one * tileSpacing * 0.9f;
                        instance.name = $"{rule.id}_Generated";
                    }

                    spawnedTiles.Add(instance);
                }
            }
        }

        private void ClearSpawned()
        {
            if (!clearPrevious)
            {
                spawnedTiles.Clear();
                return;
            }

            for (int i = spawnedTiles.Count - 1; i >= 0; i--)
            {
                var tile = spawnedTiles[i];
                if (tile == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(tile);
                }
                else
                {
                    DestroyImmediate(tile);
                }
            }

            spawnedTiles.Clear();
        }

        private bool IsInside(Vector2Int coord)
        {
            return coord.x >= 0 && coord.x < width && coord.y >= 0 && coord.y < height;
        }

        private int CoordToIndex(Vector2Int coord)
        {
            return coord.y * width + coord.x;
        }

        private Vector2Int IndexToCoord(int index)
        {
            return new Vector2Int(index % width, index / width);
        }

        private void SetBoardState(IReadOnlyList<TileRule> rules, IReadOnlyList<int> collapsed)
        {
            currentBoard = new string[width, height];
            boardPreviewRows.Clear();

            for (int y = 0; y < height; y++)
            {
                var rowNames = new List<string>();
                for (int x = 0; x < width; x++)
                {
                    int idx = collapsed[CoordToIndex(new Vector2Int(x, y))];
                    string id = rules[idx].id;
                    currentBoard[x, y] = id;
                    rowNames.Add(id);
                }
                boardPreviewRows.Add(string.Join(", ", rowNames));
            }
        }

        private void ClearBoardState()
        {
            currentBoard = null;
            boardPreviewRows.Clear();
        }

        private int GetTileIndex(IReadOnlyList<TileRule> rules, string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return -1;
            }

            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private bool HasPath2x2(IReadOnlyList<int> collapsed, int pathIndex)
        {
            if (pathIndex < 0)
            {
                return false;
            }

            for (int y = 0; y < height - 1; y++)
            {
                for (int x = 0; x < width - 1; x++)
                {
                    int a = collapsed[CoordToIndex(new Vector2Int(x, y))];
                    int b = collapsed[CoordToIndex(new Vector2Int(x + 1, y))];
                    int c = collapsed[CoordToIndex(new Vector2Int(x, y + 1))];
                    int d = collapsed[CoordToIndex(new Vector2Int(x + 1, y + 1))];

                    if (a == pathIndex && b == pathIndex && c == pathIndex && d == pathIndex)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    internal class TileRule
    {
        public string id;
        public GameObject prefab;
        public float weight;
        public readonly HashSet<int>[] allowed = { new HashSet<int>(), new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };
    }
}
