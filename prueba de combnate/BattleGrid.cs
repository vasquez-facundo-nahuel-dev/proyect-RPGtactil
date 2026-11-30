using System;
using System.Collections.Generic;

namespace TacticalRPG.Core
{
    // Coordenada de casillero. Distancia Manhattan (sin diagonales), como en Dofus.
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;
        public GridPos(int x, int y) { X = x; Y = y; }

        public int DistanceTo(GridPos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos p && Equals(p);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
    }

    public class Cell
    {
        public GridPos Pos { get; }
        public bool Walkable { get; set; } = true;
        public Unit Occupant { get; set; }
        public bool IsFree => Walkable && Occupant == null;
        public Cell(GridPos pos) { Pos = pos; }
    }

    // Se llama BattleGrid (y no Grid) para no chocar con UnityEngine.Grid.
    public class BattleGrid
    {
        public int Width { get; }
        public int Height { get; }
        private readonly Cell[,] cells;

        public BattleGrid(int width, int height)
        {
            Width = width;
            Height = height;
            cells = new Cell[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    cells[x, y] = new Cell(new GridPos(x, y));
        }

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public Cell GetCell(GridPos p) => InBounds(p) ? cells[p.X, p.Y] : null;

        public IEnumerable<GridPos> Neighbors(GridPos p)
        {
            var candidates = new[]
            {
                new GridPos(p.X + 1, p.Y), new GridPos(p.X - 1, p.Y),
                new GridPos(p.X, p.Y + 1), new GridPos(p.X, p.Y - 1)
            };
            foreach (var c in candidates)
                if (InBounds(c)) yield return c;
        }

        public bool PlaceUnit(Unit unit, GridPos pos)
        {
            var cell = GetCell(pos);
            if (cell == null || !cell.IsFree) return false;
            cell.Occupant = unit;
            unit.Position = pos;
            return true;
        }

        public bool MoveUnit(Unit unit, GridPos dest)
        {
            var to = GetCell(dest);
            if (to == null || !to.IsFree) return false;
            var from = GetCell(unit.Position);
            if (from != null && from.Occupant == unit) from.Occupant = null;
            to.Occupant = unit;
            unit.Position = dest;
            return true;
        }

        public void RemoveUnit(Unit unit)
        {
            var cell = GetCell(unit.Position);
            if (cell != null && cell.Occupant == unit) cell.Occupant = null;
        }
    }
}
