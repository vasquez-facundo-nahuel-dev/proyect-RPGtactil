using System;
using System.Collections.Generic;

namespace TacticalRPG.Core
{
    public class CombatSystem
    {
        public BattleGrid Grid { get; }
        public int Round { get; private set; }
        public Unit Current => index >= 0 && index < order.Count ? order[index] : null;
        public event Action<string> OnLog;

        private readonly List<Unit> order = new List<Unit>();
        private int index = -1;

        public CombatSystem(BattleGrid grid) { Grid = grid; }

        public bool AddUnit(Unit unit, GridPos pos)
        {
            if (!Grid.PlaceUnit(unit, pos)) return false;
            order.Add(unit);
            return true;
        }

        public void Start()
        {
            order.Sort((a, b) => b.Initiative.CompareTo(a.Initiative)); // mayor iniciativa primero
            index = -1;
            Round = 1;
            Advance();
        }

        public void EndTurn()
        {
            if (IsFinished) return;
            Advance();
        }

        private void Advance()
        {
            for (int i = 0; i < order.Count; i++)
            {
                index++;
                if (index >= order.Count) { index = 0; Round++; }
                if (order[index].IsAlive)
                {
                    order[index].StartTurn();
                    Log($"--- Ronda {Round}: turno de {order[index].Name} ---");
                    return;
                }
            }
        }

        // ---------- Acciones ----------

        public bool TryMove(Unit unit, GridPos dest)
        {
            if (!CanAct(unit)) return false;
            var path = Pathfinder.FindPath(Grid, unit.Position, dest, unit.Stats.PM);
            if (path == null || path.Count == 0) return false;

            unit.Stats.PM -= path.Count;
            Grid.MoveUnit(unit, dest);
            Log($"{unit.Name} se mueve a {dest} (PM restantes: {unit.Stats.PM})");
            return true;
        }

        public bool TryUseSkill(Unit caster, Skill skill, GridPos target)
        {
            if (!CanAct(caster)) return false;
            if (caster.Stats.PA < skill.PaCost || caster.Stats.Mana < skill.ManaCost) return false;

            int d = caster.Position.DistanceTo(target);
            if (d < skill.MinRange || d > skill.MaxRange) return false;

            var victim = Grid.GetCell(target)?.Occupant;
            if (victim == null || !victim.IsAlive) return false;

            caster.Stats.PA -= skill.PaCost;
            caster.Stats.Mana -= skill.ManaCost;
            victim.TakeDamage(skill.Damage);
            Log($"{caster.Name} usa {skill.Name} sobre {victim.Name}: -{skill.Damage} PV (le quedan {victim.Stats.HP})");

            if (!victim.IsAlive)
            {
                Grid.RemoveUnit(victim);
                Log($"{victim.Name} cae derrotado");
            }
            return true;
        }

        // ---------- Consultas ----------

        public bool IsFinished => !(HasAlive(Team.Players) && HasAlive(Team.Enemies));

        public Team? Winner
        {
            get
            {
                bool p = HasAlive(Team.Players), e = HasAlive(Team.Enemies);
                if (p && !e) return Team.Players;
                if (e && !p) return Team.Enemies;
                return null;
            }
        }

        public Unit NearestEnemy(Unit from)
        {
            Unit best = null;
            int bestD = int.MaxValue;
            foreach (var u in order)
            {
                if (!u.IsAlive || u.Team == from.Team) continue;
                int d = from.Position.DistanceTo(u.Position);
                if (d < bestD) { best = u; bestD = d; }
            }
            return best;
        }

        private bool HasAlive(Team team)
        {
            foreach (var u in order)
                if (u.IsAlive && u.Team == team) return true;
            return false;
        }

        private bool CanAct(Unit unit) => unit != null && unit == Current && unit.IsAlive && !IsFinished;

        private void Log(string msg) => OnLog?.Invoke(msg);
    }
}
