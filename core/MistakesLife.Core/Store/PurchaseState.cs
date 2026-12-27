namespace MistakesLife.Core.Store
{
    /// <summary>En qué va una compra.</summary>
    public enum PurchaseState
    {
        /// <summary>Google todavía espera la plata (por ejemplo, un pago en efectivo): no se abre nada.</summary>
        Pending,

        /// <summary>Pagada: ya es tuyo.</summary>
        Paid,
    }
}
