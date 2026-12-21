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
    /// La ficha "Lo que heredaste" (herencia F2c-2, boceto A aprobado por Isaias el 06-12-2026), dibujada con las
    /// piezas comunes:
    /// 1. Quién murió, con su foto carnet en blanco y negro.
    /// 2. El sobre del testamento cerrado (idea 12): se abre al tocarlo y deja ver la frase a mano.
    /// 3. El papel de la notaría con cada bien y deuda, lo que dejó y su timbre, que cae una vez.
    /// 4. Tu parte en grande, marcada en amarillo (lo tuyo), y cuánto vale hoy (idea 16).
    /// 5. El anillo del reparto entre todos los herederos (idea 14), con el nombre de cada uno.
    /// 6. Si eras menor, quién lo administra hasta tus 18.
    /// Se usa en el correo de la notaría y en tu carpeta. Solo dibuja lo que da el núcleo (<see cref="InheritanceView"/>).
    /// </summary>
    public static class InheritancePaper
    {
        /// <summary>El ancho de la foto carnet en cada parada de la historia de tu plata.</summary>
        private const int StoryFaceWidth = 96;

        public static void Draw(Transform parent, LifePresenter presenter, InheritanceView view, PeoplePhotos? photos)
        {
            Pieces.PersonHead(parent, photos?.Of(presenter, view.DeceasedId), true, view.DeceasedName, view.DeceasedLine, string.Empty, -1f, RowTone.Normal);

            if (view.HasWill)
            {
                DrawWill(parent, presenter, view);
            }

            var lines = view.Items.Select(i => (i.Label, i.Amount, !i.Debt, (UnityEngine.Events.UnityAction?)null)).ToList();
            RectTransform receipt = Pieces.Receipt(parent, view.Title, view.When, lines, (view.TotalLabel, view.TotalAmount, true), null);
            RectTransform stamp = Pieces.ReceiptStamp(receipt, view.Stamp, view.StampBad);
            Moves.StampHit(stamp, 0.35f);

            RectTransform yours = Pieces.BigNumber(parent, view.YourLabel.ToUpperInvariant(), view.YourAmount, view.YourNote.Length > 0 ? view.YourNote : null,
                view.StampBad ? RowTone.Bad : RowTone.Good);
            Pieces.MarkYours(yours);
            if (view.TodayLine.Length > 0)
            {
                UiFactory.Label(parent, view.TodayLine, TextSize.Body, Theme.MutedInk, FontStyles.Italic);
            }

            // La historia de esa plata (F2c-2b) va justo bajo tu parte: es lo primero que se pregunta un niño que hereda.
            bool story = view.HeldNote.Length > 0 && DrawStory(parent, presenter, photos);

            if (view.KeepsakeLine.Length > 0)
            {
                // El recuerdo de la familia (idea 13): el objeto ya está en tu pieza en 3D; aquí se dice de quién era.
                Pieces.Section(parent, presenter.Text("ui.herencia.recuerdo"));
                UiFactory.Label(parent, view.KeepsakeLine, TextSize.Body, Theme.Ink);
            }

            if (view.HomeLabel.Length > 0)
            {
                // La casa en comunidad (F2c-3): su propio papel, con lo que pasó con ella.
                var home = new List<(string, string, bool, UnityEngine.Events.UnityAction?)> { (view.HomeStatus, view.HomeAmount, true, null) };
                Pieces.Receipt(parent, view.HomeLabel, null, home, null, null);
            }

            if (view.Shares.Count > 1)
            {
                Pieces.Section(parent, presenter.Text("ui.herencia.reparto"));
                int order = 0;
                var slices = new List<(float Share, Color Tint, string Label)>();
                foreach ((string label, float share, bool you) in view.Shares)
                {
                    slices.Add((share, Theme.InheritanceSlice(you ? 0 : order++, you), label));
                }

                (string _, float mine, bool _) = view.Shares.FirstOrDefault(s => s.You);
                RingGraph ring = Pieces.Ring(parent, slices, Mathf.RoundToInt(mine * 100f) + " %", presenter.Text("ui.herencia.tu").ToLowerInvariant());
                Moves.Run(ring.gameObject, 0.8f, t => ring.Shown = t, 0.1f);
            }

            if (view.Others.Length > 0)
            {
                UiFactory.Label(parent, view.Others, TextSize.Body, Theme.Ink);
            }

            if (view.HeldNote.Length > 0)
            {
                // Si hay historia de la plata, ella ya dice quién la administra: la nota suelta se repetiría.
                if (!story)
                {
                    Pieces.Rule(parent);
                    UiFactory.Label(parent, view.HeldNote, TextSize.Body, Theme.Ink);
                }
            }
        }

        /// <summary>
        /// "Tu plata tiene historia" (F2c-2b, boceto C): si heredaste siendo menor, la línea de lo que pasó mientras
        /// crecías hasta que la plata pasa a tu cuenta, y cuánto es en amarillo (lo tuyo).
        /// </summary>
        private static bool DrawStory(Transform parent, LifePresenter presenter, PeoplePhotos? photos)
        {
            MoneyStoryView? story = presenter.MoneyStory();
            if (story == null)
            {
                return false;
            }

            Pieces.Section(parent, story.Title);
            UiFactory.Label(parent, story.Note, TextSize.Body, Theme.MutedInk, FontStyles.Italic);
            var shown = new HashSet<int>();
            foreach (MoneyStoryLineView line in story.Lines)
            {
                Pieces.LifeStop(parent, line.Age, line.Text, string.Empty, string.Empty, RowTone.Normal, line.Yours, () => { }, out RectTransform words);
                if (line.PersonId is int person && shown.Add(person))
                {
                    // La cara de quien hizo esa parada (quien firmó, quien murió), la primera vez que sale: la historia
                    // es de personas. Va en su propia fila para que la foto no se estire al ancho del texto.
                    RectTransform holder = UiFactory.Child(words, "Cara");
                    HorizontalLayoutGroup row = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
                    row.childControlWidth = true;
                    row.childControlHeight = true;
                    row.childForceExpandWidth = false;
                    row.childForceExpandHeight = false;
                    row.childAlignment = TextAnchor.UpperLeft;
                    holder.SetSiblingIndex(0);
                    Pieces.Carnet(holder, photos?.Of(presenter, person), StoryFaceWidth, true);
                }
            }

            // El monto ya está arriba en tu parte: aquí no se repite (en "Desde los 18" sí va, con su "Empiezas con").
            return true;
        }

        /// <summary>
        /// El sobre del testamento (idea 12): primero cerrado, con "Ver el testamento"; al tocarlo se abre una sola vez
        /// y aparece la frase escrita a mano (corta, por eso puede ir a mano).
        /// </summary>
        private static void DrawWill(Transform parent, LifePresenter presenter, InheritanceView view)
        {
            var empty = new List<(string, string, bool, UnityEngine.Events.UnityAction?)>();
            RectTransform will = Pieces.Receipt(parent, view.WillTitle, view.WillWritten.Length > 0 ? view.WillWritten : null, empty, null, view.WillQuote);
            if (view.ChoseYou)
            {
                Pieces.MarkYours(will);
            }

            will.gameObject.SetActive(false);
            RectTransform? open = null;
            open = Pieces.Row(parent, view.WillTitle, "›", presenter.Text("ui.herencia.ver_testamento"), RowTone.Normal, () =>
            {
                Sounds.Play(Sound.PageTurn);
                will.gameObject.SetActive(true);
                open!.gameObject.SetActive(false);
                Moves.FadeIn(will.gameObject, 0.35f);
            });
            will.SetSiblingIndex(open.GetSiblingIndex() + 1);
        }
    }
}
