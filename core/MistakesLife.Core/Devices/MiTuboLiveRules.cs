using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// MiTubo parte 4, el directo (boceto v3 aprobado por Isaias el 11-12-2026): prepararlo (de qué,
    /// la meta que se ve en pantalla, quién modera), vivirlo por ratos (el chat avanza, tu gente
    /// entra, puedes lanzar una encuesta, agradecer o pedir que se suscriban, llega alguien pesado o
    /// un curioso que pregunta dónde vives, un canal te manda a su gente) y el resumen, que se puede
    /// guardar como video.
    /// <para>Datos reales (ayuda de YouTube): transmitir en vivo se puede desde los 16 años, y antes
    /// solo con un adulto que se vea (support.google.com/youtube/answer/2853834); los aportes en el
    /// chat piden 18 años, 500 suscriptores, 3 videos en 90 días y 3.000 horas vistas en 12 meses
    /// (support.google.com/youtube/answer/13429240) y a quien transmite le queda el 70 %. Cuánta
    /// gente entra, se queda o se suscribe es estimación del juego, y sale siempre igual para la
    /// misma vida.</para>
    /// </summary>
    public static class MiTuboLiveRules
    {
        /// <summary>Por qué no se puede empezar.</summary>
        public enum Refusal
        {
            None,
            NoChannel,
            NoTime,
            NeedsAdult,
            GoalLocked,
            Busy,
            BadChoice,
        }

        public const string LinePeople = "gente";
        public const string LineFan = "desconocido";
        public const string LineSupport = "aporte";
        public const string LineVisit = "visita";
        public const string LineTroll = "pesado";
        public const string LineCurious = "curioso";

        /// <summary>Lo que dices tú (gracias, suscríbanse, lo que contestaste).</summary>
        public const string LineYou = "tu";

        /// <summary>Un aviso de la app: la encuesta, la meta, el moderador.</summary>
        public const string LineNote = "aviso";

        public const string GoalSubscribers = "suscriptores";
        public const string GoalMicrophone = "microfono";

        /// <summary>Alguien pesado en el chat.</summary>
        public const string AskTroll = "pesado";

        /// <summary>Un curioso pide que muestres tu calle.</summary>
        public const string AskStreet = "calle";

        public const string ActionPoll = "encuesta";
        public const string ActionThanks = "gracias";
        public const string ActionSubscribe = "suscribanse";

        /// <summary>Lo que se puede hacer en vivo, cada cosa una vez.</summary>
        public static readonly IReadOnlyList<string> Actions = new[] { ActionPoll, ActionThanks, ActionSubscribe };

        /// <summary>El largo de un directo guardado como video (ver <see cref="MiTuboOwnVideo.Form"/>).</summary>
        public const string FormLive = "directo";

        /// <summary>Desde esta edad se transmite solo (dato real); antes, con un adulto en cámara.</summary>
        public const int LiveAge = 16;

        /// <summary>Lo que piden para recibir aportes (dato real).</summary>
        public const int SupportSubscribers = 500;

        public const int SupportHours = 3000;

        public const int SupportUploads = 3;

        /// <summary>Los 90 días de los 3 videos, en semanas.</summary>
        public const int SupportUploadWeeks = 13;

        /// <summary>El tiempo libre que gasta un directo.</summary>
        public const int Afternoons = 2;

        /// <summary>Un directo son 12 ratos de 6 minutos: 1 hora y 12.</summary>
        public const int Steps = 12;

        public const int StepMinutes = 6;

        /// <summary>La marca de tiempo libre al transmitir.</summary>
        public const string LiveDoneKey = "mitubo.directo";

        /// <summary>Lo que te escribe por Mensajito quien más te quiere de los que te vieron.</summary>
        public const string LiveChat = "mitubo.vivo.chat_despues";

        /// <summary>Cuántas cosas distintas dice tu gente y cuántas los desconocidos (<c>mitubo.vivo.gente.1</c>...).</summary>
        public const int PeopleTexts = 10;

        public const int FanTexts = 12;

        public const int SupportTexts = 5;

        /// <summary>Cuánto mejor salen tus videos con el micrófono.</summary>
        public const double MicrophoneQuality = 0.05;

        /// <summary>Cuánto más ven el video de la idea que ganó la encuesta (estimación).</summary>
        public const double AskedBoost = 1.25;

        // Estimaciones del juego (sin fuente).
        private const double FanShare = 0.06;
        private const double QuietShare = 0.45;
        private const double SubscribersPerViewer = 0.08;
        private const double SupportChance = 0.45;
        private const double VisitChance = 0.25;
        private const double StreetChance = 0.6;

        /// <summary>El directo en curso (o su resumen), o null.</summary>
        public static MiTuboLive? Live(Character player) => MiTuboStudioRules.Studio(player)?.Live;

        /// <summary>El adulto de tu familia que puede salir contigo si tienes menos de <see cref="LiveAge"/>, o null.</summary>
        public static Character? Adult(World world, Character player) =>
            world.Characters
                .Where(c => c.IsAlive && c.Id != player.Id && c.AgeInYears(world.Date) >= 18 && RelationshipRules.IsFamily(world, player, c)
                    && MiTuboStudioRules.WillAppear(world, player, c))
                .OrderByDescending(c => RelationshipRules.Feelings(world, c, player).Affection).ThenBy(c => c.Id)
                .FirstOrDefault();

        /// <summary>Si por su edad necesita un adulto en cámara.</summary>
        public static bool NeedsAdult(World world, Character player) => player.AgeInYears(world.Date) < LiveAge;

        /// <summary>Quiénes te pueden ayudar a moderar: tu gente que te quiere, desde los 13 años.</summary>
        public static IReadOnlyList<Character> Moderators(World world, Character player) =>
            MiTuboRules.People(world, player)
                .Where(p => p.IsAlive && p.AgeInYears(world.Date) >= MiTuboRules.AccountAge && MiTuboStudioRules.WillAppear(world, player, p))
                .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection).ThenBy(p => p.Id)
                .Take(4).ToList();

        /// <summary>Cuántos videos subió en los últimos 90 días.</summary>
        public static int RecentUploads(World world, MiTuboStudio studio) =>
            studio.Videos.Count(v => world.Date.WeeksSince(v.Date) >= 0 && world.Date.WeeksSince(v.Date) < SupportUploadWeeks);

        /// <summary>Si ya puede recibir aportes en sus directos (los cuatro requisitos reales).</summary>
        public static bool CanReceive(World world, Character player)
        {
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            return studio != null && player.AgeInYears(world.Date) >= MiTuboRules.PaymentAge && studio.Subscribers >= SupportSubscribers
                && RecentUploads(world, studio) >= SupportUploads && MiTuboStudioRules.YearHours(world, studio) >= SupportHours;
        }

        /// <summary>Lo que cuesta hoy el micrófono en tu país (0 si el país no lo trae).</summary>
        public static decimal MicrophonePrice(World world, ContentDatabase content, Character player)
        {
            if (player.Residence == null)
            {
                return 0;
            }

            decimal price = content.GetCountry(player.Residence.CountryId).Economy?.MiTubo?.Microphone ?? 0;
            return Economy.PayrollCalculator.ToToday(price, world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1);
        }

        /// <summary>Los suscriptores nuevos que pide la meta: 5, o el 5 % de los que tienes.</summary>
        public static int SubscriberGoal(MiTuboStudio studio) => Math.Max(5, (int)Math.Ceiling(studio.Subscribers * 0.05));

        /// <summary>Lo que falta para empezar ese directo.</summary>
        public static Refusal Check(World world, ContentDatabase content, Character player, bool ownsPack, MiTuboLiveDraft draft)
        {
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            if (studio == null || MiTuboStudioRules.CanCreate(world, player, ownsPack) != MiTuboStudioRules.Refusal.None)
            {
                return Refusal.NoChannel;
            }

            if (studio.Live != null)
            {
                return Refusal.Busy;
            }

            MiTuboCategoryDefinition? category = content.MiTuboCategory(draft.CategoryId);
            if (category == null || !MiTuboStudioRules.IsOpen(world, content, player, category)
                || (draft.Goal != GoalSubscribers && draft.Goal != GoalMicrophone)
                || (draft.ModeratorId is int id && Moderators(world, player).All(p => p.Id != id)))
            {
                return Refusal.BadChoice;
            }

            if (draft.Goal == GoalMicrophone && (studio.HasMicrophone || !CanReceive(world, player)))
            {
                return Refusal.GoalLocked;
            }

            if (NeedsAdult(world, player) && Adult(world, player) == null)
            {
                return Refusal.NeedsAdult;
            }

            return FreeTimeRules.Left(world, content, player) < Afternoons ? Refusal.NoTime : Refusal.None;
        }

        /// <summary>Empieza el directo: gasta el tiempo libre y entra la primera gente.</summary>
        public static Refusal Start(World world, ContentDatabase content, Character player, bool ownsPack, MiTuboLiveDraft draft)
        {
            Refusal refusal = Check(world, content, player, ownsPack, draft);
            if (refusal != Refusal.None)
            {
                return refusal;
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            FreeTimeRules.Spend(world, player, Afternoons, LiveDoneKey);
            var live = new MiTuboLive(draft.CategoryId, draft.Goal, world.Date, studio.Lives)
            {
                ModeratorId = draft.ModeratorId,
                Notify = draft.Notify,
                SlowChat = draft.SlowChat,
                GoalAmount = draft.Goal == GoalMicrophone ? MicrophonePrice(world, content, player) : SubscriberGoal(studio),
            };
            studio.Live = live;
            studio.Lives++;
            foreach (Character person in MiTuboRules.People(world, player).Where(p => p.IsAlive && p.AgeInYears(world.Date) >= MiTuboRules.AccountAge).OrderBy(p => p.Id))
            {
                int affection = RelationshipRules.Feelings(world, person, player).Affection;
                if (person.Id == live.ModeratorId
                    || (affection >= MiTuboAfterRules.WatchAffection && Luck(player, live, "entra" + person.Id) < 0.2 + (affection / 250.0)))
                {
                    live.Present.Add(person.Id);
                }
            }

            Count(studio, player, live);
            return Refusal.None;
        }

        private static double Luck(Character player, MiTuboLive live, string what) =>
            MiTuboRules.Stable($"live:{player.Id}:{live.Number}:{live.Date.TotalWeeks}:{what}:azar");

        /// <summary>Cuánta gente mira en este rato: tu gente, tus suscriptores que alcanzan a llegar, curiosos y quien mandó otro canal.</summary>
        private static void Count(MiTuboStudio studio, Character player, MiTuboLive live)
        {
            double fans = studio.Subscribers * FanShare * (live.Notify ? 1 : QuietShare) * (0.6 + (0.8 * Luck(player, live, "fans")));
            double curious = 1 + (5 * Luck(player, live, "curiosos"));
            // Entran de a poco, el momento de más gente es pasada la mitad y al final se van algunos.
            double x = live.Step / (double)Steps;
            double wave = x < 0.6 ? 0.35 + (x / 0.6 * 0.65) : 1 - ((x - 0.6) / 0.4 * 0.25);
            live.Viewers = live.Present.Count + (int)Math.Round((((fans + curious) * (live.SlowChat ? 0.95 : 1)) + live.Visitors) * wave * live.Mood);
            live.Peak = Math.Max(live.Peak, live.Viewers);
        }

        private static MiTuboLive Running(Character player)
        {
            MiTuboLive? live = Live(player);
            return live != null && !live.Finished ? live : throw new InvalidOperationException("No hay un directo en curso.");
        }

        /// <summary>
        /// Pasa un rato: llega una línea al chat (o algo que resolver, que espera tu respuesta).
        /// Después del último rato, termina solo. No hace nada si hay algo por resolver.
        /// </summary>
        public static void Next(World world, ContentDatabase content, Character player)
        {
            MiTuboLive live = Running(player);
            if (live.Ask.Length > 0)
            {
                return;
            }

            if (live.Step >= Steps)
            {
                Finish(world, player);
                return;
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            live.Step++;
            int trollStep = 3 + (int)(Luck(player, live, "cuando") * 3);
            double trollChance = (0.4 + Math.Min(0.4, studio.Subscribers / 1000.0) + (studio.ShowedStreet ? 0.2 : 0)) * (live.SlowChat ? 0.5 : 1);
            int streetStep = 8 + (int)(Luck(player, live, "pregunta") * 2);
            if (live.Step == trollStep && Luck(player, live, "pesado") < trollChance)
            {
                List<MiTuboCommentDefinition> rude = content.MiTuboComments.Where(c => c.Category == live.CategoryId && c.IsRude).ToList();
                if (rude.Count > 0)
                {
                    live.Lines.Add(new MiTuboLiveLine(LineTroll, rude[0].Id) { Seed = Author(player, live, "pesado") });
                    live.Ask = AskTroll;
                }
            }
            else if (live.Step == streetStep && Luck(player, live, "calle") < StreetChance)
            {
                live.Lines.Add(new MiTuboLiveLine(LineCurious, "mitubo.vivo.curioso") { Seed = Author(player, live, "curioso") });
                live.Ask = AskStreet;
            }
            else if (live.Step == 6 && studio.Subscribers >= 20 && Luck(player, live, "visita") < VisitChance)
            {
                Visit(content, player, studio, live);
            }
            else
            {
                Talk(world, content, player, live);
            }

            Count(studio, player, live);
            live.ViewerSum += live.Viewers;
        }

        private static string Author(Character player, MiTuboLive live, string what) => $"live:{player.Id}:{live.Number}:{what}:autor";

        private static void Visit(ContentDatabase content, Character player, MiTuboStudio studio, MiTuboLive live)
        {
            MiTuboChannelDefinition? channel = content.MiTuboChannels.FirstOrDefault(c => c.Category == live.CategoryId);
            if (channel == null)
            {
                return;
            }

            // Te mandan más gente mientras más grande es tu canal: los grandes visitan a los que ya se mueven.
            int sent = 8 + (int)(Luck(player, live, "cuantos") * Math.Min(150, 10 + (studio.Subscribers * 0.12)));
            live.Visitors += sent;
            live.Lines.Add(new MiTuboLiveLine(LineVisit, "mitubo.vivo.visita") { ChannelId = channel.Id, Amount = sent });
        }

        /// <summary>Una línea normal: un aporte (si ya puede recibir), alguien de tu gente o un desconocido, sin repetir lo dicho.</summary>
        private static void Talk(World world, ContentDatabase content, Character player, MiTuboLive live)
        {
            double roll = Luck(player, live, "linea" + live.Step);
            IReadOnlyList<decimal> amounts = CanReceive(world, player) ? MiTuboRules.SupportAmounts(world, content, player) : Array.Empty<decimal>();
            double support = SupportChance * (live.Done.Contains(ActionThanks) ? 1.3 : 1);
            if (amounts.Count > 0 && Luck(player, live, "aporte" + live.Step) < support)
            {
                double size = Luck(player, live, "monto" + live.Step);
                decimal amount = amounts[size < 0.6 ? 0 : size < 0.9 ? Math.Min(1, amounts.Count - 1) : amounts.Count - 1];
                bool before = Reached(live);
                live.Raised += amount;
                live.Lines.Add(new MiTuboLiveLine(LineSupport, Fresh(live, "mitubo.vivo.aporte.", SupportTexts, roll)) { Seed = Author(player, live, "a" + live.Step), Amount = amount });
                if (live.Goal == GoalMicrophone && !before && Reached(live))
                {
                    live.Lines.Add(new MiTuboLiveLine(LineNote, "mitubo.vivo.nota.meta"));
                }

                return;
            }

            List<int> quiet = live.Present.Where(id => live.Lines.All(l => l.AuthorId != id)).ToList();
            bool strangers = live.Viewers > live.Present.Count;
            if (quiet.Count > 0 && (roll < 0.55 || !strangers))
            {
                int who = quiet[(int)(Luck(player, live, "quien" + live.Step) * quiet.Count)];
                live.Lines.Add(new MiTuboLiveLine(LinePeople, Fresh(live, "mitubo.vivo.gente.", PeopleTexts, Luck(player, live, "dice" + live.Step))) { AuthorId = who });
                return;
            }

            List<string> themed = content.MiTuboComments.Where(c => c.Category == live.CategoryId && !c.IsRude && live.Lines.All(l => l.TextKey != c.Id)).Select(c => c.Id).ToList();
            string text = themed.Count > 0 && roll > 0.85 ? themed[0] : Fresh(live, "mitubo.vivo.publico.", FanTexts, Luck(player, live, "dice" + live.Step));
            live.Lines.Add(new MiTuboLiveLine(LineFan, text) { Seed = Author(player, live, "f" + live.Step) });
        }

        /// <summary>Un texto numerado que todavía no se haya dicho en este directo.</summary>
        private static string Fresh(MiTuboLive live, string prefix, int count, double roll)
        {
            List<string> all = Enumerable.Range(1, count).Select(i => prefix + i.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
            List<string> left = all.Where(k => live.Lines.All(l => l.TextKey != k)).ToList();
            List<string> pool = left.Count > 0 ? left : all;
            return pool[(int)(roll * pool.Count)];
        }

        private static bool Reached(MiTuboLive live) =>
            live.Goal == GoalMicrophone ? live.GoalAmount > 0 && live.Raised >= live.GoalAmount : live.NewSubscribers >= live.GoalAmount;

        /// <summary>
        /// Cómo se puede resolver lo que pasó. Alguien pesado: que lo saque quien modera, contestar
        /// con humor, sacarlo tú o ignorarlo. Un curioso que quiere ver tu calle: mostrarla,
        /// esquivarlo o bloquearlo.
        /// </summary>
        public static IReadOnlyList<string> Answers(MiTuboLive live) =>
            live.Ask == AskTroll
                ? (live.ModeratorId.HasValue ? new[] { "moderador", "humor", "sacar", "ignorar" } : new[] { "humor", "sacar", "ignorar" })
                : live.Ask == AskStreet ? new[] { "mostrar", "esquivar", "bloquear" }
                : Array.Empty<string>();

        /// <summary>Resuelves lo que pasó; el directo sigue.</summary>
        public static void Answer(World world, Character player, string answer)
        {
            MiTuboLive live = Running(player);
            if (!Answers(live).Contains(answer))
            {
                throw new InvalidOperationException($"No se puede responder '{answer}' en este directo.");
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            MiTuboLiveLine asked = live.Lines.Last(l => l.Kind == LineTroll || l.Kind == LineCurious);
            string ask = live.Ask;
            live.Ask = string.Empty;
            live.Done.Add(ask + "." + answer);
            switch (answer)
            {
                case "moderador":
                    live.Mood *= 0.97;
                    if (live.ModeratorId is int id && world.TryGetCharacter(id, out Character? moderator))
                    {
                        RelationshipRules.Edit(world, moderator, player).Affection += 1;
                    }

                    live.Lines.Add(new MiTuboLiveLine(LineNote, "mitubo.vivo.nota.moderador") { AuthorId = live.ModeratorId });
                    break;
                case "humor":
                    live.Mood *= 1.1;
                    using (player.Because(StatCause.Videos))
                    {
                        player.Stats.Happiness -= 2;
                    }
                    live.Lines.Add(new MiTuboLiveLine(LineYou, "mitubo.vivo.tu.humor"));
                    break;
                case "sacar":
                case "bloquear":
                    studio.Blocked.Add(asked.Seed);
                    live.Mood *= answer == "sacar" ? 0.93 : 0.97;
                    live.Lines.Add(new MiTuboLiveLine(LineNote, "mitubo.vivo.nota.sacaste") { Seed = asked.Seed });
                    break;
                case "ignorar":
                    live.Mood *= 0.9;
                    live.Lines.Add(new MiTuboLiveLine(LineTroll, "mitubo.vivo.pesado.sigue") { Seed = asked.Seed });
                    break;
                case "mostrar":
                    // Más gente en el momento; pero los que te ven ya saben dónde vives y tu familia se asusta.
                    live.Mood *= 1.15;
                    studio.ShowedStreet = true;
                    live.Lines.Add(new MiTuboLiveLine(LineYou, "mitubo.vivo.tu.mostrar"));
                    foreach (Character person in live.Present.Select(p => world.TryGetCharacter(p, out Character? c) ? c : null).OfType<Character>().Where(c => RelationshipRules.IsFamily(world, player, c)))
                    {
                        RelationshipRules.Edit(world, person, player).Trust -= 2;
                    }

                    break;
                default:
                    live.Mood *= 0.96;
                    live.Lines.Add(new MiTuboLiveLine(LineYou, "mitubo.vivo.tu.esquivar"));
                    break;
            }

            Count(studio, player, live);
        }

        /// <summary>Si puede hacer eso ahora: cada cosa una vez, y la encuesta con al menos dos ideas y dos personas mirando.</summary>
        public static bool CanAct(World world, ContentDatabase content, Character player, string action)
        {
            MiTuboLive? live = Live(player);
            if (live == null || live.Finished || live.Ask.Length > 0 || live.Step == 0 || !Actions.Contains(action) || live.Done.Contains(action))
            {
                return false;
            }

            return action != ActionPoll || (live.Viewers >= 2 && PollIdeas(world, content, player, live).Count == 2);
        }

        private static List<string> PollIdeas(World world, ContentDatabase content, Character player, MiTuboLive live) =>
            MiTuboStudioRules.Ideas(world, content, player, live.CategoryId)
                .OrderBy(i => Luck(player, live, i.Idea.Id)).ThenBy(i => i.Idea.Id, StringComparer.Ordinal)
                .Take(2).Select(i => i.Idea.Id).ToList();

        /// <summary>
        /// Haces algo en vivo. La encuesta: tu público elige entre dos ideas y la que gana queda
        /// pedida (se ve en su carta y ese video lo ven más). Agradecer: se anima el chat. Pedir que
        /// se suscriban: llegan más suscriptores, pero a algunos les cansa.
        /// </summary>
        public static void Act(World world, ContentDatabase content, Character player, string action)
        {
            MiTuboLive live = Running(player);
            if (!CanAct(world, content, player, action))
            {
                throw new InvalidOperationException($"No se puede hacer '{action}' ahora.");
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            live.Done.Add(action);
            switch (action)
            {
                case ActionPoll:
                    live.Poll.AddRange(PollIdeas(world, content, player, live));
                    int first = 25 + (int)(Luck(player, live, "votos") * 51);
                    live.PollFirst = first == 50 ? 51 : first;
                    studio.Asked = live.Poll[live.PollFirst > 50 ? 0 : 1];
                    live.Lines.Add(new MiTuboLiveLine(LineNote, "mitubo.vivo.nota.encuesta"));
                    break;
                case ActionThanks:
                    live.Mood *= 1.05;
                    live.Lines.Add(new MiTuboLiveLine(LineYou, "mitubo.vivo.tu.gracias"));
                    break;
                default:
                    live.Mood *= 0.97;
                    live.Lines.Add(new MiTuboLiveLine(LineYou, "mitubo.vivo.tu.suscribanse"));
                    break;
            }

            Count(studio, player, live);
        }

        /// <summary>Los suscriptores nuevos que van: salen de los desconocidos que pasaron y de cuánto duró.</summary>
        public static int SubscribersSoFar(Character player, MiTuboLive live)
        {
            int strangers = Math.Max(0, live.Peak - live.Present.Count);
            double done = live.Step / (double)Steps;
            return (int)Math.Round(strangers * SubscribersPerViewer * done * (live.Done.Contains(ActionSubscribe) ? 1.4 : 1) * (0.7 + (0.6 * Luck(player, live, "subs"))));
        }

        /// <summary>
        /// Termina el directo: suscriptores nuevos, horas vistas (cuentan para el programa de
        /// socios), los aportes menos el 30 % que se queda la app, y lo que siente tu gente que
        /// estuvo. Quien más te quiere te escribe después.
        /// </summary>
        public static void Finish(World world, Character player)
        {
            MiTuboLive live = Running(player);
            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            live.Ask = string.Empty;
            live.Finished = true;
            live.NewSubscribers = SubscribersSoFar(player, live);
            studio.Subscribers += live.NewSubscribers;
            studio.BestLive = Math.Max(studio.BestLive, live.Peak);
            int month = FreeTimeRules.MonthKey(live.Date);
            studio.MonthMinutes[month] = (studio.MonthMinutes.TryGetValue(month, out int sum) ? sum : 0) + (live.ViewerSum * StepMinutes);
            if (live.Raised > 0)
            {
                live.Paid = Math.Round(live.Raised * MiTuboRules.CreatorShare, MidpointRounding.AwayFromZero);
                player.Move(world.Date, MiTuboRules.SupportReceivedMovement, live.Paid);
            }

            live.GoalMet = Reached(live);
            if (live.GoalMet)
            {
                using (player.Because(StatCause.Videos))
                {
                    player.Stats.Happiness += 3;
                }
            }

            // El cariño sube solo si te acompañaron de verdad: con la mitad del directo o más.
            if (live.Step * 2 < Steps)
            {
                return;
            }

            Character? closest = null;
            foreach (int id in live.Present)
            {
                if (world.TryGetCharacter(id, out Character? person) && person.IsAlive)
                {
                    RelationshipRules.Edit(world, person, player).Affection += 1;
                    if (closest == null || RelationshipRules.Feelings(world, person, player).Affection > RelationshipRules.Feelings(world, closest, player).Affection)
                    {
                        closest = person;
                    }
                }
            }

            if (closest != null)
            {
                MiTuboAfterRules.Write(world, player, closest, LiveChat);
            }
        }

        /// <summary>
        /// Cierra el resumen. Con <paramref name="save"/>, el directo queda en tu canal como un video
        /// largo (la gente lo ve de a pedazos) y cuenta para la racha.
        /// </summary>
        public static void Close(World world, ContentDatabase content, Character player, bool save)
        {
            MiTuboLive? live = Live(player);
            if (live == null || !live.Finished)
            {
                throw new InvalidOperationException("No hay un resumen de directo que cerrar.");
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            if (save)
            {
                string idea = content.MiTuboIdeas.First(i => i.Category == live.CategoryId && i.With == null).Id;
                var video = new MiTuboOwnVideo(idea, live.CategoryId, FormLive, 1, live.Date)
                {
                    CommentsOpen = true,
                    Quality = 0.4,
                    Retention = 0.15,
                    TargetViews = Math.Max(3, live.Peak * 2),
                };
                video.ClickRate = MiTuboStudioRules.ClickRate(video, Luck(player, live, "clics"));
                studio.Add(video);
                MiTuboStudioRules.MarkUpload(world, studio);
            }

            studio.Live = null;
        }

        /// <summary>Solo para las capturas de pantalla: un canal que ya creció y puede recibir aportes.</summary>
        public static void GrowForCaptures(World world, MiTuboStudio studio, int subscribers)
        {
            studio.Subscribers = Math.Max(studio.Subscribers, subscribers);
            studio.MonthMinutes[FreeTimeRules.MonthKey(world.Date)] = SupportHours * 60;
        }

        /// <summary>Si puede comprar el micrófono ahora: todavía no lo tiene y le alcanza.</summary>
        public static bool CanBuyMicrophone(World world, ContentDatabase content, Character player)
        {
            decimal price = MicrophonePrice(world, content, player);
            return MiTuboStudioRules.Studio(player) is MiTuboStudio studio && !studio.HasMicrophone && price > 0 && player.Money >= price;
        }

        /// <summary>Compra el micrófono: sale de tu plata y tus videos salen mejor desde ahora.</summary>
        public static void BuyMicrophone(World world, ContentDatabase content, Character player)
        {
            if (!CanBuyMicrophone(world, content, player))
            {
                throw new InvalidOperationException("No puede comprar el micrófono.");
            }

            player.Move(world.Date, "movimiento.mitubo.microfono", -MicrophonePrice(world, content, player));
            MiTuboStudioRules.Studio(player)!.HasMicrophone = true;
        }

        /// <summary>Si el jugador avanza el tiempo con un directo abierto, se termina solo y queda guardado como video.</summary>
        internal static void Settle(World world, ContentDatabase content, Character player)
        {
            if (!(Live(player) is MiTuboLive live))
            {
                return;
            }

            if (!live.Finished)
            {
                Finish(world, player);
            }

            Close(world, content, player, save: live.Step > 0);
        }
    }
}
