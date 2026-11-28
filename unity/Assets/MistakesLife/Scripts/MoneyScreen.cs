#nullable enable

using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu dinero (docs/archivo/diseno-app.md, "Tu dinero"): se abre encima de la vida como el papel que
    /// sale del cajero. Arriba, lo que tienes; después, cada movimiento del último mes con el
    /// nombre de lo que lo causó y cuántos días de sueldo es; al final, lo que debes.
    /// Regla de Isaias, nada se inventa: solo se dibuja lo que da LifePresenter.Money()
    /// (lo que el núcleo de verdad cobró y pagó). Al final, "Lo que decides tú": los botones de
    /// LifePresenter.MoneyActions() (revisar la compra, el plan, repactar...). Al apretar uno se
    /// cierra la billetera y la decisión se toma en la carta, como cualquier momento.
    /// </summary>
    public sealed class MoneyScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private TextMeshProUGUI _closeLabel = null!;

        public MoneyScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Abre tu banco (la cuenta o, si no tienes, los bancos para elegir).</summary>
        public System.Action<LifePresenter>? OpenBank { get; set; }

        /// <summary>Abre tu presupuesto (D6-3b): en qué se va tu sueldo y lo que ganas y pierdes con cada gasto.</summary>
        public System.Action<LifePresenter>? OpenBudget { get; set; }

        /// <summary>Se llama cuando pediste algo, para que la vida se vuelva a dibujar con la carta.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw(presenter, presenter.Money());
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Arma una sola vez: fondo oscuro, la billetera abierta (verde) y adentro el papel con scroll.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu dinero", Theme.Shade);
            RectTransform wallet = UiFactory.Column(_layer, "Billetera abierta", 28, 20, Theme.Wallet);
            wallet.anchorMin = new Vector2(0.05f, 0.05f);
            wallet.anchorMax = new Vector2(0.95f, 0.95f);
            wallet.offsetMin = Vector2.zero;
            wallet.offsetMax = Vector2.zero;

            _body = UiFactory.ScrollColumn(wallet, "Papel del cajero", 40, 14);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Theme.Paper;
            Button close = UiFactory.MakeButton(wallet, string.Empty, Theme.Paper, Theme.PaperInk, Close);
            _closeLabel = close.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Draw(LifePresenter presenter, MoneyView money)
        {
            _closeLabel.text = presenter.Text("ui.boton.cerrar");
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;

            UiFactory.Label(_body, presenter.Text("ui.dinero.titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, presenter.Text(presenter.Header().Cash ? "ui.dinero.tienes_efectivo" : "ui.dinero.tienes"), TextSize.Note, Theme.PaperMutedInk);
            UiFactory.Label(_body, money.BalanceLabel, TextSize.Amount, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            if (presenter.Bank() != null && OpenBank != null)
            {
                // Con cuenta: tu banco por dentro (lo que entra en el mes y el año, la cartola, el seguro).
                UiFactory.MakeButton(_body, presenter.Text("ui.dinero.tu_banco"), Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenBank(presenter);
                });
            }

            if (presenter.Budget() != null && OpenBudget != null)
            {
                // Tu presupuesto: cada gasto del mes con lo que ganas y lo que pierdes al elegirlo.
                UiFactory.MakeButton(_body, presenter.Text("ui.dinero.tu_presupuesto"), Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenBudget(presenter);
                });
            }

            Cut();

            UiFactory.Label(_body, presenter.Text("ui.dinero.movimientos").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            if (money.Lines.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.dinero.sin_movimientos"), TextSize.Body, Theme.PaperInk);
            }

            foreach (MoneyLineView line in money.Lines)
            {
                Line(line, line.IsIncome ? Theme.GoodPaperInk : Theme.KeyInk);
            }

            if (money.SpentLabel.Length > 0)
            {
                Cut();
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.dinero.salio"), money.SpentLabel, false, string.Empty), Theme.KeyInk);
                if (money.DaysLabel.Length > 0)
                {
                    // Lo más importante del mes, con la letra a mano del jugador.
                    UiFactory.Label(_body, money.DaysLabel, TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Hand);
                }
            }

            if (money.Debts.Count > 0)
            {
                Cut();
                UiFactory.Label(_body, presenter.Text("ui.dinero.debes").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
                foreach (MoneyLineView debt in money.Debts)
                {
                    Line(debt, Theme.PaperInk);
                }
            }

            DrawActions(presenter);
        }

        /// <summary>Los botones de lo que puedes decidir sobre tu plata, al final del papel.</summary>
        private void DrawActions(LifePresenter presenter)
        {
            var actions = presenter.MoneyActions();
            if (actions.Count == 0)
            {
                return;
            }

            Cut();
            UiFactory.Label(_body, presenter.Text("ui.dinero.decides_tu").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            foreach (ActionView action in actions)
            {
                string eventId = action.EventId;
                bool opensBank = action.OpensBank && OpenBank != null;
                UiFactory.MakeButton(_body, action.Label, Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (opensBank)
                    {
                        // Abrir tu cuenta: en vez de la carta, los bancos en sus tarjetas para elegir.
                        Close();
                        OpenBank!(presenter);
                        return;
                    }

                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }
        }

        /// <summary>Un movimiento: el nombre a la izquierda, el monto a la derecha y, debajo, la nota chica.</summary>
        private void Line(MoneyLineView line, Color amountColor)
        {
            RectTransform block = UiFactory.Column(_body, "Movimiento", 0, 2);
            RectTransform row = UiFactory.Child(block, "Fila");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI name = UiFactory.Label(row, line.Label, TextSize.Body, Theme.PaperInk);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, line.AmountLabel, TextSize.Body, amountColor, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.TopRight;
            if (line.Note.Length > 0)
            {
                UiFactory.Label(block, line.Note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }
        }

        /// <summary>La línea punteada del papel del cajero, entre una parte y otra.</summary>
        private void Cut()
        {
            TextMeshProUGUI cut = UiFactory.Label(_body, new string('-', 32), TextSize.Note, Theme.PaperOption, FontStyles.Normal, Face.Mono);
            cut.overflowMode = TextOverflowModes.Truncate;
        }
    }
}
