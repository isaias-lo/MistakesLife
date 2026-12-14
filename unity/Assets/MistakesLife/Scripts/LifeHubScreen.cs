#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu vida" (reemplaza a "Más"; opción A aprobada por Isaias el 14-12-2026, bocetos MA2 y MA2b): toda la
    /// pantalla, sin franja azul ni título grande. Arriba tu foto (abre Tu historia, idea 53), la lupa (idea 52)
    /// y cerrar; después "Te espera" con lo pendiente de todos los grupos (idea 46) y los cinco grupos fijos, como
    /// las secciones de BitLife: cada uno con su color, su número rojo, la línea de cómo vas (idea 47) y cuántas
    /// cosas tiene. Al tocar un grupo se ven sus módulos en subgrupos; lo que todavía no tienes va al final con
    /// candado y lo que pide la vida real (idea 48), y lo recién abierto llega con el timbre NUEVO una vez (idea 49).
    /// Solo dibuja lo que da <see cref="LifePresenter.LifeGroups"/>; qué pantalla abre cada módulo lo decide
    /// <see cref="ModuleChosen"/>.
    /// </summary>
    public sealed class LifeHubScreen
    {
        private readonly Transform _parent;
        private readonly Texture _portrait;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private RectTransform _searchBox = null!;
        private TMP_InputField _search = null!;
        private TextMeshProUGUI _title = null!;
        private TextMeshProUGUI _subtitle = null!;
        private TextMeshProUGUI _closeMark = null!;
        private LifePresenter? _presenter;
        private string? _group;
        private bool _searching;
        private string _query = string.Empty;

        public LifeHubScreen(Transform parent, Texture portrait)
        {
            _parent = parent;
            _portrait = portrait;
        }

        /// <summary>Se llama al tocar un módulo abierto, con su id ("salud", "donde_vives", "testamento"…).</summary>
        public Action<string>? ModuleChosen { get; set; }

        /// <summary>Se llama al tocar tu foto: abre Tu historia.</summary>
        public Action? PhotoChosen { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre Tu vida con los cinco grupos.</summary>
        public void Show(LifePresenter presenter)
        {
            Open(presenter, null);
        }

        /// <summary>Abre Tu vida directo en un grupo (desde una línea de "Te espera" y para las capturas).</summary>
        public void ShowGroup(LifePresenter presenter, string groupId)
        {
            Open(presenter, groupId);
        }

        public void Close()
        {
            if (_layer == null || !_layer.gameObject.activeSelf)
            {
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            _layer.gameObject.SetActive(false);
        }

        private void Open(LifePresenter presenter, string? groupId)
        {
            Ensure();
            _presenter = presenter;
            _group = groupId;
            _searching = false;
            _query = string.Empty;
            _search.SetTextWithoutNotify(string.Empty);
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
        }

        /// <summary>Atrás: de la búsqueda o de un grupo vuelve a los grupos; de los grupos, cierra.</summary>
        private void Back()
        {
            if (_presenter != null && (_searching || _group != null))
            {
                Sounds.Play(Sound.PageTurn);
                _searching = false;
                _group = null;
                Draw();
                return;
            }

            Close();
        }

        private void ToggleSearch()
        {
            Sounds.Play(Sound.PencilTap);
            _searching = !_searching;
            _group = null;
            _query = string.Empty;
            _search.SetTextWithoutNotify(string.Empty);
            Draw();
            if (_searching)
            {
                _search.ActivateInputField();
            }
        }

        private void Draw()
        {
            if (_presenter == null)
            {
                return;
            }

            LifePresenter presenter = _presenter;
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            LifeGroupsView view = presenter.LifeGroups();
            HashSet<string> seen = Seen(presenter, view);
            LifeSnapshot life = presenter.Snapshot();
            _searchBox.gameObject.SetActive(_searching);
            _closeMark.text = _group != null || _searching ? "‹" : "×";

            if (_searching)
            {
                _title.text = presenter.Text("ui.vida.titulo");
                _subtitle.text = presenter.Text("ui.vida.buscar");
                DrawSearch(presenter, view, seen);
            }
            else if (_group != null && view.Groups.FirstOrDefault(g => g.Id == _group) is LifeGroupView group)
            {
                _title.text = group.Title;
                _subtitle.text = Count(presenter, group.Count);
                DrawGroup(presenter, group, seen);
                MarkSeen(presenter, seen, group.Modules.Where(m => m.IsOpen).Select(m => m.Id));
            }
            else
            {
                _group = null;
                _title.text = presenter.Text("ui.vida.titulo");
                _subtitle.text = presenter.Text("ui.vida.quien", ShortName(life.PlayerName), life.AgeInYears, life.Place);
                DrawWaiting(presenter, view);
                foreach (LifeGroupView each in view.Groups)
                {
                    GroupCard(presenter, each, each.Modules.Any(m => m.IsOpen && !seen.Contains(m.Id)));
                }

                TextMeshProUGUI foot = UiFactory.Label(_body, presenter.Text("ui.vida.pie"), TextSize.Note, Theme.MutedInk);
                foot.margin = new Vector4(8f, 6f, 8f, 0f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
        }

        // ─── Los cinco grupos ───

        /// <summary>"Te espera": el papel beige con lo pendiente de todos los grupos, cada línea con su motivo.</summary>
        private void DrawWaiting(LifePresenter presenter, LifeGroupsView view)
        {
            RectTransform card = UiFactory.Column(_body, "Te espera", 36, 14, Theme.Paper);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 30, 34);
            string kicker = presenter.Text("ui.vida.espera").ToUpperInvariant() + (view.Waiting.Count > 0 ? " · " + view.Waiting.Count : string.Empty);
            TextMeshProUGUI head = UiFactory.Label(card, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            head.characterSpacing = 2f;
            if (view.Waiting.Count == 0)
            {
                UiFactory.Label(card, presenter.Text("ui.vida.nada_espera"), TextSize.Body, Theme.PaperInk);
                return;
            }

            foreach (LifeWaitingView waiting in view.Waiting)
            {
                RectTransform row = Row(card, waiting.Title, 20);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 8, 8);
                Icons.Place(row, ModuleIcon(waiting.ModuleId), 52f, Theme.PaperInk);
                TextMeshProUGUI line = UiFactory.Label(row, $"<b>{waiting.Title}</b> · {waiting.Detail}", TextSize.Body, Theme.PaperInk);
                line.richText = true;
                line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string module = waiting.ModuleId;
                Touch(row, () => Choose(module));
            }
        }

        /// <summary>Un grupo: el lomo de su color con su ícono, el nombre con el número rojo, cómo vas y cuántas cosas tiene.</summary>
        private void GroupCard(LifePresenter presenter, LifeGroupView group, bool fresh)
        {
            RectTransform card = UiFactory.Child(_body, group.Title);
            Image back = UiFactory.RoundedImage(card.gameObject, Theme.LifeHubCard);
            HorizontalLayoutGroup layout = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            card.gameObject.AddComponent<LayoutElement>().minHeight = 236;

            RectTransform spine = UiFactory.Child(card, "Lomo");
            UiFactory.RoundedImage(spine.gameObject, Theme.LifeGroup(group.Id));
            LayoutElement spineSize = spine.gameObject.AddComponent<LayoutElement>();
            spineSize.minWidth = spineSize.preferredWidth = 172;
            CenterIcon(spine, GroupIcon(group.Id), 92f, Theme.LifeHubBadgeInk);

            RectTransform middle = UiFactory.Column(card, "Texto", 0, 10);
            middle.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 16, 28, 28);
            middle.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            middle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform titleRow = Row(middle, "Nombre", 16);
            UiFactory.Label(titleRow, group.Title, TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            if (group.Badge > 0)
            {
                Badge(titleRow, group.Badge);
            }

            UiFactory.Label(middle, group.Line, TextSize.Body, Theme.MutedInk);
            RectTransform chips = Row(middle, "Modulos", 10);
            foreach (LifeModuleView module in group.Modules.Take(6))
            {
                RectTransform chip = UiFactory.Child(chips, module.Id);
                UiFactory.RoundedImage(chip.gameObject, Theme.LifeHubChip);
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minWidth = chipSize.preferredWidth = 64;
                chipSize.minHeight = chipSize.preferredHeight = 64;
                CenterIcon(chip, module.IsOpen ? ModuleIcon(module.Id) : Icons.Lock, 40f, Theme.MutedInk);
            }

            UiFactory.Label(chips, Count(presenter, group.Count), TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            Chevron(card);
            if (fresh)
            {
                Pieces.Stamp(card, presenter.Text("ui.vida.nuevo"), new Vector2(1f, 1f), new Vector2(-24f, 20f), Theme.Accent, Theme.LifeHubCard, Face.Mono);
            }

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            string id = group.Id;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                _group = id;
                Draw();
            });
        }

        // ─── Dentro de un grupo ───

        /// <summary>Un grupo por dentro: sus módulos en subgrupos y, al final, lo que todavía no tienes.</summary>
        private void DrawGroup(LifePresenter presenter, LifeGroupView group, HashSet<string> seen)
        {
            RectTransform band = UiFactory.Child(_body, "Franja del grupo");
            UiFactory.RoundedImage(band.gameObject, Theme.LifeGroup(group.Id));
            HorizontalLayoutGroup bandRow = band.gameObject.AddComponent<HorizontalLayoutGroup>();
            bandRow.padding = new RectOffset(40, 40, 32, 32);
            bandRow.spacing = 28;
            bandRow.childAlignment = TextAnchor.MiddleLeft;
            bandRow.childControlWidth = true;
            bandRow.childControlHeight = true;
            bandRow.childForceExpandWidth = false;
            bandRow.childForceExpandHeight = false;
            Icons.Place(band, GroupIcon(group.Id), 96f, Theme.LifeHubBadgeInk);
            TextMeshProUGUI line = UiFactory.Label(band, group.Line, TextSize.Emphasis, Theme.LifeHubBadgeInk, FontStyles.Bold);
            line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            foreach (IGrouping<string, LifeModuleView> section in group.Modules.Where(m => m.IsOpen).GroupBy(m => m.Section))
            {
                Kicker(section.Key);
                foreach (LifeModuleView module in section)
                {
                    ModuleRow(presenter, group.Id, module, !seen.Contains(module.Id));
                }
            }

            List<LifeModuleView> locked = group.Modules.Where(m => !m.IsOpen).ToList();
            if (locked.Count > 0)
            {
                Kicker(presenter.Text("ui.vida.todavia_no"));
                foreach (LifeModuleView module in locked)
                {
                    ModuleRow(presenter, group.Id, module, false);
                }
            }
        }

        /// <summary>
        /// Un módulo: su ícono en el color del grupo, el nombre con su número, cómo vas y la flecha. Si está
        /// cerrado: candado, letra apagada y lo que pide la vida real, sin flecha ni toque.
        /// </summary>
        private void ModuleRow(LifePresenter presenter, string groupId, LifeModuleView module, bool fresh)
        {
            RectTransform row = UiFactory.Child(_body, module.Title);
            Image back = UiFactory.RoundedImage(row.gameObject, Theme.LifeHubCard);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 16, 26, 26);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight + 40;

            RectTransform chip = UiFactory.Child(row, "Icono");
            UiFactory.RoundedImage(chip.gameObject, module.IsOpen ? Theme.LifeGroup(groupId) : Theme.LifeHubChip);
            LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
            chipSize.minWidth = chipSize.preferredWidth = 104;
            chipSize.minHeight = chipSize.preferredHeight = 104;
            CenterIcon(chip, module.IsOpen ? ModuleIcon(module.Id) : Icons.Lock, 60f, module.IsOpen ? Theme.LifeHubBadgeInk : Theme.MutedInk);

            RectTransform text = UiFactory.Column(row, "Texto", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform titleRow = Row(text, "Nombre", 16);
            UiFactory.Label(titleRow, module.Title, TextSize.Emphasis, module.IsOpen ? Theme.Ink : Theme.MutedInk, FontStyles.Bold);
            if (module.Badge > 0)
            {
                Badge(titleRow, module.Badge);
            }

            UiFactory.Label(text, module.Locked ?? module.Line, TextSize.Body, Theme.MutedInk);
            if (!module.IsOpen)
            {
                return;
            }

            Chevron(row);
            if (fresh)
            {
                Pieces.Stamp(row, presenter.Text("ui.vida.nuevo"), new Vector2(1f, 1f), new Vector2(-64f, 18f), Theme.Accent, Theme.LifeHubCard, Face.Mono);
            }

            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            string id = module.Id;
            button.onClick.AddListener(() => Choose(id));
        }

        // ─── Buscar (idea 52) ───

        /// <summary>Lo que calza con lo escrito, en cualquier grupo; con la caja vacía, todos los módulos por grupo.</summary>
        private void DrawSearch(LifePresenter presenter, LifeGroupsView view, HashSet<string> seen)
        {
            string query = Plain(_query);
            bool any = false;
            foreach (LifeGroupView group in view.Groups)
            {
                List<LifeModuleView> found = group.Modules
                    .Where(m => query.Length == 0 || Plain(m.Title).Contains(query) || Plain(m.Line).Contains(query) || Plain(group.Title).Contains(query))
                    .ToList();
                if (found.Count == 0)
                {
                    continue;
                }

                any = true;
                Kicker(group.Title);
                foreach (LifeModuleView module in found)
                {
                    ModuleRow(presenter, group.Id, module, module.IsOpen && !seen.Contains(module.Id));
                }
            }

            if (!any)
            {
                UiFactory.Label(_body, presenter.Text("ui.vida.sin_resultados"), TextSize.Body, Theme.MutedInk);
            }
        }

        /// <summary>Sin tildes ni mayúsculas, para que "dónde" y "donde" sean lo mismo.</summary>
        private static string Plain(string text)
        {
            string decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var plain = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    plain.Append(c);
                }
            }

            return plain.ToString().Trim();
        }

        // ─── Timbre NUEVO (idea 49) ───

        /// <summary>
        /// Los módulos que ya viste en esta vida (se guarda en el teléfono, como la configuración). La primera vez
        /// que se abre Tu vida en una vida se anotan todos los abiertos, para que el timbre salga solo con lo que
        /// se abra después (te dan la licencia, firmas un arriendo).
        /// </summary>
        private static HashSet<string> Seen(LifePresenter presenter, LifeGroupsView view)
        {
            string key = SeenKey(presenter);
            if (!PlayerPrefs.HasKey(key))
            {
                var first = new HashSet<string>(view.Groups.SelectMany(g => g.Modules).Where(m => m.IsOpen).Select(m => m.Id));
                PlayerPrefs.SetString(key, string.Join(",", first));
                PlayerPrefs.Save();
                return first;
            }

            return new HashSet<string>(PlayerPrefs.GetString(key).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static void MarkSeen(LifePresenter presenter, HashSet<string> seen, IEnumerable<string> ids)
        {
            bool changed = false;
            foreach (string id in ids)
            {
                changed |= seen.Add(id);
            }

            if (changed)
            {
                PlayerPrefs.SetString(SeenKey(presenter), string.Join(",", seen));
                PlayerPrefs.Save();
            }
        }

        private static string SeenKey(LifePresenter presenter)
        {
            LifeSnapshot life = presenter.Snapshot();
            return "tu_vida_visto_" + life.Seed.ToString(CultureInfo.InvariantCulture) + "_" + life.Generation.ToString(CultureInfo.InvariantCulture);
        }

        // ─── Piezas ───

        private void Choose(string moduleId)
        {
            if (_presenter != null)
            {
                MarkSeen(_presenter, Seen(_presenter, _presenter.LifeGroups()), new[] { moduleId });
            }

            Sounds.Play(Sound.PageTurn);
            _layer!.gameObject.SetActive(false);
            ModuleChosen?.Invoke(moduleId);
        }

        private void Kicker(string text)
        {
            TextMeshProUGUI kicker = UiFactory.Label(_body, text.ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            kicker.characterSpacing = 2f;
            kicker.margin = new Vector4(8f, 18f, 8f, 0f);
        }

        /// <summary>El número rojo: cuántas cosas esperan (con número, nunca solo un punto de color).</summary>
        private static void Badge(Transform parent, int count)
        {
            RectTransform badge = UiFactory.Child(parent, "Numero");
            UiFactory.RoundedImage(badge.gameObject, Theme.LifeHubBadge);
            HorizontalLayoutGroup layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            UiFactory.Label(badge, count.ToString(CultureInfo.InvariantCulture), TextSize.Note, Theme.LifeHubBadgeInk, FontStyles.Bold, Face.Mono);
        }

        private static void Chevron(Transform parent)
        {
            TextMeshProUGUI arrow = UiFactory.Label(parent, "›", TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold);
            arrow.alignment = TextAlignmentOptions.Center;
            LayoutElement size = arrow.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 64;
        }

        private static void Touch(RectTransform row, UnityEngine.Events.UnityAction action)
        {
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
        }

        private static RectTransform Row(Transform parent, string name, int spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static string Count(LifePresenter presenter, int count) =>
            count == 1 ? presenter.Text("ui.vida.una_cosa") : presenter.Text("ui.vida.cosas", count);

        private static string ShortName(string fullName)
        {
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts[0] : fullName;
        }

        /// <summary>El ícono de cada grupo.</summary>
        public static string GroupIcon(string groupId)
        {
            switch (groupId)
            {
                case "cuerpo": return Icons.Health;
                case "casa": return Icons.Home;
                case "pega": return Icons.Work;
                case "tiempo": return Icons.FreeTime;
                default: return Icons.Law;
            }
        }

        /// <summary>El ícono de cada módulo (uno nuevo agrega aquí su línea).</summary>
        public static string ModuleIcon(string moduleId)
        {
            switch (moduleId)
            {
                case "salud": return Icons.Health;
                case "estados": return Icons.Status;
                case "donde_vives": return Icons.Home;
                case "trabajo": return Icons.Work;
                case "tiempo_libre": return Icons.FreeTime;
                case "barrio": return Icons.People;
                case "tramites": return Icons.Law;
                case "testamento": return Icons.Folder;
                default: return Icons.LifeHub;
            }
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu vida", Theme.LifeHubBack);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(36, 36, 36, 0);
            page.spacing = 24;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba, compacto y sin franja: tu foto (abre Tu historia), el nombre, la lupa y cerrar.
            RectTransform top = Row(_layer, "Arriba", 24);
            // La foto va directo en la fila (dentro de otra caja con su propio orden se estiraba a lo alto).
            RawImage photo = ProfileScreen.PortraitImage(top, _portrait, 120);
            Image ring = photo.transform.parent!.parent!.GetComponent<Image>();
            ring.raycastTarget = true;
            Button photoButton = ring.gameObject.AddComponent<Button>();
            photoButton.targetGraphic = ring;
            photoButton.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                PhotoChosen?.Invoke();
            });
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _title = UiFactory.Label(names, string.Empty, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            _subtitle = UiFactory.Label(names, string.Empty, TextSize.Note, Theme.MutedInk);
            CenterIcon(RoundButton(top, "Buscar", ToggleSearch), Icons.Search, 52f, Theme.Ink);
            RectTransform close = RoundButton(top, "Cerrar", Back);
            _closeMark = UiFactory.Label(close, "×", TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(_closeMark.rectTransform);
            _closeMark.alignment = TextAlignmentOptions.Center;

            // La caja de buscar: aparece al tocar la lupa.
            _searchBox = UiFactory.Child(_layer, "Caja de buscar");
            Image boxBack = UiFactory.RoundedImage(_searchBox.gameObject, Theme.Paper);
            LayoutElement boxSize = _searchBox.gameObject.AddComponent<LayoutElement>();
            boxSize.minHeight = boxSize.preferredHeight = UiFactory.MinButtonHeight;
            RectTransform area = UiFactory.Child(_searchBox, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(32f, 12f);
            area.offsetMax = new Vector2(-32f, -12f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperMutedInk);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI typed = UiFactory.Label(area, string.Empty, TextSize.Emphasis, Theme.PaperInk);
            UiFactory.Stretch(typed.rectTransform);
            typed.alignment = TextAlignmentOptions.MidlineLeft;
            _search = _searchBox.gameObject.AddComponent<TMP_InputField>();
            _search.targetGraphic = boxBack;
            _search.textViewport = area;
            _search.textComponent = typed;
            _search.placeholder = placeholder;
            _search.fontAsset = typed.font;
            _search.pointSize = typed.fontSize;
            _search.lineType = TMP_InputField.LineType.SingleLine;
            _search.onValueChanged.AddListener(text =>
            {
                _query = text;
                Draw();
            });
            _searchBox.gameObject.SetActive(false);

            _body = UiFactory.ScrollColumn(_layer, "Lista", 0, 20);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 48);
            _layer.gameObject.SetActive(false);
        }

        /// <summary>Un botón redondo del tamaño de un dedo (buscar, cerrar).</summary>
        private static RectTransform RoundButton(Transform parent, string name, UnityEngine.Events.UnityAction action)
        {
            RectTransform round = UiFactory.Child(parent, name);
            Image back = round.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.LifeHubChip;
            LayoutElement size = round.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = Pieces.ButtonHeight;
            size.minHeight = size.preferredHeight = Pieces.ButtonHeight;
            Button button = round.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(action);
            return round;
        }

        /// <summary>Un ícono al centro de su cuadro (el lomo de un grupo, el cuadrito de un módulo, un botón redondo).</summary>
        public static void CenterIcon(Transform parent, string icon, float size, Color color)
        {
            Image image = Icons.Place(parent, icon, size, color);
            image.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
        }
    }
}
