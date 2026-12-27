using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// MiTubo parte 4, el directo (boceto v3 aprobado por Isaias el 11-12-2026): prepararlo, vivirlo
    /// y su resumen. Las reglas viven en <see cref="MiTuboLiveRules"/>; aquí solo se arman los textos.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Preparar un directo de esa categoría (la primera abierta si no hay). Null si no tienes canal.</summary>
        public MiTuboLiveSetupView? MiTuboLiveSetup(string? categoryId = null)
        {
            World world = Session.World;
            Character player = world.Player;
            ContentDatabase content = Session.Content;
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            if (studio == null || !MiTuboRules.HasApp(player))
            {
                return null;
            }

            List<MiTuboCategoryDefinition> open = content.MiTuboCategories
                .Where(c => MiTuboStudioRules.IsOpen(world, content, player, c))
                .OrderByDescending(c => MiTuboStudioRules.Knows(player, c))
                .ThenByDescending(c => MiTuboRules.Interest(player, c))
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .ToList();
            string category = open.Any(c => c.Id == categoryId) ? categoryId! : open.Count > 0 ? open[0].Id : string.Empty;
            Character? adult = MiTuboLiveRules.NeedsAdult(world, player) ? MiTuboLiveRules.Adult(world, player) : null;
            int left = FreeTimeRules.Left(world, content, player);
            return new MiTuboLiveSetupView
            {
                Categories = open.Select(c => CategoryOption(world, content, player, c)).ToList(),
                CategoryId = category,
                Title = category.Length == 0 ? string.Empty : T(category + ".vivo"),
                Goals = LiveGoals(world, content, player, studio),
                Moderators = MiTuboLiveRules.Moderators(world, player).Select(p => Companion(world, player, p)).ToList(),
                Adult = adult == null ? null : Companion(world, player, adult),
                AgeNote = adult != null ? Text("ui.mitubo.vivo.edad.con", adult.FirstName, MiTuboLiveRules.LiveAge)
                    : MiTuboLiveRules.NeedsAdult(world, player) ? Text("ui.mitubo.vivo.edad", MiTuboLiveRules.LiveAge) : string.Empty,
                NotifyLabel = studio.Subscribers == 0 ? T("ui.mitubo.vivo.avisar.cero")
                    : studio.Subscribers == 1 ? T("ui.mitubo.vivo.avisar.uno")
                    : Text("ui.mitubo.vivo.avisar", BigNumber(studio.Subscribers)),
                Cost = Text("ui.mitubo.vivo.costo", MiTuboLiveRules.Afternoons, left),
                Blocked = LiveRefusal(MiTuboLiveRules.Check(world, content, player, Session.OwnsCreatorPack, new MiTuboLiveDraft { CategoryId = category })),
                Best = studio.BestLive > 0 ? Text("ui.mitubo.vivo.record", BigNumber(studio.BestLive)) : string.Empty,
                Player = Member(player, string.Empty, isPlayer: true),
            };
        }

        /// <summary>Empieza el directo: vacío si empezó, o por qué no se pudo.</summary>
        public string StartMiTuboLive(MiTuboLiveDraft draft) => LiveRefusal(Session.StartMiTuboLive(draft));

        public void NextMiTuboLive() => Session.NextMiTuboLive();

        public void AnswerMiTuboLive(string answer) => Session.AnswerMiTuboLive(answer);

        public void ActMiTuboLive(string action) => Session.ActMiTuboLive(action);

        public void FinishMiTuboLive() => Session.FinishMiTuboLive();

        public void CloseMiTuboLive(bool save) => Session.CloseMiTuboLive(save);

        public void BuyMiTuboMicrophone() => Session.BuyMiTuboMicrophone();

        /// <summary>El directo en curso o su resumen. Null si no hay.</summary>
        public MiTuboLiveView? MiTuboLive()
        {
            World world = Session.World;
            Character player = world.Player;
            MiTuboLive? live = MiTuboLiveRules.Live(player);
            if (live == null)
            {
                return null;
            }

            ContentDatabase content = Session.Content;
            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            bool money = live.Goal == MiTuboLiveRules.GoalMicrophone;
            decimal reached = money ? live.Raised : live.Finished ? live.NewSubscribers : MiTuboLiveRules.SubscribersSoFar(player, live);
            Character? moderator = live.ModeratorId is int id && world.TryGetCharacter(id, out Character? found) ? found : null;
            List<MiTuboLiveLineView> lines = live.Lines.Select(l => LiveLine(world, player, l)).ToList();
            int minutes = live.Step * MiTuboLiveRules.StepMinutes;
            bool canReceive = MiTuboLiveRules.CanReceive(world, player);
            return new MiTuboLiveView
            {
                Title = T(live.CategoryId + ".vivo"),
                CategoryId = live.CategoryId,
                Viewers = BigNumber(live.Viewers),
                Time = minutes < 60 ? Text("ui.mitubo.vivo.minutos", minutes) : Text("ui.mitubo.vivo.horas", (minutes - 60).ToString("00", CultureInfo.InvariantCulture)),
                JustStarted = live.Step == 0,
                LastStep = live.Step >= MiTuboLiveRules.Steps && live.Ask.Length == 0,
                Goal = T("ui.mitubo.vivo.meta." + live.Goal),
                GoalProgress = money
                    ? Text("ui.mitubo.vivo.meta.microfono.van", MoneyText(live.Raised), MoneyText(live.GoalAmount))
                    : Text("ui.mitubo.vivo.meta.suscriptores.van", BigNumber((int)reached), BigNumber((int)live.GoalAmount)),
                GoalShare = live.GoalAmount <= 0 ? 0 : (float)Math.Min(1m, reached / live.GoalAmount),
                Lines = lines,
                Poll = live.Poll.Count < 2 ? (IReadOnlyList<MiTuboShareView>)Array.Empty<MiTuboShareView>() : new[]
                {
                    new MiTuboShareView(T(live.Poll[0]), live.PollFirst, live.PollFirst > 50),
                    new MiTuboShareView(T(live.Poll[1]), 100 - live.PollFirst, live.PollFirst < 50),
                },
                Actions = MiTuboLiveRules.Actions
                    .Select(a => new MiTuboChoiceView(a, T("ui.mitubo.vivo." + a), T("ui.mitubo.vivo." + a + ".nota"), MiTuboLiveRules.CanAct(world, content, player, a)))
                    .ToList(),
                AskTitle = live.Ask.Length == 0 ? string.Empty : T("ui.mitubo.vivo." + live.Ask),
                AskLine = live.Ask.Length == 0 ? null : lines.Last(l => l.Kind == MiTuboLiveRules.LineTroll || l.Kind == MiTuboLiveRules.LineCurious),
                Answers = LiveAnswers(live, moderator),
                Moderator = moderator == null ? null : Companion(world, player, moderator),
                Player = Member(player, string.Empty, isPlayer: true),
                Adult = MiTuboLiveRules.NeedsAdult(world, player) && MiTuboLiveRules.Adult(world, player) is Character adult ? PersonFigure(adult.Id) : null,
                Finished = live.Finished,
                Peak = BigNumber(live.Peak),
                NewSubscribers = "+" + BigNumber(live.NewSubscribers),
                PollWinner = live.Poll.Count < 2 ? string.Empty : T(live.Poll[live.PollFirst > 50 ? 0 : 1]),
                Raised = live.Raised > 0 ? MoneyText(live.Raised) : string.Empty,
                AppShare = live.Raised > 0 ? MoneyText(live.Paid - live.Raised) : string.Empty,
                Yours = live.Raised > 0 ? MoneyText(live.Paid) : string.Empty,
                NoSupport = canReceive || live.Raised > 0 ? string.Empty : SupportRequirement(world, player, studio),
                GoalMet = live.GoalMet,
                Present = live.Present
                    .Select(p => world.TryGetCharacter(p, out Character? person) ? person : null).OfType<Character>()
                    .Select(p => new MiTuboContactView(p.Id, ContactName(player, p), PersonFigure(p.Id)))
                    .ToList(),
                Best = BestLines(live, lines),
                Microphone = !studio.HasMicrophone && live.Finished && money && live.GoalMet ? MoneyText(MiTuboLiveRules.MicrophonePrice(world, content, player)) : string.Empty,
                CanBuyMicrophone = MiTuboLiveRules.CanBuyMicrophone(world, content, player),
            };
        }

        /// <summary>Hasta tres momentos del chat: quien te mandó gente, el aporte más grande, y tu gente o el público.</summary>
        private static List<MiTuboLiveLineView> BestLines(MiTuboLive live, List<MiTuboLiveLineView> lines)
        {
            int Rank(MiTuboLiveLine line) =>
                line.Kind == MiTuboLiveRules.LineVisit ? 0
                : line.Kind == MiTuboLiveRules.LineSupport ? 1
                : line.Kind == MiTuboLiveRules.LinePeople ? 2
                : line.Kind == MiTuboLiveRules.LineFan ? 3 : 9;
            return live.Lines.Select((line, i) => (line, i))
                .Where(x => Rank(x.line) < 9)
                .OrderBy(x => Rank(x.line)).ThenByDescending(x => x.line.Amount).ThenBy(x => x.i)
                .Take(3).OrderBy(x => x.i).Select(x => lines[x.i]).ToList();
        }

        private List<MiTuboChoiceView> LiveGoals(World world, ContentDatabase content, Character player, MiTuboStudio studio)
        {
            bool receives = MiTuboLiveRules.CanReceive(world, player);
            return new List<MiTuboChoiceView>
            {
                new MiTuboChoiceView(MiTuboLiveRules.GoalSubscribers, T("ui.mitubo.vivo.meta.suscriptores"), Text("ui.mitubo.vivo.meta.suscriptores.nota", BigNumber(MiTuboLiveRules.SubscriberGoal(studio))), true),
                new MiTuboChoiceView(
                    MiTuboLiveRules.GoalMicrophone,
                    T("ui.mitubo.vivo.meta.microfono"),
                    studio.HasMicrophone ? T("ui.mitubo.vivo.meta.microfono.ya")
                        : receives ? Text("ui.mitubo.vivo.meta.microfono.nota", MoneyText(MiTuboLiveRules.MicrophonePrice(world, content, player)))
                        : SupportRequirement(world, player, studio),
                    receives && !studio.HasMicrophone),
            };
        }

        /// <summary>Lo que falta para recibir aportes: solo lo que todavía no cumples, con cuánto llevas.</summary>
        private string SupportRequirement(World world, Character player, MiTuboStudio studio)
        {
            var missing = new List<string>();
            void Need(string key, int have, int need)
            {
                if (have < need)
                {
                    missing.Add(Text("ui.mitubo.vivo.aportes_falta." + key, BigNumber(need), BigNumber(have)));
                }
            }

            Need("edad", player.AgeInYears(world.Date), MiTuboRules.PaymentAge);
            Need("suscriptores", studio.Subscribers, MiTuboLiveRules.SupportSubscribers);
            Need("videos", MiTuboLiveRules.RecentUploads(world, studio), MiTuboLiveRules.SupportUploads);
            Need("horas", MiTuboStudioRules.YearHours(world, studio), MiTuboLiveRules.SupportHours);
            return Text("ui.mitubo.vivo.aportes_falta", string.Join(" · ", missing));
        }

        private MiTuboLiveLineView LiveLine(World world, Character player, MiTuboLiveLine line)
        {
            var view = new MiTuboLiveLineView { Kind = line.Kind };
            Character? person = line.AuthorId is int id && world.TryGetCharacter(id, out Character? found) ? found : null;
            NamePool? names = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Names;
            string handle = line.Seed.Length == 0 ? string.Empty : Handle(names, line.Seed);
            if (line.Kind == MiTuboLiveRules.LineNote)
            {
                view.Text = Text(line.TextKey, person != null ? ContactName(player, person) : handle);
                return view;
            }

            view.Text = T(line.TextKey);
            view.Author = line.Kind == MiTuboLiveRules.LineYou ? T("ui.mitubo.vivo.tu_dices")
                : person != null ? ContactName(player, person)
                : line.ChannelId != null ? T(line.ChannelId)
                : handle;
            if (person != null)
            {
                view.Relation = ContactRelation(player, person);
                view.Figure = PersonFigure(person.Id);
            }

            view.Amount = line.Kind == MiTuboLiveRules.LineSupport ? MoneyText(line.Amount)
                : line.Kind == MiTuboLiveRules.LineVisit ? "+" + BigNumber((int)line.Amount)
                : string.Empty;
            return view;
        }

        private List<MiTuboReplyOptionView> LiveAnswers(MiTuboLive live, Character? moderator)
        {
            string best = live.Ask == MiTuboLiveRules.AskStreet ? "esquivar" : moderator != null ? "moderador" : "humor";
            return MiTuboLiveRules.Answers(live)
                .Where(a => a != "moderador" || moderator != null)
                .Select(a => new MiTuboReplyOptionView
                {
                    Id = a,
                    Icon = T("ui.mitubo.vivo.r." + a + ".icono"),
                    Label = Text("ui.mitubo.vivo.r." + a, moderator?.FirstName ?? string.Empty),
                    Good = T("ui.mitubo.vivo.r." + a + ".bueno"),
                    Bad = T("ui.mitubo.vivo.r." + a + ".malo"),
                    Recommended = a == best,
                })
                .ToList();
        }

        private string LiveRefusal(MiTuboLiveRules.Refusal refusal)
        {
            switch (refusal)
            {
                case MiTuboLiveRules.Refusal.None:
                    return string.Empty;
                case MiTuboLiveRules.Refusal.NoTime:
                    return Text("ui.mitubo.vivo.no.tiempo", MiTuboLiveRules.Afternoons);
                case MiTuboLiveRules.Refusal.NeedsAdult:
                    return Text("ui.mitubo.vivo.no.adulto", MiTuboLiveRules.LiveAge);
                default:
                    return T("ui.mitubo.vivo.no.otro");
            }
        }
    }
}
