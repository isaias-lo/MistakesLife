using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// MiTubo parte 3, "después de subir" (boceto v3 aprobado por Isaias el 11-12-2026): la página
    /// de tu video con el contador, los avisos, los comentarios para moderar y las estadísticas.
    /// Las reglas viven en <see cref="MiTuboAfterRules"/>; aquí solo se arman los textos.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Con menos vistas que esto (y ya salido), el video "no lo vio nadie": se muestra qué hacer.</summary>
        public const int MiTuboNobodyViews = 10;

        /// <summary>Cuántos videos se comparan en "tus últimos videos".</summary>
        public const int MiTuboLastVideos = 10;

        /// <summary>Tu video número <paramref name="index"/> de tu canal, o null si no existe.</summary>
        public MiTuboVideoPageView? MiTuboOwnVideo(int index)
        {
            World world = Session.World;
            Character player = world.Player;
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            if (studio == null || index < 0 || index >= studio.Videos.Count)
            {
                return null;
            }

            MiTuboOwnVideo video = studio.Videos[index];
            int weeks = world.Date.WeeksSince(video.Date);
            var comments = new List<MiTuboOwnCommentView>();
            for (int i = 0; i < video.Thread.Count; i++)
            {
                if (!video.Thread[i].Deleted)
                {
                    comments.Add(OwnComment(world, player, video.Thread[i], i));
                }
            }

            // Lo fijado arriba; luego lo por revisar; luego el resto del más nuevo al más viejo.
            comments = comments
                .OrderByDescending(c => c.Pinned)
                .ThenByDescending(c => c.ToReview)
                .ThenByDescending(c => c.Index)
                .ToList();

            return new MiTuboVideoPageView
            {
                Index = index,
                Card = OwnCard(player, studio, video),
                Status = weeks < 0 ? Text("ui.mitubo.tu_video.sale", MonthLabel(video.Date))
                    : weeks == 0 ? T("ui.mitubo.tu_video.recien")
                    : weeks < MiTuboRules.GrowWeeks ? Text("ui.mitubo.tu_video.juntando", weeks + 1, MiTuboRules.GrowWeeks)
                    : T("ui.mitubo.tu_video.quieto"),
                ViewsBig = BigNumber(video.Views),
                Likes = video.Likes,
                Comments = video.Comments,
                Subscribers = "+" + BigNumber(video.NewSubscribers),
                News = video.News.AsEnumerable().Reverse().Select(n => NewsView(world, player, n)).ToList(),
                CommentList = comments,
                PeopleCount = comments.Count(c => c.Kind == MiTuboAfterRules.KindPeople),
                ReviewCount = comments.Count(c => c.ToReview),
                Closed = video.CommentsOpen ? string.Empty : T("ui.mitubo.tu_video.cerrados"),
                Nobody = weeks >= 0 && video.Views < MiTuboNobodyViews,
                ShareTo = MiTuboAfterRules.ShareTargets(world, player, index)
                    .Select(p => new MiTuboContactView(p.Id, ContactName(player, p), PersonFigure(p.Id)))
                    .ToList(),
                CanChangeThumbnail = MiTuboAfterRules.CanChangeThumbnail(world, video),
                Stats = Stats(world, player, studio, video),
            };
        }

        /// <summary>Abre tu video: sus avisos quedan vistos.</summary>
        public void SeeMiTuboOwnVideo(int index) => Session.SeeOwnMiTuboVideo(index);

        public void HeartMiTuboComment(int video, int comment) => Session.HeartMiTuboComment(video, comment);

        public void PinMiTuboComment(int video, int comment) => Session.PinMiTuboComment(video, comment);

        /// <summary>Lo que eligió en la carta de un comentario: un tono, <c>borrar</c> o <c>bloquear</c>.</summary>
        public void ModerateMiTuboComment(int video, int comment, string option)
        {
            switch (option)
            {
                case MiTuboDelete:
                    Session.DeleteMiTuboComment(video, comment);
                    break;
                case MiTuboBlock:
                    Session.BlockMiTuboComment(video, comment);
                    break;
                default:
                    Session.ReplyMiTuboComment(video, comment, option);
                    break;
            }
        }

        public void ShareOwnMiTubo(int video, int toId) => Session.ShareOwnMiTubo(video, toId);

        public void ChangeMiTuboThumbnail(int video, int thumbnail, bool bigText) => Session.ChangeMiTuboThumbnail(video, thumbnail, bigText);

        /// <summary>Opción de la carta de un comentario: borrarlo.</summary>
        public const string MiTuboDelete = "borrar";

        /// <summary>Opción de la carta de un comentario: bloquear a quien lo escribió.</summary>
        public const string MiTuboBlock = "bloquear";

        private MiTuboOwnCommentView OwnComment(World world, Character player, MiTuboComment comment, int index)
        {
            var view = new MiTuboOwnCommentView
            {
                Index = index,
                Kind = comment.Kind,
                Text = T(comment.TextKey),
                When = WhenLabel(Math.Max(0, world.Date.WeeksSince(comment.Date))),
                Likes = comment.Likes,
                Hearted = comment.Hearted,
                Pinned = comment.Pinned,
                Reply = comment.Reply == null ? string.Empty : T("mitubo.tu_respuesta." + comment.Reply),
                ToReview = MiTuboAfterRules.ToReview(comment),
            };

            if (comment.AuthorId is int id && world.TryGetCharacter(id, out Character? author))
            {
                view.Author = ContactName(player, author);
                view.Relation = ContactRelation(player, author);
                view.Figure = PersonFigure(author.Id);
            }
            else if (comment.ChannelId != null)
            {
                MiTuboChannelDefinition? channel = Session.Content.MiTuboChannel(comment.ChannelId);
                view.Author = T(comment.ChannelId);
                view.Relation = SubscribersText(channel?.Subscribers ?? 0);
                view.Icon = channel == null ? string.Empty : Session.Content.MiTuboCategory(channel.Category)?.Icon ?? string.Empty;
            }
            else
            {
                NamePool? names = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Names;
                view.Author = Handle(names, comment.Seed);
            }

            string who = comment.AuthorId != null ? "gente" : "otro";
            var options = MiTuboAfterRules.Tones(comment)
                .Select(t => new MiTuboReplyOptionView
                {
                    Id = t,
                    Icon = T("ui.mitubo.resp." + t + ".icono"),
                    Label = T("ui.mitubo.resp." + t),
                    Good = T("ui.mitubo.resp." + t + "." + who + ".bueno"),
                    Bad = T("ui.mitubo.resp." + t + "." + who + ".malo"),
                    Recommended = t == (comment.Kind == MiTuboAfterRules.KindRude ? MiTuboAfterRules.ToneCalm : MiTuboAfterRules.ToneThanks),
                })
                .ToList();
            if (view.ToReview || (comment.Reply == null && !comment.Deleted && comment.Kind == MiTuboAfterRules.KindFan))
            {
                options.Add(new MiTuboReplyOptionView
                {
                    Id = MiTuboDelete,
                    Icon = T("ui.mitubo.resp.borrar.icono"),
                    Label = T("ui.mitubo.resp.borrar"),
                    Good = T("ui.mitubo.resp.borrar.bueno"),
                    Bad = T("ui.mitubo.resp.borrar.malo"),
                    Recommended = comment.Kind == MiTuboAfterRules.KindSpam,
                });
            }

            if (view.ToReview && MiTuboAfterRules.CanBlock(comment))
            {
                options.Add(new MiTuboReplyOptionView
                {
                    Id = MiTuboBlock,
                    Icon = T("ui.mitubo.resp.bloquear.icono"),
                    Label = T("ui.mitubo.resp.bloquear"),
                    Good = T("ui.mitubo.resp.bloquear.bueno"),
                    Bad = T("ui.mitubo.resp.bloquear.malo"),
                });
            }

            view.Options = options;
            return view;
        }

        private MiTuboVideoNewsView NewsView(World world, Character player, MiTuboNews news)
        {
            Character? person = news.PersonId is int id && world.TryGetCharacter(id, out Character? found) ? found : null;
            string name = person == null ? string.Empty : ContactName(player, person);
            var view = new MiTuboVideoNewsView
            {
                Kind = news.Kind,
                Figure = person == null ? null : PersonFigure(person.Id),
                When = WhenLabel(Math.Max(0, world.Date.WeeksSince(news.Date))),
                IsGoal = news.Kind == MiTuboAfterRules.NewsGoal,
                IsHot = news.Kind == MiTuboAfterRules.NewsBoss,
                IsNew = !news.Seen,
            };

            switch (news.Kind)
            {
                case MiTuboAfterRules.NewsGoal:
                    view.Text = Text("ui.mitubo.aviso.meta", BigNumber(news.Number));
                    break;
                case MiTuboAfterRules.NewsCreator:
                    MiTuboChannelDefinition? channel = news.ChannelId == null ? null : Session.Content.MiTuboChannel(news.ChannelId);
                    view.Text = Text("ui.mitubo.aviso.canal", news.ChannelId == null ? string.Empty : T(news.ChannelId), BigNumber(channel?.Subscribers ?? 0));
                    view.Icon = channel == null ? string.Empty : Session.Content.MiTuboCategory(channel.Category)?.Icon ?? string.Empty;
                    break;
                default:
                    view.Text = Text("ui.mitubo.aviso." + news.Kind, name);
                    break;
            }

            return view;
        }

        private MiTuboStatsView Stats(World world, Character player, MiTuboStudio studio, MiTuboOwnVideo video)
        {
            ContentDatabase content = Session.Content;
            double? versus = MiTuboAfterRules.VersusNormal(world, studio, video);
            IReadOnlyList<double> curve = MiTuboAfterRules.Curve(video);
            int drop = MiTuboAfterRules.BiggestDrop(curve);
            IReadOnlyList<int> sources = MiTuboAfterRules.Sources(content, studio, video);
            IReadOnlyList<int> ages = MiTuboAfterRules.Ages(world, player, video);
            List<MiTuboOwnVideo> last = studio.Videos.Where(v => v.Date <= world.Date).Reverse().Take(MiTuboLastVideos).Reverse().ToList();
            int current = last.FindIndex(v => ReferenceEquals(v, video));
            int best = last.Count == 0 ? -1 : last.FindIndex(v => v.Views == last.Max(x => x.Views));
            bool canEarn = player.AgeInYears(world.Date) >= MiTuboRules.PaymentAge && studio.Subscribers >= MiTuboStudioRules.ProgramSubscribers
                && MiTuboStudioRules.YearHours(world, studio) >= MiTuboStudioRules.ProgramHours;
            int dots = (int)Math.Round(video.ClickRate);
            int keep = (int)Math.Round(curve[curve.Count - 1] * 100);
            return new MiTuboStatsView
            {
                Views = BigNumber(video.Views),
                VersusNormal = versus == null ? T("ui.mitubo.stats.primero")
                    : versus >= 1.1 ? Text("ui.mitubo.stats.mas", MercadoNumber((decimal)versus.Value, 1))
                    : versus <= 0.9 ? Text("ui.mitubo.stats.menos", MercadoNumber((decimal)versus.Value, 1))
                    : T("ui.mitubo.stats.igual"),
                Better = versus == null ? (bool?)null : versus >= 1.1 ? true : versus <= 0.9 ? false : (bool?)null,
                Hours = Text("ui.mitubo.stats.horas", BigNumber(video.WatchMinutes / 60)),
                HoursGoal = Text("ui.mitubo.stats.horas_meta", BigNumber(MiTuboStudioRules.YearHours(world, studio)), BigNumber(MiTuboStudioRules.ProgramHours)),
                SubscribersGained = "+" + BigNumber(video.NewSubscribers),
                SubscribersLost = video.LostSubscribers > 0 ? Text("ui.mitubo.stats.se_fueron", BigNumber(video.LostSubscribers)) : string.Empty,
                EarnedLocked = !canEarn,
                Earned = canEarn ? T("ui.mitubo.stats.gana_pronto") : Text("ui.mitubo.stats.gana_requisito", MiTuboRules.PaymentAge, BigNumber(MiTuboStudioRules.ProgramSubscribers), BigNumber(MiTuboStudioRules.ProgramHours)),
                ClickDots = Math.Max(0, Math.Min(100, dots)),
                ClickText = Text("ui.mitubo.stats.clics", dots),
                Curve = curve,
                DropAt = drop,
                DropText = T(drop <= 2 ? "ui.mitubo.stats.se_van.inicio" : drop <= 6 ? "ui.mitubo.stats.se_van.medio" : "ui.mitubo.stats.se_van.final"),
                KeepText = Text("ui.mitubo.stats.se_quedan", keep),
                Sources = Shares(new[] { "para_ti", "busqueda", "compartido", "canal" }.Select(k => T("ui.mitubo.stats.fuente." + k)).ToList(), sources),
                Last = last.Select(v => v.Views).ToList(),
                LastCurrent = current,
                LastBest = best,
                Ages = Shares(MiTuboAfterRules.AgeFrom.Select((from, i) => i == MiTuboAfterRules.AgeFrom.Count - 1
                    ? Text("ui.mitubo.stats.edad_mas", from)
                    : Text("ui.mitubo.stats.edad", from, MiTuboAfterRules.AgeFrom[i + 1] - 1)).ToList(), ages),
                Note = T("ui.mitubo.stats.nota"),
            };
        }

        private static List<MiTuboShareView> Shares(IReadOnlyList<string> labels, IReadOnlyList<int> percents)
        {
            int max = percents.Max();
            bool marked = false;
            var list = new List<MiTuboShareView>();
            for (int i = 0; i < labels.Count; i++)
            {
                bool highlight = !marked && percents[i] == max;
                marked |= highlight;
                list.Add(new MiTuboShareView(labels[i], percents[i], highlight));
            }

            return list;
        }

        /// <summary>El aviso que baja de MiTubo cuando hay algo nuevo de tus videos (el más importante primero).</summary>
        private string? MiTuboNewsNotice()
        {
            MiTuboStudio? studio = MiTuboStudioRules.Studio(Session.World.Player);
            MiTuboNews? news = studio?.Videos.SelectMany(v => v.News).Where(n => !n.Seen)
                .OrderByDescending(n => n.Kind == MiTuboAfterRules.NewsBoss ? 3 : n.Kind == MiTuboAfterRules.NewsGoal ? 2 : n.Kind == MiTuboAfterRules.NewsCreator ? 1 : 0)
                .ThenByDescending(n => n.Date.TotalWeeks)
                .FirstOrDefault();
            return news == null ? null : NewsView(Session.World, Session.World.Player, news).Text;
        }
    }
}
