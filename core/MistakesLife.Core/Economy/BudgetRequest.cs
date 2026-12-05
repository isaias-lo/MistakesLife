namespace MistakesLife.Core.Economy
{
    /// <summary>Qué pasó al pedir un cambio en el presupuesto (ver <see cref="BudgetRules"/>).</summary>
    public enum BudgetRequest
    {
        /// <summary>Ya tenía esa opción: no cambia nada.</summary>
        Same,

        /// <summary>Era la primera vez que elegía ese gasto: rige desde ya.</summary>
        Applied,

        /// <summary>Cambió lo que tenía: rige desde el mes siguiente.</summary>
        NextMonth,
    }
}
