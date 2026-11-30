using System.Collections.Generic;

namespace TacticalRPG.Core
{
    // BFS: en una grilla donde cada paso cuesta 1 PM alcanza y sobra.
    // Si más adelante hay terrenos con costo distinto, se cambia por A*.
    public static class Pathfinder
    {
        private static Dictionary<GridPos, GridPos> Bfs(
            BattleGrid grid, GridPos start, int maxSteps, Dictionary<GridPos, int> dist)
        {
            var parent = new Dictionary<GridPos, GridPos>();
            var queue = new Queue<GridPos>();
            dist[start] = 0;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (dist[cur] >= maxSteps) continue;

                foreach (var n in grid.Neighbors(cur))
                {
                    if (dist.ContainsKey(n)) continue;
                    if (!grid.GetCell(n).IsFree) continue;
                    dist[n] = dist[cur] + 1;
                    parent[n] = cur;
                    queue.Enqueue(n);
                }
            }
            return parent;
        }

        // Todos los casilleros alcanzables y su costo (incluye el de origen con costo 0).
        public static Dictionary<GridPos, int> GetReachable(BattleGrid grid, GridPos start, int maxSteps)
        {
            var dist = new Dictionary<GridPos, int>();
            Bfs(grid, start, maxSteps, dist);
            return dist;
        }

        // Camino sin incluir el origen. Devuelve null si no se llega con esos pasos.
        public static List<GridPos> FindPath(BattleGrid grid, GridPos start, GridPos goal, int maxSteps)
        {
            var dist = new Dictionary<GridPos, int>();
            var parent = Bfs(grid, start, maxSteps, dist);
            if (!dist.ContainsKey(goal)) return null;

            var path = new List<GridPos>();
            var cur = goal;
            while (cur != start)
            {
                path.Add(cur);
                cur = parent[cur];
            }
            path.Reverse();
            return path;
        }
    }
}
