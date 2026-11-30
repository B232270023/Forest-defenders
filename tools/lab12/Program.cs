var cases = new (string Name, float DistanceSquared, float Radius, float OtherRadius, float Clearance, bool Expected)[]
{
    ("Same cell", 0f, 0.43f, 0.43f, 0.4f, false),
    ("Non-overlapping footprints without enough gap", 1f, 0.43f, 0.43f, 0.4f, false),
    ("Level 1 allows the same spacing", 1f, 0.43f, 0.43f, 0.14f, true),
    ("Level 2 allows enough gap", 2.25f, 0.43f, 0.43f, 0.4f, true),
    ("Exact boundary", 1.5625f, 0.5f, 0.5f, 0.25f, true),
    ("Float rounding near the boundary", 1.562499f, 0.5f, 0.5f, 0.25f, true),
    ("Below the boundary tolerance", 1.5624f, 0.5f, 0.5f, 0.25f, false),
    ("A larger existing tower needs more space", 2.25f, 0.43f, 0.8f, 0.4f, false),
    ("A larger candidate tower needs more space", 2.25f, 0.8f, 0.43f, 0.4f, false)
};

int failed = 0;
foreach (var test in cases)
{
    bool actual = TowerFootprintSpacing.HasClearance(test.DistanceSquared, test.Radius, test.OtherRadius, test.Clearance);
    if (actual != test.Expected)
    {
        Console.Error.WriteLine($"FAIL {test.Name}: expected {test.Expected}, got {actual}");
        failed++;
        continue;
    }
    Console.WriteLine($"PASS {test.Name}");
}

Console.WriteLine($"{cases.Length - failed}/{cases.Length} passed");
return failed == 0 ? 0 : 1;
