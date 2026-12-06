namespace MistakesLife.Core.Health
{
    /// <summary>En qué va una ayuda técnica (D8-3b parte 3).</summary>
    public enum DisabilityAidStatus
    {
        /// <summary>La tiene: la compró o se la dio el Estado.</summary>
        Have,

        /// <summary>Quiere postular a la ayuda del Estado: espera que abra la convocatoria.</summary>
        WaitingCall,

        /// <summary>Postuló y espera la respuesta.</summary>
        Applied,

        /// <summary>Se la rechazaron: puede comprarla o volver a postular el año siguiente.</summary>
        Rejected,
    }
}
