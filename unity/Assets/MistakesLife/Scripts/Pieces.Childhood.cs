#nullable enable

using System.Collections.Generic;
using System.Globalization;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de "Tus 17 años" (rediseño aprobado por Isaias el 27-12-2026): la barrita de momentos, el
    /// bloque diagonal con la edad en grande y lo que pasó, y el carnet con que llegas al último año.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto mínimo del bloque de un momento: siempre queda a la vista la foto de arriba.</summary>
        private const int ChildhoodBlockHeight = 1010;

        /// <summary>Cuánto baja el borde diagonal del bloque hacia la izquierda.</summary>
        private const int ChildhoodSlant = 160;

        private const int ChildhoodSide = 60;
        private const int ChildhoodFaceWidth = 118;
        private const int ChildhoodYearsHeight = 150;

        /// <summary>Arriba, una barrita por momento: llenas las que ya viste. Va encima de la foto.</summary>
        public static RectTransform ChildhoodProgress(Transform parent, int step, int total)
        {
            RectTransform line = Line(parent, "Momentos");
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.offsetMin = new Vector2(36f, -56f);
            line.offsetMax = new Vector2(-36f, -36f);
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 12;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < total; i++)
            {
                RectTransform edge = UiFactory.Child(line, "Borde");
                Image back = edge.gameObject.AddComponent<Image>();
                back.color = Theme.ChildhoodBarEdge;
                back.raycastTarget = false;
                RectTransform fill = UiFactory.Child(edge, "Momento");
                UiFactory.Stretch(fill);
                fill.offsetMin = new Vector2(3f, 3f);
                fill.offsetMax = new Vector2(-3f, -3f);
                Image color = fill.gameObject.AddComponent<Image>();
                color.color = i <= step ? Color.white : Theme.ChildhoodBarNext;
                color.raycastTarget = false;
            }

            return line;
        }

        /// <summary>La foto grande de arriba, de lado a lado y sin estirarse. <paramref name="from"/>: desde qué parte del alto.</summary>
        public static RawImage ChildhoodPhoto(Transform parent, Texture picture, float focusY, float from)
        {
            RectTransform frame = UiFactory.Child(parent, "Foto del momento");
            frame.anchorMin = new Vector2(0f, from);
            frame.anchorMax = Vector2.one;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            return CoverImage(frame, "Foto", picture, focusY);
        }

        /// <summary>Una zona sin dibujo que se puede tocar (la foto, para avanzar o volver).</summary>
        public static void TouchArea(Transform parent, Vector2 from, Vector2 to, UnityAction onClick)
        {
            RectTransform area = UiFactory.Child(parent, "Zona de toque");
            area.anchorMin = from;
            area.anchorMax = to;
            area.offsetMin = area.offsetMax = Vector2.zero;
            Image image = area.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            UnityEngine.UI.Button button = area.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
        }

        /// <summary>El botón chico de arriba a la derecha, sobre la foto: "Saltar".</summary>
        public static UnityEngine.UI.Button ChildhoodSkip(Transform parent, string text, UnityAction onClick)
        {
            UnityEngine.UI.Button button = UiFactory.MakeButton(parent, text, Theme.Card, Theme.Ink, onClick, TextSize.Body, ButtonHeight, 44);
            var rect = (RectTransform)button.transform;
            LayoutElement size = rect.TryGetComponent(out LayoutElement own) ? own : rect.gameObject.AddComponent<LayoutElement>();
            size.ignoreLayout = true;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-36f, -84f);
            ContentSizeFitter fit = rect.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return button;
        }

        /// <summary>
        /// El bloque de un momento, pegado abajo: la edad en grande, qué pasó, con quién y, si se guardó o
        /// volvió, su timbre (el color nunca va solo). Crece hacia arriba si la letra es más grande.
        /// </summary>
        /// <param name="ageBefore">La edad del momento anterior: el número sube contando desde ahí.</param>
        /// <param name="dark">Alterna el fondo de los años que marcaron, para que dos seguidos no se vean iguales.</param>
        public static RectTransform ChildhoodBlock(Transform parent, ChildhoodStepView step, int ageBefore, bool dark, IReadOnlyList<Texture> faces, string next, UnityAction onNext)
        {
            Color ink = Theme.ChildhoodInk(step.Kind, dark);
            Color fill = Theme.ChildhoodBlock(step.Kind, dark);

            RectTransform block = Stack(parent, "Momento", 26);
            block.anchorMin = new Vector2(0f, 0f);
            block.anchorMax = new Vector2(1f, 0f);
            block.pivot = new Vector2(0.5f, 0f);
            block.offsetMin = block.offsetMax = Vector2.zero;
            SlantBlock back = block.gameObject.AddComponent<SlantBlock>();
            back.color = fill;
            back.Slant = ChildhoodSlant;
            back.raycastTarget = false;
            block.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(ChildhoodSide, ChildhoodSide, ChildhoodSlant - 40, 44);
            block.gameObject.AddComponent<LayoutElement>().minHeight = ChildhoodBlockHeight;
            block.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform ageLine = Line(block, "Edad");
            ageLine.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
            TextMeshProUGUI number = UiFactory.Label(ageLine, step.Age.ToString(CultureInfo.InvariantCulture), TextSize.Age,
                Theme.ChildhoodNumber(step.Kind, dark), FontStyles.Normal, Face.Title);
            number.lineSpacing = 0f;
            number.margin = new Vector4(0f, -40f, 0f, -50f);
            KeepWhole(number);
            if (step.Age > ageBefore)
            {
                Moves.Count(number, ageBefore, step.Age, n => decimal.Round(n).ToString(CultureInfo.InvariantCulture), 0.5f);
            }

            RectTransform ageWords = Stack(ageLine, "Años", 0);
            ageWords.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 14);
            ageWords.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(ageWords, step.AgeWord, TextSize.Title, ink, FontStyles.Normal, Face.Title);
            if (step.Later.Length > 0)
            {
                UiFactory.Label(ageWords, step.Later, TextSize.Body, ink, FontStyles.Bold);
            }

            RectTransform words = Stack(block, "Qué pasó", 14);
            UiFactory.Label(words, step.Title, TextSize.Cover, ink, FontStyles.Normal, Face.Title);
            if (step.Line.Length > 0)
            {
                UiFactory.Label(words, step.Line, TextSize.Subtitle, ink);
            }

            if (step.People.Count > 0)
            {
                ChildhoodPeople(block, step.People, faces, ink);
            }

            if (step.Stamp.Length > 0)
            {
                string arrow = step.Kind == ChildhoodStepView.Good ? "▲ " : step.Kind == ChildhoodStepView.Error ? "▼ " : string.Empty;
                RectTransform place = UiFactory.Child(block, "Lugar del timbre");
                place.gameObject.AddComponent<LayoutElement>().minHeight = 120;
                RectTransform stamp = Stamp(place, arrow + step.Stamp, new Vector2(0f, 0.5f), new Vector2(4f, 0f), ink, fill, Face.Mono);
                Moves.StampHit(stamp, 0.55f);
            }

            RectTransform gap = UiFactory.Child(block, "Aire");
            gap.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            UnityEngine.UI.Button button = Button(block, next, ButtonKind.Primary, onNext);
            if (step.Kind == ChildhoodStepView.Kept)
            {
                // Sobre el bloque amarillo el botón amarillo no se vería.
                button.GetComponent<Image>().color = Theme.Brand;
                button.GetComponentInChildren<TextMeshProUGUI>().color = Theme.BrandInk;
            }

            return block;
        }

        /// <summary>Con quién fue: su foto carnet con la edad que tenía, su nombre y qué es tuyo.</summary>
        private static void ChildhoodPeople(Transform parent, IReadOnlyList<HomeMemberView> people, IReadOnlyList<Texture> faces, Color ink)
        {
            RectTransform line = Line(parent, "Con quién");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 20;
            for (int i = 0; i < people.Count; i++)
            {
                Carnet(line, faces[i], ChildhoodFaceWidth);
                RectTransform who = Stack(line, "Nombre", 0);
                who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(who, FirstName(people[i].Name), TextSize.Body, ink, FontStyles.Bold);
                if (people[i].Relation.Length > 0)
                {
                    UiFactory.Label(who, people[i].Relation, TextSize.Note, ink);
                }
            }
        }

        private static string FirstName(string name)
        {
            int space = name.IndexOf(' ');
            return space < 0 ? name : name.Substring(0, space);
        }

        /// <summary>
        /// El carnet con que llegas al último año: tu foto, con quién vives, cuatro barras que se llenan al
        /// llegar y tus notas de cada año.
        /// </summary>
        public static RectTransform ChildhoodCarnet(Transform parent, ChildhoodCarnetView carnet, Texture photo)
        {
            RectTransform card = UiFactory.Column(parent, "Carnet", 44, 34, Theme.Card);

            RectTransform top = Line(card, "Quién eres");
            top.GetComponent<HorizontalLayoutGroup>().spacing = 36;
            Carnet(top, photo, 290);
            RectTransform who = Stack(top, "Datos", 10);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(who, carnet.You.Name, TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(who, carnet.Place, TextSize.Body, Theme.Ink);
            UiFactory.Label(who, carnet.Home, TextSize.Body, Theme.MutedInk);

            RectTransform stats = Stack(card, "Cómo estás", 18);
            for (int i = 0; i < carnet.Stats.Count; i++)
            {
                ChildhoodStat(stats, carnet.Stats[i], 0.15f * i);
            }

            if (carnet.Average.Length > 0)
            {
                Rule(card);
                RectTransform marks = Line(card, "Notas");
                TextMeshProUGUI title = UiFactory.Label(marks, carnet.AverageTitle, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                KeepWhole(UiFactory.Label(marks, carnet.Average, TextSize.Amount, Theme.Ink, FontStyles.Normal, Face.Title));
                ChildhoodYears(card, carnet.Years);
            }

            return card;
        }

        /// <summary>Una barra del carnet: su nombre, la barra que se llena y el número que sube. Si está baja, lo dice.</summary>
        private static void ChildhoodStat(Transform parent, ChildhoodStatView stat, float delay)
        {
            Color tint = stat.IsLow ? Theme.Bad : Theme.StatFill;
            RectTransform row = Line(parent, stat.Label);
            TextMeshProUGUI label = UiFactory.Label(row, stat.IsLow ? stat.Label + ", " + stat.LowWord : stat.Label, TextSize.Body, stat.IsLow ? Theme.Bad : Theme.Ink, stat.IsLow ? FontStyles.Bold : FontStyles.Normal);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = Settings.Scaled(300);
            labelSize.flexibleWidth = 0;

            RectTransform bar = Meter(row, stat.Value / 100f, RowTone.Normal);
            bar.GetComponent<LayoutElement>().flexibleWidth = 1;
            bar.GetComponent<Image>().color = Theme.BarBack;
            var fill = (RectTransform)bar.Find("Relleno");
            fill.GetComponent<Image>().color = tint;
            Moves.Run(fill.gameObject, 0.7f, t => fill.anchorMax = new Vector2(Mathf.Clamp01(stat.Value / 100f) * t, 1f), delay);

            TextMeshProUGUI number = UiFactory.Label(row, stat.Value.ToString(CultureInfo.InvariantCulture), TextSize.Emphasis, stat.IsLow ? Theme.Bad : Theme.Ink, FontStyles.Normal, Face.Title);
            number.alignment = TextAlignmentOptions.Right;
            LayoutElement numberSize = number.gameObject.AddComponent<LayoutElement>();
            numberSize.minWidth = numberSize.preferredWidth = Settings.Scaled(90);
            Moves.Count(number, 0, stat.Value, n => decimal.Round(n).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Tus notas de cada año del colegio, de la primera a la última; las que cuentan en el promedio van llenas.</summary>
        private static void ChildhoodYears(Transform parent, IReadOnlyList<ChildhoodYearView> years)
        {
            RectTransform line = Line(parent, "Cada año");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.LowerLeft;
            line.gameObject.AddComponent<LayoutElement>().minHeight = ChildhoodYearsHeight;
            for (int i = 0; i < years.Count; i++)
            {
                RectTransform bar = UiFactory.Child(line, years[i].Mark);
                Image color = bar.gameObject.AddComponent<Image>();
                color.color = years[i].IsLastStage ? Theme.StatFill : Theme.BarBefore;
                color.raycastTarget = false;
                LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
                float height = ChildhoodYearsHeight * years[i].Height;
                size.flexibleWidth = 1;
                size.minHeight = size.preferredHeight = height;
                bar.pivot = new Vector2(0.5f, 0f);
                Moves.Run(bar.gameObject, 0.5f, t => bar.localScale = new Vector3(1f, t, 1f), 0.4f + (0.04f * i));
            }
        }
    }
}
