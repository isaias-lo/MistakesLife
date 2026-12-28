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
    /// "Lo que pasó" bajo el 3D (aprobado por Isaias el 11-12-2026): después de responder una carta,
    /// la escena queda en el lugar con su gente y debajo, en vez de preguntas, lo que pasó: las caras
    /// de quienes estaban, lo que pagaste con su timbre y lo que te cambió (▲ y ✓). Con la X vuelves
    /// a la hoja de siempre (tus barras y el botón para avanzar). Se borra al avanzar el tiempo.
    /// </summary>
    public sealed partial class LifeScreen
    {
        private const int DoneFaceWidth = 72;

        /// <summary>Lo que respondiste desde el último avance, en orden.</summary>
        private readonly List<MomentDone> _whatHappened = new List<MomentDone>();

        /// <summary>Una respuesta ya dada: lo que se muestra de ella en "Lo que pasó".</summary>
        private sealed class MomentDone
        {
            public MomentDone(MomentChoiceView choice, EventView moment, NightInvitationView? invitation, bool always, MomentSceneView? scene)
            {
                Choice = choice;
                Scene = scene;
                Where = string.Join(" · ", new[] { moment.Place, moment.Person }.Where(w => !string.IsNullOrEmpty(w)));
                FaceIds = invitation != null ? invitation.FaceIds.ToList() : moment.PersonId.HasValue ? new List<int> { moment.PersonId.Value } : new List<int>();
                Always = always;
            }

            public MomentChoiceView Choice { get; }

            /// <summary>El lugar 3D del momento, para que la escena se quede ahí mientras se lee.</summary>
            public MomentSceneView? Scene { get; }

            /// <summary>Dónde y con quién ("En el bar · Amparo"), o vacío.</summary>
            public string Where { get; }

            public List<int> FaceIds { get; }

            /// <summary>Si la dejaste como costumbre ("Responder así las próximas veces").</summary>
            public bool Always { get; }

            /// <summary>Cómo salió, si podía salir de más de una forma (idea 16); null si no.</summary>
            public MomentOutcomeView? Outcome { get; set; }

            /// <summary>La costumbre que quedó, para poder quitarla al tiro; null si no dejaste ninguna.</summary>
            public string? RuleKey { get; set; }
        }

        /// <summary>Dibuja "Lo que pasó" en la hoja, si respondiste algo desde el último avance. Devuelve si lo dibujó.</summary>
        private bool DrawWhatHappened(LifePresenter presenter)
        {
            if (_whatHappened.Count == 0)
            {
                return false;
            }

            _courtPhotos ??= new PeoplePhotos(transform);
            RectTransform head = Pieces.Line(_sheetBody, "Lo que paso");
            TextMeshProUGUI title = UiFactory.Label(head, presenter.Text("ui.lo_que_paso.titulo").ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);
            title.characterSpacing = 4f;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Button close = Pieces.Button(head, "× " + presenter.Text("ui.lo_que_paso.cerrar"), ButtonKind.Secondary, CloseWhatHappened);
            LayoutElement closeSize = close.GetComponent<LayoutElement>();
            closeSize.flexibleWidth = 0;
            closeSize.minWidth = closeSize.preferredWidth = 240;

            foreach (MomentDone done in _whatHappened)
            {
                RectTransform block = UiFactory.Column(_sheetBody, "Lo que elegiste", 28, 14, Theme.Panel);
                RectTransform who = Pieces.Line(block, "Quienes");
                who.GetComponent<HorizontalLayoutGroup>().spacing = 14;
                foreach (int id in done.FaceIds.Take(4))
                {
                    Pieces.Carnet(who, _courtPhotos.Of(presenter, id), DoneFaceWidth);
                }

                RectTransform words = Pieces.Stack(who, "Que elegiste", 6);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (done.Where.Length > 0)
                {
                    UiFactory.Label(words, done.Where, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                }

                RectTransform name = Pieces.Line(words, "Respuesta");
                name.GetComponent<HorizontalLayoutGroup>().spacing = 12;
                if (done.Choice.Icon.Length > 0)
                {
                    Pieces.EmojiIcon(name, done.Choice.Icon, 48);
                }

                UiFactory.Label(name, done.Choice.Title, TextSize.Body, Theme.Ink, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                if (done.Choice.Price.Length > 0)
                {
                    // Lo que pagaste, como boleta con su timbre.
                    RectTransform receipt = Pieces.Receipt(block, presenter.Text("ui.lo_que_paso.pagaste"), null,
                        new[] { (done.Choice.Title, "−" + done.Choice.Price, false, (UnityEngine.Events.UnityAction?)null) }, null, null);
                    Pieces.ReceiptStamp(receipt, presenter.Text("ui.lo_que_paso.timbre"), false, true);
                }

                DoneChips(block, done);
                if (done.RuleKey != null)
                {
                    UiFactory.Label(block, presenter.Text("ui.lo_que_paso.costumbre"), TextSize.Note, Theme.MutedInk);
                    string key = done.RuleKey;
                    Pieces.Button(block, presenter.Text("ui.lo_que_paso.quitar_costumbre"), ButtonKind.Secondary, () =>
                    {
                        presenter.RemoveRule(key);
                        done.RuleKey = null;
                        Save();
                        Refresh();
                    });
                }
            }

            return true;
        }

        /// <summary>
        /// Lo que te cambió una respuesta ya dada. Si podía salir mal y ya se sabe cómo salió (idea
        /// 16), las fichas de "si te resulta / si no" se cambian por el resultado, primero.
        /// </summary>
        private static void DoneChips(Transform parent, MomentDone done)
        {
            MomentOutcomeView? outcome = done.Outcome;
            IEnumerable<string> gains = done.Choice.Gains;
            IEnumerable<string> losses = done.Choice.Losses;
            if (outcome != null)
            {
                gains = gains.Except(done.Choice.Pending);
                losses = losses.Except(done.Choice.Pending);
                if (outcome.Good)
                {
                    gains = new[] { outcome.Text }.Concat(gains);
                }
                else
                {
                    losses = new[] { outcome.Text }.Concat(losses);
                }
            }

            Pieces.MomentChips(parent, gains, losses);
        }

        /// <summary>La X de "Lo que pasó": vuelve la hoja de siempre.</summary>
        private void CloseWhatHappened()
        {
            Sounds.Play(Sound.PageTurn);
            _whatHappened.Clear();
            _checkMonth = true;
            _monthWeeks = 0;
            Refresh();

            // Nació tu guagua: al cerrar la carta, a ponerle nombre (D8-5c-2). Se puede dejar para después.
            _childName.Show(_presenter!);

            // Fuiste al médico: te dice qué tienes y por qué te pasó (boceto 2D del 27-12-2026).
            _health.ShowWhy(_presenter!);
        }
    }
}
