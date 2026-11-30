using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaProgressionTests
    {
        [Fact]
        public void Step_recovers_naturally_when_legacy_timer_expired()
        {
            var state = new TraumaState(ticksRemaining: 0, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_recovers_naturally_when_legacy_timer_is_negative()
        {
            var state = new TraumaState(ticksRemaining: -10, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_keeps_natural_recovery_while_stabilized()
        {
            var state = new TraumaState(ticksRemaining: 0, underTreatment: true);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_keeps_recovering_while_stabilized_with_legacy_timer()
        {
            var state = new TraumaState(ticksRemaining: 500, underTreatment: true);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_recovers_naturally_without_treatment()
        {
            var state = new TraumaState(ticksRemaining: 500, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }
    }
}
