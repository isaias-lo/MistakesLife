#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La invitación del grupo (D8-E2c-3, boceto A aprobado por Isaias el 10-12-2026): pasa dentro de
    /// Mensajito, con su logo, las caras del grupo y el mensaje de quien invita; debajo, cuántas
    /// noches llevas este mes y cada respuesta como caja con su precio, lo que ganas y lo que pierdes.
    /// Solo dibuja lo que da LifePresenter.NightInvitation().
    /// </summary>
    public sealed partial class LifeScreen
    {
        private const int GroupFaceWidth = 84;

        private void DrawNightInvitation(RectTransform card, LifePresenter presenter, EventView pending, NightInvitationView invitation)
        {
            _courtPhotos ??= new PeoplePhotos(transform);
            AppBrand brand = Theme.Mensajito;
            RectTransform chat = Pieces.AppCard(card, brand, 28, 16);

            // Arriba, el logo de Mensajito, el nombre del grupo y sus caras.
            RectTransform head = UiFactory.Child(chat, "El grupo");
            HorizontalLayoutGroup row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 12;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleLeft;
            Pieces.AppLogo(head, brand.Id, Pieces.AppBarLogo);
            TextMeshProUGUI name = UiFactory.Label(head, invitation.Group, TextSize.Body, brand.Ink, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            foreach (int id in invitation.FaceIds)
            {
                Pieces.Carnet(head, _courtPhotos.Of(presenter, id), GroupFaceWidth);
            }

            Texture? face = invitation.FromId.HasValue ? _courtPhotos.Of(presenter, invitation.FromId.Value) : null;
            RectTransform message = Pieces.ChatPeek(chat, brand, face, invitation.From, invitation.Message, string.Empty);
            Moves.FadeIn(message.gameObject, 0.3f, 0.1f);

            if (invitation.MonthNights.Length > 0)
            {
                UiFactory.Label(card, invitation.MonthNights, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(card, presenter.Text("ui.noche.que_haces"), TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            int order = 0;
            foreach (NightOutOptionView choice in invitation.Options)
            {
                int option = choice.Position;
                RectTransform box = Pieces.OptionCard(card, choice.Title, choice.Price, null, choice.Gains, choice.Losses,
                    presenter.Text("ui.noche.responder"), () => ChooseNight(pending, option), choice.Icon);
                Moves.FadeIn(box.gameObject, 0.25f, 0.06f * order++);
            }
        }
    }
}
