using System.Collections.Generic;
using Psyche;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    // Tests des parties PURE-LOGIQUE du Psyche Core qui n'exigent pas un jeu vivant :
    //   - PsycheNodeDef.ResolveRaw : somme ponderee de facettes + clamp [-1, 1].
    //   - PsycheGateDef.IsGene : propriete derivee (trait vs gene).
    //   - GateEntry / FacetWeight : constructeurs et valeurs par defaut.
    //
    // Ces tests compilent contre les DLL runtime REELLES de RimWorld (Verse, Unity) car
    // ResolveRaw appelle UnityEngine.Mathf.Clamp et instancie des Verse.Def. Pas de
    // DefDatabase, pas de Rand, pas de ThingComp : tout est nourri a la main.
    //
    // NON TESTE ICI (exige un jeu vivant, volontairement hors scope) :
    //   * PsycheSeeder.Seed       -> Verse.Rand (PushState/Gaussian/Range) + PsycheDatabase
    //                                (rempli par StaticConstructorOnStartup depuis le
    //                                DefDatabase). La compression de gate (CompressInto,
    //                                Accumulate) est de la math pure mais PRIVEE et lit la
    //                                database, donc inatteignable proprement hors-jeu.
    //   * CompPsyche.*            -> ThingComp : EnsureSeeded touche PsycheDatabase.FacetCount,
    //                                PsycheSeeder et Rand. Non instanciable utilement hors-jeu.
    //   * PsycheFormulas          -> Register/TryGetId/Count seraient du pur C#, mais le
    //                                fichier expose Func<CompPsyche,float> et Compute(int,
    //                                CompPsyche), donc le compiler exige tout le graphe
    //                                CompPsyche -> PsycheDatabase -> PsycheSeeder. Non isole.
    //   * PsycheApi.Mutate / PsycheCache / hysteresis -> dependent de CompPsyche/Pawn.
    public class PsychePureLogicTests
    {
        private static PsycheFacetDef Facet(string defName, int storageIndex)
        {
            return new PsycheFacetDef { defName = defName, storageIndex = storageIndex };
        }

        private static PsycheNodeDef Node(params FacetWeight[] weights)
        {
            return new PsycheNodeDef { weights = new List<FacetWeight>(weights) };
        }

        // --- PsycheNodeDef.ResolveRaw : la math centrale ---------------------

        [Fact]
        public void ResolveRaw_single_positive_weight_returns_facet_value()
        {
            // Arrange
            var facet = Facet("Psyche_Facet_Compassion", 0);
            var node = Node(new FacetWeight(facet, 1f));
            var source = new FakeFacetSource().Set(facet, 0.6f);

            // Act
            float result = node.ResolveRaw(source);

            // Assert
            Assert.Equal(0.6f, result, 5);
        }

        [Fact]
        public void ResolveRaw_negative_weight_inverts_facet_pole()
        {
            // Un poids negatif inverse le pole : c'est le pattern du node Mefiance
            // (weight -1 sur Trust) -> Trust haut donne Mefiance basse.
            var trust = Facet("Psyche_Facet_Trust", 0);
            var distrust = Node(new FacetWeight(trust, -1f));
            var source = new FakeFacetSource().Set(trust, 0.7f);

            float result = distrust.ResolveRaw(source);

            Assert.Equal(-0.7f, result, 5);
        }

        [Fact]
        public void ResolveRaw_weighted_sum_of_two_facets()
        {
            // 0.4*0.5 + (-0.2)*0.5 = 0.2 - 0.1 = 0.1
            var a = Facet("A", 0);
            var b = Facet("B", 1);
            var node = Node(new FacetWeight(a, 0.5f), new FacetWeight(b, 0.5f));
            var source = new FakeFacetSource().Set(a, 0.4f).Set(b, -0.2f);

            float result = node.ResolveRaw(source);

            Assert.Equal(0.1f, result, 5);
        }

        [Fact]
        public void ResolveRaw_clamps_overshoot_to_positive_one()
        {
            // 2 * 0.8 = 1.6 -> clamp a +1.
            var facet = Facet("A", 0);
            var node = Node(new FacetWeight(facet, 2f));
            var source = new FakeFacetSource().Set(facet, 0.8f);

            float result = node.ResolveRaw(source);

            Assert.Equal(1f, result, 5);
        }

        [Fact]
        public void ResolveRaw_clamps_undershoot_to_negative_one()
        {
            // -1 * 1 (Trust=+1) sur un node a poids -2 : -2*1 = -2 -> clamp a -1.
            var facet = Facet("A", 0);
            var node = Node(new FacetWeight(facet, -2f));
            var source = new FakeFacetSource().Set(facet, 1f);

            float result = node.ResolveRaw(source);

            Assert.Equal(-1f, result, 5);
        }

        [Fact]
        public void ResolveRaw_sum_within_bounds_is_not_clamped()
        {
            // Somme pile a +1 : reste a +1 (borne incluse, pas de troncature parasite).
            var a = Facet("A", 0);
            var b = Facet("B", 1);
            var node = Node(new FacetWeight(a, 0.5f), new FacetWeight(b, 0.5f));
            var source = new FakeFacetSource().Set(a, 1f).Set(b, 1f);

            float result = node.ResolveRaw(source);

            Assert.Equal(1f, result, 5);
        }

        [Fact]
        public void ResolveRaw_null_facet_in_weights_is_skipped()
        {
            // Un FacetWeight a facette nulle (XML mal forme) est ignore, pas une exception.
            var good = Facet("A", 0);
            var node = Node(new FacetWeight(null, 1f), new FacetWeight(good, 0.5f));
            var source = new FakeFacetSource().Set(good, 0.4f);

            float result = node.ResolveRaw(source);

            Assert.Equal(0.2f, result, 5);
        }

        [Fact]
        public void ResolveRaw_empty_weights_returns_zero()
        {
            var node = Node();
            var source = new FakeFacetSource();

            float result = node.ResolveRaw(source);

            Assert.Equal(0f, result, 5);
        }

        [Fact]
        public void ResolveRaw_unknown_facet_value_treated_as_zero()
        {
            // La facette du node n'a pas de valeur dans le source -> contribue 0.
            var known = Facet("A", 0);
            var unknown = Facet("B", 1);
            var node = Node(new FacetWeight(known, 0.5f), new FacetWeight(unknown, 0.5f));
            var source = new FakeFacetSource().Set(known, 0.8f); // B absent

            float result = node.ResolveRaw(source);

            Assert.Equal(0.4f, result, 5);
        }

        [Fact]
        public void ResolveRaw_zero_weight_facet_does_not_contribute()
        {
            var a = Facet("A", 0);
            var b = Facet("B", 1);
            var node = Node(new FacetWeight(a, 1f), new FacetWeight(b, 0f));
            var source = new FakeFacetSource().Set(a, 0.3f).Set(b, 1f);

            float result = node.ResolveRaw(source);

            Assert.Equal(0.3f, result, 5);
        }

        // --- PsycheGateDef.IsGene : propriete derivee -----------------------

        [Fact]
        public void IsGene_is_false_for_trait_gate()
        {
            var gate = new PsycheGateDef { defName = "Psyche_Gate_Psychopath", trait = "Psychopath" };

            Assert.False(gate.IsGene);
        }

        [Fact]
        public void IsGene_is_true_for_gene_gate()
        {
            var gate = new PsycheGateDef { defName = "Psyche_Gate_Kind", gene = "Kind" };

            Assert.True(gate.IsGene);
        }

        [Fact]
        public void IsGene_is_false_when_gene_is_empty_string()
        {
            // Une chaine vide n'est pas un gene cible (NullOrEmpty).
            var gate = new PsycheGateDef { defName = "g", trait = "Psychopath", gene = "" };

            Assert.False(gate.IsGene);
        }

        // --- GateEntry : defauts et constructeur ----------------------------

        [Fact]
        public void GateEntry_default_constructor_has_expected_defaults()
        {
            var entry = new GateEntry();

            Assert.Null(entry.facet);
            Assert.Equal(0f, entry.center, 5);
            Assert.Equal(0.25f, entry.range, 5);
            Assert.Equal(0, entry.rank);
        }

        [Fact]
        public void GateEntry_full_constructor_sets_all_fields()
        {
            var facet = Facet("Psyche_Facet_Compassion", 0);

            var entry = new GateEntry(facet, -0.9f, 0.1f, 5);

            Assert.Same(facet, entry.facet);
            Assert.Equal(-0.9f, entry.center, 5);
            Assert.Equal(0.1f, entry.range, 5);
            Assert.Equal(5, entry.rank);
        }

        [Fact]
        public void GateEntry_constructor_rank_defaults_to_zero()
        {
            var facet = Facet("A", 0);

            var entry = new GateEntry(facet, 0.5f, 0.2f);

            Assert.Equal(0, entry.rank);
        }

        // --- FacetWeight : defauts et constructeur --------------------------

        [Fact]
        public void FacetWeight_default_weight_is_one()
        {
            var weight = new FacetWeight();

            Assert.Null(weight.facet);
            Assert.Equal(1f, weight.weight, 5);
        }

        [Fact]
        public void FacetWeight_constructor_sets_facet_and_weight()
        {
            var facet = Facet("A", 0);

            var weight = new FacetWeight(facet, -0.6f);

            Assert.Same(facet, weight.facet);
            Assert.Equal(-0.6f, weight.weight, 5);
        }
    }
}
