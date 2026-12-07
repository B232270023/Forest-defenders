internal static class TowerPlacementSpacing
{
    internal static bool IsTooClose(float distanceSquared, float radius, float otherRadius, float clearance)
    {
        const float squaredDistanceTolerance = 0.00001f;
        float minimumDistance = radius + otherRadius + clearance;
        return distanceSquared + squaredDistanceTolerance < minimumDistance * minimumDistance;
    }
}
