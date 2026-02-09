using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace WaveFunctionCollapse
{
    public class PathChecker : MonoBehaviour
    {
        public WaveFunctionCollapseGenerator waveFunctionCollapseGenerator;
    

        public void CheckPaths()
        {
            bool validBoard = false;
            for (int i = 0; i < waveFunctionCollapseGenerator.width; i++) {
                if(waveFunctionCollapseGenerator.CurrentBoard[i, 0] == "Path")
                {
                    List<Vector2Int> connectedPaths = ConnectedPaths(new Vector2Int(i, 0), new List<Vector2Int>());
                    if(connectedPaths.Where(x => x.y == waveFunctionCollapseGenerator.height).Count() > 0)
                    {
                        validBoard = true;
                    }
                }

            }
            if (!validBoard) waveFunctionCollapseGenerator.TryGenerate();
        }

        public List<Vector2Int> ConnectedPaths(Vector2Int pos, List<Vector2Int> CheckedPaths)
        {
            List<Vector2Int> paths = new List<Vector2Int> ();
            paths.Add (pos);
            Vector2Int north = new Vector2Int (0, 1);
            Vector2Int south = new Vector2Int (0, -1);
            Vector2Int west = new Vector2Int (-1, 0);
            Vector2Int east = new Vector2Int (1, 0);
            List<Vector2Int> Directions = new List<Vector2Int>()
            {
                north, south, west, east
            };
            foreach (var dir in Directions)
            {
                Vector2Int newDir = pos + dir;
                if (!CheckedPaths.Contains(newDir) && waveFunctionCollapseGenerator.CurrentBoard[newDir.x, newDir.y] == "Path")
                {
                    return ConnectedPaths(newDir, CheckedPaths);
                }
            }

            return CheckedPaths;


        }
    }
}