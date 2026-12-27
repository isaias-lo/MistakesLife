#nullable enable

using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El celular sobre la escena (aprobado por Isaias el 27-12-2026): ya no es un botón de la barra, es un
    /// objeto tuyo, cerca del pulgar. Muestra la cara de quien te escribió y cuántas cosas te esperan. Antes de
    /// tener celular no aparece nada; con correo y sin celular, aparece el computador de la casa.
    /// </summary>
    public sealed partial class LifeScreen
    {
        private const float ScenePhoneWidth = 196f;
        private const float ScenePhoneHeight = 290f;
        private const float ScenePhoneRim = 9f;
        private const int ScenePhoneFace = 108;
        private const float ScenePhoneIcon = 104f;
        private const float ScenePhoneBadge = 72f;

        /// <summary>Cuánto se separa del borde de la derecha: deja lugar a la inclinación y al globo.</summary>
        private const float ScenePhoneInset = 44f;

        /// <summary>Lo inclinado que está, como un celular dejado sobre la mesa.</summary>
        private const float ScenePhoneTilt = -6f;

        /// <summary>El ancho de la escena que ocupa el celular, contando el borde.</summary>
        private const float ScenePhoneRoom = ScenePhoneInset + ScenePhoneWidth + 24f;

        private RectTransform _scenePhone = null!;

        /// <summary>Lo que esperaba la última vez que se dibujó, para que vibre una sola vez cuando llega algo.</summary>
        private int? _phoneWaiting;

        /// <summary>El lugar del celular: abajo a la derecha de la escena, encima de la pastilla del lugar.</summary>
        private void BuildScenePhone(RectTransform focus)
        {
            _scenePhone = UiFactory.Child(focus, "Tu celular");
            _scenePhone.anchorMin = _scenePhone.anchorMax = _scenePhone.pivot = new Vector2(1f, 0f);
            _scenePhone.anchoredPosition = new Vector2(-ScenePhoneInset, PillInset + PlaceHeight + 32f);
            Across(_scenePhone, 0, TextAnchor.LowerRight);
            ContentSizeFitter fit = _scenePhone.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Dibuja el celular con lo que te espera. Solo en un mes normal, como tu tiempo libre.</summary>
        private void DrawScenePhone(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_scenePhone);
            PhoneGlanceView? glance = Normal(life) ? presenter.PhoneGlance() : null;
            _scenePhone.gameObject.SetActive(glance != null);
            if (glance == null)
            {
                return;
            }

            if (!glance.HasPhone)
            {
                RectTransform mail = Pill(_scenePhone, "Correo", Theme.OverSceneBar, () => OpenPhone(presenter));
                mail.gameObject.AddComponent<LayoutElement>().minHeight = PillHeight;
                Pieces.EmojiIcon(mail, "💻", 64);
                OneLine(UiFactory.Label(mail, presenter.Text(AppView.MailAppId), TextSize.Note, Theme.Ink, FontStyles.Bold));
                PhoneBadge(mail, glance.Waiting);
                return;
            }

            RectTransform phone = UiFactory.Child(_scenePhone, "Celular");
            LayoutElement size = phone.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ScenePhoneWidth;
            size.minHeight = size.preferredHeight = ScenePhoneHeight;
            phone.localEulerAngles = new Vector3(0f, 0f, ScenePhoneTilt);
            Image edge = UiFactory.RoundedImage(phone.gameObject, Theme.ScenePhoneEdge);
            Button button = phone.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            button.onClick.AddListener(() => OpenPhone(presenter));

            RectTransform screen = UiFactory.Column(phone, "Pantalla", 0, 10, Theme.ScenePhone);
            screen.GetComponent<Image>().raycastTarget = false;
            UiFactory.Stretch(screen);
            screen.offsetMin = new Vector2(ScenePhoneRim, ScenePhoneRim);
            screen.offsetMax = new Vector2(-ScenePhoneRim, -ScenePhoneRim);
            VerticalLayoutGroup column = screen.GetComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childForceExpandWidth = false;

            if (glance.WriterId.HasValue)
            {
                _habitPhotos ??= new PeoplePhotos(transform);
                Pieces.Carnet(screen, _habitPhotos.Of(presenter, glance.WriterId.Value), ScenePhoneFace);
            }
            else
            {
                Icons.Place(screen, Icons.Phone, ScenePhoneIcon, Theme.ScenePhoneInk);
            }

            OneLine(UiFactory.Label(screen, presenter.Text("ui.grupo.celular"), TextSize.Note, Theme.ScenePhoneInk, FontStyles.Bold));
            PhoneBadge(phone, glance.Waiting);

            // Vibra una vez cuando llegó algo desde la última vez (con "Menos movimiento", no).
            if (_phoneWaiting.HasValue && glance.Waiting > _phoneWaiting.Value)
            {
                Moves.Run(phone.gameObject, 0.7f, t => phone.localEulerAngles =
                    new Vector3(0f, 0f, ScenePhoneTilt + (Mathf.Sin(t * Mathf.PI * 6f) * 5f * (1f - t))), 0.4f);
            }

            _phoneWaiting = glance.Waiting;
        }

        private void OpenPhone(LifePresenter presenter)
        {
            Sounds.Play(Sound.PencilTap);
            _phone.Show(presenter);
        }

        /// <summary>El globo rojo con cuántas cosas te esperan, en la esquina; sin nada nuevo no aparece.</summary>
        private static void PhoneBadge(RectTransform owner, int waiting)
        {
            if (waiting <= 0)
            {
                return;
            }

            RectTransform badge = UiFactory.Child(owner, "Globo de avisos");
            badge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            badge.anchorMin = badge.anchorMax = Vector2.one;
            badge.sizeDelta = new Vector2(ScenePhoneBadge, ScenePhoneBadge);
            badge.anchoredPosition = new Vector2(-10f, -10f);
            Image disc = badge.gameObject.AddComponent<Image>();
            disc.sprite = Icons.Get(Icons.Disc);
            disc.color = Theme.ScenePhoneBadge;
            disc.raycastTarget = false;
            TextMeshProUGUI count = OneLine(UiFactory.Label(badge, waiting > 99 ? "99+" : waiting.ToString(), TextSize.Note, Theme.ScenePhoneInk, FontStyles.Bold));
            UiFactory.Stretch(count.rectTransform);
            count.alignment = TextAlignmentOptions.Center;
        }
    }
}
