namespace TraumaOfTheRim
{
    // Pose en XML sur la ConditionExtension ; orthogonal a AccumulationGauge.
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

    public enum AccumulationGauge
    {
        None,
        Misery,
        Stress,
        Social
    }
}
