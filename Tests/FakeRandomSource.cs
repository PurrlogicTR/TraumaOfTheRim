using System;
using TraumaOfTheRim.Core;

namespace TraumaOfTheRim.Tests
{
    /// <summary>
    /// RNG deterministe pour piloter les tests. Soit une valeur fixe repetee a l'infini,
    /// soit une sequence consommee dans l'ordre.
    /// </summary>
    internal sealed class FakeRandomSource : IRandomSource
    {
        private readonly double[] _sequence;
        private int _index;

        public FakeRandomSource(double constant)
        {
            _sequence = new[] { constant };
            _index = 0;
        }

        public FakeRandomSource(double[] sequence)
        {
            if (sequence == null || sequence.Length == 0)
            {
                throw new ArgumentException("Sequence must contain at least one value.", nameof(sequence));
            }

            _sequence = sequence;
            _index = 0;
        }

        public double NextDouble()
        {
            // Une seule valeur : on la renvoie indefiniment. Plusieurs : on consomme dans l'ordre.
            if (_sequence.Length == 1)
            {
                return _sequence[0];
            }

            double value = _sequence[_index];
            _index++;
            return value;
        }
    }
}
