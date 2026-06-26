using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaRollTests
    {
        [Fact]
        public void Resolve_returns_Virtue_when_rng_below_chance()
        {
            var rng = new FakeRandomSource(0.05);

            TraumaPolarity result = TraumaRoll.Resolve(0.12, rng);

            Assert.Equal(TraumaPolarity.Virtue, result);
        }

        [Fact]
        public void Resolve_returns_Affliction_when_rng_above_chance()
        {
            var rng = new FakeRandomSource(0.50);

            TraumaPolarity result = TraumaRoll.Resolve(0.12, rng);

            Assert.Equal(TraumaPolarity.Affliction, result);
        }

        [Fact]
        public void Resolve_returns_Affliction_when_rng_equals_chance()
        {
            // Borne stricte : NextDouble() == chance n'est PAS un Virtue (< et non <=).
            var rng = new FakeRandomSource(0.12);

            TraumaPolarity result = TraumaRoll.Resolve(0.12, rng);

            Assert.Equal(TraumaPolarity.Affliction, result);
        }

        [Fact]
        public void Resolve_with_zero_chance_never_returns_Virtue()
        {
            // Meme la plus petite valeur possible (0.0) ne passe pas : 0.0 < 0.0 est faux.
            var rng = new FakeRandomSource(0.0);

            TraumaPolarity result = TraumaRoll.Resolve(0.0, rng);

            Assert.Equal(TraumaPolarity.Affliction, result);
        }

        [Fact]
        public void Resolve_with_one_chance_always_returns_Virtue()
        {
            // NextDouble() est dans [0, 1), donc toujours < 1.0 : toujours Virtue.
            var rng = new FakeRandomSource(0.999999);

            TraumaPolarity result = TraumaRoll.Resolve(1.0, rng);

            Assert.Equal(TraumaPolarity.Virtue, result);
        }

        [Fact]
        public void Resolve_clamps_negative_chance_to_zero()
        {
            var rng = new FakeRandomSource(0.0);

            TraumaPolarity result = TraumaRoll.Resolve(-0.5, rng);

            Assert.Equal(TraumaPolarity.Affliction, result);
        }

        [Fact]
        public void Resolve_clamps_chance_above_one_to_one()
        {
            var rng = new FakeRandomSource(0.999999);

            TraumaPolarity result = TraumaRoll.Resolve(2.5, rng);

            Assert.Equal(TraumaPolarity.Virtue, result);
        }

        [Fact]
        public void Resolve_distribution_matches_chance_over_uniform_sweep()
        {
            // RNG qui balaie [0, 1) uniformement sur 1000 echantillons : i/1000.
            const int samples = 1000;
            const double virtueChance = 0.12;
            var sequence = new double[samples];
            for (int i = 0; i < samples; i++)
            {
                sequence[i] = (double)i / samples;
            }

            var rng = new FakeRandomSource(sequence);

            int virtueCount = 0;
            for (int i = 0; i < samples; i++)
            {
                if (TraumaRoll.Resolve(virtueChance, rng) == TraumaPolarity.Virtue)
                {
                    virtueCount++;
                }
            }

            double observed = (double)virtueCount / samples;
            // Tolerance raisonnable autour de 12 %. Le balayage uniforme donne exactement
            // 120/1000 = 0.12 ici, mais on garde une marge pour ne pas etre fragile.
            Assert.InRange(observed, 0.10, 0.14);
        }
    }
}
