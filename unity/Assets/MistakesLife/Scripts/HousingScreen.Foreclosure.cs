#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Si dejas de pagar tu casa (D7b-3d): tu dividendo atrasado con el camino al remate y la liquidación del
    /// remate, dentro de Tu casa. El dibujo es el mismo que en la app del banco (<see cref="ForeclosureDrawing"/>).
    /// </summary>
    public sealed partial class HousingScreen
    {
        /// <summary>Cuántos años alargar al repactar: el paso elegido (por defecto el del medio).</summary>
        private int _rescheduleStep = 1;

        /// <summary>Dónde empiezan "Tus salidas" en la página (hijo de _body), para la captura que baja hasta ahí.</summary>
        private int _exitsChild = -1;

        private void DrawDividend(LifePresenter presenter)
        {
            // Tu casa no es una app: franja de siempre (sin logo), con las piezas en los colores de Tu casa.
            AppBrand brand = Theme.OwnHome;
            Paint(brand.Screen);
            Pieces.TopBar(_top, presenter.Text("ui.remate.pagina.dividendo"), () =>
            {
                _rentAnswer = null;
                Back();
            });

            if (_rentAnswer != null)
            {
                RectTransform said = Pieces.AppCard(_body, brand);
                UiFactory.Label(said, _rentAnswer.Title, TextSize.Subtitle, _rentAnswer.Done ? brand.Good : brand.Bad, TMPro.FontStyles.Bold);
                UiFactory.Label(said, _rentAnswer.Message, TextSize.Body, brand.Ink);
            }

            ForeclosureDrawing.DrawQuota(_body, brand, presenter.HomeQuota(), id => Faces.Of(presenter, id));
            if (presenter.HomeForeclosure() is HomeForeclosureView view)
            {
                Texture? face = view.PersonId is int id ? Faces.Of(presenter, id) : null;
                ForeclosureDrawing.Draw(_body, brand, view, face, () => RentAction(presenter.CatchUpHome()));
            }

            _exitsChild = -1;
            if (presenter.HomeExits() is HomeExitsView exits)
            {
                _exitsChild = _body.childCount;
                ForeclosureDrawing.DrawExits(_body, brand, exits, presenter.Text("ui.remate.salidas"), _rescheduleStep, id => Faces.Of(presenter, id),
                    step =>
                    {
                        _rescheduleStep = step;
                        Redraw();
                    },
                    years => RentAction(presenter.AskReschedule(years)),
                    id => RentAction(presenter.AskHomeLoan(id)),
                    () => RentAction(presenter.ContractHomeInsurance()),
                    () => RentAction(presenter.CancelHomeInsurance()),
                    () => RentAction(presenter.AskPartnerPay()),
                    () => Go(Page.Sell));
            }
        }

        private void DrawAuctioned(LifePresenter presenter)
        {
            Top(presenter.Text("ui.remate.pagina.rematada"));
            if (presenter.AuctionedHome() is AuctionedHomeView view)
            {
                ForeclosureDrawing.DrawAuctioned(_body, view, _photos!.Get(view.TypeId, view.FormId, view.Class), BigPhoto * 3 / 4);
            }
        }
    }
}
