namespace Overlap.Simulation
{
    public readonly struct Cell
    {
        public readonly int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public override string ToString() => $"({X}, {Y})";
    }

    // Indices match BlockManager.prefab and the display in both scenes.
    public enum Shape { Square, Row, Plus, ZigZag, Hook }

    public enum Pickup { None, Clock, Heart }

    public readonly struct Piece
    {
        private static readonly Cell[][] Offsets =
        {
            new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1), new Cell(1, 1) },
            new[] { new Cell(-2, 0), new Cell(-1, 0), new Cell(0, 0), new Cell(1, 0) },
            new[] { new Cell(-1, 0), new Cell(0, 0), new Cell(1, 0), new Cell(0, -1) },
            new[] { new Cell(-1, -1), new Cell(-1, 0), new Cell(0, 0), new Cell(0, 1) },
            new[] { new Cell(-1, 0), new Cell(0, 0), new Cell(0, 1), new Cell(0, 2) }
        };

        public readonly int Id, Turns, Born;
        internal readonly long BoardBirth;
        public readonly Shape Shape;
        public readonly Cell Origin, Velocity;
        public bool Falling => Velocity.Y < 0;
        // Every unrotated shot includes its origin, independent of firing direction.
        public readonly Pickup Bonus;
        public Cell? BonusCell => Bonus == Pickup.None ? (Cell?)null : Falling ? Unit(3) : Origin;
        public Cell? Knot => Bonus == Pickup.Clock ? BonusCell : null;

        internal Piece(int id, Shape shape, int turns, Cell origin, Cell velocity, int born, long boardBirth, Pickup bonus)
        {
            Id = id;
            Shape = shape;
            Turns = turns;
            Origin = origin;
            Velocity = velocity;
            Born = born;
            BoardBirth = boardBirth;
            Bonus = bonus;
        }

        public static Cell Offset(Shape shape, int index) => Offsets[(int)shape][index];

        public Cell Unit(int index)
        {
            Cell offset = Offset(Shape, index);
            // Square pivots at (0.5, 0.5), the others at (0, 0).
            for (int i = 0; i < Turns; i++)
                offset = new Cell((Shape == Shape.Square ? 1 : 0) - offset.Y, offset.X);
            return Origin + offset;
        }

        internal Piece Advance() => new Piece(Id, Shape, Turns, Origin + Velocity, Velocity, Born, BoardBirth, Bonus);
        internal Piece Collect() => new Piece(Id, Shape, Turns, Origin, Velocity, Born, BoardBirth, Pickup.None);

        internal bool HasExited(int edge)
        {
            for (int i = 0; i < 4; i++)
            {
                Cell cell = Unit(i);
                if (Falling ? cell.Y > GridSimulation.DeathRow : cell.X * Velocity.X < edge)
                    return false;
            }
            return true;
        }
    }
}
