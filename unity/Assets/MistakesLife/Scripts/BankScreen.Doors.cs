#nullable enable

using MistakesLife.Core.Presentation;

namespace MistakesLife.Unity
{
    /// <summary>Las puertas a tu banco desde la mesa de Tu dinero: se abre directo en lo que ibas a hacer.</summary>
    public sealed partial class BankScreen
    {
        /// <summary>Se llama al cerrar el banco: la mesa de abajo se pone al día.</summary>
        public System.Action? Closed { get; set; }

        /// <summary>Abre el banco en esa parte: el ahorro, las tarjetas o los créditos (los nombres de <see cref="MoneyDoorView"/>).</summary>
        public void ShowAt(LifePresenter presenter, string target)
        {
            Show(presenter);
            if (presenter.Savings() == null)
            {
                // Sin cuenta: quedan los bancos para elegir.
                return;
            }

            _savings = target == MoneyDoorView.Savings;
            _cards = target == MoneyDoorView.Cards;
            _loan = _cards || target == MoneyDoorView.Loan;
            Redraw();
        }
    }
}
