namespace Psyche
{
    // Decouple PsycheNodeDef.ResolveRaw du storage : un faux source suffit en test.
    public interface IPsycheFacetSource
    {
        float GetFacet(PsycheFacetDef facet);
    }
}
