using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La app del banco en el celular (D6-1d): el banco, el saldo y los avisos de lo que te llegó,
    /// del más nuevo al más viejo.
    /// </summary>
    public sealed class BankAppView
    {
        public BankAppView(string kind, string initials, string bankName, string balanceLabel, IReadOnlyList<BankNoticeView> notices)
        {
            Kind = kind;
            Initials = initials;
            BankName = bankName;
            BalanceLabel = balanceLabel;
            Notices = notices;
        }

        /// <summary>Qué clase de banco es (estatal, grande, digital): de ahí el color del logo.</summary>
        public string Kind { get; }

        /// <summary>"BN".</summary>
        public string Initials { get; }

        /// <summary>"Banco Nacional".</summary>
        public string BankName { get; }

        /// <summary>"+$14.247.533".</summary>
        public string BalanceLabel { get; }

        /// <summary>Los avisos, del más nuevo al más viejo; vacío si todavía no te llega plata.</summary>
        public IReadOnlyList<BankNoticeView> Notices { get; }
    }
}
