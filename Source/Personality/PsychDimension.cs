namespace TraumaOfTheRim
{
    // Dimensions psychologiques riches (Module C). Distinctes des 4 axes (Module B) :
    // affichees en TAGS discrets, pas en barres. Chaque dimension est une valeur cachee
    // -1..+1 qui DERIVE avec le vecu ; au-dela d'un seuil, un tag apparait (pole + ou -).
    //
    //   Empathy  : Brutal (-)      <-> Compatissant (+)   -> violence, torture, culpabilite (lien A)
    //   Honesty  : Manipulateur (-) <-> Honnete (+)        -> confiance, trahison, social
    //   Ambition : Nonchalant (-)   <-> Ambitieux (+)      -> travail, statut, rivalites
    //
    // Effets : compatibilite entre colons (opinion), romance, et modulation de A.
    public enum PsychDimension
    {
        Empathy,
        Honesty,
        Ambition
    }
}
