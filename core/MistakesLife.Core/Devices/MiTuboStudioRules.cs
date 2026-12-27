using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Tu canal de MiTubo (parte 2, paquete Creador de contenido; boceto v3 aprobado por Isaias el
    /// 11-12-2026). El paquete se compra afuera de la vida (docs/publicacion.md 7.8); dentro, el
    /// canal se abre desde los <see cref="MiTuboRules.AccountAge"/> años. Grabar un video son cinco
    /// toques: categoría (las que calzan con tu vida salen mejor; algunas se abren con lo que haces),
    /// carta de idea (de tu vida, a veces con alguien de tu gente que tiene que querer salir), cómo
    /// lo haces (largo y con quién), miniatura (sale de tu escena 3D) y título (honesto, con gancho
    /// o clickbait). Grabar gasta tiempo libre del mes. Cada video junta vistas en
    /// <see cref="MiTuboRules.GrowWeeks"/> semanas según tus suscriptores, lo que se busca, la
    /// competencia, qué tan bueno salió y suerte; el clickbait trae más clics y menos gente que se
    /// queda. Siempre hay algo nuevo: los cortos se abren al quinto video, las series al hacer tres
    /// seguidos de una categoría, colaborar a los 100 suscriptores, y lo que funcionó queda con ★.
    /// Las cifras de vistas son estimaciones del juego (no hay datos públicos de canales chicos),
    /// salvo las metas del programa de socios (1.000 suscriptores y 4.000 horas en 12 meses).
    /// </summary>
    public static class MiTuboStudioRules
    {
        /// <summary>Por qué no se pudo.</summary>
        public enum Refusal
        {
            None,
            NoPack,
            NoAccount,
            NoChannel,
            HasChannel,
            NoTime,
            Locked,
            NoPermission,
            BadChoice,
        }

        /// <summary>El id del paquete Creador de contenido (se compra afuera de la vida).</summary>
        public const string CreatorPack = "paquete.creador";

        /// <summary>Con quién puede pedir una idea: alguien de tu familia, tu pareja o un amigo.</summary>
        public static readonly IReadOnlyList<string> Partners = new[] { "familia", "pareja", "amigo" };

        /// <summary>Los riesgos que avisa una carta de idea.</summary>
        public static readonly IReadOnlyList<string> Risks = new[] { "privacidad", "conocido" };

        /// <summary>Corto: menos de un minuto.</summary>
        public const string FormShort = "corto";

        /// <summary>Largo: 8 a 12 minutos.</summary>
        public const string FormLong = "largo";

        /// <summary>Serie de tres videos largos.</summary>
        public const string FormSeries = "serie";

        /// <summary>Los largos, en orden.</summary>
        public static readonly IReadOnlyList<string> Forms = new[] { FormShort, FormLong, FormSeries };

        /// <summary>Cuántos títulos y miniaturas hay para elegir.</summary>
        public const int TitleStyles = 3;

        public const int ThumbnailStyles = 3;

        /// <summary>Se descubren los cortos al hacer este número de videos.</summary>
        public const int ShortsAfterVideos = 5;

        /// <summary>Se descubren las series al subir este número de videos seguidos de una categoría.</summary>
        public const int SeriesAfterInARow = 3;

        /// <summary>Se descubre colaborar con otro canal con estos suscriptores.</summary>
        public const int CollabSubscribers = 100;

        /// <summary>Lo descubierto: los cortos, las series, colaborar y la primera combinación buena.</summary>
        public const string FoundShorts = "cortos";

        public const string FoundSeries = "serie";

        public const string FoundCollab = "colaborar";

        public const string FoundStar = "combinacion";

        /// <summary>Para salir en tu video, esa persona te tiene que tener al menos este cariño.</summary>
        public const int PermissionAffection = 35;

        /// <summary>Grabar juntos acerca: cariño que suben los dos.</summary>
        public const int TogetherAffection = 2;

        /// <summary>Las metas del programa de socios de las apps de videos (dato real: 1.000 suscriptores y 4.000 horas vistas en 12 meses).</summary>
        public const int ProgramSubscribers = 1000;

        public const int ProgramHours = 4000;

        /// <summary>La marca de tiempo libre al grabar.</summary>
        public const string RecordDoneKey = "mitubo.grabar";

        /// <summary>Un video llega solo a una parte de los suscriptores, más gente nueva (estimación).</summary>
        private const double ReachPerSubscriber = 0.12;

        private const double BaseReach = 40;

        /// <summary>Suscriptores que trae cada vista, según cuántos se quedan (estimación: cerca del 1 %).</summary>
        private const double SubscribersPerView = 0.01;

        /// <summary>Cuánto ve en promedio quien se queda (estimación).</summary>
        private const double WatchedShare = 0.6;

        /// <summary>De cada 100 videos, uno se hace viral (estimación; Bärtl 2018: pocas cosas se llevan casi todas las vistas).</summary>
        private const double ViralChance = 0.01;

        private const double ViralBoost = 20;

        /// <summary>Más clics y cuánta gente se queda, por título (honesto, gancho, clickbait) y miniatura.</summary>
        private static readonly double[] TitleClicks = { 1.0, 1.25, 1.6 };

        private static readonly double[] TitleKeep = { 1.0, 0.9, 0.7 };

        /// <summary>De los que se suscriben, cuántos se van al rato, por título (estimación: el clickbait espanta).</summary>
        private static readonly double[] LostShare = { 0.02, 0.05, 0.15 };

        private static readonly double[] ThumbnailClicks = { 1.0, 1.15, 1.35 };

        private static readonly double[] ThumbnailKeep = { 1.0, 1.0, 0.9 };

        /// <summary>Si tiene el paquete y edad: puede tener canal.</summary>
        public static Refusal CanCreate(World world, Character player, bool ownsPack)
        {
            if (!ownsPack)
            {
                return Refusal.NoPack;
            }

            return MiTuboRules.HasAccount(world, player) ? Refusal.None : Refusal.NoAccount;
        }

        /// <summary>Tu canal, o null.</summary>
        public static MiTuboStudio? Studio(Character player) => player.MiTubo?.Studio;

        /// <summary>Los nombres que puede elegir para su canal (claves que se escriben con su nombre): el suyo y el de lo que más le interesa.</summary>
        public static IReadOnlyList<string> NameKeys(ContentDatabase content, Character player)
        {
            var keys = new List<string> { "mitubo.nombre_canal.propio" };
            keys.AddRange(content.MiTuboCategories
                .OrderByDescending(c => MiTuboRules.Interest(player, c))
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .Take(2)
                .Select(c => "mitubo.nombre_canal." + Theme(c.Id)));
            return keys;
        }

        /// <summary>El tema de una categoría (<c>mitubo.cat.cocina</c> → <c>cocina</c>).</summary>
        public static string Theme(string categoryId) => categoryId.Substring(categoryId.LastIndexOf('.') + 1);

        /// <summary>Abre tu canal con ese nombre.</summary>
        public static Refusal Open(World world, ContentDatabase content, Character player, bool ownsPack, string nameKey)
        {
            Refusal can = CanCreate(world, player, ownsPack);
            if (can != Refusal.None)
            {
                return can;
            }

            if (Studio(player) != null)
            {
                return Refusal.HasChannel;
            }

            if (!NameKeys(content, player).Contains(nameKey))
            {
                return Refusal.BadChoice;
            }

            MiTuboAccount account = player.MiTubo ??= new MiTuboAccount();
            account.Studio = new MiTuboStudio(nameKey, world.Date);
            return Refusal.None;
        }

        /// <summary>Si sabe de esa categoría: la estudia, se tituló o trabaja en ella (sale mejor).</summary>
        public static bool Knows(Character player, MiTuboCategoryDefinition category) =>
            category.Careers.Count > 0 && MiTuboRules.Careers(player).Any(c => category.Careers.Any(p => c.StartsWith(p, StringComparison.Ordinal)));

        /// <summary>Si tiene alto el rasgo de esa categoría (le sale natural).</summary>
        public static bool Suits(Character player, MiTuboCategoryDefinition category) =>
            category.Trait != null && MiTuboRules.TraitOf(player.Personality, category.Trait) >= 65;

        /// <summary>Si la categoría ya está abierta para grabar (su condición <c>abrir</c>).</summary>
        public static bool IsOpen(World world, ContentDatabase content, Character player, MiTuboCategoryDefinition category)
        {
            if (category.CompiledOpenCondition == null)
            {
                return true;
            }

            var scope = new EventScope(world, content, player, null, readOnly: true);
            return category.CompiledOpenCondition.Evaluate(scope).AsBool(category.Id);
        }

        /// <summary>Las cartas de idea de una categoría que puede grabar, cada una con la persona que saldría (o null).</summary>
        public static IReadOnlyList<(MiTuboIdeaDefinition Idea, Character? With)> Ideas(World world, ContentDatabase content, Character player, string categoryId)
        {
            var ideas = new List<(MiTuboIdeaDefinition, Character?)>();
            foreach (MiTuboIdeaDefinition idea in content.MiTuboIdeas.Where(i => i.Category == categoryId))
            {
                if (idea.With == null)
                {
                    ideas.Add((idea, null));
                    continue;
                }

                Character? partner = Partner(world, player, idea.With);
                if (partner != null)
                {
                    ideas.Add((idea, partner));
                }
            }

            return ideas;
        }

        /// <summary>La persona de tu gente de ese tipo que más te quiere: de tu familia, tu pareja o tu amigo más cercano.</summary>
        public static Character? Partner(World world, Character player, string kind)
        {
            IEnumerable<Character> people;
            switch (kind)
            {
                case "pareja":
                    int? partnerId = player.SpouseId ?? player.PartnerId;
                    people = partnerId.HasValue && world.TryGetCharacter(partnerId.Value, out Character? partner) && partner.IsAlive
                        ? new[] { partner }
                        : Array.Empty<Character>();
                    break;
                case "amigo":
                    people = RelationshipRules.WithBond(world, player, RelationshipBond.Friend);
                    break;
                default:
                    people = world.Characters.Where(c => c.IsAlive && c.Id != player.Id && RelationshipRules.IsFamily(world, player, c));
                    break;
            }

            return people
                .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection)
                .ThenBy(p => p.Id)
                .FirstOrDefault();
        }

        /// <summary>
        /// Con quién puede grabar este video: la persona de la carta (si pide a alguien) y hasta dos
        /// personas más de tu gente que te quieren; desde que descubres colaborar, también la gente
        /// de tu vida que tiene su propio canal.
        /// </summary>
        public static IReadOnlyList<Character> Companions(World world, ContentDatabase content, Character player, string ideaId)
        {
            var people = new List<Character>();
            MiTuboIdeaDefinition? idea = content.MiTuboIdea(ideaId);
            if (idea?.With != null)
            {
                Character? partner = Partner(world, player, idea.With);
                if (partner != null)
                {
                    people.Add(partner);
                }
            }

            int age = player.AgeInYears(world.Date);
            foreach (Character person in MiTuboRules.People(world, player)
                .Where(p => p.IsAlive && !people.Contains(p) && Math.Abs(p.AgeInYears(world.Date) - age) <= 20)
                .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection)
                .ThenBy(p => p.Id)
                .Take(2))
            {
                people.Add(person);
            }

            MiTuboStudio? studio = Studio(player);
            if (studio != null && studio.Found.Contains(FoundCollab))
            {
                people.AddRange(MiTuboRules.People(world, player).Where(p => p.MiTuboChannel != null && !people.Contains(p)).OrderBy(p => p.Id).Take(2));
            }

            return people;
        }

        /// <summary>Si esa persona quiere salir en tu video (te tiene cariño suficiente).</summary>
        public static bool WillAppear(World world, Character player, Character person) =>
            RelationshipRules.Feelings(world, person, player).Affection >= PermissionAffection;

        /// <summary>Si ya puede usar ese largo: los cortos y las series se descubren.</summary>
        public static bool FormOpen(MiTuboStudio studio, string form) =>
            form == FormLong || (form == FormShort && studio.Found.Contains(FoundShorts)) || (form == FormSeries && studio.Found.Contains(FoundSeries));

        /// <summary>El tiempo libre que gasta grabar: corto 1 tarde, largo 2, serie 4 (el boceto).</summary>
        public static int Afternoons(string form) => form == FormShort ? 1 : form == FormSeries ? 4 : 2;

        /// <summary>Cuánto dura cada video, en minutos.</summary>
        public static int Minutes(string form) => form == FormShort ? 1 : form == MiTuboLiveRules.FormLive ? MiTuboLiveRules.Steps * MiTuboLiveRules.StepMinutes : 10;

        /// <summary>La clave de una combinación (categoría y con quién) para la ★.</summary>
        public static string ComboKey(string categoryId, string? with) => categoryId + "|" + (with ?? "solo");

        /// <summary>De qué tipo es la persona que sale contigo ("familia", "pareja", "amigo"), o null si es otra o nadie.</summary>
        public static string? KindOf(World world, Character player, Character? person)
        {
            if (person == null)
            {
                return null;
            }

            if (person.Id == (player.SpouseId ?? player.PartnerId))
            {
                return "pareja";
            }

            if (RelationshipRules.IsFamily(world, player, person))
            {
                return "familia";
            }

            return RelationshipRules.Feelings(world, player, person).Bond == RelationshipBond.Friend ? "amigo" : null;
        }

        /// <summary>Lo que falta para publicar ese borrador (<see cref="Refusal.None"/> si se puede).</summary>
        public static Refusal Check(World world, ContentDatabase content, Character player, bool ownsPack, MiTuboDraft draft)
        {
            Refusal can = CanCreate(world, player, ownsPack);
            if (can != Refusal.None)
            {
                return can;
            }

            MiTuboStudio? studio = Studio(player);
            if (studio == null)
            {
                return Refusal.NoChannel;
            }

            MiTuboCategoryDefinition? category = content.MiTuboCategory(draft.CategoryId);
            MiTuboIdeaDefinition? idea = content.MiTuboIdea(draft.IdeaId);
            if (category == null || idea == null || idea.Category != category.Id || !Forms.Contains(draft.Form)
                || draft.Thumbnail < 0 || draft.Thumbnail >= ThumbnailStyles || draft.Title < 0 || draft.Title >= TitleStyles
                || (draft.Ads && player.AgeInYears(world.Date) < MiTuboRules.PaymentAge))
            {
                return Refusal.BadChoice;
            }

            if (!IsOpen(world, content, player, category) || !FormOpen(studio, draft.Form) || !Ideas(world, content, player, category.Id).Any(i => i.Idea.Id == idea.Id))
            {
                return Refusal.Locked;
            }

            if (draft.WithId.HasValue)
            {
                Character? person = Companions(world, content, player, idea.Id).FirstOrDefault(p => p.Id == draft.WithId.Value);
                if (person == null)
                {
                    return Refusal.BadChoice;
                }

                if (!WillAppear(world, player, person))
                {
                    return Refusal.NoPermission;
                }
            }
            else if (idea.With != null)
            {
                // La carta es con alguien (las sopaipillas de tu abuela): sin esa persona no hay video.
                return Refusal.BadChoice;
            }

            return FreeTimeRules.Left(world, content, player) < Afternoons(draft.Form) ? Refusal.NoTime : Refusal.None;
        }

        /// <summary>
        /// Graba y publica el video: gasta el tiempo libre, lo deja en tu canal (programado si
        /// esperas a fin de mes; una serie son tres videos, uno por semana), suma la racha del mes,
        /// acerca a quien salió contigo y avisa lo que descubriste.
        /// </summary>
        public static MiTuboPublishResult Publish(World world, ContentDatabase content, Character player, bool ownsPack, MiTuboDraft draft)
        {
            Refusal refusal = Check(world, content, player, ownsPack, draft);
            if (refusal != Refusal.None)
            {
                return new MiTuboPublishResult(refusal, null, Array.Empty<string>());
            }

            MiTuboStudio studio = Studio(player)!;
            MiTuboCategoryDefinition category = content.MiTuboCategory(draft.CategoryId)!;
            MiTuboIdeaDefinition idea = content.MiTuboIdea(draft.IdeaId)!;
            Character? with = draft.WithId.HasValue && world.TryGetCharacter(draft.WithId.Value, out Character? person) ? person : null;
            FreeTimeRules.Spend(world, player, Afternoons(draft.Form), RecordDoneKey);

            GameDate date = draft.WaitMonthEnd ? MonthEnd(world.Date) : world.Date;
            int parts = draft.Form == FormSeries ? 3 : 1;
            MiTuboOwnVideo? first = null;
            for (int part = 1; part <= parts; part++)
            {
                var video = new MiTuboOwnVideo(idea.Id, category.Id, draft.Form, part, date.AddWeeks(part - 1))
                {
                    WithId = with?.Id,
                    Thumbnail = draft.Thumbnail,
                    BigText = draft.BigText,
                    Title = draft.Title,
                    Ads = draft.Ads,
                    CommentsOpen = draft.CommentsOpen,
                };
                Score(world, player, studio, category, idea, KindOf(world, player, with), video);
                studio.Add(video);
                first ??= video;
            }

            if (studio.Asked == idea.Id)
            {
                studio.Asked = null;
            }

            MarkUpload(world, studio);

            if (with != null)
            {
                RelationshipRules.Edit(world, with, player).Affection += TogetherAffection;
                RelationshipRules.Edit(world, player, with).Affection += TogetherAffection;
            }

            var found = new List<string>();
            if (studio.Videos.Count >= ShortsAfterVideos && studio.Found.Add(FoundShorts))
            {
                found.Add(FoundShorts);
            }

            List<MiTuboOwnVideo> last = studio.Videos.Where(v => v.Part == 1 && v.Form != MiTuboLiveRules.FormLive).Reverse().Take(SeriesAfterInARow).ToList();
            if (last.Count == SeriesAfterInARow && last.All(v => v.CategoryId == category.Id) && studio.Found.Add(FoundSeries))
            {
                found.Add(FoundSeries);
            }

            return new MiTuboPublishResult(Refusal.None, first, found);
        }

        /// <summary>Subió algo este mes: suma a la racha de meses seguidos.</summary>
        internal static void MarkUpload(World world, MiTuboStudio studio)
        {
            int month = FreeTimeRules.MonthKey(world.Date);
            if (studio.LastUploadMonth != month)
            {
                studio.Streak = studio.LastUploadMonth == month - 1 ? studio.Streak + 1 : 1;
                studio.LastUploadMonth = month;
            }
        }

        /// <summary>La última semana del mes de esa fecha (para "esperar a fin de mes").</summary>
        public static GameDate MonthEnd(GameDate date)
        {
            GameDate end = date;
            while (end.AddWeeks(1).Month == date.Month)
            {
                end = end.AddWeeks(1);
            }

            return end;
        }

        /// <summary>
        /// Calcula qué tan bueno sale y hasta cuántas vistas llega. Calidad: 0,35 de base; +0,2 si
        /// sabes del tema; +0,1 si te sale natural (tu rasgo); +0,1 si sale alguien de tu gente;
        /// +0,1 si es una combinación con ★; +0,05 con el micrófono; +0,01 por video que ya hiciste (hasta +0,1); tu
        /// inteligencia mueve hasta ±0,1. Vistas: lo que llega (40 + 12 % de tus suscriptores) por
        /// los clics (título y miniatura), lo que se busca, la competencia, la calidad, el largo
        /// (un corto se ve tres veces más) y la suerte; uno de cada cien se hace viral. Todo
        /// estimación del juego.
        /// </summary>
        private static void Score(World world, Character player, MiTuboStudio studio, MiTuboCategoryDefinition category, MiTuboIdeaDefinition idea, string? withKind, MiTuboOwnVideo video)
        {
            double quality = 0.35;
            quality += Knows(player, category) ? 0.2 : 0;
            quality += Suits(player, category) ? 0.1 : 0;
            quality += video.WithId.HasValue ? 0.1 : 0;
            quality += studio.Stars.Contains(ComboKey(category.Id, withKind)) ? 0.1 : 0;
            quality += Math.Min(0.1, studio.Videos.Count * 0.01);
            quality += (player.Stats.Smarts - 50) / 500.0;
            quality += video.Form == FormSeries ? 0.05 : 0;
            quality += studio.HasMicrophone ? MiTuboLiveRules.MicrophoneQuality : 0;
            video.Quality = Math.Max(0.1, Math.Min(0.95, quality));

            double clicks = Clicks(video);
            video.Retention = Math.Max(0.05, Math.Min(0.95, video.Quality * TitleKeep[video.Title] * ThumbnailKeep[video.Thumbnail]));

            string key = $"studio:{player.Id}:{studio.Videos.Count}:{video.Date.TotalWeeks}";
            video.ClickRate = ClickRate(video, MiTuboRules.Stable(key + ":ctr"));
            double u1 = Math.Max(1e-9, MiTuboRules.Stable(key + ":a"));
            double u2 = MiTuboRules.Stable(key + ":b");
            double normal = Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
            double luck = Math.Exp(0.7 * normal) * (MiTuboRules.Stable(key + ":viral") < ViralChance ? ViralBoost : 1);
            double reach = BaseReach + (studio.Subscribers * ReachPerSubscriber);
            double demand = 0.5 + (idea.Demand * 0.2);
            double competition = 1.3 - (idea.Competition * 0.12);
            double form = video.Form == FormShort ? 3.0 : video.Form == FormSeries ? 1.1 : 1.0;
            double asked = studio.Asked == idea.Id ? MiTuboLiveRules.AskedBoost : 1;
            video.TargetViews = Math.Max(3, (int)Math.Round(reach * clicks * demand * competition * (0.4 + video.Quality) * form * luck * asked));
        }

        /// <summary>
        /// Solo para las capturas de pantalla (Unity): fija hasta cuántas vistas llega un video, para
        /// mostrar uno al que le fue bien sin jugar meses. Nunca se usa en una partida.
        /// </summary>
        public static void SetTargetViewsForCaptures(MiTuboOwnVideo video, int targetViews) => video.TargetViews = Math.Max(video.Views, targetViews);

        /// <summary>Cuánto más entran por el título, la miniatura y las letras grandes (1 = lo de siempre).</summary>
        internal static double Clicks(MiTuboOwnVideo video) =>
            TitleClicks[video.Title] * ThumbnailClicks[video.Thumbnail] * (video.BigText ? 1.1 : 1.0);

        /// <summary>Cuánto de la gente se queda por el título y la miniatura (1 = no espanta a nadie).</summary>
        internal static double Keep(MiTuboOwnVideo video) => TitleKeep[video.Title] * ThumbnailKeep[video.Thumbnail];

        /// <summary>
        /// De cada 100 a las que se lo muestran, cuántas entran: 3,5 por lo que atraen el título y la
        /// miniatura, con suerte de ±20 %. La mitad de los canales está entre 2 y 10 (ayuda de
        /// YouTube sobre el porcentaje de clics de las impresiones).
        /// </summary>
        internal static double ClickRate(MiTuboOwnVideo video, double luck) =>
            Math.Round(3.5 * Clicks(video) * (0.8 + (0.4 * luck)), 1);

        /// <summary>
        /// Cada semana (lo llama <see cref="MiTuboSystem"/>): tus videos ya publicados juntan vistas,
        /// me gusta, comentarios, minutos vistos y suscriptores durante sus primeras semanas; al
        /// terminar, si a un video le fue bien (se quedó mucha gente y le fue mejor que a tus
        /// últimos), su combinación queda con ★. Con 100 suscriptores se descubre colaborar.
        /// </summary>
        public static void Grow(World world, ContentDatabase content, Character player)
        {
            MiTuboStudio? studio = Studio(player);
            if (studio == null)
            {
                return;
            }

            int month = FreeTimeRules.MonthKey(world.Date);
            foreach (MiTuboOwnVideo video in studio.Videos)
            {
                int weeks = world.Date.WeeksSince(video.Date);
                if (weeks < 0 || weeks >= MiTuboRules.GrowWeeks)
                {
                    continue;
                }

                int views = (int)Math.Round(video.TargetViews * (weeks + 1) / (double)MiTuboRules.GrowWeeks);
                int added = views - video.Views;
                if (added <= 0)
                {
                    continue;
                }

                video.Views = views;
                video.Likes = (int)Math.Round(views * (0.02 + (0.04 * video.Retention)));
                video.Comments = video.CommentsOpen ? (int)Math.Round(views * 0.005) : 0;
                int minutes = (int)Math.Round(added * Minutes(video.Form) * video.Retention * WatchedShare);
                video.WatchMinutes += minutes;
                studio.MonthMinutes[month] = (studio.MonthMinutes.TryGetValue(month, out int sum) ? sum : 0) + minutes;
                int subscribers = (int)Math.Round(added * SubscribersPerView * (0.4 + video.Retention));
                video.NewSubscribers += subscribers;
                int lost = (int)Math.Round(subscribers * LostShare[video.Title]);
                video.LostSubscribers += lost;
                studio.Subscribers += subscribers - lost;
                MiTuboAfterRules.Week(world, content, player, studio, video, weeks);

                if (weeks == MiTuboRules.GrowWeeks - 1 && video.Retention >= 0.5)
                {
                    List<int> recent = studio.Videos.Where(v => v != video && world.Date.WeeksSince(v.Date) >= MiTuboRules.GrowWeeks).Select(v => v.Views).ToList();
                    if (recent.Count == 0 || video.Views >= Median(recent))
                    {
                        Character? with = video.WithId.HasValue && world.TryGetCharacter(video.WithId.Value, out Character? person) ? person : null;
                        studio.Stars.Add(ComboKey(video.CategoryId, KindOf(world, player, with)));
                        studio.Found.Add(FoundStar);
                    }
                }
            }

            foreach (int old in studio.MonthMinutes.Keys.Where(k => k <= month - 12).ToList())
            {
                studio.MonthMinutes.Remove(old);
            }

            if (studio.Subscribers >= CollabSubscribers)
            {
                studio.Found.Add(FoundCollab);
            }
        }

        /// <summary>Las horas que vio la gente tus videos en los últimos 12 meses (meta del programa de socios).</summary>
        public static int YearHours(World world, MiTuboStudio studio)
        {
            int month = FreeTimeRules.MonthKey(world.Date);
            return studio.MonthMinutes.Where(p => p.Key > month - 12).Sum(p => p.Value) / 60;
        }

        private static double Median(List<int> values)
        {
            values.Sort();
            int middle = values.Count / 2;
            return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2.0;
        }
    }
}
