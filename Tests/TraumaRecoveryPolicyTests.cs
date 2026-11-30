using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaRecoveryPolicyTests
    {
        [Fact]
        public void Normal_life_recovers_a_fresh_episode_in_about_four_days()
        {
            float remaining = 0.15f - RecoveryPerDay(supported: false) * 4f;

            Assert.True(remaining <= 0.01f);
        }

        [Fact]
        public void Support_doubles_natural_recovery()
        {
            Assert.Equal(
                RecoveryPerDay(supported: false) * 2f,
                RecoveryPerDay(supported: true),
                precision: 4);
        }

        [Fact]
        public void Repeated_shock_aggravates_without_adding_another_condition()
        {
            Assert.Equal(0.15f, RepeatedShockSeverity(stabilized: false), precision: 4);
        }

        [Fact]
        public void Tranquil_stabilizes_by_halving_repeated_shock_instead_of_healing()
        {
            Assert.Equal(0.075f, RepeatedShockSeverity(stabilized: true), precision: 4);
        }

        [Theory]
        [InlineData(false, 0.15f)]
        [InlineData(true, 0.40f)]
        public void Recurrence_starts_entrenched_while_first_episode_stays_light(
            bool recurrence,
            float expected)
        {
            float result = TraumaRecoveryPolicy.InitialSeverity(0.15f, recurrence);

            Assert.Equal(expected, result, precision: 4);
        }

        [Fact]
        public void Bare_recurrence_does_not_schedule_a_therapy_session()
        {
            Assert.True(
                TraumaRecoveryPolicy.RecurrenceInitialSeverity
                < TraumaRecoveryPolicy.TherapyMinSeverity);
        }

        private static float RecoveryPerDay(bool supported)
            => TraumaRecoveryPolicy.RecoveryPerDay(supported);

        private static float RepeatedShockSeverity(bool stabilized)
            => TraumaRecoveryPolicy.RepeatedShockSeverity(stabilized);
    }
}
