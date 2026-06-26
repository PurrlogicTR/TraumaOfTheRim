namespace TraumaOfTheRim
{
    // Cause primaire d'une condition mentale : par quel canal elle peut surgir.
    // Orthogonal a la jauge d'accumulation (voir AccumulationGauge). Pose en XML
    // sur la ConditionExtension du HediffDef.
    public enum TraumaCauseFamily
    {
        // Famille 1 : un evenement violent SUBI (combat, near-death, torture).
        AcuteShock,
        // Famille 2 : un evenement relationnel (mort d'un lie, trahison).
        SocialLoss,
        // Famille 3 : la misere prolongee (humeur basse, stress, isolement).
        Chronic,
        // Famille 4 : predisposition a la generation du pawn, jamais acquis en jeu.
        Innate,
        // Ne se tire JAMAIS directement : nait de la degenerescence d'une autre condition.
        Derived
    }

    // Jauge d'accumulation qui, une fois son seuil franchi, fait emerger la condition.
    // None = la condition ne passe pas par le moteur d'accumulation (elle est
    // evenementielle ou innee). Orthogonal a la famille causale.
    public enum AccumulationGauge
    {
        None,
        // Humeur moyenne effondree sur la duree.
        Misery,
        // Malaise de fond persistant (humeur moderement basse qui traine).
        Stress,
        // Isolement / relations negatives accumulees.
        Social
    }
}
