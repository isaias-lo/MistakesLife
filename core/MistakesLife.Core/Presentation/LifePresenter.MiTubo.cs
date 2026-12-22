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
    /// MiTubo, la app de videos (parte 1, gratis): la portada con los videos de tu gente y de
    /// desconocidos, un video abierto con sus comentarios y lo que puedes hacer en él, y lo que
    /// miras. Solo lee el núcleo y le pasa lo que haces (<see cref="MiTuboRules"/>).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El filtro de la portada que muestra todo.</summary>
        public const string MiTuboAll = "todo";

        /// <summary>El filtro de la portada que muestra solo los videos de tu gente.</summary>
        public const string MiTuboPeople = "gente";

        /// <summary>Cuántas categorías salen como filtro en la portada (las que más te interesan).</summary>
        public const int MiTuboChipCategories = 4;

        /// <summary>Cuántos comentarios de tu gente y de desconocidos se ven bajo un video.</summary>
        public const int MiTuboPeopleComments = 2;

        public const int MiTuboStrangerComments = 4;

        /// <summary>Hasta cuántas personas salen para compartirles un video.</summary>
        public const int MiTuboShareContacts = 6;

        /// <summary>
        /// La portada de MiTubo, filtrada por <see cref="MiTuboAll"/>, <see cref="MiTuboPeople"/> o
        /// el id de una categoría. Null si no tienes la app.
        /// </summary>
        public MiTuboView? MiTubo(string filter = MiTuboAll)
        {
            World world = Session.World;
            Character player = world.Player;
            if (!MiTuboRules.HasApp(player))
            {
                return null;
            }

            ContentDatabase content = Session.Content;
            MiTuboAccount? account = player.MiTubo;
            var chips = new List<MiTuboChipView>
            {
                new MiTuboChipView(MiTuboAll, T("ui.mitubo.chip.todo"), string.Empty, 0),
                new MiTuboChipView(MiTuboPeople, T("ui.mitubo.chip.gente"), string.Empty, 0),
            };
            chips.AddRange(content.MiTuboCategories
                .OrderByDescending(c => MiTuboRules.Interest(player, c))
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .Take(MiTuboChipCategories)
                .Select(c => new MiTuboChipView(c.Id, T(c.Id), c.Icon, 0)));

            bool onlyPeople = filter == MiTuboPeople;
            string? category = filter == MiTuboAll || onlyPeople ? null : filter;
            int since = account?.LastOpenedWeek ?? -1;
            var videos = new List<MiTuboCardView>();
            var people = new List<(Character Person, int Index, MiTuboVideo Video)>();
            foreach (Character person in MiTuboRules.People(world, player))
            {
                MiTuboChannel? channel = person.MiTuboChannel;
                if (channel == null || (category != null && channel.CategoryId != category))
                {
                    continue;
                }

                for (int i = 0; i < channel.Videos.Count; i++)
                {
                    if (world.Date.WeeksSince(channel.Videos[i].Date) < MiTuboRules.FeedWeeks)
                    {
                        people.Add((person, i, channel.Videos[i]));
                    }
                }
            }

            foreach ((Character person, int index, MiTuboVideo video) in people
                .OrderByDescending(p => p.Video.Date.TotalWeeks).ThenBy(p => p.Person.Id).ThenByDescending(p => p.Index)
                .Take(onlyPeople ? MiTuboRules.FeedPeopleVideos * 2 : MiTuboRules.FeedPeopleVideos))
            {
                videos.Add(PersonCard(player, person, index, video, video.Date.TotalWeeks > since));
            }

            var shorts = new List<MiTuboCardView>();
            if (!onlyPeople)
            {
                int month = FreeTimeRules.MonthKey(world.Date);
                var strangers = content.MiTuboChannels
                    .Where(c => category == null || c.Category == category)
                    .SelectMany(c => c.Videos.Select(v => (Channel: c, Video: v)))
                    .Select(x => (x.Channel, x.Video, Score: Interest(player, content, x.Channel.Category) * (0.25 + MiTuboRules.Stable(month.ToString(CultureInfo.InvariantCulture) + ":" + x.Video.Id))))
                    .OrderByDescending(x => x.Score).ThenBy(x => x.Video.Id, StringComparer.Ordinal)
                    .ToList();
                videos.AddRange(strangers.Where(x => !x.Video.IsShort).Take(MiTuboRules.FeedStrangerVideos).Select(x => StrangerCard(x.Channel, x.Video, month)));
                shorts.AddRange(strangers.Where(x => x.Video.IsShort).Take(MiTuboRules.FeedShorts).Select(x => StrangerCard(x.Channel, x.Video, month)));
            }

            int minutes = account != null && account.WatchMonthKey == FreeTimeRules.MonthKey(world.Date) ? account.WatchMinutes : 0;
            var watched = account?.Watched ?? new Dictionary<string, int>();
            int total = watched.Values.Sum();
            List<MiTuboChipView> most = watched
                .OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal)
                .Take(3)
                .Select(p => new MiTuboChipView(p.Key, T(p.Key), content.MiTuboCategory(p.Key)?.Icon ?? string.Empty, total == 0 ? 0 : (int)Math.Round(100.0 * p.Value / total)))
                .ToList();

            bool hasAccount = MiTuboRules.HasAccount(world, player);
            return new MiTuboView(
                chips,
                videos,
                shorts,
                MiTuboRules.NewVideos(world, player),
                Text("ui.mitubo.horas_mes", MercadoNumber(minutes / 60m, 1)),
                account?.Subscriptions.Count ?? 0,
                account?.Subscriptions.Count(k => k.StartsWith("p:", StringComparison.Ordinal)) ?? 0,
                most,
                hasAccount && account?.LockSeen != true,
                hasAccount,
                Member(player, string.Empty, isPlayer: true),
                FullName(player));
        }

        /// <summary>Un video abierto: el video, su canal, lo que puedes hacer en él y sus comentarios. Null si la clave no es de un video.</summary>
        public MiTuboWatchView? MiTuboWatch(string key)
        {
            World world = Session.World;
            Character player = world.Player;
            ContentDatabase content = Session.Content;
            if (!MiTuboRules.HasApp(player))
            {
                return null;
            }

            MiTuboAccount? account = player.MiTubo;
            bool hasAccount = MiTuboRules.HasAccount(world, player);
            int month = FreeTimeRules.MonthKey(world.Date);
            MiTuboCardView card;
            int subscribers;
            int likes;
            int commentCount;
            string category;
            Character? creator = null;
            MiTuboVideo? personVideo = MiTuboRules.PersonVideo(world, key, out Character? person);
            if (personVideo != null && person != null)
            {
                creator = person;
                MiTuboRules.TryParseVideo(key, out _, out int index, out _);
                card = PersonCard(player, person, index, personVideo, false);
                subscribers = person.MiTuboChannel!.Subscribers;
                likes = personVideo.Likes;
                commentCount = personVideo.Comments;
                category = person.MiTuboChannel.CategoryId;
            }
            else
            {
                MiTuboVideoDefinition? video = MiTuboRules.StrangerVideo(content, key, out MiTuboChannelDefinition? channel);
                if (video == null || channel == null)
                {
                    return null;
                }

                card = StrangerCard(channel, video, month);
                subscribers = channel.Subscribers;
                likes = (int)(video.Views * (MiTuboRules.MinLikeRate + (MiTuboRules.Stable("l:" + key) * (MiTuboRules.MaxLikeRate - MiTuboRules.MinLikeRate))));
                commentCount = (int)(video.Views * (MiTuboRules.MinCommentRate + (MiTuboRules.Stable("n:" + key) * (MiTuboRules.MaxCommentRate - MiTuboRules.MinCommentRate))));
                category = channel.Category;
            }

            bool liked = account?.Likes.Contains(key) == true;
            if (liked && creator == null)
            {
                likes++;
            }

            string toneKind = creator != null ? "mitubo.comentar." : "mitubo.comentar.desconocido.";
            string toneSuffix = creator != null ? ".texto" : string.Empty;
            bool canComment = hasAccount && account?.Comments.ContainsKey(key) != true;
            List<string> tones = canComment ? MiTuboRules.Tones.Select(t => T(toneKind + t + toneSuffix)).ToList() : new List<string>();

            List<MiTuboContactView> shareTo = MiTuboRules.ShareTargets(world, player, key)
                .OrderByDescending(p => RelationshipRules.Feelings(world, player, p).Affection).ThenBy(p => p.Id)
                .Take(MiTuboShareContacts)
                .Select(p => new MiTuboContactView(p.Id, ContactName(player, p), PersonFigure(p.Id)))
                .ToList();

            List<string> amounts = creator != null && account?.Supported.ContainsKey(key) != true
                ? MiTuboRules.SupportAmounts(world, content, player).Select(MoneyText).ToList()
                : new List<string>();
            string supported = account != null && account.Supported.TryGetValue(key, out decimal given) ? MoneyText(given) : string.Empty;

            List<MiTuboCommentView> comments = MiTuboComments(player, key, creator, category, commentCount, account);
            int shownOthers = comments.Count(c => !c.IsYours);
            int othersTotal = Math.Max(0, commentCount - (account?.Comments.ContainsKey(key) == true && creator != null ? 1 : 0));

            string lockReason = hasAccount ? string.Empty : Text("ui.mitubo.sin_cuenta", MiTuboRules.AccountAge);
            return new MiTuboWatchView(
                card,
                SubscribersText(subscribers),
                likes,
                commentCount + (creator == null && account?.Comments.ContainsKey(key) == true ? 1 : 0),
                liked,
                account?.Subscriptions.Contains(card.ChannelKey) == true,
                hasAccount,
                canComment,
                tones,
                canComment ? MiTuboRules.Tones.Select(t => T("ui.mitubo.tono." + t)).ToList() : new List<string>(),
                shareTo,
                account?.Shared.Contains(key) == true,
                amounts,
                supported,
                comments,
                Math.Max(0, othersTotal - shownOthers),
                lockReason);
        }

        /// <summary>Abriste la app (los videos de tu gente ya no son nuevos).</summary>
        public void OpenMiTubo() => Session.OpenMiTubo();

        /// <summary>Abres un video (cuenta lo que ves este mes).</summary>
        public void WatchMiTubo(string key) => Session.WatchMiTubo(key);

        /// <summary>Me gusta, o lo quitas.</summary>
        public void LikeMiTubo(string key) => Session.LikeMiTubo(key);

        /// <summary>Te suscribes al canal, o te desuscribes.</summary>
        public void SubscribeMiTubo(string channelKey) => Session.SubscribeMiTubo(channelKey);

        /// <summary>Comentas el video con la forma número <paramref name="toneIndex"/> de <see cref="MiTuboWatchView.Tones"/>.</summary>
        public void CommentMiTubo(string key, int toneIndex) => Session.CommentMiTubo(key, MiTuboRules.Tones[toneIndex]);

        /// <summary>Le mandas el video por Mensajito a esa persona.</summary>
        public void ShareMiTubo(string key, int toId) => Session.ShareMiTubo(key, toId);

        /// <summary>Apoyas con el monto número <paramref name="amountIndex"/>. False si no te alcanza.</summary>
        public bool SupportMiTubo(string key, int amountIndex) => Session.SupportMiTubo(key, amountIndex) == MiTuboRules.Refusal.None;

        /// <summary>Viste el aviso de que tu canal viene con el paquete Creador de contenido.</summary>
        public void SeeMiTuboLock() => Session.SeeMiTuboLock();

        private double Interest(Character player, ContentDatabase content, string categoryId)
        {
            MiTuboCategoryDefinition? category = content.MiTuboCategory(categoryId);
            return category == null ? 1 : MiTuboRules.Interest(player, category);
        }

        private MiTuboCardView PersonCard(Character player, Character person, int index, MiTuboVideo video, bool isNew)
        {
            ContentDatabase content = Session.Content;
            string categoryId = person.MiTuboChannel!.CategoryId;
            string key = MiTuboRules.PersonVideoKey(person.Id, index);
            int minutes = content.MiTuboPeopleVideo(video.TemplateId)?.Minutes ?? 1;
            return new MiTuboCardView(
                key,
                T(video.TemplateId),
                MiTuboChannelName(person),
                MiTuboRules.PersonChannelKey(person.Id),
                categoryId,
                content.MiTuboCategory(categoryId)?.Icon ?? string.Empty,
                ViewsText(video.Views),
                WhenLabel(Session.World.Date.WeeksSince(video.Date)),
                LengthText(key, minutes, false),
                false,
                PersonFigure(person.Id),
                ContactRelation(player, person),
                isNew);
        }

        private MiTuboCardView StrangerCard(MiTuboChannelDefinition channel, MiTuboVideoDefinition video, int month)
        {
            string key = MiTuboRules.StrangerVideoKey(video.Id);
            int weeks = 1 + (int)(MiTuboRules.Stable("w:" + month.ToString(CultureInfo.InvariantCulture) + ":" + video.Id) * 12);
            return new MiTuboCardView(
                key,
                T(video.Id),
                T(channel.Id),
                MiTuboRules.StrangerChannelKey(channel.Id),
                channel.Category,
                Session.Content.MiTuboCategory(channel.Category)?.Icon ?? string.Empty,
                ViewsText(video.Views),
                WhenLabel(weeks),
                LengthText(key, video.Minutes, video.IsShort),
                video.IsShort,
                StrangerFigure(channel.Id),
                string.Empty,
                false);
        }

        /// <summary>
        /// Quien sale en los videos de un canal de desconocidos: una persona de tu país, siempre la
        /// misma para el canal (su cara la arma <see cref="FaceRules.Stranger"/>), para su miniatura.
        /// </summary>
        private HomeMemberView? StrangerFigure(string channelId)
        {
            World world = Session.World;
            if (world.Player.Residence == null)
            {
                return null;
            }

            bool female = MiTuboRules.Stable("sexo:" + channelId) < 0.5;
            int age = 22 + (int)(MiTuboRules.Stable("edad:" + channelId) * 22);
            int id = -1 - (int)(Randomness.GameRandom.StableHash("mitubo:" + channelId) % 1000000000UL);
            return new HomeMemberView(id, T(channelId), string.Empty, age, StageOf(age), female, false)
            {
                Face = FaceRules.Stranger(world, Session.Content, world.Player.Residence.CountryId, "mitubo." + channelId, female ? Gender.Female : Gender.Male),
            };
        }

        /// <summary>El nombre del canal de alguien de tu gente: "La cocina de Pía".</summary>
        private string MiTuboChannelName(Character person)
        {
            string categoryId = person.MiTuboChannel!.CategoryId;
            string suffix = categoryId.Substring(categoryId.LastIndexOf('.') + 1);
            return Text("mitubo.nombre_canal." + suffix, person.FirstName);
        }

        /// <summary>
        /// Los comentarios de un video: el tuyo primero (con lo que te contestó), luego hasta
        /// <see cref="MiTuboPeopleComments"/> de tu gente que quiere al creador y hasta
        /// <see cref="MiTuboStrangerComments"/> de desconocidos (a veces uno feo). Salen siempre iguales.
        /// </summary>
        private List<MiTuboCommentView> MiTuboComments(Character player, string key, Character? creator, string category, int commentCount, MiTuboAccount? account)
        {
            World world = Session.World;
            ContentDatabase content = Session.Content;
            var comments = new List<MiTuboCommentView>();
            if (account != null && account.Comments.TryGetValue(key, out string? tone))
            {
                string text = creator != null ? T("mitubo.comentar." + tone + ".texto") : T("mitubo.comentar.desconocido." + tone);
                string reply = account.Replies.TryGetValue(key, out string? replyKey) ? T(replyKey) : string.Empty;
                comments.Add(new MiTuboCommentView(T("ui.mitubo.tu_comentario"), PersonFigure(player.Id), string.Empty, text, string.Empty, 0, true, false, reply));
            }

            // En el video de tu gente, tu comentario ya está contado: los demás son los que quedan.
            int budget = comments.Count > 0 && creator != null ? commentCount - 1 : commentCount;
            List<MiTuboCommentDefinition> generic = content.MiTuboComments.Where(c => c.Category == null && !c.IsSpam).ToList();
            if (creator != null && generic.Count > 0)
            {
                foreach (Character friend in MiTuboRules.People(world, player)
                    .Where(p => p.Id != creator.Id && p.IsAlive && p.AgeInYears(world.Date) >= MiTuboRules.AccountAge
                        && RelationshipRules.Feelings(world, p, creator).Affection >= MiTuboRules.WarmShareAffection)
                    .OrderBy(p => MiTuboRules.Stable(key + ":" + p.Id.ToString(CultureInfo.InvariantCulture)))
                    .Take(Math.Min(MiTuboPeopleComments, budget)))
                {
                    MiTuboCommentDefinition said = generic[(int)(MiTuboRules.Stable("t:" + key + ":" + friend.Id.ToString(CultureInfo.InvariantCulture)) * generic.Count)];
                    comments.Add(new MiTuboCommentView(ContactName(player, friend), PersonFigure(friend.Id), ContactRelation(player, friend), T(said.Id), string.Empty,
                        (int)(MiTuboRules.Stable("cl:" + key + friend.Id.ToString(CultureInfo.InvariantCulture)) * 4), false, false, string.Empty));
                    budget--;
                }
            }

            List<MiTuboCommentDefinition> strangers = content.MiTuboComments.Where(c => c.Category == category).ToList();
            if (strangers.Count == 0)
            {
                return comments;
            }

            NamePool? names = player.Residence == null ? null : content.GetCountry(player.Residence.CountryId).Names;
            var used = new HashSet<string>();
            for (int i = 0; i < Math.Min(MiTuboStrangerComments, budget); i++)
            {
                string seed = key + ":" + i.ToString(CultureInfo.InvariantCulture);
                MiTuboCommentDefinition said = strangers[(int)(MiTuboRules.Stable("d:" + seed) * strangers.Count)];
                if (!used.Add(said.Id))
                {
                    continue;
                }

                int likes = said.IsRude ? 0 : (int)(MiTuboRules.Stable("dl:" + seed) * Math.Max(3, commentCount / 4.0));
                comments.Add(new MiTuboCommentView(Handle(names, seed), null, string.Empty, T(said.Id), WhenLabel(1 + (int)(MiTuboRules.Stable("dw:" + seed) * 8)),
                    likes, false, said.IsRude, string.Empty));
            }

            return comments;
        }

        /// <summary>El nombre de usuario de un desconocido: un nombre común de tu país con números, como en las apps.</summary>
        private static string Handle(NamePool? names, string seed)
        {
            List<string> pool = names == null ? new List<string>() : names.Female.Concat(names.Male).ToList();
            string name = pool.Count == 0 ? "user" : pool[(int)(MiTuboRules.Stable("h:" + seed) * pool.Count)];
            int digits = 1 + (int)(MiTuboRules.Stable("hn:" + seed) * 98);
            return "@" + name.ToLowerInvariant().Replace(" ", "_") + digits.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>"1.284 vistas", "340 mil vistas", "1,2 M de vistas".</summary>
        private string ViewsText(int views) => views == 1 ? T("ui.mitubo.vistas.una") : Text(BigKey("ui.mitubo.vistas", views), BigNumber(views));

        /// <summary>"38 suscriptores", "220 mil suscriptores".</summary>
        private string SubscribersText(int subscribers) =>
            subscribers == 1 ? T("ui.mitubo.suscriptores.uno") : Text(BigKey("ui.mitubo.suscriptores", subscribers), BigNumber(subscribers));

        private static string BigKey(string key, int number) => number >= 1_000_000 ? key + ".millones" : number >= 10_000 ? key + ".miles" : key;

        private string BigNumber(int number) =>
            number >= 1_000_000 ? MercadoNumber(number / 1_000_000m, number >= 10_000_000 ? 0 : 1)
            : number >= 10_000 ? MercadoNumber(Math.Floor(number / 1000m), 0)
            : MercadoNumber(number, 0);

        /// <summary>El largo del video como en la app: "12:07"; un corto, "0:48".</summary>
        private static string LengthText(string key, int minutes, bool isShort)
        {
            if (isShort)
            {
                return "0:" + (15 + (int)(MiTuboRules.Stable("s:" + key) * 44)).ToString("00", CultureInfo.InvariantCulture);
            }

            int seconds = (int)(MiTuboRules.Stable("s:" + key) * 60);
            return Math.Max(0, minutes - 1).ToString(CultureInfo.InvariantCulture) + ":" + seconds.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
