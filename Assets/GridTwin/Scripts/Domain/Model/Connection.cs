using System;

namespace GridTwin.Domain.Model
{
    public readonly struct Connection : IEquatable<Connection>
    {
        #region State

        public string From { get; }
        public string To { get; }

        #endregion

        #region Construction

        public Connection(string from, string to)
        {
            From = from;
            To = to;
        }

        #endregion

        #region Public API

        public bool Touches(string equipmentId)
        {
            return From == equipmentId || To == equipmentId;
        }

        public string Other(string equipmentId)
        {
            return From == equipmentId ? To : From;
        }

        #endregion

        #region Equality

        public bool Equals(Connection other)
        {
            return (From == other.From && To == other.To) || (From == other.To && To == other.From);
        }

        public override bool Equals(object obj)
        {
            return obj is Connection other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (From?.GetHashCode() ?? 0) ^ (To?.GetHashCode() ?? 0);
        }

        public override string ToString()
        {
            return $"{From} - {To}";
        }

        #endregion
    }
}
