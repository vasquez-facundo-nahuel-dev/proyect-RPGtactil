using System;
using System.Collections.Generic;

namespace TacticalRPG.Core
{
    public enum Team { Players, Enemies }

    // Valores estándar para ir probando. Más adelante salen de raza/clase/nivel.
    public class Stats
    {
        public int MaxHP = 100;
        public int MaxMana = 50;
        public int MaxPA = 6;   // puntos de acción (atacar / hechizos)
        public int MaxPM = 3;   // puntos de movimiento (casilleros por turno)

        public int HP, Mana, PA, PM;

        public Stats()
        {
            HP = MaxHP;
            Mana = MaxMana;
            PA = MaxPA;
            PM = MaxPM;
        }
    }

    // Por ahora una clase simple. Después se puede pasar a ScriptableObject.
    public class Skill
    {
        public string Name;
        public int PaCost;
        public int ManaCost;
        public int MinRange = 1;
        public int MaxRange = 1;
        public int Damage;
    }

    public class Unit
    {
        public string Name { get; }
        public Team Team { get; }
        public int Initiative { get; }
        public Stats Stats { get; } = new Stats();
        public List<Skill> Skills { get; } = new List<Skill>();
        public GridPos Position { get; set; }

        public bool IsAlive => Stats.HP > 0;

        public Unit(string name, Team team, int initiative)
        {
            Name = name;
            Team = team;
            Initiative = initiative;
        }

        // Al empezar el turno se recuperan PA y PM. El maná no se regenera (por ahora).
        public void StartTurn()
        {
            Stats.PA = Stats.MaxPA;
            Stats.PM = Stats.MaxPM;
        }

        public void TakeDamage(int amount)
        {
            Stats.HP = Math.Max(0, Stats.HP - amount);
        }
    }
}
