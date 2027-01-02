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
    /// La pantalla principal nueva (bocetos aprobados por Isaias el 26-12-2026): la escena 3D ocupa más de la
    /// mitad y encima flotan solo tres pastillas (tú, tu plata y tu tiempo libre) y el lugar. Debajo, una
    /// noticia, las cinco estadísticas en una línea y los dos botones para vivir. Lo demás se movió: los ajustes y
    /// Volver al pasado están en Tu historia (tocando tu foto), y lo que mueve cada estadística se abre en una
    /// ventanita encima, sin cambiar de pantalla.
    /// </summary>
    public sealed partial class LifeScreen
    {
        /// <summary>Alto de las pastillas que flotan sobre la escena.</summary>
        private const float PillHeight = 124f;

        /// <summary>Distancia de las pastillas al borde.</summary>
        private const float PillInset = 28f;

        /// <summary>Ancho máximo de la pastilla del lugar: deja libre la del tiempo libre.</summary>
        private const float PlaceWidth = 460f;


        private const float NewsFace = 104f;
        private const float StatIcon = 60f;
        private const float StatBarHeight = 14f;

        /// <summary>Cuántas cosas que mueven una estadística caben en la ventanita; el resto, en la pantalla entera.</summary>
        private const int PopupCauses = 2;

        /// <summary>La ventanita de una estadística, si está abierta.</summary>
        private RectTransform? _statPopup;

        /// <summary>El último resumen del que ya saltó la plata, para que salte una sola vez.</summary>
        private StepSummary? _moneyJumped;

        private RectTransform _moneyPill = null!;

        /// <summary>Bajo tu plata, cuánto cambió desde que avanzaste ("▼ $86.400").</summary>
        private TextMeshProUGUI _moneyChange = null!;
        private RectTransform _placePill = null!;

        // ─── Las pastillas sobre la escena ───

        /// <summary>
        /// Arriba, flotando sobre la escena: a la izquierda tu cara, tu nombre con tu edad y el mes (se toca y abre
        /// Tu historia); a la derecha tu plata (se toca y abre Tu dinero).
        /// </summary>
        private void BuildTopBar(RectTransform focus)
        {
            RectTransform top = UiFactory.Child(focus, "Arriba");
            _topBar = top;
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = Vector2.one;
            top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = new Vector2(0f, -PillInset);
            top.sizeDelta = new Vector2(-2f * PillInset, PillHeight);
            HorizontalLayoutGroup row = Across(top, 24, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;

            RectTransform who = Pill(top, "Quien", Theme.OverSceneBar, OpenStory);
            who.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(10, 36, 10, 10);
            _portrait = new PlayerPortrait(transform);
            _profile = new ProfileScreen(_safe, _portrait);
            _story = new StoryScreen(_safe, _portrait.Texture) { DoorChosen = OpenStoryDoor };
            ProfileScreen.PortraitImage(who, _portrait.Texture, PillHeight - 20f);
            RectTransform names = UiFactory.Column(who, "Nombre y mes", 0, 0);
            _name = OneLine(UiFactory.Label(names, string.Empty, TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title));
            _details = OneLine(UiFactory.Label(names, string.Empty, TextSize.Note, Theme.MutedInk));

            RectTransform gap = UiFactory.Child(top, "Espacio");
            gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            _moneyPill = Pill(top, "Tu plata", Theme.OverSceneBar, () =>
            {
                if (_presenter != null && _presenter.Phase == LifePhase.Living)
                {
                    Sounds.Play(Sound.Register);
                    TapMoney(_presenter);
                }
            });
            _moneyIcon = Icons.Place(_moneyPill, Icons.Bill, 60, Theme.MoneyGreen);
            RectTransform amounts = UiFactory.Column(_moneyPill, "Monto y cambio", 0, 0);
            _moneyLabel = OneLine(UiFactory.Label(amounts, string.Empty, TextSize.Subtitle, Theme.Ink, FontStyles.Bold));
            _moneyChange = OneLine(UiFactory.Label(amounts, string.Empty, TextSize.Note, Theme.Good, FontStyles.Bold));
        }

        /// <summary>
        /// Abajo de la escena, a la izquierda: dónde estás. En tu casa se toca y abre dónde vives; en las otras vistas
        /// pasa a la que sigue. Con el dedo de lado la escena cambia entre tu casa, tu barrio y tu pega.
        /// </summary>
        private void BuildSceneFoot(RectTransform focus)
        {
            RectTransform foot = UiFactory.Child(focus, "Abajo");
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1f, 0f);
            foot.pivot = new Vector2(0.5f, 0f);
            foot.anchoredPosition = new Vector2(0f, PillInset);
            foot.sizeDelta = new Vector2(-2f * PillInset, PlaceHeight);
            HorizontalLayoutGroup row = Across(foot, 24, TextAnchor.LowerLeft);
            row.childForceExpandHeight = true;
            _placePill = Pill(foot, "Lugar", Theme.OverSceneHint, TapPlace);
            _placeHome = Icons.Place(_placePill, Icons.Home, 52f, Theme.SoftButton);
            _placeLabel = UiFactory.Label(_placePill, string.Empty, TextSize.Note, Theme.Ink, FontStyles.Bold);
            // Si no cabe en dos líneas, termina en "..." en vez de achicar la letra bajo el mínimo.
            _placeLabel.overflowMode = TextOverflowModes.Ellipsis;
            _placeLabel.alignment = TextAlignmentOptions.Center;
            _placeSize = _placeLabel.gameObject.AddComponent<LayoutElement>();
            _placeSize.minHeight = _placeSize.preferredHeight = PlaceHeight - 16f;
            OneLine(UiFactory.Label(_placePill, "›", TextSize.Title, Theme.MutedInk, FontStyles.Bold));
            RectTransform gap = UiFactory.Child(foot, "Espacio");
            gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        private LayoutElement _placeSize = null!;

        /// <summary>La casita de la pastilla del lugar, solo cuando se toca para ver dónde vives.</summary>
        private Image _placeHome = null!;

        /// <summary>El texto del lugar: la pastilla mide lo que dice, hasta <see cref="PlaceWidth"/>.</summary>
        private void WritePlace(string text)
        {
            _placeLabel.text = text;
            _placePill.gameObject.SetActive(text.Length > 0);
            // Tu casa se toca y abre dónde vives: lleva la casita para que se note (boceto 4A).
            _placeHome.gameObject.SetActive(_presenter != null && _presenter.Phase == LifePhase.Living && HomeOpens(_presenter));
            _placeSize.preferredWidth = Mathf.Min(PlaceWidth, Mathf.Ceil(_placeLabel.GetPreferredValues(text, 10000f, 0f).x) + 4f);
        }

        /// <summary>Si la vista es tu casa y ya tienes algo que ver ahí (tu arriendo, tu casa propia o los avisos).</summary>
        private bool HomeOpens(LifePresenter presenter) =>
            _home.View == SceneView.Room && presenter.City().Needs.Any(n => n.Id == "donde_vives");

        private void TapPlace()
        {
            if (_presenter != null && _presenter.Phase == LifePhase.Living && HomeOpens(_presenter))
            {
                Sounds.Play(Sound.PageTurn);
                _housing.Show(_presenter);
                return;
            }

            NextView(1);
        }

        /// <summary>Pasa a la vista que sigue: tu casa, tu barrio y, si trabajas, tu pega.</summary>
        private void NextView(int step)
        {
            LifePresenter? presenter = _presenter;
            if (presenter == null || presenter.Phase != LifePhase.Living)
            {
                return;
            }

            var views = new List<SceneView> { SceneView.Room, SceneView.Neighborhood };
            if (_workCaption != null)
            {
                views.Add(SceneView.Work);
            }

            Sounds.Play(Sound.PageTurn);
            int now = views.IndexOf(_home.View);
            PickView(now < 0 ? SceneView.Room : views[(now + step + views.Count) % views.Count]);
        }

        /// <summary>Tu cara, tu nombre, el mes y tu plata, con tu gesto según cómo estás (idea 8).</summary>
        private void DrawTopBar(LifePresenter presenter, LifeSnapshot life, HeaderView header)
        {
            string first = life.PlayerName.Split(' ')[0];
            bool baby = life.AgeInYears < 1;
            _name.text = baby ? first : presenter.Text("ui.principal.quien", first, life.AgeInYears);
            _details.text = baby ? life.AgeLabel + " · " + header.Month : header.Month;
            HomeMemberView? me = life.Home.Members.FirstOrDefault(m => m.IsPlayer);
            if (me != null)
            {
                // La cara trae tu ánimo (LifePresenter.Home): la misma en la foto y en la casa.
                _portrait.Show(me);
            }

            _moneyLabel.text = header.Money;
            _moneyLabel.color = header.BelowZero ? Theme.Bad : Theme.Ink;
            _moneyIcon.sprite = Icons.Get(header.Cash ? Icons.Coin : Icons.Bill);
            _moneyIcon.color = header.BelowZero ? Theme.Bad : header.Cash ? Theme.CoinGold : Theme.MoneyGreen;

            MoneyWhyView? why = life.Phase == LifePhase.Living ? presenter.MoneyWhy() : null;
            _moneyChange.gameObject.SetActive(why != null && why.Change.Length > 0);
            if (why != null)
            {
                _moneyChange.text = why.Change;
                _moneyChange.color = why.Good ? Theme.Good : Theme.Bad;
            }

            // Idea 5: lo que ganaste o gastaste salta una vez hacia tu plata.
            if (_lastStep != null && _lastStep != _moneyJumped)
            {
                _moneyJumped = _lastStep;
                ChangeView? money = _lastStep.Changes.FirstOrDefault(c => c.Label.Contains("$"));
                if (money != null)
                {
                    Jump(_moneyPill, money.Label, money.IsGood, new Vector2(0f, -PillHeight - 40f));
                }
            }
        }

        /// <summary>
        /// Tocar tu plata cuenta en qué se fue (boceto 4C) y desde ahí se entra a Dinero. Si no entró ni salió nada, abre
        /// Dinero de una vez.
        /// </summary>
        private void TapMoney(LifePresenter presenter)
        {
            MoneyWhyView? why = presenter.MoneyWhy();
            if (why == null)
            {
                _money.Show(presenter, barRoom: GroupBarHeight);
                return;
            }

            CloseBarSheet();
            _barSheet = Pieces.CenterSheet(_safe, "En qué se fue tu plata", why.Title, why.Subtitle, CloseBarSheet, out RectTransform body);
            foreach (WhyLineView line in why.Lines)
            {
                Pieces.WhyRow(body, line);
            }

            if (why.Note.Length > 0)
            {
                RectTransform note = UiFactory.Column(body, "Lo distinto", 0, 0);
                note.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 32, 26, 26);
                Pieces.Soft(note.gameObject, Theme.Background, 36f).raycastTarget = false;
                UiFactory.Label(note, why.Note, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            }

            Pieces.SoftButton(body, presenter.Text("ui.porque.plata.abrir"), true, () =>
            {
                CloseBarSheet();
                _money.Show(presenter, barRoom: GroupBarHeight);
            }, strong: true);
        }

        /// <summary>Si es un mes normal: nada que decidir, sin capítulo ni "Lo que pasó" abiertos.</summary>
        private bool Normal(LifeSnapshot life) =>
            life.Phase == LifePhase.Living && !_pickingMoment && _chapter == null && _whatHappened.Count == 0 && _meetingEnding == null;

        // ─── Una sola noticia ───

        /// <summary>
        /// Lo que pasa, en una sola tarjeta: primero lo que más pesa (tu licencia médica, lo atrasado de este mes),
        /// después lo que hizo tu costumbre, lo que quedó en tu diario, lo que trae el mes y la noticia del país.
        /// El botón abre lo completo. Lo demás no se pierde: está en el diario de lo que pasa.
        /// </summary>
        private void DrawWeek(LifePresenter presenter, LifeSnapshot life)
        {
            MonthSheetView sheet = presenter.MonthSheet();
            CheckNewMonth(presenter, sheet);

            string read = presenter.Text("ui.noticia.leer");
            if (_guide != null)
            {
                NewsCard(_guide.PersonId, "📓", _guide.News, null, null, false);
                return;
            }

            SickLeaveView? leave = presenter.SickLeave();
            if (leave != null && leave.Band.Length > 0)
            {
                NewsCard(null, "🤒", leave.Band, presenter.Text("ui.noticia.ver"), () => _health.ShowLeave(presenter), true);
                return;
            }

            SickView? sick = presenter.Sick();
            if (sick != null)
            {
                // Dejaste pasar una enfermedad (B3): el aviso queda puesto hasta que vayas o se te pase.
                NewsCard(null, "🤒", "<b>" + presenter.Text("ui.enfermo.titulo") + "</b> " + sick.Symptom, presenter.Text("ui.enfermo.ir"), () => _health.AskWhere(presenter), true, true);
                return;
            }

            if (presenter.ChildName() != null)
            {
                // Una guagua recién nacida sin inscribir (D8-5c-2): el botón abre la hoja del Registro Civil.
                NewsCard(null, "👶", presenter.Text("ui.nombre_hijo.fila"), presenter.Text("ui.noticia.ver"), () => _childName.Show(presenter), false);
                return;
            }

            if (_sheetFresh && sheet.Items.Any(i => i.Bad))
            {
                MonthNews(presenter, sheet, true);
                return;
            }

            // Tu mes en una línea (idea 26): lo que más te pesó; al tocarla se abre el porqué de esa barra.
            LedgerNewsView? weighed = presenter.WhatWeighed();
            if (weighed != null)
            {
                NewsCard(weighed.PersonId, "📓", weighed.Text, presenter.Text("ui.noticia.ver"), () => OpenStat(presenter, weighed.BarId), false);
                return;
            }

            IReadOnlyList<HabitLineView> habits = presenter.RecentHabits(_habitWeeks);
            if (habits.Count > 0)
            {
                HabitLineView last = habits[habits.Count - 1];
                NewsCard(last.PersonId, "📓", last.Choice, read, () => ShowNews(true), false);
                return;
            }

            if (_lastNews.Count > 0)
            {
                NewsCard(MentionedIn(life, _lastNews[0].Text), "📓", _lastNews[0].Text, read, () => ShowNews(true), false);
            }
            else if (_sheetFresh && sheet.Items.Count > 0)
            {
                MonthNews(presenter, sheet, false);
            }
            else if (_lastHeadline != null)
            {
                NewsCard(null, "📖", _lastHeadline.Headline, read, () => ShowNews(true), false);
            }
            else if (_journal.Count > 0)
            {
                NewsCard(MentionedIn(life, _journal[0].Text), "📓", _journal[0].Text, read, () => ShowNews(true), false);
            }
            else
            {
                NewsCard(null, "📓", presenter.Text("ui.lo_que_pasa.vacio"), null, null, false);
            }
        }

        /// <summary>Lo que trae este mes ("Cumples 30 y 1 más"); el botón abre la hoja del calendario.</summary>
        private void MonthNews(LifePresenter presenter, MonthSheetView sheet, bool bad)
        {
            string line = sheet.Items.Count == 1 ? sheet.Items[0].Text : presenter.Text("ui.hoja.y_mas", sheet.Items[0].Text, sheet.Items.Count - 1);
            NewsCard(null, "📅", line, presenter.Text("ui.noticia.ver"), () => OpenMonthSheet(presenter, false), bad);
        }

        /// <summary>
        /// Al cambiar el mes ya no baja ninguna hoja encima (cortaba el juego en cada avance): lo que trae queda en
        /// la noticia. En enero sí se abre tu año en cifras, que es una vez al año.
        /// </summary>
        private void CheckNewMonth(LifePresenter presenter, MonthSheetView sheet)
        {
            if (_sheetKey == sheet.Key)
            {
                return;
            }

            bool opening = _sheetKey == null;
            string yearBefore = _sheetGoneYear;
            _sheetKey = sheet.Key;
            _sheetGoneMonth = sheet.Month;
            _sheetGoneYear = sheet.YearLine;
            _sheetFresh = !opening;
            if (!opening && yearBefore != sheet.YearLine)
            {
                OpenYearSheet(presenter);
            }
        }

        /// <summary>La cara de quien nombra la noticia, si vive contigo; null si no nombra a nadie de tu casa.</summary>
        private static int? MentionedIn(LifeSnapshot life, string text)
        {
            foreach (HomeMemberView member in life.Home.Members)
            {
                string first = member.Name.Split(' ')[0];
                if (!member.IsPlayer && first.Length > 2 && text.Contains(first))
                {
                    return member.Id;
                }
            }

            return null;
        }

        /// <summary>La tarjeta de la noticia: cara (o dibujo), el texto corto y un botón. Lo malo lleva una franja roja al lado; con <paramref name="framed"/>, el borde rojo entero (estar enfermo).</summary>
        private void NewsCard(int? personId, string emoji, string text, string? action, System.Action? open, bool bad, bool framed = false)
        {
            RectTransform card = UiFactory.Child(_sheetBody, "Noticia");
            Image back = framed ? Pieces.Framed(card, Theme.LevelLow, Theme.Card, 40f, 7f) : UiFactory.RoundedImage(card.gameObject, Theme.Card);
            HorizontalLayoutGroup row = Across(card, 26, TextAnchor.MiddleLeft);
            row.padding = new RectOffset(bad && !framed ? 40 : 28, 28, 24, 24);
            card.gameObject.AddComponent<LayoutElement>().minHeight = NewsFace + 48f;
            if (bad && !framed)
            {
                RectTransform stripe = UiFactory.Child(card, "Franja");
                stripe.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                stripe.anchorMin = Vector2.zero;
                stripe.anchorMax = new Vector2(0f, 1f);
                stripe.pivot = new Vector2(0f, 0.5f);
                stripe.sizeDelta = new Vector2(14f, 0f);
                stripe.anchoredPosition = Vector2.zero;
                UiFactory.RoundedImage(stripe.gameObject, Theme.LevelLow).raycastTarget = false;
            }

            if (personId.HasValue)
            {
                _habitPhotos ??= new PeoplePhotos(transform);
                Pieces.Carnet(card, _habitPhotos.Of(_presenter!, personId.Value), 84);
            }
            else
            {
                Pieces.EmojiIcon(card, emoji, 78);
            }

            // El texto toma lo que sobra al lado del botón y su alto sale solo de cuántas líneas ocupa: con un alto
            // fijado a mano, una noticia corta no se dibujaba.
            TextMeshProUGUI words = UiFactory.Label(card, framed ? text : Shorten(text), framed ? TextSize.Emphasis : TextSize.Body, Theme.Ink);
            words.richText = framed;
            LayoutElement wordsSize = words.gameObject.AddComponent<LayoutElement>();
            wordsSize.minWidth = wordsSize.preferredWidth = 0;
            wordsSize.flexibleWidth = 1;
            if (action == null || open == null)
            {
                back.raycastTarget = false;
                return;
            }

            // Toda la tarjeta se toca; el botón dice qué hace.
            Button whole = card.gameObject.AddComponent<Button>();
            whole.targetGraphic = back;
            whole.transition = Selectable.Transition.None;
            whole.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                open();
            });
            RectTransform word = UiFactory.Child(card, "Boton");
            UiFactory.RoundedImage(word.gameObject, Theme.SoftButton).raycastTarget = false;
            Across(word, 0, TextAnchor.MiddleCenter).padding = new RectOffset(38, 38, 0, 0);
            LayoutElement wordSize = word.gameObject.AddComponent<LayoutElement>();
            wordSize.minHeight = NewsFace;
            wordSize.flexibleWidth = 0;
            OneLine(UiFactory.Label(word, action, TextSize.Emphasis, Theme.SoftButtonInk, FontStyles.Bold));
        }

        /// <summary>Hasta cuántas letras de la noticia se ven (unas tres líneas); lo completo está detrás de "Leer".</summary>
        private const int NewsLetters = 75;

        /// <summary>La noticia cortada en una palabra entera, con puntos suspensivos si no cabe toda.</summary>
        private static string Shorten(string text)
        {
            if (text.Length <= NewsLetters)
            {
                return text;
            }

            int space = text.LastIndexOf(' ', NewsLetters);
            return text.Substring(0, space > 0 ? space : NewsLetters).TrimEnd(' ', ',', ';', ':', '.') + "…";
        }

        // ─── Las estadísticas en una línea ───

        /// <summary>
        /// Las cinco estadísticas en una sola línea: dibujo y número, una barra fina y su nombre. Lo bajo va en rojo
        /// y con un "!" o su cambio (nunca solo el color). Cuando un número cambia, el cambio salta y cae en su barra
        /// (idea 5). Tocar una abre su ventanita.
        /// </summary>
        private void DrawBars(LifePresenter presenter, LifeSnapshot life)
        {
            CloseStatPopup();
            UiFactory.Clear(_bars);
            bool show = Normal(life);
            _bars.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            foreach (LifeBarView bar in presenter.LifeBars())
            {
                bool low = bar.Level == LifeBarLevel.Low;
                Color ink = low ? Theme.LevelLow : Theme.StatFill;
                RectTransform cell = UiFactory.Column(_bars, bar.Label, 0, 10);
                cell.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 14, 10);
                LayoutElement width = cell.gameObject.AddComponent<LayoutElement>();
                width.minWidth = width.preferredWidth = 0;
                width.flexibleWidth = 1;

                RectTransform top = UiFactory.Child(cell, "Numero");
                Across(top, 8, TextAnchor.MiddleCenter);
                Icons.BarMark(top, bar.Id, StatIcon, ink, Theme.Background);
                OneLine(UiFactory.Label(top, bar.Value.ToString(), TextSize.Title, low ? Theme.LevelLow : Theme.Ink, FontStyles.Bold));

                RectTransform track = UiFactory.Child(cell, "Barra");
                track.gameObject.AddComponent<Image>().color = Theme.BarBack;
                LayoutElement trackSize = track.gameObject.AddComponent<LayoutElement>();
                trackSize.minHeight = trackSize.preferredHeight = StatBarHeight;
                RectTransform fill = UiFactory.Child(track, "Relleno");
                fill.gameObject.AddComponent<Image>().color = ink;
                UiFactory.Stretch(fill);
                float to = Mathf.Clamp01(bar.Value / 100f);
                fill.anchorMax = new Vector2(to, 1f);
                fill.gameObject.SetActive(bar.Value > 0);

                // Bajo la barra, su nombre; si cambió desde que avanzaste, el cambio con ▲ o ▼ (boceto 4A). Lo bajo lleva "!".
                bool moved = bar.Change != 0;
                TextMeshProUGUI name = OneLine(UiFactory.Label(cell,
                    moved ? LifePresenter.PointsLabel(bar.Change) : (low ? "! " : string.Empty) + presenter.Text("ui.barra.corta." + bar.Id),
                    TextSize.Note, moved ? bar.Change > 0 ? Theme.Good : Theme.Bad : low ? Theme.LevelLow : Theme.MutedInk, moved ? FontStyles.Bold : FontStyles.Normal));
                name.alignment = TextAlignmentOptions.Center;

                // Se llena desde lo último que mostró, y el cambio cae en la barra, solo si cambió.
                if (_barsShown.TryGetValue(bar.Id, out int shown) && shown != bar.Value)
                {
                    float from = Mathf.Clamp01(shown / 100f);
                    Moves.Run(fill.gameObject, 0.6f, t => fill.anchorMax = new Vector2(Mathf.Lerp(from, to, t), 1f), 0.5f);
                    int change = bar.Value - shown;
                    Jump(cell, (change > 0 ? "+" : "−") + Mathf.Abs(change), change > 0, new Vector2(0f, 130f));
                }

                _barsShown[bar.Id] = bar.Value;

                Image touch = cell.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                LifeBarView tapped = bar;
                button.onClick.AddListener(() => OpenStatPopup(presenter, tapped, cell));
            }
        }

        /// <summary>
        /// Un cambio que salta (idea 5): aparece lejos, en verde o rojo con su signo, cae hacia su lugar y se va. Una
        /// sola vez y corto; con "Menos movimiento" no aparece (el número ya quedó cambiado).
        /// </summary>
        private void Jump(RectTransform target, string text, bool good, Vector2 from)
        {
            if (!Application.isPlaying || !Moves.Enabled)
            {
                return;
            }

            RectTransform chip = UiFactory.Child(target, "Cambio");
            chip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            chip.anchorMin = chip.anchorMax = new Vector2(0.5f, 0.5f);
            UiFactory.RoundedImage(chip.gameObject, good ? Theme.Good : Theme.Bad).raycastTarget = false;
            Across(chip, 0, TextAnchor.MiddleCenter).padding = new RectOffset(22, 22, 8, 8);
            ContentSizeFitter fit = chip.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            OneLine(UiFactory.Label(chip, text, TextSize.Emphasis, good ? Theme.GoodBandInk : Theme.BreakingInk, FontStyles.Bold));
            CanvasGroup fade = chip.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            chip.anchoredPosition = from;
            Moves.Run(chip.gameObject, 1f, t =>
            {
                // La primera mitad se queda quieto para poder leerlo; después cae y se va.
                float fall = Mathf.Clamp01((t - 0.55f) / 0.45f);
                chip.anchoredPosition = Vector2.Lerp(from, Vector2.zero, fall);
                fade.alpha = 1f - fall;
                if (t >= 1f)
                {
                    Destroy(chip.gameObject);
                }
            });
        }

        // ─── La ventanita de una estadística ───

        /// <summary>
        /// La ventanita: sobre la pantalla principal, apuntando a su estadística, el número y lo que la mueve con su
        /// ▲ o ▼. Se cierra con la × o tocando afuera.
        /// </summary>
        private void OpenStatPopup(LifePresenter presenter, LifeBarView bar, RectTransform cell)
        {
            CloseStatPopup();
            Sounds.Play(Sound.PencilTap);
            RectTransform layer = UiFactory.Overlay(_safe, "Ventanita de " + bar.Label, Theme.PopupShade);
            _statPopup = layer;
            Button outside = layer.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(CloseStatPopup);

            RectTransform box = UiFactory.Column(layer, "Ventanita", 0, 20, Theme.Card);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 32, 38);
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.sizeDelta = new Vector2(-88f, 0f);
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Tocar la ventanita no la cierra.
            box.GetComponent<Image>().raycastTarget = true;
            box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            RectTransform point = UiFactory.Child(box, "Punta");
            point.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            point.gameObject.AddComponent<Image>().color = Theme.Card;
            point.anchorMin = point.anchorMax = new Vector2(0.5f, 0f);
            point.sizeDelta = new Vector2(34f, 34f);
            point.localEulerAngles = new Vector3(0f, 0f, 45f);
            point.SetAsFirstSibling();

            bool low = bar.Level == LifeBarLevel.Low;
            RectTransform head = UiFactory.Child(box, "Titulo");
            Across(head, 20, TextAnchor.MiddleLeft);
            Icons.BarMark(head, bar.Id, 76f, low ? Theme.LevelLow : Theme.StatFill, Theme.Card);
            TextMeshProUGUI title = UiFactory.Label(head, bar.Label + " " + bar.Value, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform close = UiFactory.Child(head, "Cerrar");
            Image closeBack = close.gameObject.AddComponent<Image>();
            closeBack.sprite = Icons.Get(Icons.Disc);
            closeBack.color = Theme.Option;
            LayoutElement closeSize = close.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = closeSize.preferredWidth = closeSize.minHeight = closeSize.preferredHeight = Pieces.ButtonHeight;
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = closeBack;
            closeButton.onClick.AddListener(CloseStatPopup);
            TextMeshProUGUI mark = UiFactory.Label(close, "×", TextSize.RoundMark, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(mark.rectTransform);
            mark.alignment = TextAlignmentOptions.Center;

            if (bar.ChangeLabel.Length > 0)
            {
                UiFactory.Label(box, (bar.Change > 0 ? "▲ " : "▼ ") + bar.ChangeLabel, TextSize.Emphasis, bar.Change > 0 ? Theme.Good : Theme.Bad, FontStyles.Bold);
            }

            // Primero lo que de verdad pasó; si no cambió nada, lo que hoy te mueve esa barra.
            IReadOnlyList<StatusView> causes = presenter.StatusesOf(bar.Id);
            IReadOnlyList<WhyLineView> why = presenter.WhyOf(bar.Id);
            foreach (WhyLineView line in why)
            {
                Pieces.WhyRow(box, line);
            }

            if (why.Count == 0)
            {
                if (causes.Count == 0)
                {
                    UiFactory.Label(box, presenter.Text("ui.estados.ninguno"), TextSize.Body, Theme.MutedInk);
                }

                foreach (StatusView cause in causes.Take(PopupCauses))
                {
                    StatCause(box, cause, bar.Id);
                }
            }

            StatExits(box, presenter, bar.Id);
            if (causes.Count > (why.Count == 0 ? PopupCauses : 0) || causes.Any(c => c.SeeDoctor))
            {
                Pieces.SoftButton(box, presenter.Text("ui.estados.ver_todos", causes.Count), false, () =>
                {
                    CloseStatPopup();
                    _status.ShowBar(presenter, bar);
                });
            }

            _statCell = cell;
            _statBox = box;
            _statPoint = point;
            PlaceStatPopup();
            Moves.FadeIn(box.gameObject, 0.18f);
        }

        private RectTransform? _statCell;
        private RectTransform? _statBox;
        private RectTransform? _statPoint;

        /// <summary>Apoya la ventanita justo encima de su estadística. Se repite antes de dibujar, por si la pantalla cambió de medida.</summary>
        private void PlaceStatPopup()
        {
            if (_statPopup == null || _statCell == null || _statBox == null || _statPoint == null)
            {
                return;
            }

            var corners = new Vector3[4];
            _statCell.GetWorldCorners(corners);
            Vector3 top = _statPopup.InverseTransformPoint((corners[1] + corners[2]) / 2f);
            _statBox.anchoredPosition = new Vector2(0f, top.y - _statPopup.rect.yMin + 22f);
            _statPoint.anchoredPosition = new Vector2(top.x, 0f);
        }

        /// <summary>Una fila de la ventanita: qué es, de dónde viene y cuánto te hace, con ▲ o ▼.</summary>
        private static void StatCause(Transform box, StatusView cause, string barId)
        {
            RectTransform rule = UiFactory.Child(box, "Raya");
            rule.gameObject.AddComponent<Image>().color = Theme.Rule;
            LayoutElement ruleSize = rule.gameObject.AddComponent<LayoutElement>();
            ruleSize.minHeight = ruleSize.preferredHeight = 3f;

            int at = 0;
            for (int i = 0; i < cause.Bars.Count; i++)
            {
                if (cause.Bars[i] == barId)
                {
                    at = i;
                    break;
                }
            }

            (string effect, bool good) = cause.Effects[at];
            UiFactory.Label(box, cause.Title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(box, (good ? "▲ " : "▼ ") + effect, TextSize.Body, good ? Theme.Good : Theme.Bad, FontStyles.Bold);
            UiFactory.Label(box, cause.Cause, TextSize.Note, Theme.MutedInk);
        }

        private void CloseStatPopup()
        {
            if (_statPopup == null)
            {
                return;
            }

            GameObject old = _statPopup.gameObject;
            _statPopup = null;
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

        /// <summary>Abre la ventanita de una estadística por su id (desde la noticia).</summary>
        private void OpenStat(LifePresenter presenter, string barId)
        {
            LifeBarView? bar = presenter.LifeBars().FirstOrDefault(b => b.Id == barId);
            RectTransform? cell = bar == null ? null : _bars.Find(bar.Label) as RectTransform;
            if (bar != null && cell != null)
            {
                OpenStatPopup(presenter, bar, cell);
            }
        }

        /// <summary>Abre la ventanita de una estadística, para las capturas.</summary>
        public void OpenStatForCapture(string barId) => OpenStat(_presenter!, barId);

        /// <summary>Abre "En qué se fue tu plata", para las capturas.</summary>
        public void OpenMoneyWhyForCapture() => TapMoney(_presenter!);

        // ─── Los botones para vivir ───

        /// <summary>
        /// El botón grande amarillo vive un mes; al lado, el otro paso de tu forma de vivir: una semana en Vida
        /// intensa, un año en Vida ágil. Los dos avanzan el período completo.
        /// </summary>
        private void DrawAdvance(LifePresenter presenter)
        {
            RectTransform row = UiFactory.Child(_footer, "Avanzar");
            Across(row, 26, TextAnchor.MiddleCenter);
            bool agile = presenter.Session.Pace == MistakesLife.Core.Worlds.LifePace.Agile;
            Button main = UiFactory.MakeButton(row, presenter.Text("ui.boton.vivir_mes"), Theme.Accent, Theme.AccentText, AdvanceMonth, TextSize.Subtitle, AdvanceHeight, 20);
            main.GetComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI word = main.GetComponentInChildren<TextMeshProUGUI>();
            word.font = Fonts.Get(Face.Title) ?? word.font;
            word.fontStyle = FontStyles.Normal;
            Button other = UiFactory.MakeButton(row, presenter.Text(agile ? "ui.boton.un_ano" : "ui.boton.una_semana"), Theme.YearButton, Theme.Ink,
                agile ? (UnityEngine.Events.UnityAction)AdvanceYear : AdvanceWeek, TextSize.Emphasis, AdvanceHeight, 20);
            LayoutElement otherSize = other.GetComponent<LayoutElement>();
            otherSize.minWidth = otherSize.preferredWidth = 330;
        }

        private const int AdvanceHeight = 152;

        // ─── Decisiones con pantalla propia, también en carta ───

        /// <summary>La capa de la carta de los momentos con cajas propias (la oferta, la noche, el juicio).</summary>
        private RectTransform? _wideCard;

        /// <summary>
        /// Las decisiones que se quedaban bajo la escena (la llamada, la entrevista, la carta oferta, la noche y el
        /// juicio con el banco) también van como carta al centro (Isaias, 26-12-2026). Por dentro son las mismas:
        /// solo cambia dónde se dibujan. Queda justo encima de la pantalla principal y debajo de las demás.
        /// </summary>
        private void DrawInWideCard(System.Action draw)
        {
            float scrolled = 0f;
            if (_wideCard != null && _wideCard.GetComponentInChildren<ScrollRect>() is ScrollRect before)
            {
                scrolled = before.content.anchoredPosition.y;
            }

            CloseWideCard();
            RectTransform layer = UiFactory.Overlay(_safe, "Carta de la decisión", Theme.MomentShade);
            layer.SetSiblingIndex(_page.GetSiblingIndex() + 1);
            _wideCard = layer;
            RectTransform frame = UiFactory.Child(layer, "Marco");
            UiFactory.Stretch(frame);
            frame.offsetMin = new Vector2(CardMargin, CardBottom);
            frame.offsetMax = new Vector2(-CardMargin, -CardTop);
            VerticalLayoutGroup center = frame.gameObject.AddComponent<VerticalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = true;
            center.childForceExpandHeight = false;

            RectTransform content = UiFactory.ScrollColumn(frame, "Carta", 44, 20);
            RectTransform scroll = (RectTransform)content.parent!.parent!;
            LayoutElement size = scroll.GetComponent<LayoutElement>();
            size.flexibleHeight = 0;

            // Se dibuja con el mismo código de siempre, pero dentro de la carta.
            RectTransform sheet = _sheetBody;
            _sheetBody = content;
            try
            {
                draw();
            }
            finally
            {
                _sheetBody = sheet;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            size.preferredHeight = LayoutUtility.GetPreferredHeight(content);
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            content.anchoredPosition = new Vector2(0f, scrolled);
        }

        private void CloseWideCard()
        {
            if (_wideCard == null)
            {
                return;
            }

            GameObject old = _wideCard.gameObject;
            _wideCard = null;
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

        // ─── Piezas de esta pantalla ───

        /// <summary>Una pastilla redondeada que flota sobre la escena y se toca.</summary>
        private static RectTransform Pill(Transform parent, string name, Color back, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform pill = UiFactory.Child(parent, name);
            Image image = UiFactory.RoundedImage(pill.gameObject, back);
            Across(pill, 18, TextAnchor.MiddleCenter).padding = new RectOffset(30, 32, 8, 8);
            Button button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            return pill;
        }

        /// <summary>Ordena a los hijos de lado, cada uno con su ancho.</summary>
        private static HorizontalLayoutGroup Across(RectTransform rect, int spacing, TextAnchor alignment)
        {
            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        private static TextMeshProUGUI OneLine(TextMeshProUGUI label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }
}
