using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Health;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu terapia" y elegir psicóloga en Salud (D8-4b, bocetos C y E aprobados por Isaias el 21-12-2026,
    /// ideas 72, 73, 74, 76 y 78). Solo arma lo que muestra: las reglas están en <see cref="TherapyRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos meses muestra la tira del ánimo.</summary>
        public const int TherapyMonthsShown = 6;

        /// <summary>Cuántas cosas que están bien (✓) muestra como máximo, para que lo que pesa no se pierda.</summary>
        private const int TherapyGoodShown = 3;

        /// <summary>Felicidad bajo la que el mes se ve "mal".</summary>
        private const int LowMood = 35;

        /// <summary>Felicidad desde la que el mes se ve "bien".</summary>
        private const int GoodMood = 60;

        /// <summary>
        /// "Tu terapia", o null si nunca fue a la psicóloga ni su médica lo derivó (o su país no tiene
        /// terapia todavía).
        /// </summary>
        public TherapyView? Therapy()
        {
            World world = Session.World;
            Character player = world.Player;
            TherapyRulesDefinition? rules = TherapyRules.RulesFor(Session.Content, player);
            Therapy? therapy = TherapyRules.Current(player) ?? player.Therapies.LastOrDefault();
            bool referred = TherapyRules.Referred(player);
            if (rules == null || (therapy == null && !referred))
            {
                return null;
            }

            var view = new TherapyView
            {
                Title = T("ui.terapia.titulo"),
                RoomModel = "salida." + TherapyRules.Shape,
                Referred = referred,
                MonthsTitle = T("ui.terapia.meses"),
                CausesTitle = T("ui.terapia.causas"),
                LearnedTitle = T("ui.terapia.aprendiste"),
                Learned = TherapyRules.Learned(player).Select(T).ToList(),
                Help = T("ui.terapia.ayuda"),
                QuitNote = T("ui.terapia.dejar.nota"),
            };

            // Si la última terminó con un cambio de psicóloga, la que sigue es la nueva: Current ya la trae.
            if (therapy == null || (referred && !therapy.Active))
            {
                view.Summary = T("ui.terapia.elige");
                view.Lead = T("ui.terapia.elige.lead");
                view.Causes = TherapyCauses(world, player, rules.Diagnoses.Count > 0 ? rules.Diagnoses[0] : null);
                return view;
            }

            Character? therapist = world.TryGetCharacter(therapy.TherapistId, out Character? found) ? found : null;
            TherapyFormDefinition? form = rules.Forms.FirstOrDefault(f => f.Id == therapy.FormId);
            view.Active = therapy.Active;
            view.TherapistId = therapist?.Id;
            view.TherapistName = therapist == null ? T(therapy.FormId) : FullName(therapist);
            view.TherapistLine = T(therapy.FormId + ".etiqueta") + (form == null || !therapy.Active ? string.Empty : " · " + FormPrice(world, player, form));
            view.Progress = therapy.Progress;
            view.ProgressLabel = Text("ui.terapia.avance", therapy.Progress, TherapySessions(player, therapy));
            if (!therapy.Active)
            {
                bool done = therapy.EndReason == Health.Therapy.Discharged;
                view.Stamp = T(done ? "ui.terapia.timbre.alta" : "ui.terapia.timbre.dejaste");
                view.StampBad = !done;
            }

            string first = therapist?.FirstName ?? string.Empty;
            view.Summary = therapy.Active ? Text("ui.terapia.fila", first, therapy.Progress)
                : Text(therapy.EndReason == Health.Therapy.Discharged ? "ui.terapia.fila.alta" : "ui.terapia.fila.dejo", first);
            view.NoteTitle = Text("ui.terapia.anoto", first);
            view.Note = T("ui.terapia.nota." + NoteBand(therapy));
            int shown = Math.Min(TherapyMonthsShown, therapy.Months.Count);
            view.Months = therapy.Months.Skip(therapy.Months.Count - shown)
                .Select((m, i) => MonthView(m, i == shown - 1))
                .ToList();
            view.Causes = TherapyCauses(world, player, therapy.DiagnosisId);
            view.CanChange = therapy.Active && TherapyRules.Forms(world, Session.Content, player).Any(f => f.Id != therapy.FormId);
            view.CanQuit = therapy.Active;
            return view;
        }

        /// <summary>
        /// Las psicólogas para elegir (boceto C): una por forma, todas con cara aunque no la puedas usar
        /// (se ve apagada con el porqué). La más barata que puedes usar lleva la franja.
        /// </summary>
        public IReadOnlyList<TherapistChoiceView> TherapistChoices()
        {
            World world = Session.World;
            Character player = world.Player;
            TherapyRulesDefinition? rules = TherapyRules.RulesFor(Session.Content, player);
            if (rules == null)
            {
                return Array.Empty<TherapistChoiceView>();
            }

            Therapy? current = TherapyRules.Current(player);
            bool referred = TherapyRules.Referred(player);
            var available = new HashSet<string>(TherapyRules.Forms(world, Session.Content, player).Select(f => f.Id));
            string? cheapest = rules.Forms.Where(f => available.Contains(f.Id) && f.Id != current?.FormId)
                .OrderBy(f => TherapyRules.MonthCost(world, player, f))
                .Select(f => f.Id)
                .FirstOrDefault();
            var choices = new List<TherapistChoiceView>();
            foreach (TherapyFormDefinition form in rules.Forms)
            {
                Character therapist = TherapyRules.TherapistFor(world, Session.Content, player, form.Id);
                bool isCurrent = current?.FormId == form.Id;
                bool can = !isCurrent && available.Contains(form.Id) && (referred || current != null);
                string why = isCurrent ? T("ui.terapia.es_tuya") : !available.Contains(form.Id) ? T(form.Id + ".pide") : string.Empty;
                choices.Add(new TherapistChoiceView(form.Id, therapist.Id, FullName(therapist), T(form.Id + ".etiqueta"), T(form.Id + ".estilo"),
                    TherapistStars(therapist), FormPrice(world, player, form), can, why, isCurrent, can && form.Id == cheapest));
            }

            return choices;
        }

        /// <summary>Empieza la terapia con la psicóloga de esa forma, o se cambia a ella si ya tiene una.</summary>
        public void ChooseTherapist(string formId)
        {
            if (TherapyRules.Current(Session.World.Player) != null)
            {
                Session.ChangeTherapy(formId);
            }
            else
            {
                Session.StartTherapy(formId);
            }
        }

        /// <summary>Deja la terapia a medias.</summary>
        public void QuitTherapy() => Session.QuitTherapy();

        /// <summary>La nota de sus pacientes, de 3 a 5 estrellas: sale de lo amable que es.</summary>
        public static int TherapistStars(Character therapist)
        {
            int agreeableness = therapist.Personality.Agreeableness;
            return 3 + (agreeableness >= 45 ? 1 : 0) + (agreeableness >= 75 ? 1 : 0);
        }

        /// <summary>
        /// D8-4b: la consulta de la psicóloga, con ella. Su sala se hizo en Blender ("salida.psicologa").
        /// </summary>
        private MomentSceneView TherapyScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? therapist = person ?? TherapyRules.Therapist(world, player);
            string place = T(TherapyRules.Place);
            string where = therapist == null ? place : place + " · " + Text("ui.barrio.con", therapist.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = therapist == null ? null
                : Member(therapist, T("ui.terapia.tu_psicologa." + (therapist.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(TherapyRules.Place, TherapyRules.Shape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, therapist?.Id, caption);
        }

        private string FormPrice(World world, Character player, TherapyFormDefinition form)
        {
            string month = Text("ui.terapia.precio.mes", MoneyLabel(TherapyRules.MonthCost(world, player, form)));
            if (form.SessionPrice <= 0)
            {
                return month;
            }

            decimal session = TherapyRules.MonthCost(world, player, form) / Math.Max(1, form.SessionsPerMonth);
            return Text("ui.terapia.precio.sesion", MoneyLabel(session)) + " · " + month;
        }

        /// <summary>Las sesiones de esta terapia y de las anteriores con las que se cambió de psicóloga.</summary>
        private static int TherapySessions(Character player, Therapy therapy)
        {
            int index = player.Therapies.IndexOf(therapy);
            int sessions = therapy.Sessions;
            for (int i = index - 1; i >= 0 && player.Therapies[i].EndReason == Health.Therapy.Changed; i--)
            {
                sessions += player.Therapies[i].Sessions;
            }

            return sessions;
        }

        private static string NoteBand(Therapy therapy)
        {
            if (!therapy.Active)
            {
                return therapy.EndReason == Health.Therapy.Discharged ? "alta" : "dejo";
            }

            return therapy.Progress < 25 ? "empieza" : therapy.Progress < 60 ? "avanza" : "cerca";
        }

        private TherapyMonthView MonthView(TherapyMonth month, bool now)
        {
            int mood = month.Mood < LowMood ? TherapyMonthView.Low : month.Mood >= GoodMood ? TherapyMonthView.Good : TherapyMonthView.Middle;
            string word = T("ui.terapia.animo." + mood);
            string sessions = month.Sessions == 0 ? T("ui.terapia.sin_plata") : Text("ui.terapia.sesiones", month.Sessions);
            return new TherapyMonthView(ShortMonth(month.Date.Month), mood, word, sessions, now);
        }

        /// <summary>
        /// Lo que hoy te pesa y lo que te ayuda (ideas 73 y 78), con las causas del diagnóstico: primero lo
        /// que pesa (▲), después lo que te protege y lo que está bien (✓).
        /// </summary>
        private IReadOnlyList<ConsultCauseView> TherapyCauses(World world, Character player, string? diagnosisId)
        {
            DiagnosisDefinition? diagnosis = diagnosisId == null ? null : Session.Content.Diagnosis(diagnosisId);
            if (diagnosis == null)
            {
                return Array.Empty<ConsultCauseView>();
            }

            var active = new HashSet<string>(MedicalRecordRules.ActiveCauses(world, Session.Content, player, diagnosis).Select(c => c.Id));
            return diagnosis.Causes.Where(c => !c.Protects && active.Contains(c.Id)).Select(c => new ConsultCauseView(T(c.Id), true))
                .Concat(diagnosis.Causes.Where(c => c.Protects && active.Contains(c.Id)).Select(c => new ConsultCauseView(T(c.Id), false)))
                .Concat(diagnosis.Causes.Where(c => !c.Protects && !active.Contains(c.Id)).Take(TherapyGoodShown).Select(c => new ConsultCauseView(T(c.Id + ".bien"), false)))
                .ToList();
        }
    }
}
