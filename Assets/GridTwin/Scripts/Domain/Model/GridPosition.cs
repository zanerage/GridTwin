using System;

namespace GridTwin.Domain.Model
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        #region State

        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        #endregion

        #region Construction

        public GridPosition(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        #endregion

        #region Equality

        public bool Equals(GridPosition other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
        }

        public override bool Equals(object obj)
        {
            return obj is GridPosition other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Z);
        }

        public override string ToString()
        {
            return $"({X:0.##}, {Y:0.##}, {Z:0.##})";
        }

        #endregion
    }
}
