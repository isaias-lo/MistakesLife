using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Qué movimientos de plata no son ganar ni gastar, sino mover tu propia plata de un lado a otro
    /// (para tu año en cifras, ideas 25 y 27): lo que te prestan, lo que guardas o sacas de tus
    /// ahorros, lo que compras o vendes en la bolsa, el pie de una casa, las garantías y la herencia.
    /// </summary>
    public static class MoneyFlows
    {
        private static readonly HashSet<string> Transfers = new HashSet<string>(StringComparer.Ordinal)
        {
            BankRules.OpeningDeposit,
            ConsumerLoanRules.LoanMovement,
            "movimiento.garantia",
            "movimiento.devolucion_garantia",
            "movimiento.herencia",
            SavingsRules.DepositMovement,
            SavingsRules.AsideMovement,
            SavingsRules.WithdrawMovement,
            SavingsRules.MaturityMovement,
            StockMarketRules.BuyMovement,
            StockMarketRules.SellMovement,
            SigningRules.DownPaymentMovement,
            PaperworkRules.DepositMovement,
            PaperworkRules.DepositBackMovement,
            DownPaymentHelpRules.GiftMovement,
        };

        /// <summary>Si ese movimiento es plata tuya que cambia de lugar (no se gana ni se gasta).</summary>
        public static bool IsTransfer(string id) => Transfers.Contains(id);
    }
}
