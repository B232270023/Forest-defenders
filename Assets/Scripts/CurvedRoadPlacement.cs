using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed class CurvedRoadPlacement
{
    public const float Step = 0.5f;
    public const float DefaultRadius = 0.43f;

    private readonly Vector2[] vertices;
    private readonly int[] triangles;
    private readonly Tilemap grass;
    private readonly List<Tilemap> blockers;
    private readonly ContactFilter2D filter;
    private readonly Collider2D[] hits = new Collider2D[1];
    private readonly Dictionary<Vector3Int, bool> terrainCache = new Dictionary<Vector3Int, bool>();
    private float cachedRadius = -1f;

    public CurvedRoadPlacement(MeshFilter road, Tilemap grass, List<Tilemap> blockers, int obstacleMask)
    {
        this.grass = grass;
        this.blockers = blockers;
        filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(obstacleMask);

        var source = road.sharedMesh.vertices;
        vertices = new Vector2[source.Length];
        for (int i = 0; i < source.Length; i++)
            vertices[i] = road.transform.TransformPoint(source[i]);
        triangles = road.sharedMesh.triangles;
        Physics2D.SyncTransforms();
    }

    public static Vector3Int GetCell(Vector3 world)
    {
        return new Vector3Int(Mathf.FloorToInt(world.x / Step), Mathf.FloorToInt(world.y / Step), 0);
    }

    public static Vector3 GetCenter(Vector3Int cell)
    {
        return new Vector3((cell.x + 0.5f) * Step, (cell.y + 0.5f) * Step, 0f);
    }

    public bool IsTerrainClear(Vector3Int cell, float radius)
    {
        if (radius != cachedRadius)
        {
            terrainCache.Clear();
            cachedRadius = radius;
        }
        if (!terrainCache.TryGetValue(cell, out bool clear))
        {
            clear = CheckTerrain(GetCenter(cell), radius);
            terrainCache[cell] = clear;
        }
        return clear;
    }

    private bool CheckTerrain(Vector2 center, float radius)
    {
        if (!FootprintMatchesTilemap(grass, center, radius, true)) return false;
        foreach (var map in blockers)
            if (map != null && !FootprintMatchesTilemap(map, center, radius, false)) return false;

        if (Physics2D.OverlapCircle(center, radius, filter, hits) > 0) return false;

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector2 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
            if (TouchesTriangle(center, a, b, c, radius * radius)) return false;
        }
        return true;
    }

    // These tilemaps have axis-aligned rectangular cells, including the rotated grid.
    private static bool FootprintMatchesTilemap(Tilemap map, Vector2 center, float radius, bool requireTile)
    {
        Vector3 extent = new Vector3(radius, radius, 0f);
        Vector3Int a = map.WorldToCell((Vector3)center - extent);
        Vector3Int b = map.WorldToCell((Vector3)center + extent);
        Vector3 origin = map.CellToWorld(Vector3Int.zero);
        Vector3 strideX = map.CellToWorld(Vector3Int.right) - origin;
        Vector3 strideY = map.CellToWorld(Vector3Int.up) - origin;
        float radiusSquared = radius * radius;

        for (int y = Mathf.Min(a.y, b.y); y <= Mathf.Max(a.y, b.y); y++)
        for (int x = Mathf.Min(a.x, b.x); x <= Mathf.Max(a.x, b.x); x++)
        {
            var cell = new Vector3Int(x, y, a.z);
            if (map.HasTile(cell) == requireTile) continue;

            Vector3 corner = map.CellToWorld(cell);
            Vector3 opposite = corner + strideX + strideY;
            float nearestX = Mathf.Clamp(center.x, Mathf.Min(corner.x, opposite.x), Mathf.Max(corner.x, opposite.x));
            float nearestY = Mathf.Clamp(center.y, Mathf.Min(corner.y, opposite.y), Mathf.Max(corner.y, opposite.y));
            if ((center - new Vector2(nearestX, nearestY)).sqrMagnitude < radiusSquared)
                return false;
        }
        return true;
    }

    private static bool TouchesTriangle(Vector2 center, Vector2 a, Vector2 b, Vector2 c, float radiusSquared)
    {
        float sideA = Cross(b - a, center - a);
        float sideB = Cross(c - b, center - b);
        float sideC = Cross(a - c, center - c);
        if (Mathf.Abs(Cross(b - a, c - a)) > 0.000001f &&
            ((sideA >= 0 && sideB >= 0 && sideC >= 0) || (sideA <= 0 && sideB <= 0 && sideC <= 0)))
            return true;

        return SegmentDistanceSquared(center, a, b) <= radiusSquared ||
               SegmentDistanceSquared(center, b, c) <= radiusSquared ||
               SegmentDistanceSquared(center, c, a) <= radiusSquared;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    private static float SegmentDistanceSquared(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 edge = b - a;
        float length = edge.sqrMagnitude;
        float along = length > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / length) : 0f;
        return (point - (a + edge * along)).sqrMagnitude;
    }
}
