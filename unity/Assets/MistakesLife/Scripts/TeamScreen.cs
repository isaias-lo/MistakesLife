#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu pega en páginas (D15-3c, bocetos aprobados por Isaias el 29-11-2026), con las mismas
    /// piezas que el curso de Estudios:
    /// <list type="bullet">
    /// <item><b>Tu equipo:</b> cuántos son en grande, tu jefa arriba con la barra de cómo te ve y
    /// cada colega con su foto carnet y la barra de cariño. Al tocar a alguien se abre su ficha.</item>
    /// <item><b>Agenda del mes:</b> "2 de 4" hechas en grande y cada tarea en una fila con su
    /// plazo y cómo va (la palabra siempre, además del color).</item>
    /// <item><b>Lo que decides:</b> pedir aumento, vacaciones, ascenso o renunciar, cada cosa con
    /// lo que significa debajo. El botón solo pide el momento al núcleo (<c>Session.Request</c>);
    /// la decisión se toma después en el momento, como cualquier otro.</item>
    /// </list>
    /// Abajo de cada página, las puertas a las otras. Todo lo da <see cref="LifePresenter.Team"/>.
    /// </summary>
    public sealed class TeamScreen
    {
        /// <summary>Las páginas de tu pega.</summary>
        public const int TeamPage = 0;
        public const int AgendaPage = 1;
        public const int DecisionsPage = 2;

        /// <summary>Colegas que se ven al abrir el equipo; el resto con "Ver más".</summary>
        private const int MatesShown = 4;
        private const int MatesStep = 5;

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;
        private int _page;
        private int _matesShown = MatesShown;

        public TeamScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se llama después de pedir un momento, para que la vida dibuje su carta.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>La ficha completa de un colega o de tu jefa, en Tu gente.</summary>
        public System.Action<int>? OpenCard { get; set; }

        /// <summary>Abre la app de empleo en el celular: 0 los avisos, 2 tus postulaciones (D15-3g).</summary>
        public System.Action<int>? OpenPortal { get; set; }

        /// <summary>Abre un aviso de la vitrina en la app de empleo (D15-3g).</summary>
        public System.Action<string>? OpenPosting { get; set; }

        /// <summary>Avisos que se ven en la vitrina de tu búsqueda.</summary>
        private const int ShowcasePostings = 3;

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter) => Show(presenter, TeamPage);

        /// <summary>Abre en una página: <see cref="TeamPage"/>, <see cref="AgendaPage"/> o <see cref="DecisionsPage"/>.</summary>
        public void Show(LifePresenter presenter, int page)
        {
            Ensure();
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Open(page);
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
                _photos.Clear();
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu pega", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 48, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        /// <summary>Pasa a una página desde su principio (con la lista otra vez corta).</summary>
        private void Open(int page)
        {
            _page = Mathf.Clamp(page, TeamPage, DecisionsPage);
            _matesShown = MatesShown;
            Draw();
            Sounds.Play(Sound.PageTurn);
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            TeamView? team = presenter.Team();
            _photos.Trim();
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            JobSearchPageView? search = team == null ? presenter.JobSearchPage() : null;
            string title = search != null ? presenter.Text("ui.busqueda.titulo")
                : presenter.Text(_page == AgendaPage ? "ui.pega.agenda" : _page == DecisionsPage ? "ui.pega.decides" : "ui.pega.titulo");
            Pieces.TopBar(_top, title, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            if (team == null)
            {
                if (search != null)
                {
                    DrawSearch(presenter, search);
                }
                else
                {
                    UiFactory.Label(_body, presenter.Text("ui.pega.sin_equipo"), TextSize.Body, Theme.MutedInk);
                }

                return;
            }

            switch (_page)
            {
                case AgendaPage:
                    DrawAgenda(presenter, team);
                    break;
                case DecisionsPage:
                    DrawDecisions(presenter, team);
                    break;
                default:
                    DrawTeam(presenter, team);
                    break;
            }

            DrawDoors(presenter, team);
        }

        /// <summary>
        /// Trabajo cuando no tienes pega (D15-3g, opción B "la vitrina de la app", aprobada por
        /// Isaias el 02-12-2026): cuánto llevas buscando en grande con tus números, una tarjeta de
        /// Vacante o Laburo con tres avisos para ti (cada uno se abre en la app), lo último que pasó
        /// en un recorte, tus postulaciones y lo que puedes pedir (empezar, cambiar cómo buscas).
        /// </summary>
        private void DrawSearch(LifePresenter presenter, JobSearchPageView search)
        {
            if (search.Searching)
            {
                Pieces.BigNumber(_body, presenter.Text("ui.busqueda.llevas").ToUpperInvariant(), search.Weeks, search.Numbers);
                if (search.Method != null)
                {
                    UiFactory.Label(_body, search.Method, TextSize.Note, Theme.MutedInk);
                }
            }
            else
            {
                UiFactory.Label(_body, search.Weeks, TextSize.Title, Theme.Ink, TMPro.FontStyles.Normal, Face.Title);
            }

            JobPortalView? portal = presenter.Phone().HasPhone ? presenter.JobPortal() : null;
            if (portal != null && search.Searching)
            {
                DrawShowcase(presenter, portal);
            }
            else if (portal != null)
            {
                UiFactory.Label(_body, presenter.Text("ui.busqueda.no_buscas_nota", portal.Name), TextSize.Body, Theme.MutedInk);
            }

            if (search.Latest != null)
            {
                Pieces.Clipping(_body, presenter.Text("ui.busqueda.lo_ultimo").ToUpperInvariant() + " · " + search.Latest.DateLabel, search.Latest.Text);
            }

            if (portal != null && portal.Applications.Count > 0)
            {
                Pieces.Row(_body, presenter.Text("ui.busqueda.postulaciones"), portal.Applications.Count + " ›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    OpenPortal?.Invoke(2);
                });
            }

            foreach (ActionView action in search.Actions)
            {
                string eventId = action.EventId;
                Pieces.Row(_body, action.Label, "›", action.Note, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }
        }

        /// <summary>La vitrina: la tarjeta de la app de empleo con los avisos para ti y el botón a todos.</summary>
        private void DrawShowcase(LifePresenter presenter, JobPortalView portal)
        {
            AppBrand brand = Theme.JobPortalBrand(portal.Brand);
            RectTransform card = Pieces.ShadowCard(_body, brand.Card, brand.Border, brand.Shadow, 0, 0);

            RectTransform head = UiFactory.Column(card, "Marca", 28, 0, brand.Header);
            UiFactory.Label(head, presenter.Text("ui.busqueda.para_ti", portal.Where), TextSize.Emphasis, brand.HeaderInk, TMPro.FontStyles.Bold);

            RectTransform list = UiFactory.Column(card, "Avisos", 28, 0);
            // Primero los de tu carrera u oficio, después los que cumples (como "Nuevo para ti" en la app).
            var picks = portal.Postings.Where(p => !p.Applied && !p.Blocked)
                .OrderByDescending(p => p.Yours).ThenByDescending(p => p.Meets)
                .Take(ShowcasePostings).ToList();
            foreach (JobPostingView posting in picks)
            {
                string id = posting.Id;
                Pieces.PostingLine(list, posting.Icon, posting.Title, posting.Company, posting.Salary, brand.Ink, brand.MutedInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    OpenPosting?.Invoke(id);
                });
            }

            UiFactory.MakeButton(card, presenter.Text("ui.busqueda.ver_avisos", portal.Postings.Count, portal.Where), brand.Accent, brand.AccentInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                OpenPortal?.Invoke(0);
            });
        }

        /// <summary>Las puertas a las otras páginas, con lo que hay en cada una.</summary>
        private void DrawDoors(LifePresenter presenter, TeamView team)
        {
            if (_page != TeamPage)
            {
                Door(presenter.Text("ui.pega.titulo"), People(team).ToString(), TeamPage);
            }

            if (_page != AgendaPage && team.Tasks.Count > 0)
            {
                Door(presenter.Text("ui.pega.agenda"), AgendaWord(presenter, team), AgendaPage);
            }

            if (_page != DecisionsPage && (team.Actions.Count > 0 || team.Status != null))
            {
                Door(presenter.Text("ui.pega.decides"), team.Actions.Count > 0 ? team.Actions.Count.ToString() : null, DecisionsPage);
            }
        }

        private void Door(string text, string? value, int page)
        {
            Pieces.Row(_body, text, value == null ? "›" : value + " ›", null, RowTone.Normal, () => Open(page));
        }

        /// <summary>Cuántas personas trabajan contigo: tu jefa y tus colegas.</summary>
        public static int People(TeamView team) => team.Colleagues.Count + (team.Boss != null ? 1 : 0);

        /// <summary>Cómo va la agenda en pocas palabras, para su puerta: "atrasadas: 1", "pendientes: 2" o "al día".</summary>
        public static string AgendaWord(LifePresenter presenter, TeamView team)
        {
            int late = team.Tasks.Count(t => t.Late && !t.Done);
            int pending = team.Tasks.Count(t => !t.Done);
            return late > 0 ? presenter.Text("ui.pega.atrasadas", late)
                : pending > 0 ? presenter.Text("ui.pega.pendientes", pending)
                : presenter.Text("ui.pega.al_dia");
        }

        /// <summary>
        /// Tu equipo: cuántos son, tu jefa con la barra de cómo te ve (si tienes cargo) y cada
        /// colega con su foto carnet y lo unidos que están. Quienes se fueron, al final.
        /// </summary>
        private void DrawTeam(LifePresenter presenter, TeamView team)
        {
            Pieces.BigNumber(_body, presenter.Text("ui.pega.titulo").ToUpperInvariant(), People(team).ToString(), presenter.Text("ui.pega.trabajan_contigo"));
            if (team.Boss != null)
            {
                ClassmateView boss = team.Boss;
                if (team.BossView is int view)
                {
                    // La barra de la jefa es cómo te ve en la pega, con su frase.
                    Pieces.Section(_body, team.BossTitle ?? boss.Bond ?? string.Empty, view.ToString());
                    Person(presenter, boss.Id, boss.Name, (boss.Bond ?? string.Empty) + (team.BossPhrase != null ? " · " + team.BossPhrase : string.Empty), view, false);
                }
                else
                {
                    Person(presenter, boss.Id, boss.Name, boss.Bond ?? string.Empty, boss.Affection, false);
                }
            }

            if (team.Colleagues.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.pega.colegas"), team.Colleagues.Count.ToString());
            }

            int shown = Mathf.Min(_matesShown, team.Colleagues.Count);
            for (int i = 0; i < shown; i++)
            {
                ClassmateView mate = team.Colleagues[i];
                Person(presenter, mate.Id, mate.Name, mate.Bond ?? mate.Memory ?? string.Empty, mate.Affection, false);
            }

            if (shown < team.Colleagues.Count)
            {
                Pieces.Row(_body, presenter.Text("ui.curso.ver_mas"), (team.Colleagues.Count - shown) + " ›", null, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _matesShown += MatesStep;
                    Draw();
                });
            }
            else if (team.Left.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.curso.se_fueron"), team.Left.Count.ToString());
                foreach (ClassmateView mate in team.Left)
                {
                    Person(presenter, mate.Id, mate.Name, mate.Bond ?? string.Empty, mate.Affection, true);
                }
            }
        }

        /// <summary>Una persona de tu pega: su foto carnet, su nombre, qué es y su barra (0 a 100). Se toca para abrir su ficha.</summary>
        private void Person(LifePresenter presenter, int id, string name, string line, int value, bool gone)
        {
            LifeBarLevel level = LifeBarView.LevelOf(value);
            RowTone tone = level == LifeBarLevel.Good ? RowTone.Good : level == LifeBarLevel.Low ? RowTone.Bad : RowTone.Normal;
            Pieces.PersonRow(_body, _photos.Of(presenter, id), gone, name, line, Mathf.Clamp01(value / 100f), tone,
                OpenCard == null ? (UnityEngine.Events.UnityAction?)null : () =>
                {
                    Sounds.Play(Sound.PhotoClick);
                    OpenCard?.Invoke(id);
                });
        }

        /// <summary>
        /// La agenda del mes: cuántas hechas en grande y cada tarea en una fila con su plazo y cómo
        /// va. Lo hecho, apagado; lo atrasado, en rojo; la que viene, con la raya amarilla de lo tuyo.
        /// </summary>
        private void DrawAgenda(LifePresenter presenter, TeamView team)
        {
            if (team.Tasks.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.pega.sin_tareas"), TextSize.Body, Theme.MutedInk);
                return;
            }

            int done = team.Tasks.Count(t => t.Done);
            int late = team.Tasks.Count(t => t.Late && !t.Done);
            Pieces.BigNumber(_body, presenter.Text("ui.tarea.titulo").ToUpperInvariant(), presenter.Text("ui.pega.agenda_de", done, team.Tasks.Count),
                late > 0 ? presenter.Text("ui.pega.agenda_hechas_atrasadas", late) : presenter.Text("ui.pega.agenda_hechas"),
                late > 0 ? RowTone.Bad : RowTone.Normal);
            bool marked = false;
            foreach (WorkTaskView task in team.Tasks)
            {
                RowTone tone = task.Late && !task.Done ? RowTone.Bad : RowTone.Normal;
                RectTransform row = Pieces.Row(_body, task.Text, task.Due, task.State, tone);
                if (task.Done)
                {
                    Pieces.Dim(row);
                }
                else if (!marked && !task.Late)
                {
                    // La que viene: la primera pendiente que no está atrasada.
                    Pieces.MarkYours(row);
                    marked = true;
                }
            }
        }

        /// <summary>Lo que decides tú en la pega: cómo va tu contrato (vacaciones, renuncia) y cada cosa que puedes pedir con lo que significa.</summary>
        private void DrawDecisions(LifePresenter presenter, TeamView team)
        {
            if (team.Status != null)
            {
                Pieces.Clipping(_body, presenter.Text("ui.pega.tu_contrato").ToUpperInvariant(), team.Status);
            }

            if (team.Actions.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.pega.nada_que_decidir"), TextSize.Body, Theme.MutedInk);
                return;
            }

            Pieces.Section(_body, presenter.Text("ui.pega.decides"), presenter.FreeTime()?.Label);
            foreach (ActionView action in team.Actions)
            {
                string eventId = action.EventId;
                Pieces.Row(_body, action.Label, "›", action.Note, RowTone.Normal, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Changed?.Invoke();
                    }
                });
            }
        }
    }
}
