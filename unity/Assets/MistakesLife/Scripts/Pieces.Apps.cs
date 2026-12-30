#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de las pantallas que pasan DENTRO de una app (regla de Isaias del 07-12-2026: "cuando
    /// tiene que hacerse algo en la app, se tiene que sentir algo en la app"). El ejemplo modelo es el
    /// rediseño de Arrendarla en Mi Techo y Mudate (https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL):
    /// la franja con el logo (nunca el nombre escrito), bloques separados con una idea cada uno, el aviso
    /// como lo ven los demás, cajas que se comparan, personas con cara de carnet en una carta que se
    /// desliza, recibos con timbre. Todo toma los colores de la marca de la app (<see cref="AppBrand"/>).
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lado del logo en la franja de arriba de una app.</summary>
        public const int AppBarLogo = 96;

        /// <summary>
        /// El logo de una app (<see cref="AppLogos"/>): el cuadro redondeado de su color con el símbolo
        /// encima, o solo el símbolo. Si la app todavía no tiene logo, queda el cuadro de su color.
        /// </summary>
        public static RectTransform AppLogo(Transform parent, string appId, float size, bool withTile = true)
        {
            RectTransform box = UiFactory.Child(parent, "Logo " + appId);
            LayoutElement layout = box.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            layout.flexibleWidth = 0;
            if (withTile)
            {
                UiFactory.RoundedImage(box.gameObject, Theme.AppLogoTile(appId)).raycastTarget = false;
            }

            if (AppLogos.Has(appId))
            {
                Image symbol = Icons.Place(box, "logo." + appId, size, withTile ? Theme.AppLogoInk(appId) : Theme.AppLogoMark(appId));
                symbol.GetComponent<LayoutElement>().ignoreLayout = true;
                RectTransform rect = symbol.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
            }

            return box;
        }

        /// <summary>
        /// El logo falso de una estafa (idea 5 de los logos): el de la app verdadera, pero con otro tono y
        /// el símbolo un poco más chico y corrido. Quien mira con atención lo nota, como en la vida real.
        /// </summary>
        /// <summary>
        /// Los sellos de las apps en Tu vida (idea 14 de los logos, aprobada por Isaias el 07-12-2026): sus
        /// logos chicos, pegados en la esquina de arriba a la derecha de un recorte (fuera de su orden), como
        /// estampillas. Lo que pasó en Flechazo lleva el de Flechazo; en tu banco, el de tu banco.
        /// </summary>
        public static RectTransform AppSeals(Transform card, IReadOnlyList<string> logoIds)
        {
            RectTransform seals = UiFactory.Child(card, "Sellos de las apps");
            seals.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            seals.anchorMin = seals.anchorMax = seals.pivot = new Vector2(1f, 1f);
            seals.anchoredPosition = new Vector2(-AppSealInset, -AppSealInset);
            HorizontalLayoutGroup row = seals.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childAlignment = TextAnchor.UpperRight;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            seals.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach (string logoId in logoIds)
            {
                AppLogo(seals, logoId, AppSealSize);
            }

            return seals;
        }

        /// <summary>El sello de una app sobre lo que pasó en la línea de tu vida (idea 14), a la izquierda y en su tamaño.</summary>
        public static RectTransform AppSeal(Transform parent, string logoId)
        {
            RectTransform row = Line(parent, "Sello de la app");
            AppLogo(row, logoId, AppSealSize);
            return row;
        }

        /// <summary>Lado del sello de una app en Tu vida y cuánto se entra desde la esquina.</summary>
        public const int AppSealSize = 48;
        private const int AppSealInset = 18;

        public static RectTransform FakeAppLogo(Transform parent, string appId, float size)
        {
            RectTransform box = UiFactory.Child(parent, "Logo falso " + appId);
            LayoutElement layout = box.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            layout.flexibleWidth = 0;
            UiFactory.RoundedImage(box.gameObject, Theme.AppLogoFakeTile(appId)).raycastTarget = false;
            if (AppLogos.Has(appId))
            {
                float symbolSize = size * FakeLogoShrink;
                Image symbol = Icons.Place(box, "logo." + appId, symbolSize, Theme.AppLogoInk(appId));
                symbol.GetComponent<LayoutElement>().ignoreLayout = true;
                RectTransform rect = symbol.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(size * FakeLogoShift, -size * FakeLogoShift);
            }

            return box;
        }

        /// <summary>Cuánto más chico va el símbolo del logo falso.</summary>
        private const float FakeLogoShrink = 0.86f;

        /// <summary>Cuánto se corre el símbolo del logo falso (parte del lado del logo).</summary>
        private const float FakeLogoShift = 0.04f;

        /// <summary>
        /// La franja de arriba de una app: Volver, el logo de la app (no su nombre) y, a la derecha, en qué
        /// página estás ("Tu aviso").
        /// </summary>
        public static RectTransform AppTopBar(Transform parent, AppBrand brand, string page, UnityAction onBack)
        {
            RectTransform bar = UiFactory.Child(parent, "Franja de la app");
            bar.gameObject.AddComponent<Image>().color = brand.Header;
            HorizontalLayoutGroup layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 40, 22, 22);
            layout.spacing = 28;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            RectTransform back = UiFactory.Child(bar, "Volver");
            Image backImage = back.gameObject.AddComponent<Image>();
            backImage.sprite = Straight;
            backImage.type = Image.Type.Sliced;
            backImage.color = brand.Card;
            UnityEngine.UI.Button button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = backImage;
            button.onClick.AddListener(onBack);
            LayoutElement backSize = back.gameObject.AddComponent<LayoutElement>();
            backSize.minWidth = backSize.preferredWidth = ButtonHeight;
            backSize.minHeight = backSize.preferredHeight = ButtonHeight;
            TextMeshProUGUI arrow = UiFactory.Label(back, "‹", TextSize.BigTitle, brand.Ink, FontStyles.Bold);
            UiFactory.Stretch(arrow.rectTransform);
            arrow.alignment = TextAlignmentOptions.Center;

            AppLogo(bar, brand.Id, AppBarLogo);

            TextMeshProUGUI name = UiFactory.Label(bar, page, TextSize.Note, brand.MutedInk, FontStyles.Bold, Face.Mono);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            name.alignment = TextAlignmentOptions.Right;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            return bar;
        }

        /// <summary>Un bloque de una app: tarjeta del color de la marca, con su borde, que separa una idea de la otra.</summary>
        public static RectTransform AppCard(Transform parent, AppBrand brand, int padding = 32, int spacing = 14)
        {
            RectTransform card = UiFactory.Column(parent, "Bloque", padding, spacing, brand.Card);
            Edge(card, brand.Border);
            return card;
        }

        /// <summary>El título chico de un bloque de una app, en el color de la marca.</summary>
        public static TextMeshProUGUI AppKicker(Transform parent, AppBrand brand, string text) =>
            UiFactory.Label(parent, text, TextSize.Note, brand.WordInk, FontStyles.Bold, Face.Mono);

        /// <summary>Un botón de la app: el principal en el color de la marca; el otro, borde y fondo de tarjeta.</summary>
        public static UnityEngine.UI.Button AppButton(Transform parent, AppBrand brand, string text, bool primary, UnityAction onClick)
        {
            UnityEngine.UI.Button button = UiFactory.MakeButton(parent, text, primary ? brand.Accent : brand.Card, primary ? brand.AccentInk : brand.Ink, onClick);
            if (!primary)
            {
                Edge((RectTransform)button.transform, brand.Border);
            }

            return button;
        }

        /// <summary>
        /// Tu aviso como lo ven los demás (rediseño de Arrendarla): la foto 3D con el letrero ("SE ARRIENDA")
        /// y "Así te ven", el precio grande y la línea de la casa.
        /// </summary>
        public static RectTransform ListingPreview(Transform parent, AppBrand brand, Texture? photo, string sign, string seenAs,
            string price, string perMonth, string line, int photoHeight)
        {
            RectTransform card = UiFactory.Column(parent, "Tu aviso", 0, 0, brand.Card);
            RawImage picture = Photo(card, photo, false, photoHeight);
            if (sign.Length > 0)
            {
                Stamp(picture.transform, sign, new Vector2(0f, 1f), new Vector2(24f, -24f), brand.AccentInk, brand.Accent, Face.Mono)
                    .localEulerAngles = Vector3.zero;
            }

            if (seenAs.Length > 0)
            {
                Stamp(picture.transform, seenAs, new Vector2(1f, 0f), new Vector2(-24f, 24f), Color.white, Theme.PhotoCaption, Face.Mono)
                    .localEulerAngles = Vector3.zero;
            }

            RectTransform words = UiFactory.Column(card, "Precio", 32, 6);
            RectTransform row = Line(words, "Precio y mes");
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
            TextMeshProUGUI amount = UiFactory.Label(row, price, TextSize.Amount, brand.Ink, FontStyles.Bold, Face.Mono);
            KeepWhole(amount);
            UiFactory.Label(row, perMonth, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(words, line, TextSize.Body, brand.MutedInk);
            return card;
        }

        /// <summary>
        /// Un aviso falso que copió tus fotos (D7b-3b-2, idea 10): la misma foto de tu casa con el timbre
        /// rojo "NO ES TUYO" torcido encima, el precio que tienta y quién lo publicó. El timbre dice con
        /// palabras lo que el color dice, nunca solo el color.
        /// </summary>
        public static RectTransform FakeListing(Transform parent, AppBrand brand, Texture? photo, string stamp, string price, string perMonth,
            string line, string by, int photoHeight)
        {
            RectTransform card = UiFactory.Column(parent, "Aviso falso", 0, 0, brand.Card);
            Edge(card, brand.Bad);
            RawImage picture = Photo(card, photo, false, photoHeight);
            if (stamp.Length > 0)
            {
                Moves.StampHit(Stamp(picture.transform, stamp, new Vector2(0.5f, 0.5f), Vector2.zero, brand.Bad, brand.Card, Face.Mono));
            }

            RectTransform words = UiFactory.Column(card, "Precio", 32, 6);
            RectTransform row = Line(words, "Precio y mes");
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
            TextMeshProUGUI amount = UiFactory.Label(row, price, TextSize.Amount, brand.Ink, FontStyles.Bold, Face.Mono);
            KeepWhole(amount);
            UiFactory.Label(row, perMonth, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(words, line, TextSize.Body, brand.MutedInk);
            UiFactory.Label(words, by, TextSize.Note, brand.Bad, FontStyles.Bold);
            return card;
        }

        /// <summary>
        /// Los pasos de un precio (−5 %, Comuna, +10 %) con cuántos te escribirían, uno al lado del otro. El
        /// elegido va con borde y fondo de la marca; se toca para elegir. Sirve también para opciones cortas
        /// (la garantía, con o sin corredor), con el segundo texto vacío.
        /// </summary>
        public static RectTransform Steps(Transform parent, AppBrand brand, IReadOnlyList<(string Top, string Bottom)> steps, int selected, UnityAction<int> onPick)
        {
            RectTransform row = UiFactory.Child(parent, "Pasos");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < steps.Count; i++)
            {
                int index = i;
                bool on = i == selected;
                RectTransform step = UiFactory.Column(row, "Paso", 14, 2, on ? Color.Lerp(brand.Card, brand.Accent, 0.22f) : brand.Card);
                step.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                step.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
                Edge(step, on ? brand.Accent : brand.Border);
                UnityEngine.UI.Button button = step.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = step.GetComponent<Image>();
                button.onClick.AddListener(() => onPick(index));
                TextMeshProUGUI top = UiFactory.Label(step, steps[i].Top, TextSize.Body, on ? brand.Ink : brand.MutedInk, FontStyles.Bold, Face.Mono);
                top.alignment = TextAlignmentOptions.Center;
                if (steps[i].Bottom.Length > 0)
                {
                    TextMeshProUGUI bottom = UiFactory.Label(step, steps[i].Bottom, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
                    bottom.alignment = TextAlignmentOptions.Center;
                }
            }

            return row;
        }

        /// <summary>
        /// La franja de lo que se arrienda en tu comuna (idea 1): una regla con el tramo típico pintado, una
        /// raya por cada precio que puedes pedir y la tuya más gruesa con "Tu precio" encima; abajo, el
        /// arriendo bajo y alto del tramo.
        /// </summary>
        public static RectTransform PriceBand(Transform parent, AppBrand brand, string title, string low, string high, float from, float to,
            IReadOnlyList<float> marks, int selected, string mine)
        {
            RectTransform column = Stack(parent, "Franja de la comuna", 8);
            UiFactory.Label(column, title, TextSize.Note, brand.MutedInk);

            RectTransform labels = UiFactory.Child(column, "Tu precio");
            labels.gameObject.AddComponent<LayoutElement>().preferredHeight = TextSize.Note + 12;
            if (selected >= 0 && selected < marks.Count)
            {
                BandWord(labels, mine, marks[selected], brand.WordInk);
            }

            RectTransform bar = UiFactory.Child(column, "Regla");
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = BandHeight;
            bar.gameObject.AddComponent<Image>().color = brand.Border;
            Zone(bar, from, to, Color.Lerp(brand.Card, brand.Good, 0.55f));
            for (int i = 0; i < marks.Count; i++)
            {
                RectTransform mark = UiFactory.Child(bar, "Precio");
                mark.anchorMin = new Vector2(marks[i], -0.25f);
                mark.anchorMax = new Vector2(marks[i], 1.25f);
                mark.sizeDelta = new Vector2(i == selected ? 14f : 6f, 0f);
                Image image = mark.gameObject.AddComponent<Image>();
                image.color = i == selected ? brand.Accent : brand.MutedInk;
                image.raycastTarget = false;
            }

            RectTransform ends = UiFactory.Child(column, "Bajo y alto");
            ends.gameObject.AddComponent<LayoutElement>().preferredHeight = TextSize.Note + 12;
            BandWord(ends, low, from, brand.MutedInk);
            BandWord(ends, high, to, brand.MutedInk);
            return column;
        }

        private const int BandHeight = 36;

        private static void BandWord(RectTransform parent, string text, float at, Color ink)
        {
            TextMeshProUGUI word = UiFactory.Label(parent, text, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
            RectTransform rect = word.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp(at, 0.12f, 0.88f), 0.5f);
            rect.sizeDelta = new Vector2(320f, TextSize.Note + 12);
            word.alignment = TextAlignmentOptions.Center;
            word.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// Lo que entra y lo que sale, en dos cajas lado a lado (rediseño de Arrendarla): cada una con su
        /// nombre, su monto y una barra del mismo largo relativo; la de lo que entra con borde verde y la de
        /// lo que sale con borde rojo, y abajo cuánto te queda o te falta con su signo (nunca solo color).
        /// </summary>
        public static RectTransform InAndOut(Transform parent, AppBrand brand, (string Title, string Amount, float Share) money,
            (string Title, string Amount, float Share) cost, string balanceTitle, string balance, bool good)
        {
            RectTransform column = Stack(parent, "Entra y sale", 12);
            RectTransform row = UiFactory.Child(column, "Cajas");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            MoneyBox(row, brand, money.Title, money.Amount, money.Share, brand.Good);
            if (cost.Title.Length > 0)
            {
                MoneyBox(row, brand, cost.Title, cost.Amount, cost.Share, brand.Bad);
            }

            if (balance.Length > 0)
            {
                RectTransform line = Line(column, "Te queda");
                TextMeshProUGUI title = UiFactory.Label(line, balanceTitle, TextSize.Body, brand.Ink);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI amount = UiFactory.Label(line, balance, TextSize.Subtitle, good ? brand.Good : brand.Bad, FontStyles.Bold, Face.Mono);
                KeepWhole(amount);
            }

            return column;
        }

        private static void MoneyBox(Transform row, AppBrand brand, string title, string amount, float share, Color edge)
        {
            RectTransform box = UiFactory.Column(row, "Caja", 22, 8, brand.Card);
            EqualWidth(box.gameObject.AddComponent<LayoutElement>());
            Edge(box, edge);
            UiFactory.Label(box, title, TextSize.Note, brand.MutedInk);
            TextMeshProUGUI money = UiFactory.Label(box, amount, TextSize.Subtitle, brand.Ink, FontStyles.Bold, Face.Mono);
            money.textWrappingMode = TextWrappingModes.NoWrap;
            money.enableAutoSizing = true;
            money.fontSizeMin = TextSize.Note;
            money.fontSizeMax = TextSize.Subtitle;
            RectTransform track = UiFactory.Child(box, "Barra");
            track.gameObject.AddComponent<LayoutElement>().preferredHeight = 18;
            track.gameObject.AddComponent<Image>().color = brand.Border;
            Zone(track, 0f, Mathf.Clamp01(share), edge);
        }

        /// <summary>Un número grande de una app con su título y una nota (lo que te rinde tu casa, idea 5).</summary>
        public static RectTransform AppFigure(Transform parent, AppBrand brand, string title, string figure, string note, bool good)
        {
            RectTransform card = AppCard(parent, brand, 28, 6);
            UiFactory.Label(card, title, TextSize.Note, brand.MutedInk);
            TextMeshProUGUI big = UiFactory.Label(card, (good ? "▲ " : "▼ ") + figure, TextSize.Amount, good ? brand.Good : brand.Bad, FontStyles.Bold, Face.Mono);
            big.textWrappingMode = TextWrappingModes.NoWrap;
            if (note.Length > 0)
            {
                UiFactory.Label(card, note, TextSize.Note, brand.MutedInk);
            }

            return card;
        }

        /// <summary>
        /// La carta de una persona que postula (rediseño de Arrendarla, idea 17 de la carta que se desliza):
        /// su carnet en papel beige (foto, nombre, edad y trabajo), una fila por dato con su timbre (✓ bueno,
        /// × malo, ? no se sabe: nunca solo el color), lo que dijo quien la conoce entre comillas y las notas
        /// de abajo. Detrás asoman las cartas que siguen. Devuelve la carta, para ponerle <see cref="CardSwipe"/>.
        /// </summary>
        public static RectTransform PersonCard(Transform parent, AppBrand brand, Texture? face, string name, string age, string work,
            IReadOnlyList<(string Stamp, string Line, int Tone)> facts, string quote, IReadOnlyList<(string Text, bool Accent)> notes, int behind)
        {
            RectTransform deck = Stack(parent, "Mazo", 0);
            deck.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, behind > 0 ? 30 : 0, 0);
            for (int i = Mathf.Min(2, behind); i >= 1; i--)
            {
                RectTransform sheet = UiFactory.Child(deck, "Carta que sigue");
                sheet.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(sheet);
                sheet.offsetMin = new Vector2(i * 26f, 0f);
                sheet.offsetMax = new Vector2(-i * 26f, -(30f - (i * 14f)));
                Image image = sheet.gameObject.AddComponent<Image>();
                image.sprite = Straight;
                image.type = Image.Type.Sliced;
                image.color = Color.Lerp(brand.Screen, brand.Card, i == 1 ? 0.75f : 0.45f);
                image.raycastTarget = false;
            }

            RectTransform card = UiFactory.Column(deck, "Carta", 28, 16, brand.Card);
            Edge(card, brand.Border);
            card.localEulerAngles = new Vector3(0f, 0f, -1.2f);

            RectTransform carnet = UiFactory.Child(card, "Carnet");
            carnet.gameObject.AddComponent<Image>().color = Theme.Paper;
            HorizontalLayoutGroup carnetLayout = carnet.gameObject.AddComponent<HorizontalLayoutGroup>();
            carnetLayout.padding = new RectOffset(20, 20, 20, 20);
            carnetLayout.spacing = 24;
            carnetLayout.childControlWidth = true;
            carnetLayout.childControlHeight = true;
            carnetLayout.childForceExpandWidth = false;
            carnetLayout.childForceExpandHeight = false;
            Carnet(carnet, face, 180);
            RectTransform who = Stack(carnet, "Quién es", 6);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(who, name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(who, age, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(who, work, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);

            foreach ((string stamp, string line, int tone) in facts)
            {
                RectTransform row = Line(card, "Dato");
                Color ink = tone > 0 ? brand.Good : tone < 0 ? brand.Bad : brand.MutedInk;
                string mark = tone > 0 ? "✓ " : tone < 0 ? "× " : string.Empty;
                RectTransform seal = UiFactory.Child(row, "Timbre");
                HorizontalLayoutGroup sealLayout = seal.gameObject.AddComponent<HorizontalLayoutGroup>();
                sealLayout.padding = new RectOffset(14, 14, 8, 8);
                sealLayout.childControlWidth = true;
                sealLayout.childControlHeight = true;
                LayoutElement sealSize = seal.gameObject.AddComponent<LayoutElement>();
                sealSize.minWidth = sealSize.preferredWidth = 250;
                Edge(seal, ink);
                seal.localEulerAngles = new Vector3(0f, 0f, 2.5f);
                TextMeshProUGUI word = UiFactory.Label(seal, mark + stamp, TextSize.Note, ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
                word.alignment = TextAlignmentOptions.Center;
                word.textWrappingMode = TextWrappingModes.NoWrap;
                word.enableAutoSizing = true;
                word.fontSizeMin = 24;
                word.fontSizeMax = TextSize.Note;
                TextMeshProUGUI text = UiFactory.Label(row, line, TextSize.Body, brand.Ink);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (quote.Length > 0)
            {
                RectTransform said = Line(card, "Cita");
                RectTransform rule = UiFactory.Child(said, "Raya");
                rule.gameObject.AddComponent<Image>().color = brand.Border;
                LayoutElement ruleSize = rule.gameObject.AddComponent<LayoutElement>();
                ruleSize.minWidth = ruleSize.preferredWidth = 6;
                ruleSize.minHeight = 60;
                TextMeshProUGUI words = UiFactory.Label(said, quote, TextSize.Body, brand.MutedInk, FontStyles.Italic);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            foreach ((string text, bool accent) in notes)
            {
                UiFactory.Label(card, text, accent ? TextSize.Body : TextSize.Note, accent ? brand.WordInk : brand.MutedInk, accent ? FontStyles.Bold : FontStyles.Normal);
            }

            return card;
        }

        /// <summary>Una persona con su cara, su nombre y una línea, dentro de una app (quien vive en tu casa).</summary>
        public static RectTransform AppPerson(Transform parent, AppBrand brand, Texture? face, string name, string line)
        {
            RectTransform row = Line(parent, "Persona");
            Carnet(row, face, 132);
            RectTransform words = Stack(row, "Nombre", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, name, TextSize.Subtitle, brand.Ink, FontStyles.Bold);
            UiFactory.Label(words, line, TextSize.Note, brand.MutedInk);
            return row;
        }

        /// <summary>
        /// El recibo del mes (idea 2): el papel con su título, el mes, quién pagó y el monto, con el timbre
        /// "PAGADO" que golpea; detrás asoman los recibos de los meses anteriores.
        /// </summary>
        public static RectTransform ReceiptPile(Transform parent, string title, string month, string from, string amount, string stamp, int older, bool late = false)
        {
            RectTransform pile = Stack(parent, "Pila de recibos", 0);
            pile.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, Mathf.Min(2, older) * 14, Mathf.Min(2, older) * 14, 0);
            for (int i = Mathf.Min(2, older); i >= 1; i--)
            {
                RectTransform sheet = UiFactory.Child(pile, "Recibo anterior");
                sheet.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(sheet);
                sheet.offsetMin = new Vector2(i * 14f, i * 14f);
                sheet.offsetMax = new Vector2(i * 14f - (Mathf.Min(2, older) * 14f), 0f);
                Image image = sheet.gameObject.AddComponent<Image>();
                image.sprite = Straight;
                image.type = Image.Type.Sliced;
                image.color = i == 1 ? Theme.PaperBehind : Theme.PaperBehindFar;
                image.raycastTarget = false;
            }

            var lines = new List<(string Text, string Amount, bool Income, UnityAction? OnClick)> { (from, amount, !late, null) };
            RectTransform receipt = Receipt(pile, title, month, lines, null, null);
            Moves.StampHit(ReceiptStamp(receipt, stamp, late));
            return pile;
        }

        /// <summary>
        /// La tira de un año de contrato (rediseño de Arrendarla): doce casillas, las pagadas en verde con ✓
        /// (nunca solo el color) y las que vienen con la inicial de su mes.
        /// </summary>
        public static RectTransform MonthStrip(Transform parent, AppBrand brand, string title, IReadOnlyList<(string Label, bool Paid)> months,
            IReadOnlyList<bool>? late = null)
        {
            RectTransform column = Stack(parent, "Tira de meses", 10);
            UiFactory.Label(column, title, TextSize.Note, brand.MutedInk);
            RectTransform row = UiFactory.Child(column, "Meses");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < months.Count; i++)
            {
                (string label, bool paid) = months[i];
                bool owed = late != null && i < late.Count && late[i];
                RectTransform cell = UiFactory.Child(row, "Mes");
                cell.gameObject.AddComponent<Image>().color = paid ? brand.Good : owed ? brand.Bad : brand.Border;
                LayoutElement size = cell.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = 64;
                size.minWidth = 0;
                size.flexibleWidth = 1;
                TextMeshProUGUI word = UiFactory.Label(cell, label, TextSize.Note, paid || owed ? brand.Screen : brand.MutedInk, FontStyles.Bold, Face.Mono);
                UiFactory.Stretch(word.rectTransform);
                word.alignment = TextAlignmentOptions.Center;
            }

            return column;
        }

        /// <summary>
        /// El cobro como el seguimiento de un envío (D7b-3b-2, idea 1): cada paso en su fila, con su marca
        /// (✓ hecho, → ahora, · falta: nunca solo el color), su nota y el mes a la derecha.
        /// </summary>
        public static RectTransform Track(Transform parent, AppBrand brand, IReadOnlyList<(string Title, string Note, string When, string State)> steps)
        {
            RectTransform card = AppCard(parent, brand, 24, 14);
            foreach ((string title, string note, string when, string state) in steps)
            {
                bool done = state == "hecho";
                bool now = state == "ahora";
                RectTransform row = Line(card, "Paso");
                RectTransform mark = UiFactory.Child(row, "Marca");
                mark.gameObject.AddComponent<Image>().color = done ? brand.Good : now ? brand.Accent : brand.Border;
                LayoutElement size = mark.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 44;
                size.minHeight = size.preferredHeight = 44;
                TextMeshProUGUI sign = UiFactory.Label(mark, done ? "✓" : now ? "→" : "·", TextSize.Note, done ? brand.Screen : now ? brand.AccentInk : brand.MutedInk, FontStyles.Bold, Face.Mono);
                UiFactory.Stretch(sign.rectTransform);
                sign.alignment = TextAlignmentOptions.Center;
                RectTransform words = Stack(row, "Que", 2);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, title, TextSize.Body, done || now ? brand.Ink : brand.MutedInk, FontStyles.Bold);
                if (note.Length > 0)
                {
                    UiFactory.Label(words, note, TextSize.Note, brand.MutedInk);
                }

                if (when.Length > 0)
                {
                    // El mes entero en una línea ("julio", "¿noviembre?"): nunca se corta a la mitad.
                    TextMeshProUGUI month = UiFactory.Label(row, when, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
                    month.alignment = TextAlignmentOptions.TopRight;
                    KeepWhole(month);
                }
            }

            return card;
        }

        /// <summary>
        /// Cuánto aguanta tu garantía (D7b-3b-2, idea 2): una casilla por mes que debe; las que cubre la
        /// garantía en verde con ✓ y las que no, con "!" (nunca solo el color), y debajo la frase.
        /// </summary>
        public static RectTransform CoverStrip(Transform parent, AppBrand brand, string title, string label, int covered, int owed)
        {
            RectTransform column = Stack(parent, "Garantia cubre", 8);
            UiFactory.Label(column, title + ": " + label, TextSize.Note, brand.MutedInk);
            RectTransform row = UiFactory.Child(column, "Meses");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            int cells = Mathf.Clamp(Mathf.Max(owed, covered), 1, 12);
            for (int i = 0; i < cells; i++)
            {
                bool inside = i < covered;
                RectTransform cell = UiFactory.Child(row, "Mes");
                cell.gameObject.AddComponent<Image>().color = inside ? brand.Good : brand.Bad;
                LayoutElement size = cell.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = 48;
                size.flexibleWidth = 1;
                TextMeshProUGUI word = UiFactory.Label(cell, inside ? "✓" : "!", TextSize.Note, brand.Screen, FontStyles.Bold, Face.Mono);
                UiFactory.Stretch(word.rectTransform);
                word.alignment = TextAlignmentOptions.Center;
            }

            return column;
        }

        /// <summary>El último mensaje de alguien, como asoma un chat (idea 7): su cara chica, quién y la burbuja.</summary>
        public static RectTransform ChatPeek(Transform parent, AppBrand brand, Texture? face, string title, string text, string when)
        {
            RectTransform row = Line(parent, "Mensaje");
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            Carnet(row, face, 96);
            RectTransform bubble = UiFactory.Column(row, "Burbuja", 24, 6, Color.Lerp(brand.Card, brand.Accent, 0.12f));
            bubble.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(bubble, title, TextSize.Note, brand.WordInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(bubble, text, TextSize.Body, brand.Ink);
            if (when.Length > 0)
            {
                UiFactory.Label(bubble, when, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
            }

            return row;
        }

        /// <summary>Una foto grande con un letrero abajo a la izquierda (tu casa arrendada: "Vive Carla").</summary>
        public static RawImage CaptionPhoto(Transform parent, Texture? picture, string caption, int height)
        {
            RawImage photo = Photo(parent, picture, false, height);
            if (caption.Length > 0)
            {
                Stamp(photo.transform, caption, new Vector2(0f, 0f), new Vector2(24f, 24f), Color.white, Theme.PhotoCaption, Face.Mono)
                    .localEulerAngles = Vector3.zero;
            }

            return photo;
        }

        /// <summary>Le pone un borde fino del color pedido a un bloque (sin tapar lo de adentro).</summary>
        private static void Edge(RectTransform target, Color color)
        {
            RectTransform border = UiFactory.Child(target, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image frame = border.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = color;
            frame.raycastTarget = false;
        }

        /// <summary>
        /// Acciones con íconos (regla de Isaias del 27-12-2026: "que no solo quede como una acción de texto"):
        /// pone el ícono a la izquierda del texto de un botón hecho con <see cref="UiFactory.MakeButton(Transform, string, Color, Color, UnityAction)"/>,
        /// del mismo color que su texto, y los deja juntos al centro.
        /// </summary>
        public static Button WithIcon(Button button, string icon)
        {
            HorizontalLayoutGroup layout = button.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.spacing = 14;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            float size = Mathf.Round(label.fontSize * 1.25f);
            Image image = Icons.Place(button.transform, icon, size, label.color);
            image.transform.SetAsFirstSibling();
            return button;
        }

        /// <summary>
        /// Un fondo con borde de color (una respuesta corta de Mensajito, blanca con borde verde): el borde y
        /// el relleno con las mismas esquinas, detrás de todo lo que se ponga dentro. Los dos van en hijos que
        /// el armado no mide, para que las esquinas redondas no le pidan alto de más a la caja.
        /// </summary>
        public static Image Bordered(RectTransform rect, Color edge, Color fill, float width = 4f, float roundness = 1f)
        {
            Image outer = Layer(rect, "Borde", edge, roundness, 0f);
            Layer(rect, "Relleno", fill, roundness, width).raycastTarget = false;
            return outer;
        }

        private static Image Layer(RectTransform rect, string name, Color color, float roundness, float inset)
        {
            RectTransform layer = UiFactory.Child(rect, name);
            layer.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(layer);
            layer.offsetMin = new Vector2(inset, inset);
            layer.offsetMax = new Vector2(-inset, -inset);
            layer.SetSiblingIndex(inset > 0f ? 1 : 0);
            Image image = UiFactory.RoundedImage(layer.gameObject, color);
            image.pixelsPerUnitMultiplier = roundness;
            return image;
        }
    }
}
