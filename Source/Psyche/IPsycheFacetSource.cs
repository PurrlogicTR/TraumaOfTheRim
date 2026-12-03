namespace Psyche
{
    // Abstraction minimale : "donne-moi la valeur -1..1 d'une facette". CompPsyche
    // l'implemente. Permet a PsycheNodeDef.ResolveRaw de rester decouple du storage
    // concret (et facilite les tests : un faux source suffit, pas besoin d'un Pawn).
    public interface IPsycheFacetSource
    {
        float GetFacet(PsycheFacetDef facet);
    }
}
