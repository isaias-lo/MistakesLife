#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Registro Civil" (D8-5c-2, boceto K e idea 85): el nombre de la guagua, entre los dos. Se abre sola al
    /// cerrar la carta de "Nace tu guagua" y se puede dejar para después (queda un recorte en "Lo que pasa").
    /// El jugador escribe un nombre, elige uno o tira el dado; su pareja, con su cara, propone el suyo y dice si
    /// le gusta el otro. Si no están de acuerdo, el jugador cede, insiste (y se recuerda) o propone otro.
    /// Solo dibuja lo que da el núcleo (LifePresenter.ChildName()).
    /// </summary>
    public sealed class ChildNameScreen
    {
        /// <summary>Cuántos nombres se muestran a la vez para elegir.</summary>
        private const int NamesShown = 4;

        private const int MaxLetters = 30;

        private readonly Transform _parent;
        private readonly Transform _photosOwner;
        private PeoplePhotos? _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private RectTransform _paper = null!;
        private RectTransform _answer = null!;
        private RectTransform? _says;
        private TMP_InputField? _box;
        private LifePresenter? _presenter;
        private ChildNameView? _view;
        private string _name = string.Empty;

        // Si ya se le preguntó a su pareja por el nombre que está escrito.
        private bool _asked;
        private int _dice;

        public ChildNameScreen(Transform parent, Transform photosOwner)
        {
            _parent = parent;
            _photosOwner = photosOwner;
        }

        /// <summary>Se avisa cuando quedó inscrita: la pantalla principal se redibuja.</summary>
        public UnityAction? Changed { get; set; }

        /// <summary>Abre la hoja si hay una guagua por inscribir.</summary>
        public void Show(LifePresenter presenter)
        {
            _presenter = presenter;
            _view = presenter.ChildName();
            if (_view == null)
            {
                return;
            }

            Ensure();
            _name = string.Empty;
            _asked = false;
            _dice = 0;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Para las capturas: elige el primer nombre que le gusta (o no) a su pareja.</summary>
        public void PickForCapture(bool liked)
        {
            string? name = _view?.Suggestions.FirstOrDefault(n => _presenter!.ChildNameVote(n).Likes == liked);
            if (name != null)
            {
                Pick(name);
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Registro Civil", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;
            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hoja", 48, 28);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Back()
        {
            Sounds.Play(Sound.WoodKnock);
            Close();
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            ChildNameView view = _view!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            Pieces.TopBar(_top, presenter.Text("ui.nombre_hijo.titulo"), Back);

            _paper = UiFactory.Column(_body, "Inscripcion", 0, 0);
            _says = null;
            if (view.PartnerId.HasValue)
            {
                // Lo que propone su pareja va siempre a la vista: es la otra mitad de la decisión.
                Pieces.Section(_body, presenter.Text("ui.nombre_hijo.entre_los_dos"));
                _says = UiFactory.Column(_body, "Lo que dice", 0, 16);
                Pieces.Button(_body, presenter.Text("ui.nombre_hijo.usar_suyo", view.PartnerProposal), ButtonKind.Secondary, () => Pick(view.PartnerProposal));
            }

            Pieces.Section(_body, presenter.Text("ui.nombre_hijo.pregunta"));
            _box = Pieces.NameBox(_body, presenter.Text("ui.nombre_hijo.escribe"), MaxLetters, Typed);
            Pieces.DiceButton(_body, presenter.Text("ui.nombre_hijo.dado"), Roll, Theme.Ink);
            RectTransform? row = null;
            int shown = 0;
            foreach (string name in view.Suggestions.Take(NamesShown))
            {
                if (shown++ % 2 == 0)
                {
                    row = Pieces.Line(_body, "Nombres");
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
                }

                Button button = Pieces.Button(row!, name, ButtonKind.Secondary, () => Pick(name));
                LayoutElement size = button.GetComponent<LayoutElement>();
                size.preferredWidth = 0;
                size.flexibleWidth = 1;
            }

            _answer = UiFactory.Column(_body, "Respuesta", 0, 24);
            DrawChoice();
            ScrollTo(1f);
        }

        /// <summary>El papel con el nombre que se está eligiendo y, abajo, lo que dice su pareja y los botones.</summary>
        private void DrawChoice()
        {
            LifePresenter presenter = _presenter!;
            ChildNameView view = _view!;
            UiFactory.Clear(_paper);
            UiFactory.Clear(_answer);
            bool written = _name.Trim().Length > 0;
            RectTransform paper = Pieces.BirthRecord(_paper, presenter.Text("ui.nombre_hijo.inscripcion"),
                written ? _name.Trim() : presenter.Text("ui.nombre_hijo.sin_nombre"), view.Surnames, view.Title + " · " + view.Born,
                presenter.Text("ui.nombre_hijo.apellidos"));
            Pieces.ReceiptStamp(paper, presenter.Text("ui.nombre_hijo.timbre"), false, true);

            // Su pareja habla en un solo lugar: primero propone el suyo y después opina del que se está eligiendo.
            bool valid = written && presenter.CanRegisterName(_name);
            ChildNameVoteView? vote = valid && (_asked || !view.PartnerId.HasValue) ? presenter.ChildNameVote(_name) : null;
            if (_says != null)
            {
                UiFactory.Clear(_says);
                Says(_says, vote != null ? vote.Quote : view.PartnerQuote);
                if (vote != null)
                {
                    Pieces.Changes(_says, new[] { (vote.Consequence, vote.Likes) });
                }
            }

            if (!written)
            {
                Pieces.Button(_answer, presenter.Text("ui.nombre_hijo.despues"), ButtonKind.Secondary, Back);
                return;
            }

            if (!valid)
            {
                Pieces.Changes(_answer, new[] { (presenter.Text("ui.nombre_hijo.no_vale"), false) });
                return;
            }

            if (vote == null)
            {
                Pieces.Button(_answer, presenter.Text("ui.nombre_hijo.preguntar", view.PartnerName), ButtonKind.Primary, () => Pick(_name));
                return;
            }

            Pieces.Button(_answer, presenter.Text(vote.Likes ? "ui.nombre_hijo.inscribir" : "ui.nombre_hijo.insistir", _name.Trim()),
                vote.Likes ? ButtonKind.Primary : ButtonKind.Urgent, Register);
        }

        /// <summary>Su pareja, con su cara y lo que dice.</summary>
        private void Says(Transform parent, string quote)
        {
            _photos ??= new PeoplePhotos(_photosOwner);
            Pieces.ChatBubble(parent, _photos.Of(_presenter!, _view!.PartnerId!.Value), _view.PartnerName, quote, Theme.PaperInk, Theme.Paper, Theme.PaperInk, false);
        }

        private void Typed(string text)
        {
            _name = text;
            _asked = false;
            DrawChoice();
        }

        /// <summary>Queda ese nombre escrito y su pareja dice qué le parece.</summary>
        private void Pick(string name)
        {
            _box!.SetTextWithoutNotify(name.Trim());
            _name = name;
            _asked = true;
            DrawChoice();

            // El botón para inscribir queda abajo de todo: la hoja baja para que se vea.
            ScrollTo(0f);
        }

        /// <summary>Lleva la hoja arriba (1) o abajo (0).</summary>
        private void ScrollTo(float position)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            ScrollRect? scroll = _body.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = position;
            }
        }

        private void Roll()
        {
            IReadOnlyList<string> names = _view!.Suggestions;
            if (names.Count == 0)
            {
                return;
            }

            // El dado parte después de los que ya están a la vista y no repite hasta darlos todos.
            Pick(names[(NamesShown + _dice++) % names.Count]);
        }

        private void Register()
        {
            LifePresenter presenter = _presenter!;
            ChildNameView view = _view!;
            string result = presenter.RegisterChildName(view.ChildId, _name);
            Sounds.Play(Sound.Stamp);
            Changed?.Invoke();

            // La inscripción firmada, con lo que va a quedar en el diario.
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            RectTransform paper = Pieces.BirthRecord(_body, presenter.Text("ui.nombre_hijo.inscripcion"), _name.Trim(), view.Surnames,
                view.Title + " · " + view.Born, result);
            Moves.StampHit(Pieces.ReceiptStamp(paper, presenter.Text("ui.nombre_hijo.firmado"), false, true));
            Pieces.Button(_body, presenter.Text("ui.nombre_hijo.listo"), ButtonKind.Primary, Close);
        }
    }
}
