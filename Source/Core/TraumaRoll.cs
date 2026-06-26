namespace TraumaOfTheRim.Core
{
    /// <summary>
    /// Tirage jackpot-rare de la polarite d'un trauma. Pure : le hasard est injecte
    /// via <see cref="IRandomSource"/>, aucune dependance RimWorld.
    /// </summary>
    public static class TraumaRoll
    {
        /// <summary>
        /// Resout la polarite. Renvoie <see cref="TraumaPolarity.Virtue"/> si la valeur
        /// tiree est strictement inferieure a <paramref name="virtueChance"/> (clampe dans [0, 1]),
        /// sinon <see cref="TraumaPolarity.Affliction"/>.
        /// </summary>
        public static TraumaPolarity Resolve(double virtueChance, IRandomSource rng)
        {
            double chance = Clamp01(virtueChance);
            return rng.NextDouble() < chance
                ? TraumaPolarity.Virtue
                : TraumaPolarity.Affliction;
        }

        private static double Clamp01(double value)
        {
            if (value < 0.0)
            {
                return 0.0;
            }

            if (value > 1.0)
            {
                return 1.0;
            }

            return value;
        }
    }
}
