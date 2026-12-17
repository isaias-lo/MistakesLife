#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu barrio de noche en Dónde vives (D8-E2d-4, idea 46, boceto F aprobado por Isaias el
    /// 14-12-2026): si desde que vives aquí te robaron o asaltaron dos veces volviendo de noche, se ve
    /// el lugar en 3D, cuántas veces y cuándo, y lo que puedes hacer. No obliga a nada. Va en su propio
    /// archivo para no chocar con el hilo de Dónde vives (una sola llamada en <see cref="Redraw"/>).
    /// Solo dibuja lo que da el núcleo.
    /// </summary>
    public sealed partial class HousingScreen
    {
        private YearPhotos? _nightPhotos;

        /// <summary>Solo para las capturas: deja la hoja bajada hasta tu barrio de noche, que va al final.</summary>
        public static bool ScrollToNightForCapture { get; set; }

        /// <summary>El bloque de tu barrio de noche al final de Dónde vives, si el núcleo lo da.</summary>
        private void DrawNightNeighborhood(LifePresenter presenter)
        {
            if (!(presenter.NightNeighborhood() is NightNeighborhoodView night))
            {
                return;
            }

            if (night.Photo != null)
            {
                _nightPhotos ??= new YearPhotos(_studioOwner);
                Pieces.YearPhoto(_body, _nightPhotos.Get(night.Photo), night.Photo.Caption);
            }

            // La marca ▲ va escrita en letra de máquina, así el rojo nunca va solo.
            RectTransform row = Pieces.Line(_body, "Tu barrio de noche");
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Pieces.MomentTag(row, night.Tag.ToUpperInvariant(), Theme.MomentLoss, Theme.MomentLossInk);
            Pieces.Header(_body, string.Empty, night.Heading);
            UiFactory.Label(_body, night.Summary, TextSize.Body, Theme.Ink);
            Pieces.MomentChips(_body, Enumerable.Empty<string>(), night.Incidents);

            Section(night.TipsTitle);
            Pieces.CauseList(_body, night.Tips.Select(t => (t, false)).ToList());
            if (night.RideId.Length > 0)
            {
                // Un toque: queda como tu costumbre de noche y el consejo desaparece.
                Pieces.Button(_body, night.RideButton, ButtonKind.Secondary, () =>
                {
                    if (presenter.ChooseNightRide(night.RideId))
                    {
                        Sounds.Play(Sound.PencilTap);
                        Redraw();
                    }
                });
            }

            if (ScrollToNightForCapture)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
                if (_body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
                {
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = 0f;
                }
            }
        }
    }
}
