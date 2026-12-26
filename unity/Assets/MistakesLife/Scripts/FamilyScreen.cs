#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu familia (familias F4b, bocetos 1, 2, 3 y 6 aprobados por Isaias el 21-12-2026, con las ideas 28, 29, 31 y 32).
    /// Se abre desde Tu gente. Cuatro páginas:
    /// <list type="bullet">
    /// <item>Portada: la foto 3D de quienes viven contigo en el living, con "Hoy" y "Hace N años" (idea 31); con quién
    /// vives; el árbol por generaciones con la cara de cada uno, la raya llena de la sangre o la punteada de la familia
    /// que llega (ideas 1 y 29); lo que puedes hacer este mes con tu familia (idea 28) y las puertas a tu ficha, el
    /// álbum y la carpeta del caso.</item>
    /// <item>Tu ficha del Registro Civil (boceto 2): el certificado con su timbre y cómo naciste, con las caras.</item>
    /// <item>El álbum (boceto 3): las fotos de los años en que tu casa cambió, con quién llegó, quién ya no sale y lo que
    /// pasó entremedio.</item>
    /// <item>La carpeta del caso (boceto 6), solo si tus papás se separaron: cuidado personal, relación directa y pensión
    /// de alimentos, cada papel con su timbre.</item>
    /// </list>
    /// Solo dibuja lo que da el núcleo (LifePresenter.FamilyTree, FamilyAlbum, FamilyThisMonth, BirthCertificate y
    /// FamilyCase).
    /// </summary>
    public sealed class FamilyScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private PeoplePhotos? _faces;
        private FamilyPhotos? _photos;
        private RoomAidPhotos? _roomPhotos;
        private LifePresenter? _presenter;
        private System.Action _onBack = () => { };
        private System.Action<int> _openPerson = _ => { };
        private System.Action _changed = () => { };

        /// <summary>Si la foto de la portada muestra la de hace unos años (idea 31) en vez de la de hoy.</summary>
        private bool _then;

        public FamilyScreen(Transform parent)
        {
            _parent = parent;
        }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>
        /// Abre la portada. <paramref name="onBack"/> vuelve a Tu gente, <paramref name="openPerson"/> abre la ficha de
        /// alguien del árbol y <paramref name="changed"/> avisa que hiciste algo (para dibujar de nuevo tu vida).
        /// </summary>
        public void Show(LifePresenter presenter, System.Action onBack, System.Action<int> openPerson, System.Action changed)
        {
            _presenter = presenter;
            _onBack = onBack;
            _openPerson = openPerson;
            _changed = changed;
            _then = false;
            DrawHome(null);
        }

        public void Close()
        {
            if (_layer != null && _layer.gameObject.activeSelf)
            {
                _layer.gameObject.SetActive(false);
                _faces?.Clear();
                _photos?.Clear();
            }
        }

        /// <summary>Para las capturas: "inicio", "hace" (la foto de hace unos años), "mes", "ficha", "album", "caso" o "pieza".</summary>
        public void ShowPageForCapture(string page)
        {
            switch (page)
            {
                case "hace":
                    _then = true;
                    DrawHome(null);
                    break;
                case "mes":
                    ScrollToTextForCapture(_presenter!.Text("ui.familia.mes"));
                    break;
                case "ficha": DrawCertificate(); break;
                case "album": DrawAlbum(); break;
                case "caso": DrawCase(); break;
                case "pieza": DrawRoom(null); break;
            }
        }

        private PeoplePhotos Faces => _faces ??= new PeoplePhotos(_parent);

        private FamilyPhotos Photos => _photos ??= new FamilyPhotos(_parent);

        /// <summary>La foto de tu pieza: la misma pieza chica de las fotos de la invalidez, con tu cama de una plaza.</summary>
        private RoomAidPhotos RoomPhotos => _roomPhotos ??= new RoomAidPhotos(_parent);

        /// <summary>Alto de la foto de tu pieza (la foto es de 800 x 500).</summary>
        private const int RoomPhotoHeight = 500;

        // ─── Portada ───

        private void DrawHome(ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            StartPage(presenter.Text("ui.familia.titulo"), () =>
            {
                Close();
                _onBack();
            });

            FamilyTreeView tree = presenter.FamilyTree();
            FamilyAlbumView album = presenter.FamilyAlbum();

            // La foto del living: la de hoy, o la de hace unos años (idea 31).
            FamilyPhotoView? today = album.Photos.Count > 0 ? album.Photos[album.Photos.Count - 1] : null;
            FamilyPhotoView? shown = _then && album.Flashback != null ? album.Flashback : today;
            if (shown != null)
            {
                Pieces.CaptionPhoto(_body, Photos.Get(shown), shown.Caption, Pieces.FamilyPhotoHeight);
                if (album.Flashback != null)
                {
                    var labels = new List<string> { presenter.Text("ui.familia.foto.hoy"), presenter.Text("ui.familia.foto.hace", album.FlashbackYears) };
                    Pieces.Tabs(_body, labels, _then ? 1 : 0, picked =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _then = picked == 1;
                        DrawHome(null);
                    });
                }
            }

            UiFactory.Label(_body, tree.LivingWith, TextSize.Emphasis, Theme.Ink, TMPro.FontStyles.Bold);

            // El árbol, de los abuelos a tus hijos (ideas 1 y 29).
            Pieces.Section(_body, presenter.Text("ui.familia.arbol"));
            Pieces.FamilyLegend(_body, presenter.Text("ui.familia.leyenda.sangre"), presenter.Text("ui.familia.leyenda.llego"));
            Generation(presenter, "ui.familia.gen.abuelos", tree.Grandparents);
            Generation(presenter, "ui.familia.gen.papas", tree.Parents);
            Generation(presenter, "ui.familia.gen.tuyos", tree.Yours);
            Generation(presenter, "ui.familia.gen.hijos", tree.Children);

            // Tu pieza (boceto 5): solo si la compartes con un hermano.
            if (presenter.FamilyRoom() is SharedRoomView room)
            {
                Pieces.Door(_body, presenter.Text("ui.familia.pieza.puerta"), room.SharedWith, false, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    DrawRoom(null);
                });
            }

            // Lo que puedes hacer este mes con tu familia (idea 28): lo mismo que en la ficha de cada uno.
            IReadOnlyList<DoableActionView> month = presenter.FamilyThisMonth();
            Pieces.Section(_body, presenter.Text("ui.familia.mes"), presenter.FreeTime()?.Label);
            Result(result);

            if (month.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.familia.mes.nada"), TextSize.Body, Theme.MutedInk);
            }

            Actions(presenter, month, done =>
            {
                DrawHome(done);
                ScrollToTextForCapture(presenter.Text("ui.familia.mes"));
            });

            // Tus papeles de familia.
            Pieces.Section(_body, presenter.Text("ui.familia.papeles"));
            BirthCertificateView certificate = presenter.BirthCertificate();
            Pieces.Door(_body, certificate.Title, certificate.Registry + " · " + certificate.Inscription, false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                DrawCertificate();
            });
            Pieces.Door(_body, presenter.Text("ui.familia.album.titulo"), presenter.Text("ui.familia.album.cuantas", album.Photos.Count), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                DrawAlbum();
            });
            if (presenter.FamilyCase() is FamilyCaseView familyCase)
            {
                bool bad = familyCase.Papers.Any(p => p.Bad);
                Pieces.Door(_body, presenter.Text("ui.familia.caso.titulo"), familyCase.Court + " · " + familyCase.CaseNumber, bad, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    DrawCase();
                });
            }

            Done();
        }

        /// <summary>Las filas de lo que puedes hacer este mes; al tocar una se hace y se vuelve a dibujar la página.</summary>
        private void Actions(LifePresenter presenter, IReadOnlyList<DoableActionView> actions, System.Action<ActionResultView> redraw)
        {
            foreach (DoableActionView action in actions)
            {
                string id = action.Id;
                int? personId = action.PersonId;
                Pieces.ActionRow(_body, action.Title, action.Cost, action.Why, action.Gives.Select(g => (g.Label, g.IsGood)), action.CanAfford, () =>
                {
                    ActionResultView done = presenter.DoAction(id, personId);
                    Sounds.Play(Sound.PencilTap);
                    _changed();
                    redraw(done);
                }, action.FreeTimeCost);
            }
        }

        /// <summary>Lo que pasó con lo que hiciste recién: el recorte y sus cambios.</summary>
        private void Result(ActionResultView? result)
        {
            if (result == null)
            {
                return;
            }

            Pieces.Clipping(_body, result.DateLabel, result.Text);
            if (result.Changes.Count > 0)
            {
                Pieces.Changes(_body, result.Changes.Select(c => (c.Label, c.IsGood)));
            }
        }

        // ─── Tu pieza (boceto 5) ───

        /// <summary>
        /// La pieza que compartes con tus hermanos: la foto en 3D con el camarote (tu cama abajo, la de tu hermano
        /// arriba), quiénes duermen ahí con su punto, la casa con sus dormitorios de verdad y lo que pueden hacer este mes.
        /// </summary>
        private void DrawRoom(ActionResultView? result)
        {
            LifePresenter presenter = _presenter!;
            SharedRoomView? room = presenter.FamilyRoom();
            if (room == null)
            {
                DrawHome(null);
                return;
            }

            StartPage(presenter.Text("ui.familia.pieza.titulo"), () => DrawHome(null));
            Pieces.CaptionPhoto(_body, RoomPhotos.Get(new[] { "escena.casa.camarote" }, "mueble.cama", withTable: false), room.SharedWith, RoomPhotoHeight);
            UiFactory.Label(_body, room.Home, TextSize.Body, Theme.MutedInk);

            // Quién duerme dónde: tú abajo, tu hermano mayor arriba, como en el boceto.
            RectTransform row = Pieces.SideRow(_body, 560, 8);
            int you = presenter.FamilyTree().Yours.First(n => n.IsYou).PersonId;
            Pieces.FamilyNode(row, Faces.Of(presenter, you), false, presenter.Text("ui.familia.pieza.tu"), string.Empty,
                presenter.Text("ui.familia.pieza.abajo"), true, null, true, null);
            int order = 1;
            foreach (FamilyNodeView node in room.Roommates)
            {
                int id = node.PersonId;
                string bed = presenter.Text(order == 1 ? "ui.familia.pieza.arriba" : "ui.familia.pieza.tambien");
                RectTransform card = Pieces.FamilyNode(row, Faces.Of(presenter, id), false, node.Name, node.Relation,
                    bed, node.Blood, null, false, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        Close();
                        _openPerson(id);
                    }, node.Stage, node.StageKey);
                Moves.FadeIn(card.gameObject, 0.3f, 0.05f * order++);
            }

            Pieces.Section(_body, presenter.Text("ui.familia.pieza.mes"), presenter.FreeTime()?.Label);
            Result(result);
            if (room.Actions.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.familia.mes.nada"), TextSize.Body, Theme.MutedInk);
            }

            Actions(presenter, room.Actions, DrawRoom);
            UiFactory.Label(_body, room.OwnRoom, TextSize.Note, Theme.FadedInk);
            Done();
        }

        /// <summary>Una generación del árbol: su nombre y sus caras en una fila que se desliza.</summary>
        private void Generation(LifePresenter presenter, string titleKey, IReadOnlyList<FamilyNodeView> people)
        {
            if (people.Count == 0)
            {
                return;
            }

            UiFactory.Label(_body, presenter.Text(titleKey).ToUpperInvariant(), TextSize.Note, Theme.FadedInk, TMPro.FontStyles.Bold, Face.Mono);
            RectTransform row = Pieces.SideRow(_body, 560, 8);
            string atHome = presenter.Text("ui.familia.en_casa");
            int order = 0;
            foreach (FamilyNodeView node in people)
            {
                int id = node.PersonId;
                bool you = node.IsYou;
                RectTransform card = Pieces.FamilyNode(row, Faces.Of(presenter, id), !node.IsAlive, node.Name, node.Relation, node.Note, node.Blood,
                    node.LivesWithYou && !you && node.IsAlive ? atHome : null, you, you ? (UnityEngine.Events.UnityAction?)null : () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        Close();
                        _openPerson(id);
                    }, node.Stage, node.StageKey);
                Moves.FadeIn(card.gameObject, 0.3f, 0.05f * order++);
            }
        }

        // ─── Tu ficha del Registro Civil ───

        private void DrawCertificate()
        {
            LifePresenter presenter = _presenter!;
            BirthCertificateView view = presenter.BirthCertificate();
            StartPage(presenter.Text("ui.familia.ficha.pantalla"), () => DrawHome(null));

            RectTransform paper = Pieces.ShadowCard(_body, Theme.Paper, Theme.PaperRule, Theme.PaperBehind, 36, 12);
            UiFactory.Label(paper, view.Registry.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, TMPro.FontStyles.Bold, Face.Mono);
            UiFactory.Label(paper, view.Title, TextSize.Title, Theme.PaperInk, TMPro.FontStyles.Normal, Face.Title);
            var lines = new List<(string, string)>
            {
                (presenter.Text("ui.familia.ficha.nombre"), view.Name),
                (presenter.Text("ui.familia.ficha.nacio"), view.Born),
            };
            if (view.Circumscription.Length > 0)
            {
                lines.Add((presenter.Text("ui.familia.ficha.circunscripcion"), view.Circumscription));
            }

            lines.Add((presenter.Text("ui.familia.ficha.numero"), view.Inscription));
            if (view.Mother != null)
            {
                lines.Add((view.Mother.Relation, view.Mother.Name));
            }

            if (view.Father != null)
            {
                lines.Add((view.Father.Relation, view.Father.Name));
            }

            Pieces.Rule(paper);
            Pieces.PaperFile(paper, lines);
            // El timbre abajo a la derecha, en un espacio propio bajo los datos: no tapa ninguna letra.
            StampRoom(paper);
            RectTransform stamp = Pieces.Stamp(paper, presenter.Text("ui.familia.ficha.timbre"), new Vector2(1f, 0f), new Vector2(-30f, 24f));
            Moves.StampHit(stamp, 0.35f);

            // Cómo naciste (idea 2): con quién llegaste a la casa, con sus caras.
            Pieces.Section(_body, presenter.Text("ui.familia.ficha.como"));
            UiFactory.Label(_body, view.AtBirth, TextSize.Body, Theme.Ink);
            if (view.AtBirthPeopleIds.Count > 0)
            {
                RectTransform row = Pieces.SideRow(_body, 300, 16);
                foreach (int id in view.AtBirthPeopleIds)
                {
                    RectTransform person = Pieces.Stack(row, "Quién estaba", 6);
                    person.gameObject.AddComponent<LayoutElement>().preferredWidth = 150;
                    Pieces.Carnet(person, Faces.Of(presenter, id), 150);
                    if (presenter.PersonCard(id) is PersonCardView card)
                    {
                        UiFactory.Label(person, card.Person.Name.Split(' ')[0], TextSize.Note, Theme.MutedInk);
                    }
                }
            }

            Pieces.Row(_body, presenter.Text("ui.familia.ficha.copia_titulo"), view.CopyCost, presenter.Text("ui.familia.ficha.copia_nota"), RowTone.Normal, null);
            Done();
        }

        // ─── El álbum ───

        private void DrawAlbum()
        {
            LifePresenter presenter = _presenter!;
            FamilyAlbumView album = presenter.FamilyAlbum();
            StartPage(presenter.Text("ui.familia.album.titulo"), () => DrawHome(null));
            if (album.Photos.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.familia.album.vacio"), TextSize.Body, Theme.MutedInk);
                Done();
                return;
            }

            string arrived = presenter.Text("ui.familia.album.llego");
            string left = presenter.Text("ui.familia.album.ya_no");
            int order = 0;

            // Del más nuevo al más viejo, como un álbum que se hojea hacia atrás.
            foreach (FamilyPhotoView photo in album.Photos.Reverse())
            {
                RectTransform print = Pieces.FamilyAlbumPhoto(_body, Photos.Get(photo), photo.Caption,
                    photo.Changes.Select(c => (c.Name, c.Why, c.Arrived)).ToList(), arrived, left);
                Moves.FadeIn(print.gameObject, 0.3f, 0.08f * order++);

                // Debajo, lo que pasó antes de esta foto (desde la anterior), también del más nuevo al más viejo.
                foreach (FamilyMomentView moment in photo.Between.Reverse())
                {
                    Pieces.Clipping(_body, presenter.Text("ui.familia.album.a_los", moment.Age), moment.Text);
                }
            }

            Done();
        }

        // ─── La carpeta del caso ───

        private void DrawCase()
        {
            LifePresenter presenter = _presenter!;
            FamilyCaseView? view = presenter.FamilyCase();
            if (view == null)
            {
                DrawHome(null);
                return;
            }

            StartPage(presenter.Text("ui.familia.caso.titulo"), () => DrawHome(null));
            Pieces.FolderCover(_body, view.Court, presenter.Text("ui.familia.caso.titulo"), view.CaseNumber);

            // Quiénes son las partes, con su cara.
            RectTransform parties = Pieces.SideRow(_body, 300, 24);
            foreach (int? id in new[] { view.MotherId, view.FatherId })
            {
                if (id is int person)
                {
                    RectTransform column = Pieces.Stack(parties, "Parte", 6);
                    column.gameObject.AddComponent<LayoutElement>().preferredWidth = 170;
                    Pieces.Carnet(column, Faces.Of(presenter, person), 150);
                    if (presenter.PersonCard(person) is PersonCardView card)
                    {
                        UiFactory.Label(column, card.Person.Name, TextSize.Note, Theme.Ink, TMPro.FontStyles.Bold);
                    }
                }
            }

            int order = 0;
            foreach (FamilyCasePaperView paper in view.Papers)
            {
                RectTransform sheet = Pieces.ShadowCard(_body, Theme.Paper, Theme.PaperRule, Theme.PaperBehind, 32, 10);
                UiFactory.Label(sheet, paper.Title.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, TMPro.FontStyles.Bold, Face.Mono);
                UiFactory.Label(sheet, paper.Text, TextSize.Body, Theme.PaperInk);
                // El timbre dice la palabra ("No llegó · a los 11"): el rojo nunca va solo.
                Color ink = paper.Bad ? Theme.Bad : Theme.Good;
                StampRoom(sheet);
                RectTransform stamp = Pieces.Stamp(sheet, paper.Stamp, new Vector2(1f, 0f), new Vector2(-24f, 20f), ink, Theme.StampBack, Face.Mono);
                Moves.StampHit(stamp, 0.35f + (0.15f * order++));
            }

            Done();
        }

        // ─── Piezas de la pantalla ───

        /// <summary>El espacio vacío al pie de un papel donde cae su timbre.</summary>
        private static void StampRoom(Transform paper)
        {
            RectTransform room = UiFactory.Child(paper, "Lugar del timbre");
            room.gameObject.AddComponent<LayoutElement>().minHeight = 96;
        }

        /// <summary>Para las capturas: baja hasta un texto (el título de una parte).</summary>
        private void ScrollToTextForCapture(string text)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            ScrollRect? scroll = _body.GetComponentInParent<ScrollRect>();
            TMPro.TMP_Text? label = _body.GetComponentsInChildren<TMPro.TMP_Text>()
                .FirstOrDefault(t => string.Equals(t.text, text, System.StringComparison.OrdinalIgnoreCase));
            if (scroll == null || label == null || scroll.viewport == null)
            {
                return;
            }

            scroll.StopMovement();
            float top = -_body.InverseTransformPoint(label.rectTransform.position).y - label.rectTransform.rect.height;
            float room = Mathf.Max(0f, _body.rect.height - scroll.viewport.rect.height);
            _body.anchoredPosition = new Vector2(_body.anchoredPosition.x, Mathf.Clamp(top - 40f, 0f, room));
        }

        private void StartPage(string title, System.Action back)
        {
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            UiFactory.Clear(_top);
            Pieces.TopBar(_top, title, () =>
            {
                Sounds.Play(Sound.PageTurn);
                back();
            });
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        private void Done()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            if (_body.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu familia", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Tu familia", 48, 22);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }
    }
}
