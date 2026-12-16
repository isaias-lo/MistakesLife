using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// MiTubo, la app de videos, en su parte gratis (parte 1, bocetos v3 aprobados por Isaias el
    /// 11-12-2026: https://claude.ai/artifact/WacP9yAFWyrTnQEroVPCps). Cualquiera con la app ve
    /// videos; desde <see cref="AccountAge"/> años, con cuenta, da me gusta, se suscribe, comenta y
    /// comparte; desde <see cref="PaymentAge"/>, apoya con plata. Los videos de tu gente son de
    /// personas reales del juego (<see cref="MiTuboSystem"/>) y lo que haces con ellos les cambia lo
    /// que sienten por ti. Tu propio canal llega con el paquete Creador de contenido (más adelante).
    /// </summary>
    public static class MiTuboRules
    {
        /// <summary>Por qué no se pudo hacer algo en MiTubo.</summary>
        public enum Refusal
        {
            None,

            /// <summary>No te alcanza la plata.</summary>
            NoMoney,
        }

        /// <summary>Id de la app.</summary>
        public const string AppId = "app.mitubo";

        /// <summary>
        /// Edad para tener cuenta (comentar, suscribirse, dar me gusta). Las condiciones de la app de
        /// videos piden 13 años en casi todos los países; lo acordó Isaias el 09-12-2026.
        /// </summary>
        public const int AccountAge = 13;

        /// <summary>Edad para pagar en la app (apoyar a un creador): los pagos en línea piden ser mayor de edad.</summary>
        public const int PaymentAge = 18;

        /// <summary>Lo que se queda el creador de un aporte: el 70 % (ayuda de YouTube sobre Super Chat y Super Thanks).</summary>
        public const decimal CreatorShare = 0.70m;

        /// <summary>Semanas que crece un video nuevo hasta sus vistas de llegada (ESTIMACIÓN: la mayoría de las vistas llegan el primer mes).</summary>
        public const int GrowWeeks = 4;

        /// <summary>Probabilidad por semana de que alguien con canal suba un video: uno cada cinco semanas, más o menos (ESTIMACIÓN).</summary>
        public const double UploadChance = 0.2;

        /// <summary>Me gusta por vista, entre estos dos (ESTIMACIÓN: los análisis de canales citan cerca de 4 %).</summary>
        public const double MinLikeRate = 0.02;

        public const double MaxLikeRate = 0.06;

        /// <summary>Comentarios por vista, entre estos dos (ESTIMACIÓN: cerca de 0,5 %).</summary>
        public const double MinCommentRate = 0.003;

        public const double MaxCommentRate = 0.01;

        /// <summary>Suscriptores nuevos por cada vista nueva (ESTIMACIÓN: 1 de cada 100).</summary>
        public const double SubscribersPerView = 0.01;

        /// <summary>Suscriptores con que parte un canal de alguien de tu gente: entre estos dos (ESTIMACIÓN; casi todos los canales son chicos: Bärtl 2018, 3 % de los canales se lleva el 85 % de las vistas).</summary>
        public const int MinStartSubscribers = 8;

        public const int MaxStartSubscribers = 2500;

        /// <summary>Cuántos videos de tu gente muestra la portada (los más nuevos, de los últimos <see cref="FeedWeeks"/>).</summary>
        public const int FeedPeopleVideos = 6;

        /// <summary>Semanas que un video de tu gente sigue en tu portada.</summary>
        public const int FeedWeeks = 26;

        /// <summary>Videos largos y cortos de desconocidos en la portada del mes.</summary>
        public const int FeedStrangerVideos = 6;

        public const int FeedShorts = 3;

        /// <summary>Cómo puedes comentar el video de alguien de tu gente.</summary>
        public const string ToneSupport = "apoyar";

        public const string ToneJoke = "bromear";

        public const string ToneAdvice = "consejo";

        public static readonly IReadOnlyList<string> Tones = new[] { ToneSupport, ToneJoke, ToneAdvice };

        /// <summary>Los rasgos que puede pedir una categoría.</summary>
        public static readonly IReadOnlyList<string> Traits = new[] { "apertura", "responsabilidad", "extraversion", "amabilidad", "neuroticismo" };

        /// <summary>Lo que queda en la cartola al apoyar a un creador.</summary>
        public const string SupportMovement = "movimiento.mitubo.aporte";

        /// <summary>Lo que le llega al creador por tu aporte.</summary>
        public const string SupportReceivedMovement = "movimiento.mitubo.aporte_recibido";

        /// <summary>El mensaje de Mensajito al compartir un video, y las respuestas de quien lo recibe.</summary>
        public const string ShareMessage = "mitubo.compartir";

        public const string ShareAnswerWarm = "mitubo.compartir.resp.buena";

        public const string ShareAnswerDry = "mitubo.compartir.resp.seca";

        /// <summary>Desde este cariño, quien recibe el video contesta con ganas.</summary>
        public const int WarmShareAffection = 45;

        /// <summary>Desde este rencor, quien recibe el video lo deja en visto.</summary>
        public const int IgnoreShareResentment = 60;

        /// <summary>Desde este cariño, la persona se ríe con tu broma; con menos, le cae mal.</summary>
        public const int JokeAffection = 55;

        /// <summary>Desde esta confianza (o si es muy amable), la persona agradece tu consejo; si no, le duele.</summary>
        public const int AdviceTrust = 55;

        public const int AdviceAgreeableness = 65;

        /// <summary>
        /// Probabilidad de que alguien de tu vida tenga canal y suba videos, según su edad
        /// (ESTIMACIÓN: no hay cifra pública de cuánta gente sube videos en Chile o Argentina;
        /// mucho más común en jóvenes).
        /// </summary>
        public static double ChannelChance(int age) =>
            age < AccountAge ? 0 : age < 25 ? 0.12 : age < 40 ? 0.06 : age < 60 ? 0.03 : 0.01;

        /// <summary>Si tiene la app (para ver basta tenerla, a cualquier edad).</summary>
        public static bool HasApp(Character character) => character.Phone != null && character.Phone.Has(AppId);

        /// <summary>Si tiene cuenta: la app y la edad.</summary>
        public static bool HasAccount(World world, Character character) => HasApp(character) && character.AgeInYears(world.Date) >= AccountAge;

        /// <summary>La clave de un video de alguien de tu gente.</summary>
        public static string PersonVideoKey(int personId, int index) => $"p:{personId}:{index}";

        /// <summary>La clave de un video de un desconocido.</summary>
        public static string StrangerVideoKey(string videoId) => "c:" + videoId;

        /// <summary>La clave del canal de alguien de tu gente.</summary>
        public static string PersonChannelKey(int personId) => $"p:{personId}";

        /// <summary>La clave del canal de un desconocido.</summary>
        public static string StrangerChannelKey(string channelId) => "c:" + channelId;

        /// <summary>
        /// Lee una clave de video: de quién (persona, o -1) y qué número de video, o el id del
        /// video del desconocido. False si la clave no es de un video.
        /// </summary>
        public static bool TryParseVideo(string key, out int personId, out int index, out string strangerVideoId)
        {
            personId = -1;
            index = -1;
            strangerVideoId = string.Empty;
            if (key.StartsWith("c:", StringComparison.Ordinal) && key.Length > 2)
            {
                strangerVideoId = key.Substring(2);
                return true;
            }

            string[] parts = key.Split(':');
            return parts.Length == 3 && parts[0] == "p"
                && int.TryParse(parts[1], out personId) && int.TryParse(parts[2], out index) && index >= 0;
        }

        /// <summary>La gente de tu vida que puede tener canal: la misma que ve lo que subes a Instante para "Todos".</summary>
        public static IReadOnlyList<Character> People(World world, Character player) =>
            InstanteSystem.Viewers(world, player, isPublic: true);

        /// <summary>Un video de alguien de tu gente, o null si la clave no es de uno que exista.</summary>
        public static MiTuboVideo? PersonVideo(World world, string key, out Character? person)
        {
            person = null;
            if (!TryParseVideo(key, out int personId, out int index, out _) || personId < 0
                || !world.TryGetCharacter(personId, out Character? found) || found.MiTuboChannel == null
                || index >= found.MiTuboChannel.Videos.Count)
            {
                return null;
            }

            person = found;
            return found.MiTuboChannel.Videos[index];
        }

        /// <summary>Un video de un desconocido (y su canal), o null.</summary>
        public static MiTuboVideoDefinition? StrangerVideo(ContentDatabase content, string key, out MiTuboChannelDefinition? channel)
        {
            channel = null;
            if (!TryParseVideo(key, out int personId, out _, out string videoId) || personId >= 0)
            {
                return null;
            }

            foreach (MiTuboChannelDefinition candidate in content.MiTuboChannels)
            {
                MiTuboVideoDefinition? video = candidate.Videos.FirstOrDefault(v => v.Id == videoId);
                if (video != null)
                {
                    channel = candidate;
                    return video;
                }
            }

            return null;
        }

        /// <summary>
        /// Cuánto le interesa una categoría a una persona: 1 de base; +3 si estudia, se tituló o
        /// trabaja en una de sus carreras; +1 si tiene alto el rasgo de la categoría; y lo que ya
        /// miró de ella (+1 cada 5 videos, hasta +4).
        /// </summary>
        public static double Interest(Character character, MiTuboCategoryDefinition category)
        {
            double weight = 1;
            if (category.Careers.Count > 0 && Careers(character).Any(c => category.Careers.Any(p => c.StartsWith(p, StringComparison.Ordinal))))
            {
                weight += 3;
            }

            if (category.Trait != null && TraitOf(character.Personality, category.Trait) >= 65)
            {
                weight += 1;
            }

            if (character.MiTubo != null && character.MiTubo.Watched.TryGetValue(category.Id, out int seen))
            {
                weight += Math.Min(4, seen / 5);
            }

            return weight;
        }

        /// <summary>La categoría que elige alguien para su canal: más probable la que más le interesa.</summary>
        public static string PickCategory(ContentDatabase content, Character person, GameRandom random)
        {
            List<MiTuboCategoryDefinition> categories = content.MiTuboCategories.ToList();
            var weights = categories.Select(c => (int)Math.Round(Interest(person, c) * 10)).ToList();
            return categories[random.PickWeightedIndex(weights)].Id;
        }

        /// <summary>
        /// Un número entre 0 y 1 que siempre sale igual para el mismo texto: así la portada del mes,
        /// los comentarios de un video y sus me gusta se ven iguales cada vez que entras.
        /// </summary>
        public static double Stable(string text) => (GameRandom.StableHash(text) >> 11) * (1.0 / (1UL << 53));

        /// <summary>
        /// Abre el video: suma lo que viste este mes (minutos y la categoría). Abrir el mismo video
        /// otra vez también cuenta: lo volviste a ver.
        /// </summary>
        public static void Watch(World world, ContentDatabase content, Character player, string key)
        {
            if (!HasApp(player))
            {
                throw new InvalidOperationException("No tienes MiTubo.");
            }

            (string category, int minutes) = Describe(world, content, key);
            MiTuboAccount account = player.MiTubo ??= new MiTuboAccount();
            int month = FreeTimeRules.MonthKey(world.Date);
            if (account.WatchMonthKey != month)
            {
                account.WatchMonthKey = month;
                account.WatchMinutes = 0;
            }

            account.WatchMinutes += Math.Max(1, minutes);
            account.Watched[category] = (account.Watched.TryGetValue(category, out int seen) ? seen : 0) + 1;
        }

        /// <summary>Da o quita el me gusta a un video. A alguien de tu gente le sube (o baja) un poco el cariño.</summary>
        public static void ToggleLike(World world, ContentDatabase content, Character player, string key)
        {
            MiTuboAccount account = RequireAccount(world, player);
            Describe(world, content, key);
            bool add = !account.Likes.Contains(key);
            if (add)
            {
                account.Likes.Add(key);
            }
            else
            {
                account.Likes.Remove(key);
            }

            MiTuboVideo? video = PersonVideo(world, key, out Character? person);
            if (video != null && person != null)
            {
                video.Likes = Math.Max(0, video.Likes + (add ? 1 : -1));
                RelationshipRules.Edit(world, person, player).Affection += add ? 1 : -1;
            }
        }

        /// <summary>Se suscribe o se desuscribe de un canal. A alguien de tu gente le sube (o baja) el cariño.</summary>
        public static void ToggleSubscribe(World world, ContentDatabase content, Character player, string channelKey)
        {
            MiTuboAccount account = RequireAccount(world, player);
            Character? person = null;
            if (channelKey.StartsWith("p:", StringComparison.Ordinal))
            {
                if (!int.TryParse(channelKey.Substring(2), out int personId) || !world.TryGetCharacter(personId, out person) || person.MiTuboChannel == null)
                {
                    throw new InvalidOperationException($"No hay canal '{channelKey}'.");
                }
            }
            else if (!channelKey.StartsWith("c:", StringComparison.Ordinal) || content.MiTuboChannel(channelKey.Substring(2)) == null)
            {
                throw new InvalidOperationException($"No hay canal '{channelKey}'.");
            }

            bool add = !account.Subscriptions.Contains(channelKey);
            if (add)
            {
                account.Subscriptions.Add(channelKey);
            }
            else
            {
                account.Subscriptions.Remove(channelKey);
            }

            if (person != null)
            {
                person.MiTuboChannel!.Subscribers = Math.Max(0, person.MiTuboChannel.Subscribers + (add ? 1 : -1));
                RelationshipRules.Edit(world, person, player).Affection += add ? 2 : -2;
            }
        }

        /// <summary>A quién de tu gente le puedes mandar un video por Mensajito (con cuenta, una vez por video).</summary>
        public static IReadOnlyList<Character> ShareTargets(World world, Character player, string key)
        {
            if (!HasAccount(world, player) || player.MiTubo?.Shared.Contains(key) == true || !player.Phone!.Has(ChatSystem.AppId))
            {
                return Array.Empty<Character>();
            }

            PersonVideo(world, key, out Character? creator);
            return ChatSystem.Contacts(world, player).Where(p => p.IsAlive && p.Id != creator?.Id).ToList();
        }

        /// <summary>
        /// Comparte el video con alguien por Mensajito: le llega el video y te contesta según lo que
        /// siente por ti (con ganas, seco, o te deja en visto). Si es de alguien de tu gente, suma
        /// una vista y te lo agradece en cariño.
        /// </summary>
        public static void Share(World world, ContentDatabase content, Character player, string key, int toId)
        {
            Describe(world, content, key);
            Character to = ShareTargets(world, player, key).FirstOrDefault(p => p.Id == toId)
                ?? throw new InvalidOperationException($"No le puedes compartir '{key}' a #{toId}.");
            (player.MiTubo ??= new MiTuboAccount()).Shared.Add(key);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            Chat chat = player.Chats.Open(to.Id);
            chat.Add(new ChatMessage(world.Date, ShareMessage, fromPlayer: true));
            Relationship feelings = RelationshipRules.Feelings(world, to, player);
            if (feelings.Resentment < IgnoreShareResentment)
            {
                chat.Add(new ChatMessage(world.Date, feelings.Affection >= WarmShareAffection ? ShareAnswerWarm : ShareAnswerDry, fromPlayer: false));
            }

            MiTuboVideo? video = PersonVideo(world, key, out Character? creator);
            if (video != null && creator != null)
            {
                video.Views++;
                RelationshipRules.Edit(world, creator, player).Affection += 2;
            }
        }

        /// <summary>Los montos con que puedes apoyar hoy (dinero de hoy, según tu país), o nada si no puedes pagar en la app.</summary>
        public static IReadOnlyList<decimal> SupportAmounts(World world, ContentDatabase content, Character player)
        {
            if (!HasAccount(world, player) || player.AgeInYears(world.Date) < PaymentAge || player.Residence == null)
            {
                return Array.Empty<decimal>();
            }

            MiTuboEconomyDefinition? economy = content.GetCountry(player.Residence.CountryId).Economy?.MiTubo;
            double index = world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            return economy == null
                ? (IReadOnlyList<decimal>)Array.Empty<decimal>()
                : economy.Supports.Select(a => Economy.PayrollCalculator.ToToday(a, index)).ToList();
        }

        /// <summary>
        /// Apoya con plata el video de alguien de tu gente (una vez por video): sale de tu saldo,
        /// al creador le llega el <see cref="CreatorShare"/> y lo siente.
        /// </summary>
        public static Refusal Support(World world, ContentDatabase content, Character player, string key, int amountIndex)
        {
            IReadOnlyList<decimal> amounts = SupportAmounts(world, content, player);
            MiTuboVideo? video = PersonVideo(world, key, out Character? creator);
            if (video == null || creator == null || amountIndex < 0 || amountIndex >= amounts.Count || player.MiTubo?.Supported.ContainsKey(key) == true)
            {
                throw new InvalidOperationException($"No se puede apoyar '{key}' con el monto {amountIndex}.");
            }

            decimal amount = amounts[amountIndex];
            if (player.Money < amount)
            {
                return Refusal.NoMoney;
            }

            (player.MiTubo ??= new MiTuboAccount()).Supported.Add(key, amount);
            player.Move(world.Date, SupportMovement, -amount, creator.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            creator.Move(world.Date, SupportReceivedMovement, Math.Round(amount * CreatorShare, MidpointRounding.AwayFromZero));
            Relationship feelings = RelationshipRules.Edit(world, creator, player);
            feelings.Affection += 4;
            feelings.Trust += 1;
            return Refusal.None;
        }

        /// <summary>
        /// Comenta un video (una vez por video), de una de las <see cref="Tones"/> formas. En el
        /// video de alguien de tu gente, lo que dices le llega: apoyarlo le sube el cariño; una broma
        /// le cae bien si te quiere harto y mal si no; un consejo lo agradece si confía en ti (o es
        /// muy amable) y le duele si no. Devuelve la clave de lo que te contesta (vacía en el video
        /// de un desconocido: no te contesta).
        /// </summary>
        public static string Comment(World world, ContentDatabase content, Character player, string key, string tone)
        {
            MiTuboAccount account = RequireAccount(world, player);
            Describe(world, content, key);
            if (!Tones.Contains(tone) || account.Comments.ContainsKey(key))
            {
                throw new InvalidOperationException($"No se puede comentar '{key}' así: '{tone}'.");
            }

            account.Comments.Add(key, tone);
            MiTuboVideo? video = PersonVideo(world, key, out Character? creator);
            if (video == null || creator == null)
            {
                return string.Empty;
            }

            video.Comments++;
            string reply = CommentReply(world, player, creator, tone, apply: true);
            account.Replies[key] = reply;
            return reply;
        }

        /// <summary>Lo que te contesta a tu comentario en su video según lo que siente por ti; con <paramref name="apply"/>, además le cambia lo que siente.</summary>
        public static string CommentReply(World world, Character player, Character creator, string tone, bool apply)
        {
            Relationship feelings = apply ? RelationshipRules.Edit(world, creator, player) : RelationshipRules.Feelings(world, creator, player);
            if (tone == ToneSupport)
            {
                if (apply)
                {
                    feelings.Affection += 3;
                }

                return "mitubo.comentar.apoyar.resp";
            }

            if (tone == ToneJoke)
            {
                bool laughs = feelings.Affection >= JokeAffection;
                if (apply)
                {
                    if (laughs)
                    {
                        feelings.Affection += 2;
                    }
                    else
                    {
                        feelings.Resentment += 3;
                    }
                }

                return laughs ? "mitubo.comentar.bromear.resp.bien" : "mitubo.comentar.bromear.resp.mal";
            }

            bool thanks = feelings.Trust >= AdviceTrust || creator.Personality.Agreeableness >= AdviceAgreeableness;
            if (apply)
            {
                if (thanks)
                {
                    feelings.Trust += 2;
                }
                else
                {
                    feelings.Resentment += 3;
                }
            }

            return thanks ? "mitubo.comentar.consejo.resp.bien" : "mitubo.comentar.consejo.resp.mal";
        }

        /// <summary>El jugador vio el aviso de que crear su canal viene con el paquete (no se vuelve a mostrar).</summary>
        public static void SeeLock(Character player)
        {
            if (!HasApp(player))
            {
                throw new InvalidOperationException("No tienes MiTubo.");
            }

            (player.MiTubo ??= new MiTuboAccount()).LockSeen = true;
        }

        /// <summary>El jugador abrió la app: los videos de su gente hasta hoy ya no son nuevos.</summary>
        public static void Open(World world, Character player)
        {
            if (HasApp(player))
            {
                (player.MiTubo ??= new MiTuboAccount()).LastOpenedWeek = world.Date.TotalWeeks;
            }
        }

        /// <summary>Cuántos videos nuevos de tu gente hay desde la última vez que abriste la app (el globo rojo del ícono).</summary>
        public static int NewVideos(World world, Character player)
        {
            if (!HasApp(player))
            {
                return 0;
            }

            int since = player.MiTubo?.LastOpenedWeek ?? -1;
            return People(world, player)
                .Where(p => p.MiTuboChannel != null)
                .Sum(p => p.MiTuboChannel!.Videos.Count(v => v.Date.TotalWeeks > since && world.Date.WeeksSince(v.Date) < FeedWeeks));
        }

        /// <summary>La categoría y los minutos de un video, o error si la clave no es de uno que exista.</summary>
        public static (string Category, int Minutes) Describe(World world, ContentDatabase content, string key)
        {
            MiTuboVideo? video = PersonVideo(world, key, out Character? person);
            if (video != null && person != null)
            {
                return (person.MiTuboChannel!.CategoryId, content.MiTuboPeopleVideo(video.TemplateId)?.Minutes ?? 1);
            }

            MiTuboVideoDefinition? stranger = StrangerVideo(content, key, out MiTuboChannelDefinition? channel);
            if (stranger != null && channel != null)
            {
                return (channel.Category, stranger.Minutes);
            }

            throw new InvalidOperationException($"No hay video '{key}'.");
        }

        private static MiTuboAccount RequireAccount(World world, Character player)
        {
            if (!HasAccount(world, player))
            {
                throw new InvalidOperationException($"Para eso necesitas cuenta en MiTubo (desde los {AccountAge} años).");
            }

            return player.MiTubo ??= new MiTuboAccount();
        }

        internal static IEnumerable<string> Careers(Character character)
        {
            if (character.Studies != null)
            {
                yield return character.Studies.CareerId;
            }

            foreach (string degree in character.Degrees)
            {
                yield return degree;
            }

            if (character.Job?.Position != null)
            {
                yield return character.Job.Position.AreaId;
            }
        }

        internal static int TraitOf(Personality personality, string trait) => trait switch
        {
            "apertura" => personality.Openness,
            "responsabilidad" => personality.Conscientiousness,
            "extraversion" => personality.Extraversion,
            "amabilidad" => personality.Agreeableness,
            _ => personality.Neuroticism,
        };
    }
}
