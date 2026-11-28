using UnityEngine;

public class PathVisualizer : MonoBehaviour
{
    [Header("Path Visualization")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private Color pathColor = Color.green;
    [SerializeField] private float sphereSize = 0.2f;
    [SerializeField] private bool drawPath = true;

    private void OnDrawGizmos()
    {
        if (!drawPath || waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        Gizmos.color = pathColor;

        // Draw waypoints
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;

            Gizmos.DrawWireSphere(waypoints[i].position, sphereSize);

            // Draw line to next waypoint
            if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
