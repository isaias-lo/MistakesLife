#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La barra de abajo y sus dos ventanitas, Tiempo libre y Ciudad (D16c-B2, tercera vuelta de bocetos aprobada por
    /// Isaias el 27-12-2026). Qué botones hay hoy, qué se puede hacer y qué cuesta lo dice el núcleo
    /// (<see cref="LifePresenter.BottomBar"/>, <see cref="LifePresenter.Leisure"/>, <see cref="LifePresenter.City"/>).
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>Cuántos cuadros por fila en Tiempo libre y en Ciudad.</summary>
        private const int LeisureColumns = 4;
        private const int CityColumns = 2;

        private RectTransform? _barSheet;

        /// <summary>El grupo de Tiempo libre que miraste la última vez.</summary>
        private string _leisureGroup = string.Empty;

        /// <summary>Dibuja los botones de hoy. Sin una vida en curso, la barra queda vacía.</summary>
        private void DrawGroups(LifePresenter presenter)
        {
            UiFactory.Clear(_groups);
            if (presenter.Phase != LifePhase.Living)
            {
                return;
            }

            foreach (BarButtonView button in presenter.BottomBar())
            {
                switch (button.Id)
                {
                    case BarButtonView.People:
                        Group(Icons.People, button, () => OpenGroup(presenter, "gente"), Sound.PhotoClick, _openGroup == "gente");
                        break;
                    case BarButtonView.Daily:
                        DailyButtonView daily = presenter.DailyButton();
                        Group(daily.Kind == DailyButtonView.Work ? Icons.Work : Icons.Studies, button, () => OpenDaily(presenter, daily), Sound.PageTurn,
                            (_openGroup == "estudios" || _openGroup == "trabajo") && (daily.Group == _openGroup || daily.Other != null));
                        break;
                    case BarButtonView.Health:
                        Group(Icons.Health, button, () => _health.Show(presenter), Sound.PageTurn);
                        break;
                    case BarButtonView.FreeTime:
                        Group(Icons.FreeTime, button, () => OpenLeisure(), Sound.PencilTap);
                        break;
                    case BarButtonView.Money:
                        Group(Icons.Money, button, () => _money.Show(presenter, barRoom: GroupBarHeight), Sound.Register, _openGroup == "dinero");
                        break;
                    case BarButtonView.City:
                        Group(Icons.City, button, OpenCity, Sound.PageTurn);
                        break;
                }
            }
        }

        /// <summary>Un botón de la barra: su dibujo, su nombre y, si algo te espera ahí, el punto rojo. El del tiempo libre es el círculo con su número.</summary>
        private void Group(string icon, BarButtonView view, UnityEngine.Events.UnityAction open, Sound sound, bool selected = false)
        {
            RectTransform item = UiFactory.Column(_groups, view.Label, 0, view.Count.HasValue ? 2 : 10);
            // Todos del mismo ancho, repartidos en toda la barra.
            LayoutElement width = item.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0;
            width.flexibleWidth = 1;
            VerticalLayoutGroup layout = item.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = view.Count.HasValue ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            // Una imagen transparente para que se pueda tocar todo el botón, no solo el dibujo.
            Image hit = item.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            if (_guide?.BarId == view.Id && !view.Count.HasValue)
            {
                Pieces.GuideFrame(item);
            }

            button.onClick.AddListener(() =>
            {
                Sounds.Play(sound);
                // Tocar cualquier botón cierra el globo; solo el que te mostraron lo da por visto.
                CloseGuideLayer(ref _guideLayer);
                _people.Close();
                _money.Close();
                open();
            });
            if (selected)
            {
                // El grupo en que estás: relleno Pacífico y letra clara, además de quedar abierto arriba.
                RectTransform mark = UiFactory.Child(item, "Estás aquí");
                mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(mark);
                mark.offsetMin = new Vector2(6f, -14f);
                mark.offsetMax = new Vector2(-6f, 14f);
                Pieces.Soft(mark.gameObject, Theme.BarSelected, 40f).raycastTarget = false;
            }

            Color color = selected ? Theme.BarSelectedInk : Theme.Ink;
            if (view.Count is int left)
            {
                Pieces.BarClock(item, left, _openGroup != null);
            }
            else
            {
                Image drawing = Icons.Place(item, icon, 72f, color);
                if (view.Waiting)
                {
                    Pieces.WaitingMark(drawing.rectTransform, 0);
                }
            }

            TextMeshProUGUI name = UiFactory.Label(item, view.Label, TextSize.Note, view.Count.HasValue ? Theme.FreeTime : color, view.Count.HasValue ? FontStyles.Bold : FontStyles.Normal);
            name.alignment = TextAlignmentOptions.Center;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.rectTransform.sizeDelta = new Vector2(210f, 44f);
        }

        // ─── Tiempo libre ───

        /// <summary>
        /// Tiempo libre: cuánto te queda, planes con tu gente y, por grupos, todo lo que puedes hacer hoy. Para elegir
        /// basta el ícono; el lugar en 3D sale al decidir con quién vas.
        /// </summary>
        private void OpenLeisure(string? group = null)
        {
            LifePresenter presenter = _presenter!;
            LeisureView? view = presenter.Leisure();
            if (view == null)
            {
                return;
            }

            bool fresh = _barSheet == null;
            // Si alguien te mostró este botón, su plan va primero.
            LeisurePlanView? invited = _guide?.BarId == BarButtonView.FreeTime ? GuideDone()?.Plan : null;
            RectTransform body = NewBarSheet("Tiempo libre");
            RectTransform head = SheetHead(body, presenter.Text("ui.ocio.titulo"), view.FreeTime.Label);
            Button clock = Pieces.ClockDisc(head, view.FreeTime.Left, 116f).gameObject.AddComponent<Button>();
            clock.transition = Selectable.Transition.None;
            clock.GetComponent<Image>().raycastTarget = true;
            clock.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseBarSheet();
                _freeTimeScreen.Show(presenter);
            });
            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, CloseBarSheet);

            foreach (LeisurePlanView plan in invited == null ? view.Plans : new[] { invited })
            {
                LeisurePlanView chosen = plan;
                Pieces.PlanCard(body, _people.FaceOf(presenter, plan.PersonId), plan, () => GoTo(chosen.Activity, chosen.PersonId));
            }

            if (view.Groups.Count == 0)
            {
                UiFactory.Label(body, presenter.Text("ui.ocio.nada"), TextSize.Body, Theme.MutedInk);
            }
            else
            {
                int at = 0;
                for (int i = 0; i < view.Groups.Count; i++)
                {
                    if (view.Groups[i].Id == (group ?? _leisureGroup))
                    {
                        at = i;
                    }
                }

                _leisureGroup = view.Groups[at].Id;
                Pieces.Tabs(body, view.Groups.Select(g => g.Label).ToList(), at, picked =>
                {
                    Sounds.Play(Sound.PencilTap);
                    OpenLeisure(view.Groups[picked].Id);
                });
                Tiles(body, view.Groups[at].Activities, LeisureColumns, (row, activity) => Pieces.LeisureTile(row, activity, () => GoTo(activity, null)));
            }

            if (fresh)
            {
                Moves.FadeIn(_barSheet!.gameObject, 0.18f);
            }
        }

        /// <summary>Lo que se abre al elegir una actividad: con quién vas (si es un lugar) o su confirmación (en la casa).</summary>
        private void GoTo(LeisureActivityView activity, int? guest)
        {
            LifePresenter presenter = _presenter!;
            Sounds.Play(Sound.PencilTap);
            if (activity.Outing != null)
            {
                CloseBarSheet();
                _people.ShowOuting(presenter, activity.Outing, guest);
                return;
            }

            RectTransform body = NewBarSheet(activity.Label);
            RectTransform head = SheetHead(body, activity.Title, activity.Why);
            Pieces.EmojiIcon(head, activity.Icon, 116f);
            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, CloseBarSheet);
            Pieces.EffectChips(body, activity.Gives.Select(g => (g.Label, g.IsGood)), SheetChipsWidth);
            if (activity.Blocked != null)
            {
                UiFactory.Label(body, activity.Blocked, TextSize.Body, Theme.Bad, FontStyles.Bold);
            }
            else
            {
                Pieces.SoftButton(body, presenter.Text("ui.ocio.hacerlo"), true, () => DoAtHome(activity), activity.FreeTimeCost, activity.Price);
            }

            Pieces.SoftButton(body, presenter.Text("ui.ocio.volver"), false, () => OpenLeisure());
        }

        /// <summary>Ancho de una ventanita para las fichas de lo que cambia.</summary>
        private const float SheetChipsWidth = 960f;

        /// <summary>Hace algo sin salir (descansar, leer, ordenar) y cuenta qué pasó, en la misma ventanita.</summary>
        private void DoAtHome(LeisureActivityView activity)
        {
            LifePresenter presenter = _presenter!;
            ActionResultView result = presenter.DoAction(activity.Id, null);
            Sounds.Play(Sound.PencilTap);
            ActionDone();
            RectTransform body = NewBarSheet("Lo que pasó");
            RectTransform head = SheetHead(body, activity.Title, result.DateLabel);
            Pieces.EmojiIcon(head, activity.Icon, 116f);
            UiFactory.Label(body, result.Text, TextSize.Emphasis, Theme.Ink);
            Pieces.EffectChips(body, result.Changes.Select(c => (c.Label, c.IsGood)), SheetChipsWidth);
            if (result.TiredNote != null)
            {
                UiFactory.Label(body, result.TiredNote, TextSize.Note, Theme.YoursInk);
            }

            Pieces.SoftButton(body, presenter.Text("ui.boton.cerrar"), true, CloseBarSheet);
        }

        // ─── Ciudad ───

        /// <summary>Ciudad: "¿Qué necesitas?", y cada cosa que se resuelve ahí dicha con un verbo.</summary>
        private void OpenCity()
        {
            LifePresenter presenter = _presenter!;
            CityView city = presenter.City();
            if (_guide?.BarId == BarButtonView.City)
            {
                GuideDone();
            }

            RectTransform body = NewBarSheet("Ciudad");
            string where = presenter.Text("ui.ciudad.titulo");
            RectTransform head = SheetHead(body, presenter.Text("ui.ciudad.pregunta"), city.Commune.Length == 0 ? where : where + " · " + city.Commune);
            Pieces.RoundButton(head, "×", "Cerrar", Theme.Option, CloseBarSheet);
            Tiles(body, city.Needs, CityColumns, (row, need) => Pieces.NeedTile(row, need, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseBarSheet();
                OpenModule(need.Id);
            }));
            Moves.FadeIn(_barSheet!.gameObject, 0.18f);
        }

        /// <summary>Abre un módulo por su id: lo que eliges en Ciudad y las salidas de tus estadísticas. Un módulo nuevo agrega aquí su línea.</summary>
        private void OpenModule(string moduleId)
        {
            LifePresenter presenter = _presenter!;
            switch (moduleId)
            {
                case "salud": _health.Show(presenter); break;
                case "banco": OpenBank(presenter); break;
                case "donde_vives": _housing.Show(presenter); break;
                case "barrio": _map.Show(presenter); break;
                case "tramites": _court.Show(presenter); break;
                case "testamento":
                    _will ??= new WillScreen(_safe);
                    _will.Show(presenter, OpenCity);
                    break;
                case "gente":
                case "estudios":
                case "trabajo": OpenGroup(presenter, moduleId); break;
            }
        }

        // ─── Las estadísticas son puertas (idea 17) ───

        /// <summary>"Qué puedes hacer": hasta tres salidas para subir esa barra, cada una con el nombre de su lugar en la barra.</summary>
        private void StatExits(RectTransform box, LifePresenter presenter, string barId)
        {
            IReadOnlyList<StatExitView> exits = presenter.StatExits(barId);
            if (exits.Count == 0)
            {
                return;
            }

            UiFactory.Label(box, presenter.Text("ui.salida.titulo"), TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            foreach (StatExitView exit in exits)
            {
                StatExitView chosen = exit;
                Pieces.ExitRow(box, exit, () =>
                {
                    CloseStatPopup();
                    if (chosen.Activity != null)
                    {
                        GoTo(chosen.Activity, null);
                        return;
                    }

                    Sounds.Play(Sound.PageTurn);
                    OpenModule(chosen.Target);
                });
            }
        }

        // ─── La ventanita ───

        private RectTransform NewBarSheet(string name)
        {
            CloseBarSheet();
            _barSheet = Pieces.HalfSheet(_safe, name, CloseBarSheet, out RectTransform body);
            return body;
        }

        private void CloseBarSheet()
        {
            if (_barSheet == null)
            {
                return;
            }

            GameObject old = _barSheet.gameObject;
            _barSheet = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>El título de una ventanita con su línea chica; lo que va a la derecha se agrega a la fila que devuelve.</summary>
        private static RectTransform SheetHead(RectTransform body, string title, string line)
        {
            RectTransform head = UiFactory.Child(body, "Titulo");
            Across(head, 26, TextAnchor.MiddleLeft);
            RectTransform text = UiFactory.Column(head, "Texto", 0, 4);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, title, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            if (line.Length > 0)
            {
                UiFactory.Label(text, line, TextSize.Body, Theme.MutedInk);
            }

            return head;
        }

        /// <summary>Reparte cuadros en filas del mismo ancho; la última se completa con huecos.</summary>
        private static void Tiles<T>(RectTransform body, IReadOnlyList<T> items, int columns, System.Action<RectTransform, T> draw)
        {
            for (int start = 0; start < items.Count; start += columns)
            {
                RectTransform row = UiFactory.Child(body, "Fila");
                Across(row, 18, TextAnchor.UpperLeft).childForceExpandHeight = true;
                for (int i = start; i < start + columns; i++)
                {
                    if (i < items.Count)
                    {
                        draw(row, items[i]);
                    }
                    else
                    {
                        Pieces.EmptyTile(row);
                    }
                }
            }
        }

        // ─── Capturas ───

        /// <summary>Para las capturas: Ciudad ("ciudad"), Tiempo libre ("tiempo", o "tiempo:casa" en ese grupo), una actividad ("hacer:id") o el primer plan ("plan").</summary>
        public void OpenBarForCapture(string what)
        {
            if (what == "ciudad")
            {
                OpenCity();
                return;
            }

            int cut = what.IndexOf(':');
            LeisureView? view = _presenter!.Leisure();
            if (what == "plan" && view != null && view.Plans.Count > 0)
            {
                GoTo(view.Plans[0].Activity, view.Plans[0].PersonId);
                return;
            }

            if (what.StartsWith("hacer:", System.StringComparison.Ordinal) && view != null)
            {
                LeisureActivityView? chosen = view.Groups.SelectMany(g => g.Activities).FirstOrDefault(a => a.Id == what.Substring(cut + 1));
                if (chosen != null)
                {
                    GoTo(chosen, null);
                    return;
                }
            }

            OpenLeisure(cut < 0 ? null : what.Substring(cut + 1));
        }
    }
}
