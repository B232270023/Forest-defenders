using System;

const float radius = 0.25f;
const float otherRadius = 0.375f;
const float clearance = 0.125f;
const float minimumDistance = radius + otherRadius + clearance;
const float boundarySquared = minimumDistance * minimumDistance;

var cases = new (string Name, float DistanceSquared, bool ExpectedTooClose)[]
{
    ("same position", 0f, true),
    ("overlapping footprints", Square(0.5f), true),
    ("separate footprints with insufficient clearance", Square(0.6875f), true),
    ("exactly the required clearance", boundarySquared, false),
    ("just inside the floating-point tolerance", boundarySquared - 0.000005f, false),
    ("short of clearance beyond the tolerance", boundarySquared - 0.00002f, true),
    ("more than the required clearance", Square(0.875f), false),
};

int failures = 0;
foreach (var test in cases)
{
    bool tooClose = TowerPlacementSpacing.IsTooClose(test.DistanceSquared, radius, otherRadius, clearance);
    if (tooClose != test.ExpectedTooClose)
    {
        Console.Error.WriteLine($"FAIL {test.Name}: expected IsTooClose={test.ExpectedTooClose}, got {tooClose}");
        failures++;
        continue;
    }

    Console.WriteLine($"PASS {test.Name}");
}

Console.WriteLine($"{cases.Length - failures}/{cases.Length} placement checks passed.");
return failures == 0 ? 0 : 1;

static float Square(float distance) => distance * distance;
