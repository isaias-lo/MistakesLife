#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Lo que se abre desde Trabajo: el mapa de tu equipo por jerarquía (D16c, parte 3, boceto B aprobado por Isaias el
    /// 27-12-2026), con tu jefa arriba, tú al medio y lo que puedes pedir abajo; tu pega si trabajas por tu cuenta (sin
    /// equipo); y tu búsqueda, si no tienes pega. Todo lo dan <see cref="LifePresenter.WorkHome"/> y
    /// <see cref="LifePresenter.JobSearchPage"/>.
    /// </summary>
    public sealed class TeamScreen
    {
        /// <summary>Casillas por fila en el mapa del equipo.</summary>
        private const int BoxesPerRow = 3;

        private readonly Transform _parent;
        private readonly PeoplePhotos _photos;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;

        public TeamScreen(Transform parent)
        {
            _parent = parent;
            _photos = new PeoplePhotos(parent);
        }

        /// <summary>Se llama después de pedir un momento, para que la vida dibuje su carta.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>La ventanita de un colega o de tu jefa, la misma de Tu gente.</summary>
        public System.Action<int>? OpenPerson { get; set; }

        /// <summary>La ventanita de tu empresa.</summary>
        public System.Action? OpenCompany { get; set; }

        /// <summary>Abre la app de empleo en el celular: 0 los avisos, 2 tus postulaciones (D15-3g).</summary>
        public System.Action<int>? OpenPortal { get; set; }

        /// <summary>Abre un aviso de la vitrina en la app de empleo (D15-3g).</summary>
        public System.Action<string>? OpenPosting { get; set; }

        /// <summary>Avisos que se ven en la vitrina de tu búsqueda.</summary>
        private const int ShowcasePostings = 3;

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
            Sounds.Play(Sound.PageTurn);
        }

        /// <summary>Vuelve a dibujarla si está abierta (después de hacer algo).</summary>
        public void Redraw()
        {
            if (IsOpen && _presenter != null)
            {
                Draw();
            }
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
            _body = UiFactory.ScrollColumn(_layer, "Hojas", 38, 26);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            WorkHomeView? work = presenter.WorkHome();
            _photos.Trim();
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            JobSearchPageView? search = work == null ? presenter.JobSearchPage() : null;
            Pieces.SoftTop(_top, search != null ? presenter.Text("ui.busqueda.titulo") : work?.Team != null ? presenter.Text("ui.trabajo.equipo") : presenter.Text("ui.lugar.titulo.pega"), () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            if (search != null)
            {
                DrawSearch(presenter, search);
            }
            else if (work != null)
            {
                DrawPeople(presenter, work);
            }
        }

        /// <summary>El mapa del equipo (o tu empresa, si trabajas por tu cuenta) y lo que puedes pedir.</summary>
        private void DrawPeople(LifePresenter presenter, WorkHomeView work)
        {
            if (work.Team != null)
            {
                DrawMap(presenter, work.Team, work.Role);
            }
            else
            {
                Pieces.CompanyRow(_body, work.Icon, work.Company, work.Role, presenter.Text("ui.trabajo.ver_empresa"), () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    OpenCompany?.Invoke();
                });
                UiFactory.Label(_body, presenter.Text("ui.trabajo.sin_equipo"), TextSize.Body, Theme.MutedInk);
                if (work.Task != null)
                {
                    PlaceScreen.DrawTask(_body, presenter, work, _photos, () =>
                    {
                        Sounds.Play(Sound.PencilTap);
                        if (presenter.Session.StartWorkTask())
                        {
                            Leave();
                        }
                    });
                }
            }

            if (presenter.WorkCompany() is WorkCompanyView company)
            {
                CompanySheet.Asks(_body, presenter, company, Leave);
            }
        }

        private void Leave()
        {
            Close();
            Changed?.Invoke();
        }

        /// <summary>Tu jefa arriba, la rama que baja y las casillas de a tres, contigo al medio de la primera fila.</summary>
        private void DrawMap(LifePresenter presenter, TeamView team, string role)
        {
            RectTransform map = Pieces.SoftCard(_body, "Mapa del equipo", 22);
            if (team.Boss != null)
            {
                ClassmateView boss = team.Boss;
                RectTransform top = Pieces.Line(map, "Jefatura");
                Pieces.TeamGap(top);
                string note = (boss.Bond ?? string.Empty) + (team.BossView is int view ? " · " + presenter.Text("ui.trabajo.te_ve_en", view) : string.Empty);
                RectTransform box = Pieces.TeamBox(top, _photos.Of(presenter, boss.Id), boss.Name, note, false, () => Touch(boss.Id));
                box.GetComponent<LayoutElement>().flexibleWidth = 2.4f;
                Pieces.TeamGap(top);
                Pieces.TeamBranch(map);
            }

            // Cada casilla: una persona del equipo, o tú (null).
            List<ClassmateView?> boxes = team.Colleagues.Select(c => (ClassmateView?)c).ToList();
            boxes.Insert(Mathf.Min(1, boxes.Count), null);
            for (int first = 0; first < boxes.Count; first += BoxesPerRow)
            {
                RectTransform row = Pieces.Line(map, "Fila del equipo");
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 18;
                layout.childForceExpandHeight = true;
                for (int i = first; i < first + BoxesPerRow; i++)
                {
                    if (i >= boxes.Count)
                    {
                        Pieces.TeamGap(row);
                    }
                    else if (boxes[i] is ClassmateView mate)
                    {
                        Pieces.TeamBox(row, _photos.Of(presenter, mate.Id), mate.Name.Split(' ')[0], mate.Feeling ?? mate.Bond ?? presenter.Text("ui.trabajo.colega"), false, () => Touch(mate.Id), PlaceScreen.FeelingInk(mate));
                    }
                    else
                    {
                        Pieces.TeamBox(row, _photos.Of(presenter, presenter.Session.World.Player.Id), presenter.Text("ui.trabajo.tu"), role.Split('·')[0].Trim(), true, null);
                    }
                }
            }

            if (team.Left.Count > 0)
            {
                UiFactory.Label(map, presenter.Text("ui.curso.se_fueron") + ": " + string.Join(", ", team.Left.Select(p => p.Name)), TextSize.Note, Theme.MutedInk);
            }
        }

        private void Touch(int personId)
        {
            Sounds.Play(Sound.PhotoClick);
            OpenPerson?.Invoke(personId);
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
                Pieces.AskRow(_body, action.Label, action.Note ?? string.Empty, true, false, action.Icon, () =>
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
    }
}
