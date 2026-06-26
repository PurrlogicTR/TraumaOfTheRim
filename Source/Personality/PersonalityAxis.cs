namespace TraumaOfTheRim
{
    // Les 4 axes de personnalite (Module B). Chaque axe est une jauge BIPOLAIRE
    // -1..+1 (0 = neutre). La personnalite n'est pas figee : elle DERIVE selon ce
    // que le colon vit (evenements du Module A). C'est ce qui la distingue d'un
    // simple trait vanilla statique.
    //
    //   Resilience   : Fragile (-)   <-> Endurci (+)    -> seuils d'accumulation, odds vertu
    //   Temperament  : Placide (-)   <-> Volcanique (+) -> rupture mentale, colere
    //   Sociability  : Solitaire (-) <-> Gregaire (+)   -> jauge sociale, moral relationnel
    //   Optimism     : Sombre (-)    <-> Lumineux (+)   -> plancher de moral, jauge de misere
    public enum PersonalityAxis
    {
        Resilience,
        Temperament,
        Sociability,
        Optimism
    }
}
