namespace TacticalRPG.Core
{
    // IA mínima para probar. La inteligencia estilo Baldur's Gate va a reemplazar esto.
    public static class SimpleAI
    {
        public static void PlayTurn(CombatSystem combat, Unit u)
        {
            var target = combat.NearestEnemy(u);
            if (target == null) return;

            TryAttack(combat, u, target);

            // Acercarse: elegir el casillero alcanzable más cercano al objetivo.
            var reachable = Pathfinder.GetReachable(combat.Grid, u.Position, u.Stats.PM);
            GridPos best = u.Position;
            int bestDist = u.Position.DistanceTo(target.Position);
            foreach (var kv in reachable)
            {
                int d = kv.Key.DistanceTo(target.Position);
                if (d < bestDist) { best = kv.Key; bestDist = d; }
            }
            if (best != u.Position) combat.TryMove(u, best);

            TryAttack(combat, u, target);
        }

        private static void TryAttack(CombatSystem combat, Unit u, Unit target)
        {
            foreach (var skill in u.Skills)
                while (target.IsAlive && combat.TryUseSkill(u, skill, target.Position)) { }
        }
    }
}
