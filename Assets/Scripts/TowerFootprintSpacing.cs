internal static class TowerFootprintSpacing
{
    // Preserve the existing placement tolerance in squared world units.
    private const float SquaredDistanceTolerance = 0.00001f;

    internal static bool HasClearance(float distanceSquared, float radius, float otherRadius, float clearance)
    {
        float minimumDistance = radius + otherRadius + clearance;
        return distanceSquared + SquaredDistanceTolerance >= minimumDistance * minimumDistance;
    }
}
