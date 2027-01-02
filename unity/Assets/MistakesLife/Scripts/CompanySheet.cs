#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La ventanita de tu empresa (D16c, parte 3; pedido de Isaias del 27-12-2026: "presionar la empresa, que te salgan
    /// más opciones para hacer ahí"): cuánto llevas, tu último sueldo y tu contrato, lo que puedes hacer con tu tiempo
    /// libre, lo que puedes pedir (con candado y su motivo lo que todavía no) y las salidas a la bolsa y a otras pegas.
    /// Todo lo da <see cref="LifePresenter.WorkCompany"/>.
    /// </summary>
    public sealed class CompanySheet
    {
        /// <summary>Ancho para las fichas de lo que cambió.</summary>
        private const float ChipsWidth = 960f;

        private readonly Transform _parent;
        private RectTransform? _sheet;
        private LifePresenter? _presenter;

        public CompanySheet(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Se hizo algo con el tiempo parado: la vida se vuelve a dibujar.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Se pidió un momento: se cierra Trabajo para decidirlo en su carta.</summary>
        public System.Action? Requested { get; set; }

        /// <summary>Abre tu liquidación de sueldo.</summary>
        public System.Action? OpenPayslip { get; set; }

        /// <summary>Abre la acción de tu empresa en la app de la bolsa.</summary>
        public System.Action<string>? OpenStock { get; set; }

        /// <summary>Abre la app de empleo.</summary>
        public System.Action? OpenPortal { get; set; }

        public void Show(LifePresenter presenter)
        {
            _presenter = presenter;
            Draw(null);
        }

        private void Draw(ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            WorkCompanyView? company = presenter.WorkCompany();
            Close();
            if (company == null)
            {
                return;
            }

            _sheet = Pieces.HalfSheet(_parent, "Ventanita de tu empresa", Close, out RectTransform body);
            if (result == null)
            {
                Moves.FadeIn(_sheet.gameObject, 0.18f);
            }

            RectTransform head = Pieces.Line(body, "Empresa");
            HorizontalLayoutGroup layout = head.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.CompanyMark(head, company.Icon);
            RectTransform text = Pieces.Stack(head, "Nombre", 10);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(text, company.Name, TextSize.BigTitle, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            foreach (string line in new[] { company.Role, company.About.Length > 0 ? company.About + " · " + company.Time : company.Time })
            {
                if (line.Length > 0)
                {
                    UiFactory.Label(text, line, TextSize.Body, Theme.MutedInk);
                }
            }

            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, Close);

            if (result != null)
            {
                RectTransform told = Pieces.Stack(body, "Lo que pasó", 14);
                UiFactory.Label(told, result.Title + " · " + result.DateLabel, TextSize.Note, Theme.MutedInk, TMPro.FontStyles.Bold);
                UiFactory.Label(told, result.Text, TextSize.Emphasis, Theme.Ink);
                Pieces.EffectChips(told, result.Changes.Select(c => (c.Label, c.IsGood)), ChipsWidth);
                if (result.TiredNote != null)
                {
                    UiFactory.Label(told, result.TiredNote, TextSize.Note, Theme.YoursInk);
                }
            }

            if (company.Contract != null)
            {
                UiFactory.Label(body, company.Contract, TextSize.Body, Theme.Ink, TMPro.FontStyles.Bold);
            }

            if (company.Pay != null)
            {
                Pieces.AskRow(body, presenter.Text("ui.trabajo.ultimo_sueldo"), company.Pay, true, false, "plata", () => Leave(OpenPayslip));
            }

            if (company.Deeds.Count > 0)
            {
                Pieces.SoftSection(body, presenter.Text("ui.trabajo.hacer"));
                foreach (DoableActionView deed in company.Deeds)
                {
                    DoableActionView chosen = deed;
                    Pieces.DeedRow(body, Icons.Action(deed.Icon), deed.Title, deed.FreeTimeCost, deed.Price, deed.Gives.Select(g => (g.Label, g.IsGood)),
                        deed.CanAfford ? null : deed.Blocked ?? presenter.Text("ui.gente.no_alcanza"), () =>
                        {
                            ActionResultView done = presenter.DoAction(chosen.Id, chosen.PersonId);
                            Sounds.Play(Sound.PencilTap);
                            Changed?.Invoke();
                            Draw(done);
                        });
                }
            }

            Asks(body, presenter, company, () =>
            {
                Close();
                Requested?.Invoke();
            });

            if (company.InstrumentId != null && company.Stock != null)
            {
                string id = company.InstrumentId;
                Pieces.SoftButton(body, company.Stock, false, () => Leave(OpenStock == null ? (System.Action?)null : () => OpenStock(id)), icon: Icons.Money);
            }

            if (presenter.Phone().HasPhone && presenter.JobPortal() != null)
            {
                Pieces.SoftButton(body, presenter.Text("ui.trabajo.otras_pegas"), false, () => Leave(OpenPortal), icon: Icons.Search);
            }
        }

        /// <summary>Lo que puedes pedir, en filas; la comparten esta ventanita y el mapa del equipo.</summary>
        public static void Asks(Transform body, LifePresenter presenter, WorkCompanyView company, System.Action requested)
        {
            if (company.Asks.Count == 0)
            {
                return;
            }

            Pieces.SoftSection(body, presenter.Text("ui.trabajo.pedir"));
            foreach (WorkAskView ask in company.Asks)
            {
                string eventId = ask.EventId;
                Pieces.AskRow(body, ask.Label, ask.Note, ask.Open, ask.Serious, ask.Icon, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId))
                    {
                        requested();
                    }
                });
            }
        }

        private void Leave(System.Action? open)
        {
            Sounds.Play(Sound.PageTurn);
            Close();
            open?.Invoke();
        }

        public void Close()
        {
            if (_sheet == null)
            {
                return;
            }

            GameObject old = _sheet.gameObject;
            _sheet = null;
            old.SetActive(false);
            Object.Destroy(old);
        }
    }
}
