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
        /// <summary>Qué parte de la pantalla ocupa el bloque de un momento (en el boceto, 452 de 844).</summary>
        private const float ChildhoodBlockShare = 0.535f;

        /// <summary>Cuánto baja el borde diagonal del bloque hacia la izquierda.</summary>
        private const int ChildhoodSlant = 166;

        private const int ChildhoodSide = 60;
        private const int ChildhoodFace = 150;
        private const int ChildhoodCorner = 39;

        /// <summary>Con más letras que estas, el timbre va en su propia línea y no al lado de la cara.</summary>
        private const int ChildhoodStampBeside = 19;
        private const int ChildhoodYearsHeight = 255;

        /// <summary>Arriba, una barrita por momento: llenas las que ya viste. Va encima de la foto.</summary>
        public static RectTransform ChildhoodProgress(Transform parent, int step, int total)
        {
            RectTransform line = Line(parent, "Momentos");
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.offsetMin = new Vector2(39f, -61f);
            line.offsetMax = new Vector2(-39f, -44f);
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < total; i++)
            {
                RectTransform edge = UiFactory.Child(line, "Borde");
                Image back = Soft(edge.gameObject, Theme.ChildhoodBarEdge, 8f);
                back.raycastTarget = false;
                RectTransform fill = UiFactory.Child(edge, "Momento");
                UiFactory.Stretch(fill);
                fill.offsetMin = new Vector2(3f, 3f);
                fill.offsetMax = new Vector2(-3f, -3f);
                Image color = Soft(fill.gameObject, i <= step ? Color.white : Theme.ChildhoodBarNext, 5f);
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
            UnityEngine.UI.Button button = UiFactory.MakeButton(parent, text, Theme.CoverRound, Theme.AccentText, onClick, TextSize.Subtitle, ButtonHeight, 47);
            button.GetComponent<Image>().pixelsPerUnitMultiplier = DrawnCorner / (ButtonHeight / 2f);
            var rect = (RectTransform)button.transform;
            LayoutElement size = rect.TryGetComponent(out LayoutElement own) ? own : rect.gameObject.AddComponent<LayoutElement>();
            size.ignoreLayout = true;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-39f, -94f);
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
        /// <param name="names">Cómo se nombra a cada persona al lado de su cara.</param>
        /// <param name="dark">Alterna el fondo de los años que marcaron, para que dos seguidos no se vean iguales.</param>
        public static RectTransform ChildhoodBlock(Transform parent, ChildhoodStepView step, int ageBefore, bool dark, IReadOnlyList<Texture> faces, IReadOnlyList<string> names, string next, UnityAction onNext)
        {
            Color ink = Theme.ChildhoodInk(step.Kind, dark);
            Color fill = Theme.ChildhoodBlock(step.Kind, dark);

            RectTransform block = Stack(parent, "Momento", 33);
            block.anchorMin = new Vector2(0f, 0f);
            block.anchorMax = new Vector2(1f, 0f);
            block.pivot = new Vector2(0.5f, 0f);
            block.offsetMin = block.offsetMax = Vector2.zero;
            SlantBlock back = block.gameObject.AddComponent<SlantBlock>();
            back.color = fill;
            back.Slant = ChildhoodSlant;
            back.raycastTarget = false;
            block.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(ChildhoodSide, ChildhoodSide, 37, 72);
            block.gameObject.AddComponent<ShareOfHeight>().Share = ChildhoodBlockShare;
            block.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform ageLine = Line(block, "Edad");
            ageLine.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
            ageLine.GetComponent<HorizontalLayoutGroup>().spacing = 28;
            Color numberInk = Theme.ChildhoodNumber(step.Kind, dark);
            TextMeshProUGUI number = UiFactory.Label(ageLine, step.Age.ToString(CultureInfo.InvariantCulture), TextSize.Age,
                numberInk, FontStyles.Normal, Face.Title);
            number.lineSpacing = 0f;
            number.margin = new Vector4(0f, -46f, 0f, -128f);
            KeepWhole(number);
            if (step.Age > ageBefore)
            {
                Moves.Count(number, ageBefore, step.Age, n => decimal.Round(n).ToString(CultureInfo.InvariantCulture), 0.5f);
            }

            // "años" se apoya en la misma línea que el número.
            TextMeshProUGUI ageWord = UiFactory.Label(ageLine, step.AgeWord, TextSize.BigTitle, numberInk, FontStyles.Normal, Face.Title);
            ageWord.margin = new Vector4(0f, 0f, 0f, 14f);
            ageWord.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform words = Stack(block, "Qué pasó", 33);
            UiFactory.Label(words, step.Title, TextSize.Cover, ink, FontStyles.Normal, Face.Title);
            string line = step.Later.Length == 0 ? step.Line : char.ToUpper(step.Later[0], CultureInfo.InvariantCulture) + step.Later.Substring(1) + ". " + step.Line;
            if (line.Length > 0)
            {
                UiFactory.Label(words, line, TextSize.Lead, ink);
            }

            if (step.People.Count > 0 || step.Stamp.Length > 0)
            {
                RectTransform row = Line(block, "Con quién");
                row.GetComponent<HorizontalLayoutGroup>().spacing = 50;
                row.gameObject.AddComponent<LayoutElement>().minHeight = 161;
                for (int i = 0; i < step.People.Count; i++)
                {
                    ChildhoodPerson(row, faces[i], names[i], ink);
                }

                if (step.Stamp.Length > 0)
                {
                    string arrow = step.Kind == ChildhoodStepView.Good ? "▲ " : step.Kind == ChildhoodStepView.Error ? "▼ " : string.Empty;
                    bool beside = step.People.Count == 0 || (step.People.Count == 1 && step.Stamp.Length <= ChildhoodStampBeside && Settings.Letter == LetterSize.Normal);
                    RectTransform place = beside ? row : Line(block, "Lugar del timbre");
                    Moves.StampHit(ChildhoodStamp(place, arrow + step.Stamp, ink, fill, beside && step.People.Count > 0 ? TextSize.Emphasis : TextSize.Row), 0.55f);
                }
            }

            RectTransform gap = UiFactory.Child(block, "Aire");
            gap.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            ChildhoodNext(block, next, ink, fill, onNext);
            return block;
        }

        /// <summary>"Seguir": del color del bloque, con borde y letra de su tinta. No suena aquí: suena el cambio de página.</summary>
        private static void ChildhoodNext(Transform parent, string text, Color ink, Color fill, UnityAction onClick)
        {
            RectTransform rect = UiFactory.Column(parent, "Seguir", 20, 0);
            rect.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            rect.gameObject.AddComponent<LayoutElement>().minHeight = 155;
            Image edge = Framed(rect, ink, fill, ChildhoodCorner, 6f);
            UiFactory.Label(rect, text, TextSize.Title, ink, FontStyles.Normal, Face.Title).alignment = TextAlignmentOptions.Center;
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = edge;
            button.onClick.AddListener(onClick);
        }

        /// <summary>El timbre de un momento: redondeado, con la letra de los títulos y un poco girado. Al lado de una cara va un poco más chico.</summary>
        private static RectTransform ChildhoodStamp(Transform parent, string text, Color ink, Color fill, int size)
        {
            RectTransform stamp = Line(parent, "Timbre");
            stamp.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(36, 36, 18, 18);
            Framed(stamp, ink, fill, 17f, 8f).raycastTarget = false;
            KeepWhole(UiFactory.Label(stamp, text, size, ink, FontStyles.UpperCase, Face.Title));
            stamp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
            stamp.localEulerAngles = new Vector3(0f, 0f, 4f);
            return stamp;
        }

        /// <summary>Un fondo redondeado con borde de otro color. Devuelve el borde.</summary>
        private static Image Framed(RectTransform rect, Color edge, Color fill, float corner, float thick)
        {
            Image border = Soft(rect.gameObject, edge, corner);
            RectTransform inside = UiFactory.Child(rect, "Relleno");
            inside.SetAsFirstSibling();
            inside.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(thick, thick);
            inside.offsetMax = new Vector2(-thick, -thick);
            Soft(inside.gameObject, fill, corner - thick).raycastTarget = false;
            return border;
        }

        /// <summary>Con quién fue: su cara con la edad que tenía, en un círculo de borde blanco, y su nombre.</summary>
        private static void ChildhoodPerson(Transform parent, Texture face, string name, Color ink)
        {
            RectTransform who = Line(parent, name);
            who.GetComponent<HorizontalLayoutGroup>().spacing = 25;
            RingedFace(who, face, ChildhoodFace);
            KeepWhole(UiFactory.Label(who, name, TextSize.Subtitle, ink));
        }

        /// <summary>Una cara redonda con un borde blanco pegado.</summary>
        private static void RingedFace(Transform parent, Texture face, float size)
        {
            RectTransform box = UiFactory.Child(parent, "Cara con borde");
            LayoutElement fit = box.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = fit.preferredWidth = fit.minHeight = fit.preferredHeight = size;
            fit.flexibleWidth = 0;
            Centered(box, "Borde", size, Color.white);
            RectTransform inside = FaceShape(box, face, size - 16f);
            inside.anchorMin = inside.anchorMax = new Vector2(0.5f, 0.5f);
            inside.anchoredPosition = Vector2.zero;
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
        public static RectTransform ChildhoodCarnet(Transform parent, ChildhoodCarnetView carnet, Texture photo, Texture? homeFace)
        {
            RectTransform card = UiFactory.Column(parent, "Carnet", 44, 42);
            Soft(card.gameObject, Theme.Card).raycastTarget = false;

            RectTransform top = Line(card, "Quién eres");
            top.GetComponent<HorizontalLayoutGroup>().spacing = 39;
            top.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            RectTransform frame = UiFactory.Child(top, "Tu foto");
            LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
            frameSize.minWidth = frameSize.preferredWidth = 310;
            frameSize.minHeight = frameSize.preferredHeight = 377;
            frameSize.flexibleWidth = 0;
            Soft(frame.gameObject, Theme.PhotoEmpty, 22f).raycastTarget = false;
            frame.gameObject.AddComponent<Mask>();
            CoverImage(frame, "Foto", photo, 0.5f);

            RectTransform who = Stack(top, "Datos", 14);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string first = FirstName(carnet.You.Name);
            UiFactory.Label(who, first + "\n" + carnet.You.Name.Substring(first.Length).TrimStart(), TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(who, carnet.Place, TextSize.Subtitle, Theme.Ink);
            RectTransform home = Line(who, "Con quién vives");
            home.GetComponent<HorizontalLayoutGroup>().spacing = 19;
            if (homeFace != null)
            {
                RingedFace(home, homeFace, 94f);
            }

            UiFactory.Label(home, carnet.Home, TextSize.Subtitle, Theme.Ink).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform stats = Stack(card, "Cómo estás", 40);
            for (int i = 0; i < carnet.Stats.Count; i++)
            {
                ChildhoodStat(stats, carnet.Stats[i], 0.15f * i);
            }

            if (carnet.Average.Length > 0)
            {
                SettingRule(card);
                RectTransform marks = Line(card, "Notas");
                marks.GetComponent<HorizontalLayoutGroup>().spacing = 44;
                marks.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
                RectTransform average = Stack(marks, "Promedio", 0);
                KeepWhole(UiFactory.Label(average, carnet.Average, TextSize.Score, Theme.Ink, FontStyles.Normal, Face.Title));
                KeepWhole(UiFactory.Label(average, carnet.AverageTitle, TextSize.Emphasis, Theme.Ink));
                ChildhoodYears(marks, carnet.Years);
            }

            return card;
        }

        /// <summary>Una barra del carnet: su nombre, la barra que se llena y el número que sube. Si está baja va en rojo; el largo y el número dicen lo mismo sin el color.</summary>
        private static void ChildhoodStat(Transform parent, ChildhoodStatView stat, float delay)
        {
            Color tint = stat.IsLow ? Theme.Bad : Theme.StatFill;
            RectTransform row = Line(parent, stat.Label);
            TextMeshProUGUI label = UiFactory.Label(row, stat.Label, TextSize.Subtitle, Theme.Ink);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = Settings.Scaled(236);
            labelSize.flexibleWidth = 0;

            RectTransform bar = SoftMeter(row, stat.Value / 100f, tint, Theme.BarBack, null);
            var fill = (RectTransform)bar.Find("Relleno");
            Moves.Run(fill.gameObject, 0.7f, t => fill.anchorMax = new Vector2(Mathf.Clamp01(stat.Value / 100f) * t, 1f), delay);

            TextMeshProUGUI number = UiFactory.Label(row, stat.Value.ToString(CultureInfo.InvariantCulture), TextSize.Subtitle, stat.IsLow ? Theme.Bad : Theme.Ink, FontStyles.Normal, Face.Title);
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
            layout.spacing = 11;
            layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.LowerLeft;
            LayoutElement room = line.gameObject.AddComponent<LayoutElement>();
            room.minHeight = ChildhoodYearsHeight;
            room.flexibleWidth = 1;
            for (int i = 0; i < years.Count; i++)
            {
                RectTransform bar = UiFactory.Child(line, years[i].Mark);
                Image color = Soft(bar.gameObject, years[i].IsLastStage ? Theme.Good : Theme.BarBefore, 8f);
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
