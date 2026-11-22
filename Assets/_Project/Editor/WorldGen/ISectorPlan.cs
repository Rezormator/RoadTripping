using System.Collections.Generic;
using UnityEngine;

namespace RoadTripping.EditorTools.WorldGen
{
    public interface ISectorPlan
    {
        int Index { get; }
        RoadPath Road { get; }
        float RoadFromS { get; }
        float RoadToS { get; }
        HashSet<Vector2Int> Tiles(float tileSize);
        float Height(float x, float z);
        bool IsSolid(float x, float z);
    }
}
