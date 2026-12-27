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
    /// MiTubo parte 2 (boceto v3 aprobado por Isaias el 11-12-2026): tu canal y el estudio para
    /// grabar en 5 pasos, con el paquete Creador de contenido. Las reglas viven en
    /// <see cref="MiTuboStudioRules"/>; aquí solo se arman los textos.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Tu canal (pestaña Tú de MiTubo). Null si no tienes la app.</summary>
        public MiTuboChannelView? MiTuboChannel()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!MiTuboRules.HasApp(player))
            {
                return null;
            }

            ContentDatabase content = Session.Content;
            MiTuboStudioRules.Refusal can = MiTuboStudioRules.CanCreate(world, player, Session.OwnsCreatorPack);
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            string blocked = can == MiTuboStudioRules.Refusal.NoAccount ? Text("ui.mitubo.canal_sin_cuenta", MiTuboRules.AccountAge) : string.Empty;
            List<MiTuboChoiceView> names = studio != null
                ? new List<MiTuboChoiceView>()
                : MiTuboStudioRules.NameKeys(content, player)
                    .Select((k, i) => new MiTuboChoiceView(i.ToString(CultureInfo.InvariantCulture), Text(k, player.FirstName), string.Empty, true))
                    .ToList();
            var videos = new List<MiTuboOwnCardView>();
            if (studio != null)
            {
                for (int i = studio.Videos.Count - 1; i >= 0; i--)
                {
                    videos.Add(OwnCard(player, studio, studio.Videos[i]));
                }
            }

            return new MiTuboChannelView(
                can != MiTuboStudioRules.Refusal.NoPack,
                blocked,
                studio != null,
                names,
                studio == null ? string.Empty : Text(studio.NameKey, player.FirstName),
                studio == null ? string.Empty : Text("ui.mitubo.desde", MonthLabel(studio.OpenedOn)),
                SubscribersText(studio?.Subscribers ?? 0),
                studio?.Subscribers ?? 0,
                studio == null ? 0 : MiTuboStudioRules.YearHours(world, studio),
                StreakText(world, studio),
                videos,
                FoundViews(studio),
                Member(player, string.Empty, isPlayer: true),
                FreeTimeRules.Left(world, content, player));
        }

        /// <summary>Abre tu canal con el nombre de esa posición de <see cref="MiTuboChannelView.Names"/>.</summary>
        public bool OpenMiTuboChannel(int nameIndex)
        {
            IReadOnlyList<string> keys = MiTuboStudioRules.NameKeys(Session.Content, Session.World.Player);
            return nameIndex >= 0 && nameIndex < keys.Count && Session.OpenMiTuboChannel(keys[nameIndex]) == MiTuboStudioRules.Refusal.None;
        }

        /// <summary>
        /// El estudio para grabar: todas las categorías; las cartas de idea de <paramref name="categoryId"/>;
        /// y, para <paramref name="ideaId"/>, con quién puede grabar y sus tres títulos. Null si no tienes canal.
        /// </summary>
        public MiTuboStudioView? MiTuboStudio(string? categoryId = null, string? ideaId = null)
        {
            World world = Session.World;
            Character player = world.Player;
            MiTuboStudio? studio = MiTuboStudioRules.Studio(player);
            if (studio == null || !MiTuboRules.HasApp(player))
            {
                return null;
            }

            ContentDatabase content = Session.Content;
            var categories = content.MiTuboCategories
                .OrderByDescending(c => MiTuboStudioRules.IsOpen(world, content, player, c))
                .ThenByDescending(c => MiTuboRules.Interest(player, c))
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .Select(c => CategoryOption(world, content, player, c))
                .ToList();

            var ideas = new List<MiTuboIdeaCardView>();
            if (categoryId != null)
            {
                foreach ((MiTuboIdeaDefinition idea, Character? with) in MiTuboStudioRules.Ideas(world, content, player, categoryId))
                {
                    ideas.Add(IdeaCard(world, content, player, studio, idea, with));
                }
            }

            var forms = MiTuboStudioRules.Forms
                .Select(f => new MiTuboChoiceView(
                    f,
                    T("ui.mitubo.forma." + f),
                    MiTuboStudioRules.FormOpen(studio, f)
                        ? T("ui.mitubo.forma." + f + ".nota") + " · " + FreeTimeText(MiTuboStudioRules.Afternoons(f))
                        : Text("ui.mitubo.forma.cerrada", T("ui.mitubo.found." + (f == MiTuboStudioRules.FormShort ? MiTuboStudioRules.FoundShorts : MiTuboStudioRules.FoundSeries) + ".como")),
                    MiTuboStudioRules.FormOpen(studio, f)))
                .ToList();

            var companions = new List<MiTuboCompanionView>();
            var titles = new List<MiTuboChoiceView>();
            if (ideaId != null && content.MiTuboIdea(ideaId) != null)
            {
                companions.AddRange(MiTuboStudioRules.Companions(world, content, player, ideaId).Select(p => Companion(world, player, p)));
                for (int i = 0; i < MiTuboStudioRules.TitleStyles; i++)
                {
                    titles.Add(new MiTuboChoiceView(i.ToString(CultureInfo.InvariantCulture), T(ideaId + ".titulo." + i), T("ui.mitubo.titulo." + i) + " · " + T("ui.mitubo.titulo.nota." + i), true));
                }
            }

            var thumbnails = Enumerable.Range(0, MiTuboStudioRules.ThumbnailStyles)
                .Select(i => new MiTuboChoiceView(i.ToString(CultureInfo.InvariantCulture), T("ui.mitubo.mini." + i), T("ui.mitubo.mini.nota." + i), true))
                .ToList();

            bool adsAllowed = player.AgeInYears(world.Date) >= MiTuboRules.PaymentAge;
            return new MiTuboStudioView(
                Text(studio.NameKey, player.FirstName),
                categories,
                ideas,
                forms,
                companions,
                thumbnails,
                titles,
                adsAllowed,
                adsAllowed ? T("ui.mitubo.anuncios.nota") : Text("ui.mitubo.anuncios.edad", MiTuboRules.PaymentAge),
                FreeTimeRules.Left(world, content, player),
                Member(player, string.Empty, isPlayer: true),
                studio.Stars.OrderBy(s => s, StringComparer.Ordinal).ToList());
        }

        /// <summary>Graba y publica el video del borrador: ¡Subido!, o por qué no se pudo.</summary>
        public MiTuboPublishedView PublishMiTubo(MiTuboDraft draft)
        {
            World world = Session.World;
            Character player = world.Player;
            MiTuboPublishResult result = Session.PublishMiTubo(draft);
            if (result.Refusal != MiTuboStudioRules.Refusal.None || result.Video == null)
            {
                string name = draft.WithId.HasValue && world.TryGetCharacter(draft.WithId.Value, out Character? person) ? person.FirstName : string.Empty;
                return new MiTuboPublishedView(false, RefusalText(result.Refusal, name), null, string.Empty, string.Empty, string.Empty, Array.Empty<MiTuboFoundView>());
            }

            MiTuboStudio studio = MiTuboStudioRules.Studio(player)!;
            MiTuboOwnVideo video = result.Video;
            int expected = Round2(video.TargetViews);
            return new MiTuboPublishedView(
                true,
                string.Empty,
                OwnCard(player, studio, video),
                Text("ui.mitubo.esperas_vistas", BigNumber(expected)),
                video.Date > world.Date ? Text("ui.mitubo.sale_el", MonthLabel(video.Date)) : string.Empty,
                StreakText(world, studio),
                FoundViews(studio).Where(f => result.Found.Contains(f.Id)).ToList());
        }

        private MiTuboCategoryOptionView CategoryOption(World world, ContentDatabase content, Character player, MiTuboCategoryDefinition category)
        {
            List<MiTuboIdeaDefinition> ideas = content.MiTuboIdeas.Where(i => i.Category == category.Id).ToList();
            int demand = ideas.Count == 0 ? 3 : (int)Math.Round(ideas.Average(i => i.Demand));
            int competition = ideas.Count == 0 ? 3 : (int)Math.Round(ideas.Average(i => i.Competition));
            string why = MiTuboStudioRules.Knows(player, category) ? "sabes"
                : MiTuboStudioRules.Suits(player, category) ? "natural"
                : (player.MiTubo?.Watched.TryGetValue(category.Id, out int seen) == true && seen > 0) ? "ves"
                : "nada";
            bool open = MiTuboStudioRules.IsOpen(world, content, player, category);
            return new MiTuboCategoryOptionView(
                category.Id,
                T(category.Id),
                category.Icon,
                T("ui.mitubo.porque." + why),
                demand,
                competition,
                open,
                open || category.OpenTextKey == null ? string.Empty : T(category.OpenTextKey));
        }

        private MiTuboIdeaCardView IdeaCard(World world, ContentDatabase content, Character player, MiTuboStudio studio, MiTuboIdeaDefinition idea, Character? with)
        {
            var tags = new List<MiTuboTagView>();
            if (studio.Asked == idea.Id)
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.lo_pidieron"), "estrella"));
            }

            if (idea.Demand >= 4)
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.se_busca"), "bueno"));
            }

            if (idea.Competition >= 4)
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.competencia"), "aviso"));
            }

            if (studio.Stars.Contains(MiTuboStudioRules.ComboKey(idea.Category, idea.With)))
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.combinacion"), "estrella"));
            }

            if (with != null)
            {
                bool will = MiTuboStudioRules.WillAppear(world, player, with);
                tags.Add(new MiTuboTagView(Text("ui.mitubo.tag.sale", with.FirstName.ToUpperInvariant()) + " · " + T(will ? "ui.mitubo.tag.permiso" : "ui.mitubo.tag.no_quiere"), will ? "aviso" : "malo"));
            }

            MiTuboCategoryDefinition? category = content.MiTuboCategory(idea.Category);
            if (category != null && MiTuboStudioRules.Knows(player, category))
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.sabes"), "bueno"));
            }

            if (idea.Risk != null)
            {
                tags.Add(new MiTuboTagView(T("ui.mitubo.tag.riesgo." + idea.Risk), "malo"));
            }

            return new MiTuboIdeaCardView(idea.Id, T(idea.Id), T(idea.Id + ".detalle"), with == null ? null : Companion(world, player, with), tags);
        }

        private MiTuboCompanionView Companion(World world, Character player, Character person) =>
            new MiTuboCompanionView(person.Id, person.FirstName, ContactRelation(player, person), PersonFigure(person.Id), MiTuboStudioRules.WillAppear(world, player, person));

        private MiTuboOwnCardView OwnCard(Character player, MiTuboStudio studio, MiTuboOwnVideo video)
        {
            World world = Session.World;
            Character? with = video.WithId.HasValue && world.TryGetCharacter(video.WithId.Value, out Character? person) ? person : null;
            bool scheduled = video.Date > world.Date;
            string title = video.Form == MiTuboLiveRules.FormLive ? T(video.CategoryId + ".vivo") : T(video.IdeaId + ".titulo." + video.Title);
            if (video.Form == MiTuboStudioRules.FormSeries)
            {
                title += " (" + video.Part.ToString(CultureInfo.InvariantCulture) + "/3)";
            }

            var card = new MiTuboOwnCardView(
                title,
                video.CategoryId,
                Session.Content.MiTuboCategory(video.CategoryId)?.Icon ?? string.Empty,
                ViewsText(video.Views),
                video.Likes,
                video.Comments,
                scheduled ? MonthLabel(video.Date) : WhenLabel(world.Date.WeeksSince(video.Date)),
                scheduled,
                video.Form,
                video.Part,
                video.Thumbnail,
                video.BigText,
                with == null ? null : PersonFigure(with.Id),
                studio.Stars.Contains(MiTuboStudioRules.ComboKey(video.CategoryId, MiTuboStudioRules.KindOf(world, player, with))));
            card.Index = IndexOfVideo(studio, video);
            card.NewNews = video.News.Count(n => !n.Seen);
            return card;
        }

        private static int IndexOfVideo(MiTuboStudio studio, MiTuboOwnVideo video)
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

        private List<MiTuboFoundView> FoundViews(MiTuboStudio? studio) =>
            new[] { MiTuboStudioRules.FoundShorts, MiTuboStudioRules.FoundSeries, MiTuboStudioRules.FoundCollab, MiTuboStudioRules.FoundStar }
                .Select(id => new MiTuboFoundView(id, T("ui.mitubo.found." + id), T("ui.mitubo.found." + id + ".como"), T("ui.mitubo.found." + id + ".que"), studio?.Found.Contains(id) == true))
                .ToList();

        private string StreakText(World world, MiTuboStudio? studio)
        {
            int month = FreeTimeRules.MonthKey(world.Date);
            int streak = studio == null || studio.LastUploadMonth < month - 1 ? 0 : studio.Streak;
            return streak == 0 ? T("ui.mitubo.racha.cero") : streak == 1 ? T("ui.mitubo.racha.uno") : Text("ui.mitubo.racha", streak);
        }

        private string FreeTimeText(int count) => count == 1 ? T("ui.mitubo.gasta.uno") : Text("ui.mitubo.gasta", count);

        private string RefusalText(MiTuboStudioRules.Refusal refusal, string name)
        {
            switch (refusal)
            {
                case MiTuboStudioRules.Refusal.NoPack:
                    return T("ui.mitubo.no.paquete");
                case MiTuboStudioRules.Refusal.NoAccount:
                    return T("ui.mitubo.no.cuenta");
                case MiTuboStudioRules.Refusal.NoTime:
                    return T("ui.mitubo.no.tiempo");
                case MiTuboStudioRules.Refusal.NoPermission:
                    return Text("ui.mitubo.no.permiso", name);
                default:
                    return T("ui.mitubo.no.cerrado");
            }
        }

        /// <summary>Redondea a dos cifras (1.234 → 1.200), para no prometer una cifra exacta.</summary>
        private static int Round2(int value)
        {
            if (value < 100)
            {
                return value;
            }

            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)) - 1);
            return (int)(Math.Round(value / magnitude) * magnitude);
        }
    }
}
