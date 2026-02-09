using System;
using System.Collections.Generic;
using UnityEngine;

namespace WaveFunctionCollapse
{
    public enum Direction
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    public static class DirectionExtensions
    {
        public static Vector2Int ToOffset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return Vector2Int.up;
                case Direction.East:
                    return Vector2Int.right;
                case Direction.South:
                    return Vector2Int.down;
                default:
                    return Vector2Int.left;
            }
        }

        public static Direction Opposite(this Direction direction)
        {
            return (Direction)(((int)direction + 2) % 4);
        }
    }

    [CreateAssetMenu(fileName = "TileSet", menuName = "Wave Function Collapse/Tile Set")]
    public class TileSet : ScriptableObject
    {
        public List<TileDefinition> tiles = new List<TileDefinition>();
    }

    [Serializable]
    public class TileDefinition
    {
        [Tooltip("Unique identifier for the tile. Used in neighbor lists.")]
        public string id = "Tile";

        [Tooltip("Prefab to spawn when this tile is chosen.")]
        public GameObject prefab;

        [Tooltip("Relative chance for this tile to be picked when multiple options are available.")]
        public float weight = 1f;

        [Tooltip("Allowed neighbor ids for each direction. Leave empty to allow any tile in that direction.")]
        public NeighborConstraints neighbors = new NeighborConstraints();
    }

    [Serializable]
    public class NeighborConstraints
    {
        public List<string> north = new List<string>();
        public List<string> east = new List<string>();
        public List<string> south = new List<string>();
        public List<string> west = new List<string>();

        public List<string> GetForDirection(Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return north;
                case Direction.East:
                    return east;
                case Direction.South:
                    return south;
                default:
                    return west;
            }
        }
    }
}
