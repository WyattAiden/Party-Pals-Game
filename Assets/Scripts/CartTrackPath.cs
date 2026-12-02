using System.Collections.Generic;
using UnityEngine;

// Put this on a cart spawn point (one that has CannonBallSpawn) to make its carts
// ride along the rails instead of rolling in a straight line.
// Each route is a list of points along the top of the rails. Every cart picks
// one of the routes at random, so a junction can send carts different ways.
public class CartTrackPath : MonoBehaviour
{
    [System.Serializable]
    public class Route
    {
        public string name = "Route";
        public List<Vector3> points = new List<Vector3>();
    }

    [SerializeField] private List<Route> routes = new List<Route>();

    [Tooltip("Size of the carts spawned here (1 = the Cart prefab's normal size). Use this when the level has been scaled.")]
    [SerializeField] private float cartScale = 1f;

    public float CartScale => cartScale;

    public bool TryGetRoute(out Vector3[] points)
    {
        points = null;

        List<Route> usable = routes.FindAll(r => r != null && r.points != null && r.points.Count >= 2);
        if (usable.Count == 0)
            return false;

        points = usable[Random.Range(0, usable.Count)].points.ToArray();
        return true;
    }

    // Shows the routes in the Scene view when the spawn point is selected
    private void OnDrawGizmosSelected()
    {
        Color[] colours = { Color.yellow, Color.cyan, Color.magenta, Color.green };
        for (int r = 0; r < routes.Count; r++)
        {
            if (routes[r] == null || routes[r].points == null)
                continue;

            Gizmos.color = colours[r % colours.Length];
            List<Vector3> p = routes[r].points;
            for (int i = 1; i < p.Count; i++)
                Gizmos.DrawLine(p[i - 1], p[i]);
        }
    }
}
