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
    /// MiTubo parte 3, "después de subir" (boceto v3 aprobado por Isaias el 11-12-2026): lo que pasa
    /// con tus videos cuando ya están arriba. Tu gente los ve, los comenta y los comparte en el
    /// grupo de la familia (y te escribe por Mensajito); tu jefe o jefa también los puede ver;
    /// llegan desconocidos que comentan (a veces feo, a veces propaganda, y el troll vuelve si no lo
    /// bloqueas); un canal más grande te puede comentar; y las metas de vistas llegan como aviso.
    /// El jugador modera (corazón, fijar, responder, borrar, bloquear), comparte su video si nadie
    /// lo vio y puede cambiar la miniatura una vez. También arma las estadísticas fáciles de leer
    /// (curva de cuánta gente se queda, de dónde llegaron, edades). Todo lo que no tiene fuente es
    /// estimación del juego, y sale siempre igual para la misma vida.
    /// </summary>
    public static class MiTuboAfterRules
    {
        public const string KindPeople = "gente";
        public const string KindFan = "desconocido";
        public const string KindRude = "feo";
        public const string KindSpam = "spam";
        public const string KindCreator = "canal";

        public const string NewsShared = "compartio";
        public const string NewsCommented = "comento";
        public const string NewsGoal = "meta";
        public const string NewsBoss = "jefe";
        public const string NewsCreator = "canal";

        public const string ToneThanks = "gracias";
        public const string ToneJoke = "bromear";
        public const string ToneMore = "contar";
        public const string ToneCalm = "calma";
        public const string ToneBack = "devolver";

        /// <summary>Cómo se le puede responder a un comentario amable (los tres primeros) o a uno feo (los dos últimos).</summary>
        public static readonly IReadOnlyList<string> ReplyTones = new[] { ToneThanks, ToneJoke, ToneMore, ToneCalm, ToneBack };

        /// <summary>Las metas de vistas que avisan la primera vez que un video tuyo llega (guardadas en <see cref="MiTuboStudio.Found"/> como <c>meta.&lt;vistas&gt;</c>).</summary>
        public static readonly IReadOnlyList<int> Goals = new[] { 100, 1000, 10_000, 100_000, 1_000_000 };

        /// <summary>Las claves de lo que escribe un canal más grande en tu video.</summary>
        public static readonly IReadOnlyList<string> CreatorTexts = new[] { "mitubo.tu_video.canal.1", "mitubo.tu_video.canal.2", "mitubo.tu_video.canal.3" };

        /// <summary>Lo que te escribe por Mensajito quien compartió tu video en el grupo de la familia.</summary>
        public const string SharedChat = "mitubo.tu_video.compartio.chat";

        /// <summary>Lo que te escribe tu jefe o jefa cuando vio tu video.</summary>
        public const string BossChat = "mitubo.tu_video.jefe.chat";

        /// <summary>Lo que le mandas a alguien cuando compartes tu propio video.</summary>
        public const string ShareOwnChat = "mitubo.tu_video.compartir";

        /// <summary>Cuántos comentarios de desconocidos se guardan por video (los que se ven; el resto solo suma al número).</summary>
        public const int MaxStrangers = 6;

        /// <summary>Cariño mínimo para que alguien de tu gente vea tu video (el mismo que para contestar con ganas).</summary>
        public const int WatchAffection = MiTuboRules.WarmShareAffection;

        /// <summary>Cariño mínimo para que alguien de tu familia lo comparta en el grupo.</summary>
        public const int ShareAffection = 60;

        /// <summary>Si borras el comentario de alguien de tu gente, se da cuenta: le baja el cariño.</summary>
        public const int DeletedAffection = 3;

        // Estimaciones del juego (sin fuente): de cada 100 comentarios de desconocidos, 18 son feos
        // y 10 propaganda; el troll vuelve 3 de cada 10 veces si no lo bloqueaste.
        private const double RudeChance = 0.18;
        private const double SpamChance = 0.10;
        private const double TrollReturns = 0.3;
        private const double CommentPerView = 0.005;
        private const double FamilyShareChance = 0.35;
        private const double BossChance = 0.2;
        private const double CreatorChance = 0.12;
        private const int CreatorViews = 1000;

        /// <summary>Los tramos de edad de "Quiénes lo ven".</summary>
        public static readonly IReadOnlyList<int> AgeFrom = new[] { 13, 18, 25, 35, 45 };

        /// <summary>
        /// Cada semana que un video tuyo junta vistas (lo llama <see cref="MiTuboStudioRules.Grow"/>):
        /// la primera semana lo ve tu gente; después llegan desconocidos, metas y otros canales.
        /// </summary>
        internal static void Week(World world, ContentDatabase content, Character player, MiTuboStudio studio, MiTuboOwnVideo video, int weeks)
        {
            string key = Key(player, studio, video);
            if (weeks == 0)
            {
                People(world, content, player, video, key);
            }

            Strangers(world, content, studio, video, key);
            GoalNews(world, studio, video);
            Creator(world, content, video, key);
            video.Comments = video.CommentsOpen ? Math.Max(video.Comments, video.Thread.Count(c => !c.Deleted)) : 0;
        }

        private static string Key(Character player, MiTuboStudio studio, MiTuboOwnVideo video) =>
            $"after:{player.Id}:{IndexOf(studio, video)}:{video.Date.TotalWeeks}";

        private static int IndexOf(MiTuboStudio studio, MiTuboOwnVideo video)
        {
            for (int i = 0; i < studio.Videos.Count; i++)
            {
                if (ReferenceEquals(studio.Videos[i], video))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Tu gente que te quiere lo ve (más probable cuanto más te quiere) y, si los comentarios
        /// están abiertos, la mitad comenta. Quien más te quiere en tu familia a veces lo comparte en
        /// el grupo de la familia (más vistas) y te escribe. Tu jefe o jefa, a veces, también lo ve.
        /// </summary>
        private static void People(World world, ContentDatabase content, Character player, MiTuboOwnVideo video, string key)
        {
            Character? boss = Work.WorkRules.Boss(world, player);
            List<MiTuboCommentDefinition> said = content.MiTuboComments.Where(c => c.Category == null && !c.IsSpam && !c.IsRude).ToList();
            var watched = new List<Character>();
            foreach (Character person in MiTuboRules.People(world, player).Where(p => p.IsAlive && p.Id != boss?.Id && p.AgeInYears(world.Date) >= MiTuboRules.AccountAge).OrderBy(p => p.Id))
            {
                int affection = RelationshipRules.Feelings(world, person, player).Affection;
                string seed = key + ":p" + person.Id;
                if (affection < WatchAffection || MiTuboRules.Stable(seed + ":ve") >= 0.35 + (affection / 250.0))
                {
                    continue;
                }

                watched.Add(person);
                if (video.CommentsOpen && said.Count > 0 && MiTuboRules.Stable(seed + ":co") < 0.5)
                {
                    MiTuboCommentDefinition text = said[(int)(MiTuboRules.Stable(seed + ":t") * said.Count)];
                    video.Thread.Add(new MiTuboComment(KindPeople, text.Id, world.Date) { AuthorId = person.Id, Likes = (int)(MiTuboRules.Stable(seed + ":l") * 4) });
                    video.News.Add(new MiTuboNews(NewsCommented, world.Date) { PersonId = person.Id });
                }
            }

            Character? sharer = watched
                .Where(p => RelationshipRules.IsFamily(world, player, p) && RelationshipRules.Feelings(world, p, player).Affection >= ShareAffection)
                .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection).ThenBy(p => p.Id)
                .FirstOrDefault();
            if (sharer != null && MiTuboRules.Stable(key + ":comparte") < FamilyShareChance)
            {
                video.TargetViews += 5 + (int)(MiTuboRules.Stable(key + ":grupo") * 16);
                video.News.Add(new MiTuboNews(NewsShared, world.Date) { PersonId = sharer.Id });
                Write(world, player, sharer, SharedChat);
            }

            if (boss != null && MiTuboRules.Stable(key + ":jefe") < BossChance)
            {
                video.News.Add(new MiTuboNews(NewsBoss, world.Date) { PersonId = boss.Id });
                Write(world, player, boss, BossChat);
            }
        }

        internal static void Write(World world, Character player, Character from, string textKey)
        {
            if (player.Phone?.Has(ChatSystem.AppId) != true)
            {
                return;
            }

            player.Chats ??= new ChatInbox(world.Journal.Count);
            player.Chats.Open(from.Id).Add(new ChatMessage(world.Date, textKey, fromPlayer: false));
        }

        /// <summary>
        /// Los desconocidos comentan a medida que llegan vistas (uno cada 200 vistas, hasta
        /// <see cref="MaxStrangers"/> guardados). Algunos son feos y otros propaganda; el último troll
        /// que no bloqueaste a veces vuelve.
        /// </summary>
        private static void Strangers(World world, ContentDatabase content, MiTuboStudio studio, MiTuboOwnVideo video, string key)
        {
            if (!video.CommentsOpen)
            {
                return;
            }

            int target = Math.Min(MaxStrangers, (int)(video.Views * CommentPerView));
            List<MiTuboCommentDefinition> fans = content.MiTuboComments.Where(c => c.Category == video.CategoryId && !c.IsRude).ToList();
            List<MiTuboCommentDefinition> rude = content.MiTuboComments.Where(c => c.Category == video.CategoryId && c.IsRude).ToList();
            List<MiTuboCommentDefinition> spam = content.MiTuboComments.Where(c => c.IsSpam).ToList();
            int count = video.Thread.Count(c => c.Kind == KindFan || c.Kind == KindRude || c.Kind == KindSpam);
            while (count < target)
            {
                string seed = key + ":s" + count;
                double roll = MiTuboRules.Stable(seed + ":k");
                string kind = roll < RudeChance && rude.Count > 0 ? KindRude
                    : roll < RudeChance + SpamChance && spam.Count > 0 ? KindSpam
                    : KindFan;
                List<MiTuboCommentDefinition> pool = kind == KindRude ? rude : kind == KindSpam ? spam : fans;
                count++;
                if (pool.Count == 0)
                {
                    continue;
                }

                // El nombre de usuario sale de un hash: lo que cambia va al medio para que dos desconocidos no se llamen igual.
                string author = seed + ":autor";
                if (kind == KindRude && MiTuboRules.Stable(seed + ":vuelve") < TrollReturns)
                {
                    MiTuboComment? troll = studio.Videos.SelectMany(v => v.Thread).LastOrDefault(c => c.Kind == KindRude && !c.Blocked);
                    author = troll?.Seed ?? author;
                }

                if (studio.Blocked.Contains(author))
                {
                    continue;
                }

                // Un mismo texto no se repite en el video mientras queden otros.
                List<MiTuboCommentDefinition> fresh = pool.Where(c => video.Thread.All(t => t.TextKey != c.Id)).ToList();
                List<MiTuboCommentDefinition> choices = fresh.Count > 0 ? fresh : pool;
                MiTuboCommentDefinition text = choices[(int)(MiTuboRules.Stable(seed + ":t") * choices.Count)];
                int likes = kind == KindFan ? (int)(MiTuboRules.Stable(seed + ":l") * Math.Max(3, video.Views / 200.0)) : 0;
                video.Thread.Add(new MiTuboComment(kind, text.Id, world.Date) { Seed = author, Likes = likes });
            }
        }

        /// <summary>La primera vez que un video tuyo llega a 100, 1.000, 10.000... vistas, avisa.</summary>
        private static void GoalNews(World world, MiTuboStudio studio, MiTuboOwnVideo video)
        {
            foreach (int goal in Goals)
            {
                if (video.Views >= goal && studio.Found.Add("meta." + goal.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                {
                    video.News.Add(new MiTuboNews(NewsGoal, world.Date) { Number = goal });
                }
            }
        }

        /// <summary>Con mil vistas, a veces un canal más grande de la misma categoría te comenta (una vez por video).</summary>
        private static void Creator(World world, ContentDatabase content, MiTuboOwnVideo video, string key)
        {
            if (!video.CommentsOpen || video.Views < CreatorViews || video.Thread.Any(c => c.Kind == KindCreator)
                || MiTuboRules.Stable(key + ":canal") >= CreatorChance)
            {
                return;
            }

            List<MiTuboChannelDefinition> channels = content.MiTuboChannels.Where(c => c.Category == video.CategoryId).ToList();
            if (channels.Count == 0)
            {
                return;
            }

            MiTuboChannelDefinition channel = channels[(int)(MiTuboRules.Stable(key + ":cual") * channels.Count)];
            string text = CreatorTexts[(int)(MiTuboRules.Stable(key + ":ct") * CreatorTexts.Count)];
            video.Thread.Add(new MiTuboComment(KindCreator, text, world.Date) { ChannelId = channel.Id, Likes = 20 + (int)(MiTuboRules.Stable(key + ":cl") * 80) });
            video.News.Add(new MiTuboNews(NewsCreator, world.Date) { ChannelId = channel.Id });
        }

        /// <summary>Tu video número <paramref name="index"/> o error.</summary>
        public static MiTuboOwnVideo Video(Character player, int index)
        {
            MiTuboStudio studio = MiTuboStudioRules.Studio(player) ?? throw new InvalidOperationException("No tienes canal.");
            return index >= 0 && index < studio.Videos.Count ? studio.Videos[index] : throw new InvalidOperationException($"No tienes el video {index}.");
        }

        private static MiTuboComment Comment(Character player, int index, int comment)
        {
            MiTuboOwnVideo video = Video(player, index);
            return comment >= 0 && comment < video.Thread.Count ? video.Thread[comment] : throw new InvalidOperationException($"El video {index} no tiene el comentario {comment}.");
        }

        /// <summary>Si el comentario está por revisar: feo o propaganda que todavía no borraste ni respondiste.</summary>
        public static bool ToReview(MiTuboComment comment) =>
            !comment.Deleted && comment.Reply == null && (comment.Kind == KindRude || comment.Kind == KindSpam);

        /// <summary>Cómo le puedes responder: a uno feo, con calma o devolviéndole; a la propaganda, nada; al resto, agradecer, bromear o contar más.</summary>
        public static IReadOnlyList<string> Tones(MiTuboComment comment) =>
            comment.Deleted || comment.Reply != null || comment.Kind == KindSpam ? Array.Empty<string>()
            : comment.Kind == KindRude ? new[] { ToneCalm, ToneBack }
            : new[] { ToneThanks, ToneJoke, ToneMore };

        /// <summary>Corazón (o quitarlo). La primera vez que se lo das a alguien de tu gente, le sube el cariño.</summary>
        public static void Heart(World world, Character player, int index, int comment)
        {
            MiTuboComment target = Comment(player, index, comment);
            if (target.Deleted)
            {
                return;
            }

            target.Hearted = !target.Hearted;
            if (target.Hearted && target.AuthorId is int id && world.TryGetCharacter(id, out Character? author))
            {
                RelationshipRules.Edit(world, author, player).Affection += 1;
            }
        }

        /// <summary>Fija el comentario arriba (o lo suelta). Solo uno por video.</summary>
        public static void Pin(Character player, int index, int comment)
        {
            MiTuboOwnVideo video = Video(player, index);
            MiTuboComment target = Comment(player, index, comment);
            if (target.Deleted)
            {
                return;
            }

            bool pin = !target.Pinned;
            foreach (MiTuboComment other in video.Thread)
            {
                other.Pinned = false;
            }

            target.Pinned = pin;
        }

        /// <summary>
        /// Respondes (una vez). A tu gente: agradecer acerca, bromear acerca si te tiene confianza y
        /// si no le cae mal, contar más acerca y da confianza. A un desconocido amable: a veces se
        /// suscribe. A otro canal: te mira su gente (más suscriptores). A uno feo: con calma te
        /// ganas a los que leen (un suscriptor), devolviéndole se arma pelea (más vistas, pero se
        /// van suscriptores). Estimaciones del juego.
        /// </summary>
        public static void Reply(World world, ContentDatabase content, Character player, int index, int comment, string tone)
        {
            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            MiTuboOwnVideo video = Video(player, index);
            MiTuboComment target = Comment(player, index, comment);
            if (!Tones(target).Contains(tone))
            {
                throw new InvalidOperationException($"No se puede responder '{tone}' a ese comentario.");
            }

            target.Reply = tone;
            if (target.AuthorId is int id && world.TryGetCharacter(id, out Character? author))
            {
                Relationship feelings = RelationshipRules.Edit(world, author, player);
                if (tone == ToneJoke)
                {
                    feelings.Affection += feelings.Affection >= MiTuboRules.JokeAffection ? 2 : -2;
                }
                else
                {
                    feelings.Affection += 1;
                    feelings.Trust += tone == ToneMore ? 1 : 0;
                }

                return;
            }

            string seed = "reply:" + player.Id + ":" + index + ":" + comment;
            switch (target.Kind)
            {
                case KindCreator:
                    MiTuboChannelDefinition? channel = target.ChannelId == null ? null : content.MiTuboChannel(target.ChannelId);
                    Gain(studio, video, Math.Min(200, (int)((channel?.Subscribers ?? 0) * 0.0002)));
                    break;
                case KindRude when tone == ToneBack:
                    target.Likes += 2;
                    video.TargetViews += video.TargetViews / 10;
                    int lost = Math.Min(2, studio.Subscribers);
                    video.LostSubscribers += lost;
                    studio.Subscribers -= lost;
                    break;
                case KindRude:
                    Gain(studio, video, 1);
                    break;
                default:
                    target.Likes += 1;
                    if (tone != ToneJoke || MiTuboRules.Stable(seed) < 0.5)
                    {
                        Gain(studio, video, MiTuboRules.Stable(seed + ":sub") < 0.5 ? 1 : 0);
                    }

                    break;
            }
        }

        private static void Gain(MiTuboStudio studio, MiTuboOwnVideo video, int subscribers)
        {
            video.NewSubscribers += subscribers;
            studio.Subscribers += subscribers;
        }

        /// <summary>Lo borras. Si lo escribió alguien de tu gente, se da cuenta y le baja el cariño.</summary>
        public static void Delete(World world, Character player, int index, int comment)
        {
            MiTuboComment target = Comment(player, index, comment);
            if (target.Deleted)
            {
                return;
            }

            target.Deleted = true;
            target.Pinned = false;
            if (target.AuthorId is int id && world.TryGetCharacter(id, out Character? author))
            {
                RelationshipRules.Edit(world, author, player).Affection -= DeletedAffection;
            }
        }

        /// <summary>Bloqueas a un desconocido: se borran sus comentarios en todos tus videos y no vuelve a comentar.</summary>
        public static void Block(Character player, int index, int comment)
        {
            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            MiTuboComment target = Comment(player, index, comment);
            if (!CanBlock(target))
            {
                throw new InvalidOperationException("Solo se bloquea a un desconocido.");
            }

            studio.Blocked.Add(target.Seed);
            foreach (MiTuboComment same in studio.Videos.SelectMany(v => v.Thread).Where(c => c.Seed == target.Seed))
            {
                same.Blocked = true;
                same.Deleted = true;
                same.Pinned = false;
            }
        }

        /// <summary>Si se puede bloquear a quien lo escribió (un desconocido que no está bloqueado).</summary>
        public static bool CanBlock(MiTuboComment comment) =>
            !comment.Blocked && comment.AuthorId == null && comment.ChannelId == null && comment.Seed.Length > 0;

        /// <summary>A quién de tu gente le puedes mandar tu video por Mensajito (a cada uno una vez).</summary>
        public static IReadOnlyList<Character> ShareTargets(World world, Character player, int index)
        {
            MiTuboOwnVideo video = Video(player, index);
            if (player.Phone?.Has(ChatSystem.AppId) != true || world.Date.WeeksSince(video.Date) < 0)
            {
                return Array.Empty<Character>();
            }

            return ChatSystem.Contacts(world, player).Where(p => p.IsAlive && !video.SharedWith.Contains(p.Id)).ToList();
        }

        /// <summary>
        /// Mandas tu video por Mensajito: te contesta según lo que siente por ti (con ganas, seco o
        /// en visto). Si te quiere lo ve (una vista más) y, si los comentarios están abiertos, te
        /// deja un comentario.
        /// </summary>
        public static void Share(World world, ContentDatabase content, Character player, int index, int toId)
        {
            MiTuboOwnVideo video = Video(player, index);
            Character to = ShareTargets(world, player, index).FirstOrDefault(p => p.Id == toId)
                ?? throw new InvalidOperationException($"No le puedes mandar tu video a #{toId}.");
            video.SharedWith.Add(to.Id);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            Chat chat = player.Chats.Open(to.Id);
            chat.Add(new ChatMessage(world.Date, ShareOwnChat, fromPlayer: true));
            Relationship feelings = RelationshipRules.Feelings(world, to, player);
            if (feelings.Resentment < MiTuboRules.IgnoreShareResentment)
            {
                chat.Add(new ChatMessage(world.Date, feelings.Affection >= MiTuboRules.WarmShareAffection ? MiTuboRules.ShareAnswerWarm : MiTuboRules.ShareAnswerDry, fromPlayer: false));
            }

            if (feelings.Affection < WatchAffection)
            {
                return;
            }

            video.Views++;
            video.TargetViews++;
            List<MiTuboCommentDefinition> said = content.MiTuboComments.Where(c => c.Category == null && !c.IsSpam && !c.IsRude).ToList();
            if (video.CommentsOpen && said.Count > 0 && video.Thread.All(c => c.AuthorId != to.Id))
            {
                MiTuboCommentDefinition text = said[(int)(MiTuboRules.Stable("own:" + index + ":" + to.Id) * said.Count)];
                video.Thread.Add(new MiTuboComment(KindPeople, text.Id, world.Date) { AuthorId = to.Id });
                video.News.Add(new MiTuboNews(NewsCommented, world.Date) { PersonId = to.Id, Seen = true });
                video.Comments = Math.Max(video.Comments, video.Thread.Count(c => !c.Deleted));
            }
        }

        /// <summary>Si todavía le puedes cambiar la miniatura: una vez, mientras sigue juntando vistas.</summary>
        public static bool CanChangeThumbnail(World world, MiTuboOwnVideo video)
        {
            int weeks = world.Date.WeeksSince(video.Date);
            return !video.ThumbnailChanged && weeks >= 0 && weeks < MiTuboRules.GrowWeeks - 1;
        }

        /// <summary>
        /// Cambias la miniatura: las vistas que le faltan suben o bajan según cuánto atrae la nueva
        /// (lo ya visto queda), y cambia cuánta gente se queda.
        /// </summary>
        public static void ChangeThumbnail(World world, Character player, int index, int thumbnail, bool bigText)
        {
            MiTuboOwnVideo video = Video(player, index);
            if (!CanChangeThumbnail(world, video) || thumbnail < 0 || thumbnail >= MiTuboStudioRules.ThumbnailStyles)
            {
                throw new InvalidOperationException("Ya no se le puede cambiar la miniatura.");
            }

            double before = MiTuboStudioRules.Clicks(video);
            double keepBefore = MiTuboStudioRules.Keep(video);
            video.Thumbnail = thumbnail;
            video.BigText = bigText;
            video.ThumbnailChanged = true;
            double ratio = MiTuboStudioRules.Clicks(video) / before;
            video.TargetViews = video.Views + (int)Math.Round((video.TargetViews - video.Views) * ratio);
            video.ClickRate = Math.Round(video.ClickRate * ratio, 1);
            video.Retention = Math.Max(0.05, Math.Min(0.95, video.Retention * MiTuboStudioRules.Keep(video) / keepBefore));
        }

        /// <summary>Cuántos avisos de tus videos no has visto (suman al globo de MiTubo).</summary>
        public static int Unseen(Character player) =>
            MiTuboStudioRules.Studio(player)?.Videos.Sum(v => v.News.Count(n => !n.Seen)) ?? 0;

        /// <summary>Marca como vistos los avisos de un video (o de todos si es -1).</summary>
        public static void MarkSeen(Character player, int index)
        {
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            if (studio == null)
            {
                return;
            }

            for (int i = 0; i < studio.Videos.Count; i++)
            {
                if (index < 0 || i == index)
                {
                    foreach (MiTuboNews news in studio.Videos[i].News)
                    {
                        news.Seen = true;
                    }
                }
            }
        }

        /// <summary>
        /// La curva de cuánta gente sigue viendo, en once puntos del principio al final (1 = todos).
        /// Baja de a poco hasta lo que se queda; con un título clickbait, mucha gente se va al tiro.
        /// </summary>
        public static IReadOnlyList<double> Curve(MiTuboOwnVideo video)
        {
            var points = new double[11];
            double early = video.Title == 2 ? 0.18 : video.Title == 1 ? 0.08 : 0.03;
            for (int i = 0; i < points.Length; i++)
            {
                double x = i / 10.0;
                double value = video.Retention + ((1 - video.Retention) * Math.Pow(1 - x, 1.6));
                points[i] = i == 0 ? 1 : Math.Max(0.02, value - (early * Math.Min(1, x * 10)));
            }

            return points;
        }

        /// <summary>Dónde se fue más gente de una vez (el punto de la curva con la caída más grande).</summary>
        public static int BiggestDrop(IReadOnlyList<double> curve)
        {
            int at = 1;
            double drop = 0;
            for (int i = 1; i < curve.Count; i++)
            {
                if (curve[i - 1] - curve[i] > drop)
                {
                    drop = curve[i - 1] - curve[i];
                    at = i;
                }
            }

            return at;
        }

        /// <summary>
        /// De dónde llegaron, en porcentajes (Para ti, Búsqueda, Compartido, Tu canal): un corto llega
        /// más por Para ti; lo que se busca y un título honesto, por búsqueda; lo que compartió tu
        /// gente, por compartido; tus suscriptores, por tu canal. Estimación del juego.
        /// </summary>
        public static IReadOnlyList<int> Sources(ContentDatabase content, MiTuboStudio studio, MiTuboOwnVideo video)
        {
            int demand = content.MiTuboIdea(video.IdeaId)?.Demand ?? 3;
            int shared = video.News.Count(n => n.Kind == NewsShared) + video.SharedWith.Count;
            double[] weights =
            {
                video.Form == MiTuboStudioRules.FormShort ? 0.6 : 0.35,
                0.1 + (demand * 0.04) + (video.Title == 0 ? 0.1 : 0),
                Math.Min(0.4, 0.05 + (shared * 0.08)),
                0.05 + (Math.Min(1.0, studio.Subscribers / (double)Math.Max(1, video.Views)) * 0.4),
            };
            return Percents(weights);
        }

        /// <summary>
        /// Quiénes lo ven, en porcentajes por tramo de edad (<see cref="AgeFrom"/>): sobre todo gente
        /// de tu edad, y más adultos si lo compartió tu familia. Estimación del juego.
        /// </summary>
        public static IReadOnlyList<int> Ages(World world, Character player, MiTuboOwnVideo video)
        {
            int age = player.AgeInYears(world.Date);
            int mine = AgeFrom.Count(from => age >= from) - 1;
            var weights = new double[AgeFrom.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                int distance = Math.Abs(i - Math.Max(0, mine));
                weights[i] = distance == 0 ? 0.45 : distance == 1 ? 0.2 : 0.07;
            }

            if (video.News.Any(n => n.Kind == NewsShared))
            {
                weights[weights.Length - 1] += 0.1;
                weights[weights.Length - 2] += 0.08;
            }

            return Percents(weights);
        }

        /// <summary>
        /// Cuántas veces lo normal lleva este video: sus vistas contra la mitad de tus videos
        /// anteriores ya terminados, a la misma edad (en su primera semana se compara con un cuarto
        /// de lo normal, como las apps de videos). Null si es el primero o todavía no sale.
        /// </summary>
        public static double? VersusNormal(World world, MiTuboStudio studio, MiTuboOwnVideo video)
        {
            int weeks = world.Date.WeeksSince(video.Date);
            if (weeks < 0 || (weeks == 0 && video.Views == 0))
            {
                return null;
            }

            List<int> before = studio.Videos
                .Where(v => !ReferenceEquals(v, video) && v.Date.TotalWeeks < video.Date.TotalWeeks && world.Date.WeeksSince(v.Date) >= MiTuboRules.GrowWeeks)
                .Select(v => v.Views).OrderBy(v => v).ToList();
            if (before.Count == 0)
            {
                return null;
            }

            int middle = before.Count / 2;
            double median = before.Count % 2 == 1 ? before[middle] : (before[middle - 1] + before[middle]) / 2.0;
            median *= Math.Min(weeks + 1, MiTuboRules.GrowWeeks) / (double)MiTuboRules.GrowWeeks;
            return median <= 0 ? (double?)null : Math.Round(video.Views / median, 1);
        }

        private static IReadOnlyList<int> Percents(double[] weights)
        {
            double sum = weights.Sum();
            var result = weights.Select(w => (int)Math.Round(w / sum * 100)).ToArray();
            int fix = 100 - result.Sum();
            int biggest = Array.IndexOf(result, result.Max());
            result[biggest] += fix;
            return result;
        }
    }
}
