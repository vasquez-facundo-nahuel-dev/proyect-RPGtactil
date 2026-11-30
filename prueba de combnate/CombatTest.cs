using UnityEngine;
using TacticalRPG.Core;

// Pegar en un GameObject vacío de la escena y dar Play. Simula un combate completo en la consola.
public class CombatTest : MonoBehaviour
{
    void Start()
    {
        var grid = new BattleGrid(8, 8);
        var combat = new CombatSystem(grid);
        combat.OnLog += msg => Debug.Log(msg);

        var strike = new Skill { Name = "Golpe", PaCost = 3, MinRange = 1, MaxRange = 1, Damage = 20 };
        var fireball = new Skill { Name = "Bola de fuego", PaCost = 4, ManaCost = 10, MinRange = 2, MaxRange = 5, Damage = 25 };

        var hero = new Unit("Héroe", Team.Players, 12);
        hero.Skills.Add(strike);
        hero.Skills.Add(fireball);

        var goblin = new Unit("Goblin", Team.Enemies, 8);
        goblin.Skills.Add(strike);

        combat.AddUnit(hero, new GridPos(1, 1));
        combat.AddUnit(goblin, new GridPos(6, 6));
        combat.Start();

        int safety = 0;
        while (!combat.IsFinished && safety++ < 100)
        {
            AutoPlay(combat, combat.Current);
            combat.EndTurn();
        }

        Debug.Log($"Combate terminado. Ganador: {combat.Winner}");
    }

    // IA tonta, solo para probar el sistema: ataca si puede, se acerca, vuelve a atacar.
    static void AutoPlay(CombatSystem combat, Unit u)
    {
        var target = combat.NearestEnemy(u);
        if (target == null) return;

        TryAttack(combat, u, target);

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

    static void TryAttack(CombatSystem combat, Unit u, Unit target)
    {
        foreach (var skill in u.Skills)
            while (target.IsAlive && combat.TryUseSkill(u, skill, target.Position)) { }
    }
}
