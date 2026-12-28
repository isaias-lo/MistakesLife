#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.Events;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las ventanitas de Tu dinero: tocar una cosa de la mesa abre su detalle corto encima, sin cambiar de pantalla.
    /// "Gastar menos" es una decisión: va en una carta al centro, con el fondo bloqueado.
    /// </summary>
    public sealed partial class MoneyScreen
    {
        private RectTransform? _sheet;

        // La carta de "Gastar menos": el gasto abierto y la opción que estás por elegir.
        private string _spendItem = string.Empty;
        private string _spendOption = string.Empty;

        /// <summary>Para las capturas: abre la ventanita de esa cosa de la mesa, o "gastar" para la carta de gastar menos.</summary>
        public void OpenSheetForCapture(string thing)
        {
            // "gastar:servicio.transporte" abre la carta de ese gasto.
            string[] parts = thing.Split(':');
            if (parts[0] != MoneyDoorView.Spend)
            {
                OpenThing(thing);
                return;
            }

            OpenSpend(parts.Length > 1 ? parts[1] : _presenter!.MoneyTable().Proposal?.BudgetItemId ?? string.Empty);
            if (_spendItem.Length == 0 && Spendable().FirstOrDefault() is BudgetItemView first)
            {
                _spendItem = first.Id;
            }

            _spendOption = Spendable().FirstOrDefault(i => i.Id == _spendItem)?.Options.FirstOrDefault(o => !o.Selected)?.Id ?? string.Empty;
            DrawSpend(null);
        }

        private RectTransform NewSheet(string name, string title, string? line, bool center = false)
        {
            bool fresh = _sheet == null;
            CloseSheet();
            _sheet = center ? Pieces.CenterCard(_parent, name, CloseSheet, out RectTransform body) : Pieces.HalfSheet(_parent, name, CloseSheet, out body);
            Pieces.SheetTop(body, title, line, CloseSheet);
            if (fresh)
            {
                Moves.FadeIn(_sheet.gameObject, 0.18f);
            }

            return body;
        }

        private void CloseSheet()
        {
            if (_sheet == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(_sheet.gameObject);
            }
            else
            {
                Object.DestroyImmediate(_sheet.gameObject);
            }

            _sheet = null;
        }

        private void OpenThing(string id)
        {
            LifePresenter presenter = _presenter!;
            MoneyTableView table = presenter.MoneyTable();
            MoneyView money = presenter.Money();
            MoneyThingView? thing = table.Things.FirstOrDefault(t => t.Id == id);
            switch (id)
            {
                case MoneyThingView.Salary:
                    Sounds.Play(Sound.Clipping);
                    DrawSalarySheet(presenter, money);
                    break;
                case MoneyThingView.Cash:
                    OpenBalance(table, money);
                    break;
                case MoneyThingView.Bills:
                    Sounds.Play(Sound.Clipping);
                    DrawBillsSheet(presenter, money, thing?.Label ?? presenter.Text("ui.mesa.cuentas"));
                    break;
                case MoneyThingView.Piggy:
                    Sounds.Play(Sound.WoodKnock);
                    DrawPiggySheet(presenter, table, money, thing?.Label ?? presenter.Text("ui.mesa.chanchito"));
                    break;
                case MoneyThingView.Card:
                    Sounds.Play(Sound.PencilTap);
                    DrawDebtSheet(presenter, table, money, thing?.Label ?? presenter.Text("ui.mesa.deudas"));
                    break;
            }
        }

        private void DrawSalarySheet(LifePresenter presenter, MoneyView money)
        {
            RectTransform body = NewSheet("Lo que te entra", presenter.Text("ui.mesa.entra.titulo"), money.LastIncomeLabel);
            foreach (MoneyLineView line in money.Lines.Where(l => l.IsIncome))
            {
                Pieces.AmountLine(body, line.Label, line.AmountLabel, line.Note, Theme.Good);
            }

            if (money.HasPayslip)
            {
                Pieces.IconButton(body, "banco.gastos", presenter.Text("ui.mesa.liquidacion"), true, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    _payslip = true;
                    _payslipOnly = false;
                    Draw(false);
                });
            }
        }

        private void DrawBillsSheet(LifePresenter presenter, MoneyView money, string title)
        {
            RectTransform body = NewSheet("Las cuentas", title, null);
            List<MoneyLineView> spent = money.Lines.Where(l => !l.IsIncome).ToList();
            if (spent.Count == 0)
            {
                UiFactory.Label(body, presenter.Text("ui.dinero.sin_movimientos"), TextSize.Body, Theme.MutedInk);
            }
            else
            {
                (string, string, bool)? total = money.SpentLabel.Length > 0 ? (presenter.Text("ui.dinero.salio"), money.SpentLabel, false) : ((string, string, bool)?)null;
                RectTransform receipt = Pieces.Receipt(body, money.MonthLabel, null, spent.Select(l => (l.Label, l.AmountLabel, false, (UnityAction?)null)), total,
                    money.ShareLabel.Length > 0 ? money.ShareLabel : null);
                if (money.StampLabel.Length > 0)
                {
                    Moves.StampHit(Pieces.ReceiptStamp(receipt, money.StampLabel, money.Stamp == MoneyView.StampLate), 0.35f);
                }
            }

            // Lo que viene el mes que sigue, y si te alcanza.
            if (money.Due.Count > 0)
            {
                Pieces.SoftSection(body, money.DueTitle);
                foreach (MoneyLineView line in money.Due)
                {
                    Pieces.AmountLine(body, line.Label, line.AmountLabel, line.Note, line.Note.Length > 0 ? Theme.Bad : Theme.Ink);
                }

                UiFactory.Label(body, money.DueNote, TextSize.Body, money.DueShort ? Theme.Bad : Theme.Good, TMPro.FontStyles.Bold);
            }

            if (Spendable().Count > 0)
            {
                Pieces.IconButton(body, Drawing(MoneyDoorView.Spend), presenter.Text("ui.mesa.gastar_menos"), true, () => Go(MoneyDoorView.Spend));
            }
        }

        private void DrawPiggySheet(LifePresenter presenter, MoneyTableView table, MoneyView money, string title)
        {
            bool account = presenter.Savings() != null;
            RectTransform body = NewSheet("Tu chanchito", title, account ? null : presenter.Text("ui.mesa.sin_cuenta"));

            // Tu meta tiene foto (idea 5): el color sube con lo que llevas.
            foreach (SavingsGoalView goal in table.Goals)
            {
                RectTransform color = Pieces.GoalPhoto(body, goal);
                float share = Mathf.Clamp01(goal.Percent / 100f);
                Moves.Run(color.gameObject, 0.9f, t => color.anchorMax = new Vector2(1f, share * t), 0.15f);
            }

            if (table.Goals.Count > 0)
            {
                UiFactory.Label(body, presenter.Text("ui.mesa.meta.nota"), TextSize.Note, Theme.MutedInk);
            }
            else if (account)
            {
                UiFactory.Label(body, presenter.Text("ui.mesa.sin_meta"), TextSize.Emphasis, Theme.Ink, TMPro.FontStyles.Bold);
                UiFactory.Label(body, presenter.Text("ui.mesa.sin_meta.nota"), TextSize.Body, Theme.MutedInk);
            }

            if (money.CushionLabel.Length > 0)
            {
                Color level = money.CushionLevel == MoneyView.CushionShort ? Theme.Bad : money.CushionLevel == MoneyView.CushionFine ? Theme.Good : Theme.MutedInk;
                Pieces.AmountLine(body, presenter.Text("ui.dinero.colchon"), money.CushionLabel, presenter.Text("ui.dinero.colchon.nota"), Theme.Ink);
                Pieces.BarLine(body, (float)money.CushionShare, money.CushionWord, level);
            }

            Pieces.IconButton(body, Drawing(account ? MoneyDoorView.Savings : MoneyDoorView.Bank), presenter.Text(account ? "ui.mesa.ir_ahorro" : "ui.mesa.abrir_cuenta"), true, () => Go(account ? MoneyDoorView.Savings : MoneyDoorView.Bank));
        }

        private void DrawDebtSheet(LifePresenter presenter, MoneyTableView table, MoneyView money, string title)
        {
            RectTransform body = NewSheet("Lo que debes", title, money.DebtPlans.Count == 0 ? presenter.Text("ui.mesa.sin_deuda") : null);
            foreach (DebtPlanView debt in money.DebtPlans)
            {
                Pieces.AmountLine(body, debt.Label, debt.BalanceLabel, debt.Plan, debt.Late ? Theme.Bad : Theme.Ink);
                if (debt.PaidShare >= 0)
                {
                    Pieces.BarLine(body, (float)debt.PaidShare, debt.Left, debt.Late ? Theme.Bad : Theme.Good);
                }
            }

            Pieces.IconButton(body, Drawing(MoneyDoorView.Bank), presenter.Text("ui.mesa.ver_deuda"), true, () => Go(table.CardId.Length > 0 ? MoneyDoorView.Cards : table.Loan ? MoneyDoorView.Loan : MoneyDoorView.Bank));
        }

        /// <summary>Tocar lo que tienes: cómo ha cambiado tu plata y tu mes contra el anterior.</summary>
        private void OpenBalance(MoneyTableView table, MoneyView money)
        {
            LifePresenter presenter = _presenter!;
            Sounds.Play(Sound.Register);
            RectTransform body = NewSheet("Lo que tienes", table.BalanceLabel, table.BalanceTitle);
            if (money.History.Count > 0)
            {
                Pieces.SoftSection(body, presenter.Text("ui.mesa.plata"));
                int low = -1;
                for (int i = 0; i < money.History.Count; i++)
                {
                    low = money.History[i].Low ? i : low;
                }

                MoneyPointView first = money.History[0];
                MoneyPointView last = money.History[money.History.Count - 1];
                LineGraph graph = Pieces.Graph(body, money.History.Select(p => p.Height).ToList(), low, first.Month + " · " + first.AmountLabel,
                    last.Month + " · " + last.AmountLabel, money.HistoryNote.Length > 0 ? money.HistoryNote : null);
                Moves.Run(graph.gameObject, 0.8f, t => graph.Shown = t, 0.15f);
            }

            if (money.TrendLabel.Length > 0)
            {
                Pieces.Trend(body, money.TrendDirection, true, money.TrendLabel, money.TrendNote.Length > 0 ? money.TrendNote : null);
            }

            Pieces.IconButton(body, Drawing(MoneyDoorView.Bank), presenter.Text(presenter.Savings() != null ? "ui.mesa.ir_banco" : "ui.mesa.abrir_cuenta"), true, () => Go(MoneyDoorView.Bank));
            if (money.BudgetNote.Length > 0)
            {
                Pieces.IconButton(body, "estados", presenter.Text("ui.mesa.gastar.todo"), false, ShowBudget);
            }
        }

        /// <summary>El dibujo de cada decisión, por el final de su id; una nueva sin dibujo propio lleva el de la plata.</summary>
        private static readonly Dictionary<string, string> ActionDrawings = new Dictionary<string, string>
        {
            ["revisar_compra"] = "\U0001F6D2",
            ["revisar_plan_celular"] = "\U0001F4F1",
            ["revisar_transporte"] = "\U0001F68C",
            ["revisar_internet"] = "\U0001F4BB",
            ["revisar_cuentas"] = "\U0001F4A1",
            ["revisar_aporte_a_la_casa"] = "\U0001F46A",
            ["irse_de_la_casa"] = "\U0001F511",
            ["revisar_jardin_hijos"] = "\U0001F9F8",
            ["revisar_colegio_hijos"] = "\U0001F392",
            ["revisar_gastos_personales"] = "\U0001F6CD",
            ["repactar"] = "\U0001F91D",
            ["reparar_grietas"] = "\U0001F527",
        };

        private static string DrawingOf(ActionView action) =>
            action.OpensBank ? "\U0001F3E6"
                : ActionDrawings.TryGetValue(action.EventId.Substring(action.EventId.LastIndexOf('.') + 1), out string? drawing) ? drawing : "\U0001F4B8";

        /// <summary>Lo que no es de todos los meses: tus escudos contra el robo y las decisiones que pides tú.</summary>
        private void OpenMore()
        {
            LifePresenter presenter = _presenter!;
            Sounds.Play(Sound.PencilTap);
            RectTransform body = NewSheet("Lo que decides tú", presenter.Text("ui.mesa.mas"), null);
            foreach (ActionView action in presenter.MoneyActions())
            {
                string eventId = action.EventId;
                bool opensBank = action.OpensBank;
                Pieces.EmojiRow(body, DrawingOf(action), action.Label, null, Theme.Ink, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (opensBank)
                    {
                        Go(MoneyDoorView.Bank);
                    }
                    else if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }

            if (presenter.Shields() is ShieldsView shields)
            {
                int active = shields.Shields.Count(s => s.Active);
                Pieces.EmojiRow(body, "\U0001F6E1", presenter.Text("ui.noche.escudos.titulo"), active + "/" + shields.Shields.Count + " · " + presenter.Text("ui.noche.escudos.subtitulo"), Theme.Ink, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    _shields = true;
                    Draw(true);
                });
            }
        }

        private void ShowBudget()
        {
            Sounds.Play(Sound.PageTurn);
            CloseSheet();
            OpenBudget?.Invoke(_presenter!);
        }

        // ─── Gastar menos ───

        /// <summary>Los gastos que se pueden cambiar este mes: tienen otra opción y todavía no los tocaste.</summary>
        private List<BudgetItemView> Spendable() =>
            _presenter!.Budget()?.Groups.SelectMany(g => g.Items).Where(i => i.CanChange && i.Options.Any(o => o.Selected) && i.Options.Any(o => !o.Selected)).ToList()
                ?? new List<BudgetItemView>();

        private void OpenSpend(string itemId)
        {
            _spendItem = itemId;
            _spendOption = string.Empty;
            DrawSpend(null);
        }

        /// <summary>
        /// Primero en qué; después las opciones de ese gasto, con su precio y lo que ganas y pierdes. Se elige, se
        /// confirma y cae el timbre. Rige desde el mes que viene, como en tu presupuesto.
        /// </summary>
        private void DrawSpend(BudgetReceiptView? done)
        {
            LifePresenter presenter = _presenter!;
            if (done != null)
            {
                RectTransform end = NewSheet("Cambio hecho", done.Title, null, true);
                var lines = new List<(string, string, bool, UnityAction?)>();
                if (done.LeaveLabel.Length > 0)
                {
                    lines.Add((presenter.Text("ui.presupuesto.dejas") + ": " + done.LeaveLabel, string.Empty, false, null));
                }

                lines.Add((presenter.Text("ui.presupuesto.tomas") + ": " + done.TakeLabel, string.Empty, true, null));
                if (done.DifferenceLabel.Length > 0)
                {
                    lines.Add((presenter.Text("ui.presupuesto.diferencia"), done.DifferenceLabel, done.Cheaper, null));
                }

                RectTransform receipt = Pieces.Receipt(end, presenter.Text("ui.presupuesto.comprobante"), null, lines, null, done.Effect.Length > 0 ? done.Effect : null);
                Moves.StampHit(Pieces.ReceiptStamp(receipt, done.StampLabel, false, true), 0.25f);
                UiFactory.Label(end, done.FromNote, TextSize.Body, Theme.Ink);
                Pieces.IconButton(end, "mitubo.listo", presenter.Text("ui.boton.listo"), true, CloseSheet);
                return;
            }

            List<BudgetItemView> items = Spendable();
            BudgetItemView? item = items.FirstOrDefault(i => i.Id == _spendItem);
            if (item == null)
            {
                RectTransform list = NewSheet("Gastar menos", presenter.Text("ui.mesa.gastar.pregunta"), items.Count == 0 ? presenter.Text("ui.mesa.gastar.nada") : null, true);
                foreach (BudgetItemView each in items)
                {
                    string id = each.Id;
                    Pieces.EmojiRow(list, each.Icon, each.Label, each.CurrentLabel + " · " + each.AmountLabel, Theme.Ink, () =>
                    {
                        Sounds.Play(Sound.PencilTap);
                        OpenSpend(id);
                    });
                }

                Pieces.IconButton(list, "estados", presenter.Text("ui.mesa.gastar.todo"), false, ShowBudget);
                return;
            }

            RectTransform body = NewSheet("Gastar menos", item.Question, null, true);
            BudgetOptionView? picked = null;
            foreach (BudgetOptionView option in item.Options)
            {
                bool chosen = option.Id == _spendOption && !option.Selected;
                picked = chosen ? option : picked;
                string id = option.Id;
                UnityAction? pick = option.Selected ? null : (UnityAction)(() =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _spendOption = id;
                    DrawSpend(null);
                });
                Pieces.SpendOption(body, item.Icon, option, option.Selected ? presenter.Text("ui.mesa.gastar.hoy") : null, chosen, pick);
            }

            if (picked != null)
            {
                string id = picked.Id;
                Pieces.IconButton(body, "mitubo.listo", presenter.Text("ui.mesa.gastar.cambiar", char.ToLowerInvariant(picked.Label[0]) + picked.Label.Substring(1)), true, () =>
                {
                    Haptics.Light();
                    Sounds.Play(Sound.Stamp);
                    BudgetReceiptView? receipt = presenter.SetBudgetOption(id);
                    Draw(false);
                    DrawSpend(receipt);
                });
            }

            UiFactory.Label(body, presenter.Text("ui.mesa.gastar.empieza"), TextSize.Body, Theme.MutedInk).alignment = TMPro.TextAlignmentOptions.Center;
        }
    }
}
