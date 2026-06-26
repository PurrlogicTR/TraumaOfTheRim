using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaProgressionTests
    {
        [Fact]
        public void Step_crystallizes_when_timer_expired_and_no_treatment()
        {
            var state = new TraumaState(ticksRemaining: 0, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Crystallize, step);
        }

        [Fact]
        public void Step_crystallizes_when_timer_negative_and_no_treatment()
        {
            var state = new TraumaState(ticksRemaining: -10, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Crystallize, step);
        }

        [Fact]
        public void Step_heals_under_treatment_even_when_timer_expired()
        {
            // Le traitement empeche la cristallisation : c'est la boucle de gestion voulue.
            var state = new TraumaState(ticksRemaining: 0, underTreatment: true);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_heals_under_treatment_when_timer_remaining()
        {
            var state = new TraumaState(ticksRemaining: 500, underTreatment: true);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Heal, step);
        }

        [Fact]
        public void Step_persists_when_timer_remaining_and_no_treatment()
        {
            var state = new TraumaState(ticksRemaining: 500, underTreatment: false);

            TraumaStep step = TraumaProgression.Step(state);

            Assert.Equal(TraumaStep.Persist, step);
        }
    }
}
