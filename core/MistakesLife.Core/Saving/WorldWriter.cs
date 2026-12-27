using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Saving
{
    /// <summary>Copia el estado de un mundo en los datos que se guardan.</summary>
    internal static class WorldWriter
    {
        public static WorldData Write(World world)
        {
            var data = new WorldData
            {
                Seed = world.Seed,
                RandomState = world.Random.State,
                Week = world.Date.TotalWeeks,
                PlayerId = world.PlayerId,
                NextCharacterId = world.NextCharacterIdValue,
                FormerPlayers = world.FormerPlayers.ToList(),
                Characters = world.Characters.Select(WriteCharacter).ToList(),
                NextSeedId = world.Seeds.NextId,
                SeedAwakenings = world.Seeds.Awakenings.Select(d => d.TotalWeeks).ToList(),
                Seeds = world.Seeds.All.Select(WriteSeed).ToList(),
                Economies = world.Economies.Select(WriteEconomy).ToList(),
                Companies = world.Companies.Select(co => new CompanyData
                {
                    Id = co.Id,
                    CountryId = co.CountryId,
                    CareerId = co.CareerId,
                    SizeId = co.SizeId,
                    NameId = co.NameId,
                    FoundedWeek = co.Founded.TotalWeeks,
                    ClosedWeek = co.ClosedDate?.TotalWeeks,
                }).ToList(),
                NextCompanyId = world.NextCompanyIdValue,
                StockMarkets = world.StockMarkets.Select(m => new StockMarketData
                {
                    CountryId = m.CountryId,
                    Index = m.Index,
                    IndexDays = m.IndexDays.ToList(),
                    IndexWeeks = m.IndexWeeks.ToList(),
                    PhaseId = m.PhaseId,
                    Quotes = m.Quotes.Values.Select(q => new StockQuoteData
                    {
                        InstrumentId = q.InstrumentId, Price = q.Price, DayCloses = q.DayCloses.ToList(), WeekCloses = q.WeekCloses.ToList(), CompanyId = q.CompanyId, GeneralManagerId = q.GeneralManagerId, ChairId = q.ChairId, LastDividend = q.LastDividend,
                        Succession = q.Succession == null ? null : new ManagerSuccessionData
                        {
                            CandidateId = q.Succession.CandidateId, RivalId = q.Succession.RivalId, OutgoingId = q.Succession.OutgoingId,
                            InterviewWeek = q.Succession.InterviewDate.TotalWeeks, DecisionWeek = q.Succession.DecisionDate.TotalWeeks,
                            ViaContacts = q.Succession.ViaContacts, Answer = q.Succession.Answer, Decided = q.Succession.Decided, Won = q.Succession.Won,
                        },
                    }).ToList(),
                    DaysClosed = m.DaysClosed,
                    Events = m.Events.Select(e => new StockMarketEventData { Week = e.Date.TotalWeeks, Day = e.Day, InstrumentId = e.InstrumentId, EventId = e.EventId, Change = e.Change }).ToList(),
                    Upcoming = m.Upcoming.Select(u => new StockUpcomingEventData { Week = u.Date.TotalWeeks, WeekDay = u.WeekDay, InstrumentId = u.InstrumentId, EventId = u.EventId, Effect = u.Effect }).ToList(),
                    Tips = m.Tips.Select(t => new StockTipData
                    {
                        Week = t.Date.TotalWeeks, ToId = t.ToId, FromId = t.FromId, InstrumentId = t.InstrumentId, Up = t.Up, Inside = t.Inside, Real = t.Real,
                        Gain = t.Gain, Checked = t.Checked, CaseOpenedWeek = t.CaseOpened?.TotalWeeks, Questioned = t.Questioned, Fine = t.Fine,
                    }).ToList(),
                    Meetings = m.Meetings.Select(j => new StockMeetingData
                    {
                        CharacterId = j.CharacterId, InstrumentId = j.InstrumentId, Week = j.Date.TotalWeeks, Dividend = j.Dividend, Vote = (int)j.Vote, Director = (int)j.Director,
                        Held = j.Held, Units = j.Units, InFavor = j.InFavor, InPerson = j.InPerson, Question = j.Question,
                    }).ToList(),
                }).ToList(),
                LawChanges = world.LawChanges.OrderBy(l => l.Key, System.StringComparer.Ordinal).Select(l => WriteLaw(l.Key, l.Value)).ToList(),
                Journal = world.Journal.Select(j => new JournalData { Week = j.Date.TotalWeeks, CharacterId = j.CharacterId, TextKey = j.TextKey }).ToList(),
                News = world.News.Select(n => new NewsData { Week = n.Date.TotalWeeks, NewsId = n.NewsId, CountryId = n.CountryId, CityId = n.CityId, TextKey = n.TextKey }).ToList(),
                CourtCases = world.CourtCases.Select(c => new CourtCaseData
                {
                    Id = c.Id, TypeId = c.TypeId, Rit = c.Rit, OwnerId = c.OwnerId, OtherPartyId = c.OtherPartyId, OpenedWeek = c.Opened.TotalWeeks,
                    StageIndex = c.StageIndex, StageStartedWeek = c.StageStarted.TotalWeeks, ClosedWeek = c.Closed?.TotalWeeks, Outcome = c.Outcome, Amount = c.Amount,
                }).ToList(),
                PendingEvents = world.PendingEvents.Select(p => new PendingEventData
                {
                    EventId = p.EventId,
                    CharacterId = p.CharacterId,
                    Week = p.Date.TotalWeeks,
                    SeedId = p.SeedId,
                    PersonId = p.PersonId,
                    AvailableOptions = p.AvailableOptions.ToList(),
                }).ToList(),
                Cards = world.Cards.Count == 0 ? null : world.Cards.Select(p => new PendingEventData
                {
                    EventId = p.EventId,
                    CharacterId = p.CharacterId,
                    Week = p.Date.TotalWeeks,
                    SeedId = p.SeedId,
                    PersonId = p.PersonId,
                    AvailableOptions = p.AvailableOptions.ToList(),
                }).ToList(),
                EventHistory = world.EventHistory.Select(e => new EventRecordData
                {
                    Week = e.Date.TotalWeeks,
                    EventId = e.EventId,
                    CharacterId = e.CharacterId,
                    ChosenOption = e.ChosenOption,
                    PersonId = e.PersonId,
                    ByHabit = e.ByHabit,
                }).ToList(),
                Pace = (int)world.Pace,
                NextPace = world.NextPace.HasValue ? (int?)world.NextPace.Value : null,
                DecideYourself = world.DecideYourself.Count == 0 ? null : world.DecideYourself.OrderBy(id => id, System.StringComparer.Ordinal).ToList(),
                PausePeople = world.PausePeople.Count == 0 ? null : world.PausePeople.OrderBy(id => id).ToList(),
                QuietTopics = world.QuietTopics.Count == 0 ? null : world.QuietTopics.OrderBy(t => t, System.StringComparer.Ordinal).ToList(),
                TookOverWeek = world.TookOverDate?.TotalWeeks,
            };
            return data;
        }

        private static CharacterData WriteCharacter(Character c)
        {
            return new CharacterData
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Sex = c.Sex.ToString(),
                Gender = c.Gender.ToString(),
                GenderIdentity = c.GenderIdentity.ToString(),
                Orientation = c.Orientation.ToString(),
                BirthWeek = c.BirthDate.TotalWeeks,
                Personality = new List<int>
                {
                    c.Personality.Openness,
                    c.Personality.Conscientiousness,
                    c.Personality.Extraversion,
                    c.Personality.Agreeableness,
                    c.Personality.Neuroticism,
                },
                Health = c.Stats.Health,
                Happiness = c.Stats.Happiness,
                Smarts = c.Stats.Smarts,
                Energy = c.Stats.Energy,
                Looks = c.Stats.Looks,
                InheritedLooks = c.InheritedLooks,
                Face = FaceOf(c.Face),
                MotherId = c.MotherId,
                FatherId = c.FatherId,
                SecondParentId = c.SecondParentId,
                Adopted = c.Adopted,
                PartnerId = c.PartnerId,
                SpouseId = c.SpouseId,
                UnionTypeId = c.UnionTypeId,
                WeddingWeek = c.WeddingDate?.TotalWeeks,
                PropertyRegime = c.PropertyRegime,
                MoneyAtUnion = c.MoneyAtUnion,
                LivesWithId = c.LivesWithId,
                SharedCustody = c.SharedCustody,
                Upbringing = c.Upbringing == Upbringing.Parents ? null : c.Upbringing.ToString(),
                CountryId = c.Residence?.CountryId,
                CityId = c.Residence?.CityId,
                CommuneId = c.Residence?.CommuneId,
                HouseholdLevel = c.HouseholdLevel,
                Money = c.Money,
                Job = JobOf(c.Job),
                LastJob = JobOf(c.LastJob),
                PendingInheritance = c.PendingInheritance,
                HeldInheritance = c.HeldInheritance,
                InheritedHomeShare = c.InheritedHomeShare,
                Will = WillData.From(c.Will),
                WillDraft = WillData.From(c.WillDraft),
                FamilyPhotos = c.FamilyPhotos.Count == 0 ? null : c.FamilyPhotos.Select(f => new FamilyPhotoData { Week = f.Date.TotalWeeks, Age = f.Age, People = f.PeopleIds.ToList(), CommuneId = f.CommuneId.Length == 0 ? null : f.CommuneId }).ToList(),
                Inheritances = c.Inheritances.Count == 0 ? null : c.Inheritances.Select(i => new InheritanceRecordData
                {
                    DeceasedId = i.DeceasedId,
                    Week = i.Date.TotalWeeks,
                    Cash = i.Cash,
                    PensionFund = i.PensionFund,
                    Home = i.Home,
                    Debts = i.Debts,
                    HadWill = i.HadWill,
                    ChosenId = i.ChosenId,
                    Heirs = i.Heirs,
                    ByRepresentation = i.ByRepresentation,
                    YourShare = i.YourShare,
                    HeldUntilAdult = i.HeldUntilAdult,
                    Pending = i.Pending,
                    Shares = new Dictionary<int, decimal>(i.Shares),
                    PriceIndex = i.PriceIndex,
                    HomeShare = i.HomeShare,
                    HomeChoice = i.HomeChoice.Length == 0 ? null : i.HomeChoice,
                    Keepsake = i.Keepsake.Length == 0 ? null : i.Keepsake,
                    Will = WillData.From(i.Will),
                    FoundationShare = i.FoundationShare,
                    SharedWithLeftOut = i.SharedWithLeftOut,
                }).ToList(),
                Venture = c.Venture == null ? null : new VentureData
                {
                    PartnerId = c.Venture.PartnerId,
                    Formal = c.Venture.Formal,
                    Contribution = c.Venture.Contribution,
                    MonthsOpen = c.Venture.MonthsOpen,
                    LastShare = c.Venture.LastShare,
                    TotalShare = c.Venture.TotalShare,
                    Luck = c.Venture.Luck,
                },
                JobSearch = c.JobSearch == null ? null : new JobSearchData
                {
                    Target = c.JobSearch.Target,
                    Kind = c.JobSearch.Kind.ToString(),
                    MethodId = c.JobSearch.MethodId,
                    ContactId = c.JobSearch.ContactId,
                    Stage = c.JobSearch.Stage.ToString(),
                    Weeks = c.JobSearch.Weeks,
                    Applications = c.JobSearch.Applications,
                    Interviews = c.JobSearch.Interviews,
                    Rejections = c.JobSearch.Rejections,
                    Negotiated = c.JobSearch.Negotiated,
                    Raise = c.JobSearch.Raise,
                    CompanyNameId = c.JobSearch.CompanyNameId,
                    LastCompanyNameId = c.JobSearch.LastCompanyNameId,
                    PositionId = c.JobSearch.PositionId,
                    PostingSalary = c.JobSearch.PostingSalary,
                    Call = c.JobSearch.Call == null ? null : new JobCallData
                    {
                        CallerName = c.JobSearch.Call.CallerName,
                        CallerFemale = c.JobSearch.Call.CallerFemale,
                        PostingId = c.JobSearch.Call.PostingId,
                        AppliedWeek = c.JobSearch.Call.AppliedWeek,
                        Week = c.JobSearch.Call.Week,
                        Day = c.JobSearch.Call.Day,
                        MinuteOfDay = c.JobSearch.Call.MinuteOfDay,
                        Missed = c.JobSearch.Call.Missed,
                        CallbackUntilWeek = c.JobSearch.Call.CallbackUntilWeek,
                        Returned = c.JobSearch.Call.Returned,
                        Points = c.JobSearch.Call.Points,
                        Seconds = c.JobSearch.Call.Seconds,
                    },
                    Meeting = c.JobSearch.Meeting == null ? null : new JobMeetingData
                    {
                        InterviewerId = c.JobSearch.Meeting.InterviewerId,
                        Week = c.JobSearch.Meeting.Week,
                        Day = c.JobSearch.Meeting.Day,
                        MinuteOfDay = c.JobSearch.Meeting.MinuteOfDay,
                        SizeId = c.JobSearch.Meeting.SizeId,
                        Points = c.JobSearch.Meeting.Points,
                        AskedRaise = c.JobSearch.Meeting.AskedRaise,
                        Attended = c.JobSearch.Meeting.Attended,
                    },
                    OfferInPerson = c.JobSearch.OfferInPerson,
                    OfferByMail = c.JobSearch.OfferByMail,
                    MailPending = c.JobSearch.MailPending,
                    PortalApplications = c.JobSearch.PortalApplications.Select(a => new JobApplicationData
                    {
                        PostingId = a.PostingId,
                        CompanyNameId = a.CompanyNameId,
                        Target = a.Target,
                        PositionId = a.PositionId,
                        Salary = a.Salary,
                        AppliedWeek = a.AppliedWeek,
                        AnswerWeek = a.AnswerWeek,
                        Outcome = a.Outcome.ToString(),
                        Answered = a.Answered,
                    }).ToList(),
                },
                Phone = c.Phone == null ? null : new PhoneData
                {
                    SinceWeek = c.Phone.Since.TotalWeeks,
                    Apps = c.Phone.Apps.ToList(),
                    Order = c.Phone.Order.Count == 0 ? null : c.Phone.Order.ToList(),
                    Known = c.Phone.Known?.ToList(),
                    Calls = c.Phone.Calls.Select(call => new PhoneCallData
                    {
                        CallerName = call.CallerName,
                        CompanyNameId = call.CompanyNameId,
                        PositionId = call.PositionId,
                        Week = call.Week,
                        Day = call.Day,
                        MinuteOfDay = call.MinuteOfDay,
                        Status = call.Status.ToString(),
                        Seconds = call.Seconds,
                    }).ToList(),
                },
                Mail = c.Mail == null ? null : new MailData
                {
                    SinceWeek = c.Mail.Since.TotalWeeks,
                    JournalCursor = c.Mail.JournalCursor,
                    Messages = c.Mail.Messages.Select(m => new MailMessageData { Week = m.Date.TotalWeeks, MailId = m.MailId, Read = m.Read }).ToList(),
                },
                Chats = c.Chats == null ? null : new ChatInboxData
                {
                    JournalCursor = c.Chats.JournalCursor,
                    Family = c.Chats.Family == null ? null : FamilyGroup(c.Chats.Family),
                    Chats = c.Chats.Chats.Select(chat => new ChatData
                    {
                        OtherId = chat.OtherId,
                        Unread = chat.Unread,
                        AwaitingReply = chat.AwaitingReply,
                        AwaitingSinceWeek = chat.AwaitingSince.TotalWeeks,
                        PlayerWrote = chat.PlayerWrote,
                        PlayerWroteWeek = chat.PlayerWroteOn.TotalWeeks,
                        Messages = chat.Messages.Select(m => new ChatMessageData { Week = m.Date.TotalWeeks, TextKey = m.TextKey, FromPlayer = m.FromPlayer }).ToList(),
                        LimitedSent = chat.LimitedSent.Count == 0 ? null : chat.LimitedSent.OrderBy(p => p.Key, System.StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                    }).ToList(),
                },
                Flechazo = c.Flechazo == null ? null : new FlechazoAccountData
                {
                    Show = c.Flechazo.Show.ToString(),
                    MinAge = c.Flechazo.MinAge,
                    MaxAge = c.Flechazo.MaxAge,
                    ProfilesWeek = c.Flechazo.ProfilesWeek,
                    LastDatePersonId = c.Flechazo.LastDatePersonId,
                    Profiles = c.Flechazo.Profiles.Select(p => new FlechazoProfileData
                    {
                        Key = p.Key,
                        FirstName = p.FirstName,
                        LastName = p.LastName,
                        Sex = p.Sex.ToString(),
                        Gender = p.Gender.ToString(),
                        Age = p.Age,
                        CommuneId = p.CommuneId,
                        Work = p.Work.ToString(),
                        CareerId = p.CareerId,
                        Interests = p.Interests.ToList(),
                        LookingFor = p.LookingFor,
                        Looks = p.Looks,
                        State = p.State.ToString(),
                        PersonId = p.PersonId,
                    }).ToList(),
                    Matches = c.Flechazo.Matches.Select(m => new FlechazoMatchData
                    {
                        PersonId = m.PersonId,
                        SinceWeek = m.Since.TotalWeeks,
                        Interests = m.Interests.ToList(),
                        Stage = m.Stage.ToString(),
                        LastActivityWeek = m.LastActivity.TotalWeeks,
                        PendingInterest = m.PendingInterest,
                        TalkedAbout = m.TalkedAbout.ToList(),
                        Lines = m.Lines.Select(l => (l.Mine ? "yo:" : "otro:") + l.TextKey).ToList(),
                        PlaceId = m.PlaceId,
                        WhenWeek = m.When?.TotalWeeks,
                        Seen = m.Seen,
                    }).ToList(),
                },
                Instante = c.Instante == null ? null : new InstantAccountData
                {
                    JournalCursor = c.Instante.JournalCursor,
                    LikesSeen = c.Instante.LikesSeen,
                    Offers = c.Instante.Offers.Select(o => new InstantOfferData { PhotoId = o.PhotoId, Week = o.Date.TotalWeeks }).ToList(),
                    Posts = c.Instante.Posts.Select(p => new InstantPostData
                    {
                        PhotoId = p.PhotoId,
                        Week = p.Date.TotalWeeks,
                        CaptionIndex = p.CaptionIndex,
                        IsPublic = p.IsPublic,
                        Archived = p.Archived,
                        Likes = p.Likes.Select(l => new InstantLikeData { PersonId = l.PersonId, Week = l.Date.TotalWeeks }).ToList(),
                    }).ToList(),
                },
                MiTubo = c.MiTubo == null ? null : new MiTuboAccountData
                {
                    Checked = c.MiTubo.Checked.OrderBy(i => i).ToList(),
                    Subscriptions = c.MiTubo.Subscriptions.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                    Likes = c.MiTubo.Likes.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                    Shared = c.MiTubo.Shared.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                    Supported = c.MiTubo.Supported.OrderBy(p => p.Key, System.StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                    Comments = c.MiTubo.Comments.OrderBy(p => p.Key, System.StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                    Replies = c.MiTubo.Replies.OrderBy(p => p.Key, System.StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                    Watched = c.MiTubo.Watched.OrderBy(p => p.Key, System.StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
                    WatchMonthKey = c.MiTubo.WatchMonthKey,
                    WatchMinutes = c.MiTubo.WatchMinutes,
                    LockSeen = c.MiTubo.LockSeen,
                    LastOpenedWeek = c.MiTubo.LastOpenedWeek,
                    Studio = c.MiTubo.Studio == null ? null : new MiTuboStudioData
                    {
                        NameKey = c.MiTubo.Studio.NameKey,
                        OpenedWeek = c.MiTubo.Studio.OpenedOn.TotalWeeks,
                        Subscribers = c.MiTubo.Studio.Subscribers,
                        Videos = c.MiTubo.Studio.Videos.Select(v => new MiTuboOwnVideoData
                        {
                            IdeaId = v.IdeaId,
                            CategoryId = v.CategoryId,
                            Form = v.Form,
                            Part = v.Part,
                            Week = v.Date.TotalWeeks,
                            WithId = v.WithId,
                            Thumbnail = v.Thumbnail,
                            BigText = v.BigText,
                            Title = v.Title,
                            Ads = v.Ads,
                            CommentsOpen = v.CommentsOpen,
                            Quality = v.Quality,
                            Retention = v.Retention,
                            TargetViews = v.TargetViews,
                            Views = v.Views,
                            Likes = v.Likes,
                            Comments = v.Comments,
                            WatchMinutes = v.WatchMinutes,
                            NewSubscribers = v.NewSubscribers,
                            LostSubscribers = v.LostSubscribers,
                            ClickRate = v.ClickRate,
                            ThumbnailChanged = v.ThumbnailChanged,
                            Thread = v.Thread.Select(m => new MiTuboCommentData
                            {
                                Kind = m.Kind,
                                TextKey = m.TextKey,
                                Week = m.Date.TotalWeeks,
                                AuthorId = m.AuthorId,
                                ChannelId = m.ChannelId,
                                Seed = m.Seed,
                                Likes = m.Likes,
                                Hearted = m.Hearted,
                                Pinned = m.Pinned,
                                Reply = m.Reply,
                                Deleted = m.Deleted,
                                Blocked = m.Blocked,
                            }).ToList(),
                            News = v.News.Select(n => new MiTuboNewsData
                            {
                                Kind = n.Kind,
                                Week = n.Date.TotalWeeks,
                                PersonId = n.PersonId,
                                ChannelId = n.ChannelId,
                                Number = n.Number,
                                Seen = n.Seen,
                            }).ToList(),
                            SharedWith = v.SharedWith.ToList(),
                        }).ToList(),
                        Live = LiveOf(c.MiTubo.Studio.Live),
                        Lives = c.MiTubo.Studio.Lives,
                        BestLive = c.MiTubo.Studio.BestLive,
                        Asked = c.MiTubo.Studio.Asked,
                        HasMicrophone = c.MiTubo.Studio.HasMicrophone,
                        ShowedStreet = c.MiTubo.Studio.ShowedStreet,
                        Blocked = c.MiTubo.Studio.Blocked.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                        Found = c.MiTubo.Studio.Found.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                        Stars = c.MiTubo.Studio.Stars.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                        Streak = c.MiTubo.Studio.Streak,
                        LastUploadMonth = c.MiTubo.Studio.LastUploadMonth,
                        MonthMinutes = c.MiTubo.Studio.MonthMinutes.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value),
                    },
                },
                MiTuboChannel = c.MiTuboChannel == null ? null : new MiTuboChannelData
                {
                    CategoryId = c.MiTuboChannel.CategoryId,
                    OpenedWeek = c.MiTuboChannel.OpenedOn.TotalWeeks,
                    Subscribers = c.MiTuboChannel.Subscribers,
                    Videos = c.MiTuboChannel.Videos.Select(v => new MiTuboVideoData
                    {
                        TemplateId = v.TemplateId,
                        Week = v.Date.TotalWeeks,
                        TargetViews = v.TargetViews,
                        Views = v.Views,
                        Likes = v.Likes,
                        Comments = v.Comments,
                    }).ToList(),
                },
                LastAreaId = c.LastPosition?.AreaId,
                LastPositionId = c.LastPosition?.PositionId,
                LastPayslip = c.LastPayslip == null ? null : new PayslipData
                {
                    Week = c.LastPayslip.Date.TotalWeeks,
                    Kind = c.LastPayslip.Kind.ToString(),
                    Gross = c.LastPayslip.Gross,
                    Taxable = c.LastPayslip.Taxable,
                    Lines = WriteLines(c.LastPayslip.Lines),
                },
                Incomes = c.Incomes.Select(i => new IncomeData
                {
                    Year = i.Year,
                    EmployeeTaxable = i.EmployeeTaxable,
                    TaxWithheld = i.TaxWithheld,
                    FreelanceGross = i.FreelanceGross,
                    FreelanceRetention = i.FreelanceRetention,
                    StockGains = i.StockGains,
                }).ToList(),
                Portfolio = c.Portfolio == null ? null : new PortfolioData
                {
                    OpenedWeek = c.Portfolio.Opened.TotalWeeks,
                    Holdings = c.Portfolio.Holdings.Select(h => new StockHoldingData { InstrumentId = h.InstrumentId, Units = h.Units, Cost = h.Cost }).ToList(),
                    Trades = c.Portfolio.Trades.Select(t => new StockTradeData
                    {
                        Week = t.Date.TotalWeeks, Kind = t.Kind.ToString(), InstrumentId = t.InstrumentId, Units = t.Units, Price = t.Price, Fees = t.Fees, Gain = t.Gain,
                    }).ToList(),
                    Orders = c.Portfolio.Orders.Select(o => new StockOrderData
                    {
                        Week = o.Placed.TotalWeeks, Kind = o.Kind.ToString(), InstrumentId = o.InstrumentId, Units = o.Units, LimitPrice = o.LimitPrice,
                    }).ToList(),
                },
                LastExpenses = WriteLines(c.LastExpenses),
                MonthsInRed = c.MonthsInRed,
                SadMonths = c.SadMonths,
                WeakMonths = c.WeakMonths,
                LastCheckupWeek = c.LastCheckup?.TotalWeeks,
                Untreated = c.Untreated == null ? null : new UntreatedIllnessData
                {
                    DiagnosisId = c.Untreated.DiagnosisId, SinceWeek = c.Untreated.Since.TotalWeeks, Months = c.Untreated.Months, Serious = c.Untreated.Serious,
                },
                UnpaidBills = c.UnpaidBills,
                Lease = c.Lease == null ? null : new LeaseData
                {
                    TypeId = c.Lease.TypeId,
                    CommuneId = c.Lease.CommuneId,
                    BaseRent = c.Lease.BaseRent,
                    AdjustedPriceIndex = c.Lease.AdjustedPriceIndex,
                    MonthsSinceAdjustment = c.Lease.MonthsSinceAdjustment,
                    MonthsLeft = c.Lease.MonthsLeft,
                    Deposit = c.Lease.Deposit,
                    RoommateIds = new List<int>(c.Lease.RoommateIds),
                    AdRoommateIds = new List<int>(c.Lease.AdRoommateIds),
                    RoommateAdWeek = c.Lease.RoommateAdWeek,
                    ApplicantIds = new List<int>(c.Lease.ApplicantIds),
                    BaseCommonFees = c.Lease.BaseCommonFees,
                    PrepaidMonths = c.Lease.PrepaidMonths,
                    GuarantorId = c.Lease.GuarantorId,
                    NoticeWeek = c.Lease.NoticeGivenOn?.TotalWeeks,
                },
                GroceryBasketId = c.GroceryBasketId,
                Services = new Dictionary<string, string>(c.Services),
                PendingBudget = new Dictionary<string, string>(c.PendingBudget),
                BudgetSince = new Dictionary<string, int>(c.BudgetSince),
                StatusSince = c.StatusSince.Count == 0 ? null : new Dictionary<string, int>(c.StatusSince),
                BarsLastMonth = c.BarsLastMonth.Count == 0 ? null : new Dictionary<string, int>(c.BarsLastMonth),
                Ledger = c.Ledger == null ? null : new LifeLedgerData
                {
                    Since = c.Ledger.Since.TotalWeeks,
                    Before = new Dictionary<string, int>(c.Ledger.Before),
                    Causes = c.Ledger.Causes.Select(cause => new StatCauseData
                    {
                        Kind = cause.Kind,
                        Subject = cause.Subject,
                        Choice = cause.Choice,
                        PersonId = cause.PersonId,
                        Points = new Dictionary<string, int>(cause.Points),
                    }).ToList(),
                    Money = c.Ledger.Money.Select(m => new BankMovementData { Week = m.Date.TotalWeeks, Id = m.Id, Amount = m.Amount, Detail = m.Detail }).ToList(),
                },
                YearEarned = c.YearEarned,
                YearSpent = c.YearSpent,
                YearBook = c.YearBook.Count == 0 ? null : c.YearBook.Select(y => new YearRecordData
                {
                    Year = y.Year,
                    Earned = y.Earned,
                    Spent = y.Spent,
                    MonthlyPay = y.MonthlyPay,
                    PriceIndex = y.PriceIndex,
                }).ToList(),
                FeelingsLastMonth = c.FeelingsLastMonth.Count == 0 ? null : new Dictionary<int, int>(c.FeelingsLastMonth),
                Papers = c.Papers.Count == 0 ? null : c.Papers.Select(p => new PaperData
                {
                    Kind = p.Kind,
                    Week = p.Week,
                    Subject = p.Subject,
                    Issuer = p.Issuer,
                    Number = p.Number,
                }).ToList(),
                Signature = c.Signature,
                PaperTrail = c.PaperTrail == null ? null : new PaperTrailData
                {
                    ContractOpen = c.PaperTrail.ContractOpen,
                    ContractCompany = c.PaperTrail.ContractCompany,
                    Degrees = c.PaperTrail.Degrees,
                    Lease = c.PaperTrail.Lease,
                    Home = c.PaperTrail.Home,
                    Disability = c.PaperTrail.Disability,
                    SchoolStage = c.PaperTrail.SchoolStage,
                },
                HealthPlanId = c.HealthPlanId,
                LastHealthCareWeek = c.LastHealthCareDate?.TotalWeeks,
                PendingTaxReturn = c.PendingTaxReturn == null ? null : new TaxReturnData
                {
                    Year = c.PendingTaxReturn.Year,
                    TaxableIncome = c.PendingTaxReturn.TaxableIncome,
                    Tax = c.PendingTaxReturn.Tax,
                    Contributions = c.PendingTaxReturn.Contributions,
                    Credits = c.PendingTaxReturn.Credits,
                },
                PensionFund = c.PensionFund,
                ContributedMonths = c.ContributedMonths,
                PensionSalaryBase = c.PensionSalaryBase,
                Pension = c.Pension,
                ReceivesUniversalPension = c.ReceivesUniversalPension,
                LastPensionPayment = c.LastPensionPayment,
                UnemploymentFund = c.UnemploymentFund,
                UnemploymentContributions = c.UnemploymentContributions,
                UnemploymentSalaryBase = c.UnemploymentSalaryBase,
                Griefs = c.Griefs.Count == 0 ? null : c.Griefs.Select(g => new GriefData
                {
                    PersonId = g.PersonId,
                    SinceWeek = g.Since.TotalWeeks,
                    Relation = g.Relation,
                    Weight = g.Weight,
                    ReliefWeeks = g.ReliefWeeks,
                }).ToList(),
                MedicalRecord = c.MedicalRecord.Count == 0 ? null : c.MedicalRecord.Select(e => new MedicalEntryData
                {
                    DiagnosisId = e.DiagnosisId,
                    Week = e.Date.TotalWeeks,
                    State = e.State,
                    DoctorId = e.DoctorId,
                    PlaceId = e.PlaceId,
                    Causes = e.Causes.Count == 0 ? null : e.Causes.ToList(),
                    MedicineForm = e.MedicineForm,
                    MedicinePaid = e.MedicinePaid,
                }).ToList(),
                Appointment = c.Appointment == null ? null : new MedicalVisitData { Week = c.Appointment.Date.TotalWeeks, PlaceId = c.Appointment.PlaceId, DoctorId = c.Appointment.DoctorId },
                HomePurchase = c.HomePurchase == null ? null : PurchaseData(c.HomePurchase),
                Home = c.Home == null ? null : new OwnedHomeData
                {
                    Purchase = PurchaseData(c.Home.Purchase),
                    KeysWeek = c.Home.KeysDate.TotalWeeks,
                    LivesThere = c.Home.LivesThere,
                    LastTenantId = c.Home.LastTenantId,
                    RescheduledWeek = c.Home.RescheduledWeek,
                    RescheduleAskedWeek = c.Home.RescheduleAskedWeek,
                    InsuredSince = c.Home.InsuredSince,
                    InsuranceClaimWeek = c.Home.InsuranceClaimWeek,
                    InsurancePaid = c.Home.InsurancePaid,
                    PartnerPaysId = c.Home.PartnerPaysId,
                    PartnerRefusedWeek = c.Home.PartnerRefusedWeek,
                    MoveWeek = c.Home.MoveDate?.TotalWeeks,
                    MovedWeek = c.Home.MovedOn?.TotalWeeks,
                    Rental = c.Home.Rental == null ? null : new HomeRentalData
                    {
                        BaseRent = c.Home.Rental.BaseRent,
                        AdjustedPriceIndex = c.Home.Rental.AdjustedPriceIndex,
                        MonthsSinceAdjustment = c.Home.Rental.MonthsSinceAdjustment,
                        PriceStep = c.Home.Rental.PriceStep,
                        DepositMonths = c.Home.Rental.DepositMonths,
                        ByBroker = c.Home.Rental.ByBroker,
                        ListedWeek = c.Home.Rental.ListedWeek,
                        ApplicantIds = c.Home.Rental.ApplicantIds.Count == 0 ? null : c.Home.Rental.ApplicantIds.ToList(),
                        TenantId = c.Home.Rental.TenantId,
                        StartedWeek = c.Home.Rental.StartedOn?.TotalWeeks,
                        Deposit = c.Home.Rental.Deposit,
                        EndsWeek = c.Home.Rental.EndsOn?.TotalWeeks,
                        StopsPayingMonth = c.Home.Rental.StopsPayingMonth,
                        MonthsIn = c.Home.Rental.MonthsIn,
                        Trouble = c.Home.Rental.Trouble == Economy.RentTroubleStage.None ? null : c.Home.Rental.Trouble.ToString(),
                        MonthsOwed = c.Home.Rental.MonthsOwed,
                        Owed = c.Home.Rental.Owed,
                        InstallmentsOffered = c.Home.Rental.InstallmentsOffered,
                        Installment = c.Home.Rental.Installment,
                        InstallmentsLeft = c.Home.Rental.InstallmentsLeft,
                        SuedWeek = c.Home.Rental.SuedOn?.TotalWeeks,
                        EvictionWeek = c.Home.Rental.EvictionOn?.TotalWeeks,
                        EarlyRestitution = c.Home.Rental.EarlyRestitution,
                        CopiedRent = c.Home.Rental.CopiedRent,
                        CopyVictimId = c.Home.Rental.CopyVictimId,
                        CopyReported = c.Home.Rental.CopyReported,
                        CopyFiled = c.Home.Rental.CopyFiled,
                        AdjustAskIndex = c.Home.Rental.AdjustAskIndex,
                        AdjustFromIndex = c.Home.Rental.AdjustFromIndex,
                    },
                    Sale = c.Home.Sale == null ? null : new HomeSaleData
                    {
                        AskedUnits = c.Home.Sale.AskedUnits,
                        PriceStep = c.Home.Sale.PriceStep,
                        ByBroker = c.Home.Sale.ByBroker,
                        ListedWeek = c.Home.Sale.ListedWeek,
                        OffersWeek = c.Home.Sale.OffersWeek,
                        Lowered = c.Home.Sale.Lowered,
                        FirstAskedUnits = c.Home.Sale.FirstAskedUnits,
                        Unsolicited = c.Home.Sale.Unsolicited,
                        OfferIds = c.Home.Sale.OfferIds.Count == 0 ? null : c.Home.Sale.OfferIds.ToList(),
                        BuyerId = c.Home.Sale.BuyerId,
                        AgreedUnits = c.Home.Sale.AgreedUnits,
                        AgreedWeek = c.Home.Sale.AgreedOn?.TotalWeeks,
                        Step = c.Home.Sale.Step,
                        StepEndsWeek = c.Home.Sale.StepEndsOn?.TotalWeeks,
                        WillFall = c.Home.Sale.WillFall,
                        DepositReceived = c.Home.Sale.DepositReceived,
                        Falls = c.Home.Sale.Falls,
                    },
                    Foreclosure = c.Home.Foreclosure == null ? null : new HomeForeclosureData
                    {
                        CollectorId = c.Home.Foreclosure.CollectorId,
                        SuedWeek = c.Home.Foreclosure.SuedWeek,
                        ReceptorId = c.Home.Foreclosure.ReceptorId,
                        Owed = c.Home.Foreclosure.Owed,
                        MonthsOwed = c.Home.Foreclosure.MonthsOwed,
                        Penalty = c.Home.Foreclosure.Penalty,
                        Costs = c.Home.Foreclosure.Costs,
                        AuctionWeek = c.Home.Foreclosure.AuctionWeek,
                        Minimum = c.Home.Foreclosure.Minimum,
                        NoticeSent = c.Home.Foreclosure.NoticeSent,
                        Deserted = c.Home.Foreclosure.Deserted,
                        Step = c.Home.Foreclosure.Step.Length == 0 ? null : c.Home.Foreclosure.Step,
                        StepWeek = c.Home.Foreclosure.StepWeek,
                        HandoverWeek = c.Home.Foreclosure.HandoverWeek,
                        AskedIds = c.Home.Foreclosure.AskedIds.Count == 0 ? null : c.Home.Foreclosure.AskedIds.ToList(),
                    },
                },
                MedicalVisits = c.MedicalVisits.Count == 0 ? null : c.MedicalVisits.Select(v => new MedicalVisitData { Week = v.Date.TotalWeeks, PlaceId = v.PlaceId, DoctorId = v.DoctorId }).ToList(),
                SickLeaves = c.SickLeaves.Count == 0 ? null : c.SickLeaves.Select(l => new SickLeaveData
                {
                    Week = l.Start.TotalWeeks, Days = l.Days, CauseId = l.CauseId, Folio = l.Folio, PrivatePlan = l.PrivatePlan, DailyPay = l.DailyPay,
                    Status = l.Status.ToString(), DecidedWeek = l.DecidedDate?.TotalWeeks, AppealWeek = l.AppealDate?.TotalWeeks,
                    AppealWithReport = l.AppealWithReport, PaidDays = l.PaidDays, Ended = l.Ended, WorkRelated = l.WorkRelated,
                }).ToList(),
                Therapies = c.Therapies.Count == 0 ? null : c.Therapies.Select(t => new TherapyData
                {
                    FormId = t.FormId, TherapistId = t.TherapistId, DiagnosisId = t.DiagnosisId, StartWeek = t.Start.TotalWeeks,
                    Sessions = t.Sessions, Progress = t.Progress, EndWeek = t.End?.TotalWeeks, EndReason = t.EndReason,
                    Months = t.Months.Count == 0 ? null : t.Months.Select(m => new[] { m.Date.TotalWeeks, m.Sessions, m.Mood }).ToList(),
                }).ToList(),
                Pregnancy = c.Pregnancy == null ? null : new PregnancyData
                {
                    CarrierId = c.Pregnancy.CarrierId, OtherParentId = c.Pregnancy.OtherParentId, ConceivedWeek = c.Pregnancy.Conceived.TotalWeeks,
                    Planned = c.Pregnancy.Planned, LossWeek = c.Pregnancy.Loss?.TotalWeeks, Told = c.Pregnancy.Told, Decision = c.Pregnancy.Decision,
                },
                TryingSinceWeek = c.TryingSince?.TotalWeeks,
                LastPregnancyLossWeek = c.LastPregnancyLoss?.TotalWeeks,
                LastUnprotectedWeek = c.LastUnprotected?.TotalWeeks,
                FertilityTreatment = c.FertilityTreatment == null ? null : new FertilityTreatmentData
                {
                    PathId = c.FertilityTreatment.PathId, StartedWeek = c.FertilityTreatment.Started.TotalWeeks,
                    NextAttemptWeek = c.FertilityTreatment.NextAttempt?.TotalWeeks, Attempts = c.FertilityTreatment.Attempts, Failed = c.FertilityTreatment.Failed,
                },
                NightStep = c.NightStep.Length == 0 ? null : c.NightStep,
                NightRide = c.NightRide.Length == 0 ? null : c.NightRide,
                LandlordReview = c.LandlordReview.Length == 0 ? null : c.LandlordReview,
                SoldHome = c.SoldHome == null ? null : new HomeSaleRecordData
                {
                    CountryId = c.SoldHome.CountryId,
                    TypeId = c.SoldHome.TypeId,
                    CommuneId = c.SoldHome.CommuneId,
                    SoldWeek = c.SoldHome.SoldOn.TotalWeeks,
                    BuyerId = c.SoldHome.BuyerId,
                    Units = c.SoldHome.Units,
                    BoughtUnits = c.SoldHome.BoughtUnits,
                    Price = c.SoldHome.Price,
                    Mortgage = c.SoldHome.Mortgage,
                    Prepayment = c.SoldHome.Prepayment,
                    Broker = c.SoldHome.Broker,
                    Costs = c.SoldHome.Costs,
                    Tax = c.SoldHome.Tax,
                    Net = c.SoldHome.Net,
                    LivedThere = c.SoldHome.LivedThere,
                },
                HomeLoan = c.HomeLoan == null ? null : new HomeLoanData { PersonId = c.HomeLoan.PersonId, Amount = c.HomeLoan.Amount, Week = c.HomeLoan.Week },
                ForeclosedHome = c.ForeclosedHome == null ? null : new HomeForeclosureRecordData
                {
                    CountryId = c.ForeclosedHome.CountryId,
                    TypeId = c.ForeclosedHome.TypeId,
                    CommuneId = c.ForeclosedHome.CommuneId,
                    AuctionedWeek = c.ForeclosedHome.AuctionedOn.TotalWeeks,
                    Price = c.ForeclosedHome.Price,
                    ToBank = c.ForeclosedHome.ToBank,
                    Mortgage = c.ForeclosedHome.Mortgage,
                    Penalty = c.ForeclosedHome.Penalty,
                    Costs = c.ForeclosedHome.Costs,
                    Surplus = c.ForeclosedHome.Surplus,
                    Leftover = c.ForeclosedHome.Leftover,
                    Value = c.ForeclosedHome.Value,
                    LivedThere = c.ForeclosedHome.LivedThere,
                },
                NightsByMonth = c.NightsByMonth.Count == 0 ? null : c.NightsByMonth.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value),
                PoliceReports = c.PoliceReports.Count == 0 ? null : c.PoliceReports.Select(r => new PoliceReportData { Kind = r.Kind, Week = r.Date.TotalWeeks, Filed = r.Filed }).ToList(),
                Fraud = c.Fraud == null ? null : new FraudCaseData
                {
                    Week = c.Fraud.Date.TotalWeeks,
                    Transfer = c.Fraud.Transfer,
                    Loan = c.Fraud.Loan,
                    LoanDebt = c.Fraud.LoanDebt,
                    Stocks = c.Fraud.Stocks,
                    Family = c.Fraud.Family,
                    FamilyId = c.Fraud.FamilyId,
                    HadSomeCare = c.Fraud.HadSomeCare,
                    HadLock = c.Fraud.HadLock,
                    HadKeys = c.Fraud.HadKeys,
                    BlockedInTime = c.Fraud.BlockedInTime,
                    JudgeId = c.Fraud.JudgeId,
                    Claimed = c.Fraud.Claimed,
                    Refunded = c.Fraud.Refunded,
                    GraveFault = c.Fraud.GraveFault,
                    Outcome = c.Fraud.Outcome.Length == 0 ? null : c.Fraud.Outcome,
                },
                Disability = c.Disability == null ? null : new DisabilityData
                {
                    ProposedWeek = c.Disability.Proposed.TotalWeeks, CauseId = c.Disability.CauseId, SequelId = c.Disability.SequelId,
                    Status = c.Disability.Status.ToString(), Degree = c.Disability.Degree.ToString(), SecondOpinion = c.Disability.SecondOpinion,
                    ProposalWeek = c.Disability.ProposalDate?.TotalWeeks, AppliedWeek = c.Disability.Applied?.TotalWeeks, Statement = c.Disability.Statement,
                    HearingWeek = c.Disability.Hearing?.TotalWeeks, DecidedWeek = c.Disability.Decided?.TotalWeeks, AppealWeek = c.Disability.AppealDate?.TotalWeeks,
                    AppealWithExam = c.Disability.AppealWithExam, Folio = c.Disability.Folio, LossPercent = c.Disability.LossPercent,
                    Pension = c.Disability.Pension, Payer = c.Disability.Payer, Step = c.Disability.Step, JobSettled = c.Disability.JobSettled, BoardDoctorId = c.Disability.BoardDoctorId,
                    Aids = c.Disability.Aids.Count == 0 ? null : c.Disability.Aids.Select(a => new DisabilityAidData
                    {
                        AidId = a.AidId, Way = a.Way, RequestedWeek = a.Requested.TotalWeeks, Status = a.Status.ToString(),
                        AppliedWeek = a.Applied?.TotalWeeks, GotWeek = a.Got?.TotalWeeks, RejectionReason = a.RejectionReason,
                    }).ToList(),
                },
                UnemploymentClaim = c.UnemploymentClaim == null ? null : new UnemploymentClaimData
                {
                    StartWeek = c.UnemploymentClaim.Start.TotalWeeks,
                    HasRight = c.UnemploymentClaim.HasRight,
                    Solidarity = c.UnemploymentClaim.Solidarity,
                    SalaryBase = c.UnemploymentClaim.SalaryBase,
                    Finished = c.UnemploymentClaim.Finished,
                    Payments = c.UnemploymentClaim.Payments.Select(p => new UnemploymentPaymentData
                    {
                        Week = p.Date.TotalWeeks,
                        Number = p.Number,
                        Amount = p.Amount,
                        FromSolidarityFund = p.FromSolidarityFund,
                    }).ToList(),
                },
                Account = c.Account == null ? null : new BankAccountData
                {
                    BankId = c.Account.BankId,
                    OpenedWeek = c.Account.Opened.TotalWeeks,
                    Movements = c.Account.Movements.Select(m => new BankMovementData
                    {
                        Week = m.Date.TotalWeeks,
                        Id = m.Id,
                        Amount = m.Amount,
                        Detail = m.Detail,
                    }).ToList(),
                    UnreadNotices = c.Account.UnreadNotices,
                    CreditScore = c.Account.CreditScore,
                    MonthsOnTime = c.Account.MonthsOnTime,
                    ScoreHistory = c.Account.ScoreHistory.ToList(),
                    Card = c.Account.Card,
                    CardLimit = c.Account.CardLimit,
                    CardExpenses = c.Account.CardExpenses.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
                    CardPaysMinimum = !c.Account.CardPaysFull,
                    CardUnbilled = c.Account.CardUnbilled,
                    CardStatement = c.Account.CardStatement,
                    CardStatementPaid = c.Account.CardStatementPaid,
                    CardMovements = c.Account.CardMovements.Select(m => new BankMovementData
                    {
                        Week = m.Date.TotalWeeks,
                        Id = m.Id,
                        Amount = m.Amount,
                        Detail = m.Detail,
                    }).ToList(),
                    Goals = c.Account.Goals.Select(g => new SavingsGoalData
                    {
                        Id = g.Id,
                        KindId = g.KindId,
                        Target = g.Target,
                        ProductId = g.ProductId,
                        Balance = g.Balance,
                        TermDays = g.TermDays,
                        MaturityWeek = g.Maturity?.TotalWeeks,
                        FixedRate = g.FixedRate,
                        WithdrawAtMaturity = g.WithdrawAtMaturity,
                        Met = g.Met,
                    }).ToList(),
                    NextGoalId = c.Account.NextGoalId,
                    AsideRate = c.Account.AsideRate,
                },
                Debts = c.Debts.Select(d => new DebtData
                {
                    TypeId = d.TypeId,
                    Balance = d.Balance,
                    RemainingInstallments = d.RemainingInstallments,
                    TotalInstallments = d.TotalInstallments,
                    MonthsLate = d.MonthsLate,
                    PriceIndex = d.PriceIndex,
                    AnnualRate = d.AnnualRate,
                }).ToList(),
                LastDebtPayment = c.LastDebtPayment,
                Delinquent = c.Delinquent,
                Relationships = c.Relationships.Select(r => new RelationshipData
                {
                    OtherId = r.OtherId,
                    Affection = r.Affection,
                    Trust = r.Trust,
                    Respect = r.Respect,
                    Resentment = r.Resentment,
                    Bond = r.Bond.ToString(),
                    LastTogetherWeek = r.LastTogetherWeek,
                }).ToList(),
                EducationStageId = c.EducationStageId,
                Flags = c.Flags.ToList(),
                WorkStatus = c.WorkStatus?.ToString(),
                CoupleStage = c.CoupleStage?.ToString(),
                CoupleSinceWeek = c.CoupleSince?.TotalWeeks,
                LatePartnerId = c.LatePartnerId,
                InterestingPeople = c.InterestingPeople.Count == 0 ? null : c.InterestingPeople
                    .Select(p => new InterestingPersonData { PersonId = p.PersonId, Source = p.Source, SinceWeek = p.Since.TotalWeeks, Declines = p.Declines })
                    .ToList(),
                Studies = c.Studies == null ? null : new StudiesData
                {
                    CareerId = c.Studies.CareerId,
                    LevelId = c.Studies.LevelId,
                    Institution = c.Studies.Institution,
                    RequiredSemesters = c.Studies.RequiredSemesters,
                    CompletedSemesters = c.Studies.CompletedSemesters,
                    WeeksIntoSemester = c.Studies.WeeksIntoSemester,
                    GradedSemesters = c.Studies.GradedSemesters,
                    Preparation = c.Studies.Preparation,
                    LastMarksSemester = c.Studies.LastMarksSemester,
                    SemestersTaken = c.Studies.SemestersTaken,
                    LastMarks = new SortedDictionary<string, double>(c.Studies.LastMarks),
                    SemesterAverages = c.Studies.SemesterAverages.ToList(),
                    ProjectDeliveries = new SortedDictionary<string, List<int>>(c.Studies.ProjectDeliveries.ToDictionary(p => p.Key, p => p.Value.ToList()), System.StringComparer.Ordinal),
                },
                Routine = c.Routine == null ? null : new RoutineData
                {
                    StageKey = c.Routine.StageKey,
                    Confirmed = c.Routine.Confirmed,
                    Slots = c.Routine.Slots.ToList(),
                },
                FreeTime = c.FreeTime == null ? null : new FreeTimeData
                {
                    MonthKey = c.FreeTime.MonthKey,
                    Used = c.FreeTime.Used,
                    Done = c.FreeTime.Done.ToList(),
                },
                OwnRules = c.OwnRules.Count == 0 ? null : c.OwnRules.Select(r => new OwnRuleData
                {
                    Key = r.Key, Choice = r.Choice, TimesUsed = r.TimesUsed, LastUsedWeek = r.LastUsed?.TotalWeeks,
                }).ToList(),
                Wishes = c.Wishes.Count == 0 ? null : c.Wishes.Select(w => new WishData
                {
                    WishId = w.WishId, StageKey = w.StageKey, SinceWeek = w.Since.TotalWeeks, PersonId = w.PersonId,
                    Highlighted = w.Highlighted, State = (int)w.State, ClosedWeek = w.Closed?.TotalWeeks,
                }).ToList(),
                SchoolClass = c.SchoolClass == null ? null : new SchoolClassData
                {
                    StageId = c.SchoolClass.StageId, Level = c.SchoolClass.Level, Letter = c.SchoolClass.Letter,
                    SchoolYear = c.SchoolClass.SchoolYear, Students = c.SchoolClass.Students,
                    TeacherId = c.SchoolClass.TeacherId, ClassmateIds = c.SchoolClass.ClassmateIds.ToList(), LeftIds = c.SchoolClass.LeftIds.ToList(),
                },
                Team = c.Team == null ? null : new WorkTeamData
                {
                    BossId = c.Team.BossId, ColleagueIds = c.Team.ColleagueIds.ToList(), LeftIds = c.Team.LeftIds.ToList(), MonthsInJob = c.Team.MonthsInJob,
                    RecommendedIds = c.Team.RecommendedIds.ToList(),
                },
                SchoolRecord = c.SchoolRecord == null ? null : new SchoolRecordData
                {
                    Marks = c.SchoolRecord.Marks.Count == 0 ? null : c.SchoolRecord.Marks.ToDictionary(m => m.Key, m => m.Value.ToList()),
                    YearAverages = c.SchoolRecord.YearAverages.Count == 0 ? null : c.SchoolRecord.YearAverages.ToList(),
                    LastFinals = c.SchoolRecord.LastFinals.Count == 0 ? null : c.SchoolRecord.LastFinals.ToDictionary(f => f.Key, f => f.Value),
                    RepeatedYears = c.SchoolRecord.RepeatedYears,
                    TestSubjectId = c.SchoolRecord.TestSubjectId,
                    TestWeek = c.SchoolRecord.TestWeek,
                    TestPreparation = c.SchoolRecord.TestPreparation,
                    TestMark = c.SchoolRecord.TestMark,
                    TestReturnedWeek = c.SchoolRecord.TestReturnedWeek,
                    TestMakeup = c.SchoolRecord.TestMakeup,
                    TestCheating = c.SchoolRecord.TestCheating,
                    TestCaught = c.SchoolRecord.TestCaught,
                    Absences = c.SchoolRecord.Absences,
                    WorkshopId = c.SchoolRecord.WorkshopId,
                    CouncilRole = c.SchoolRecord.CouncilRole,
                    CouncilVoteWeek = c.SchoolRecord.CouncilVoteWeek,
                    CouncilResult = c.SchoolRecord.CouncilResult,
                    Mastery = c.SchoolRecord.Mastery.Count == 0 ? null : c.SchoolRecord.Mastery.ToDictionary(m => m.Key, m => m.Value),
                    LastMastery = c.SchoolRecord.LastMastery.Count == 0 ? null : c.SchoolRecord.LastMastery.ToDictionary(m => m.Key, m => m.Value),
                    MasteryYear = c.SchoolRecord.MasteryYear,
                    LastStudiedWeek = c.SchoolRecord.LastStudiedWeek.Count == 0 ? null : c.SchoolRecord.LastStudiedWeek.ToDictionary(m => m.Key, m => m.Value),
                    SeenQuestions = c.SchoolRecord.SeenQuestions.Count == 0 ? null : c.SchoolRecord.SeenQuestions.ToList(),
                    StudySessions = c.SchoolRecord.StudySessions,
                    AdmissionNem = c.SchoolRecord.AdmissionNem,
                    AdmissionRanking = c.SchoolRecord.AdmissionRanking,
                    AdmissionTests = c.SchoolRecord.AdmissionTests.Count == 0 ? null : c.SchoolRecord.AdmissionTests.ToDictionary(m => m.Key, m => m.Value),
                    LastAdmissionTests = c.SchoolRecord.LastAdmissionTests.Count == 0 ? null : c.SchoolRecord.LastAdmissionTests.ToDictionary(m => m.Key, m => m.Value),
                    AdmissionAttempts = c.SchoolRecord.AdmissionAttempts,
                },
                Degrees = c.Degrees.ToList(),
                IsAlive = c.IsAlive,
                DeathWeek = c.DeathDate?.TotalWeeks,
                DeathCauseId = c.DeathCauseId,
            };
        }

        private static List<MoneyLineData> WriteLines(IEnumerable<PayslipLine> lines) =>
            lines.Select(l => new MoneyLineData { Id = l.Id, Amount = l.Amount }).ToList();

        private static SeedData WriteSeed(Seed s)
        {
            return new SeedData
            {
                Id = s.Id,
                TypeId = s.TypeId,
                Polarity = s.Polarity.ToString(),
                OwnerId = s.OwnerId,
                PlantedWeek = s.PlantedDate.TotalWeeks,
                OwnerAgeAtPlanting = s.OwnerAgeAtPlanting,
                ParentSeedId = s.ParentSeedId,
                ExpiresAfterWeeks = s.ExpiresAfterWeeks,
                MinWeeksDormant = s.MinWeeksDormant,
                Heritable = s.Heritable,
                PossibleEvents = s.PossibleEvents.ToList(),
                Witnesses = s.Witnesses.ToList(),
                Strength = s.Strength,
                State = s.State.ToString(),
                AwakenedWeek = s.AwakenedDate?.TotalWeeks,
                ClosedWeek = s.ClosedDate?.TotalWeeks,
                OriginEventId = s.Origin?.EventId,
                OriginOption = s.Origin?.OptionTextKey,
                OriginPlace = s.Origin?.PlaceKey,
                OriginPersonId = s.Origin?.PersonId,
            };
        }

        private static EconomyData WriteEconomy(CountryEconomy e)
        {
            return new EconomyData
            {
                CountryId = e.CountryId,
                RegimeId = e.RegimeId,
                PhaseId = e.PhaseId,
                AnnualInflation = e.AnnualInflation,
                PriceIndex = e.PriceIndex,
                IndexHistory = e.IndexHistory.ToList(),
            };
        }

        private static LawChangeData WriteLaw(string key, Value value)
        {
            int separator = key.IndexOf('|');
            var data = new LawChangeData { CountryId = key.Substring(0, separator), LawId = key.Substring(separator + 1) };
            switch (value.Kind)
            {
                case ValueKind.Bool:
                    data.Kind = "bool";
                    data.Bool = value.AsBool("ley");
                    break;
                case ValueKind.Number:
                    data.Kind = "number";
                    data.Number = value.AsNumber("ley");
                    break;
                case ValueKind.Text:
                    data.Kind = "text";
                    data.Text = value.AsText("ley");
                    break;
                default:
                    throw new System.InvalidOperationException($"La ley '{data.LawId}' tiene un valor que no se puede guardar ({value.Kind}).");
            }

            return data;
        }

        /// <summary>La cara como lista de números (ver <see cref="CharacterData.Face"/>).</summary>
        internal static List<int>? FaceOf(Face? f) => f == null ? null : new List<int>
        {
            f.SkinTone,
            (int)f.EyesFromMother,
            (int)f.EyesFromFather,
            (int)f.HairFromMother,
            (int)f.HairFromFather,
            f.Width,
            f.Chin,
            f.Nose,
            f.Lips,
            f.Cheekbones,
            f.EyeSize,
            f.ThickBrows ? 1 : 0,
            f.GrayFromAge,
            f.GlassesFromAge ?? -1,
            (int)f.HairStyle,
            (int)f.Beard,
            f.GlassesChoice.HasValue ? (f.GlassesChoice.Value ? 1 : 0) : -1,
            f.Chosen ? 1 : 0,
        };

        private static JobData? JobOf(Job? job) => job == null ? null : new JobData
        {
            Kind = job.Kind.ToString(),
            BaseSalary = job.BaseSalary,
            AdjustedPriceIndex = job.AdjustedPriceIndex,
            MonthsSinceAdjustment = job.MonthsSinceAdjustment,
            AreaId = job.Position?.AreaId,
            PositionId = job.Position?.PositionId,
            MonthsInPosition = job.MonthsInPosition,
            MonthsInJob = job.MonthsInJob,
            Performance = job.Performance,
            GoalPercent = job.GoalPercent,
            MonthsUnderGoal = job.MonthsUnderGoal,
            MonthsOnGoal = job.MonthsOnGoal,
            Warnings = job.Warnings,
            VariablePay = job.VariablePay,
            Tips = job.Tips,
            Challenge = job.Challenge,
            VacationDays = job.VacationDays,
            LeavingWeek = job.LeavingWeek,
            CompanyId = job.CompanyId,
            HalfTime = job.HalfTime,
            ContractPending = !job.ContractSet,
            ContractEndMonth = job.ContractEndMonth,
            ContractRenewals = job.ContractRenewals,
            TasksWeek = job.TasksWeek,
            Tasks = job.Tasks.Select(t => new WorkTaskData { Id = t.Id, DueWeek = t.DueWeek, Postponed = t.Postponed, Result = t.Result }).ToList(),
        };

        /// <summary>Una compra de casa guardada (la que está viendo o la de la casa que ya es suya).</summary>
        private static HomePurchaseData PurchaseData(Economy.HomePurchase purchase)
        {
            return new HomePurchaseData
            {
                ListingId = purchase.ListingId,
                CommuneId = purchase.CommuneId,
                TypeId = purchase.TypeId,
                UnitPrice = purchase.UnitPrice,
                BaseCommonFees = purchase.BaseCommonFees,
                Floor = purchase.Floor,
                AgentId = purchase.AgentId,
                VisitWeek = purchase.VisitDate.TotalWeeks,
                Stage = purchase.Stage.ToString(),
                OfferUnitPrice = purchase.OfferUnitPrice,
                AnswerWeek = purchase.AnswerDate?.TotalWeeks,
                AgreedUnitPrice = purchase.AgreedUnitPrice,
                DownShare = purchase.DownShare,
                Years = purchase.Years,
                WithPartner = purchase.WithPartner,
                PartnerAnswerWeek = purchase.PartnerAnswerDate?.TotalWeeks,
                PartnerAgreed = purchase.PartnerAgreed,
                Requests = purchase.Requests.Count == 0 ? null : purchase.Requests
                    .Select(r => new MortgageRequestData { BankId = r.BankId, AnswerWeek = r.AnswerDate.TotalWeeks, Result = r.Result, Seen = r.Seen }).ToList(),
                FamilyHelp = purchase.FamilyHelp.Count == 0 ? null : purchase.FamilyHelp
                    .Select(h => new FamilyHelpRequestData { PersonId = h.PersonId, Role = h.Role, AnswerWeek = h.AnswerDate.TotalWeeks, Asked = h.Asked, Amount = h.Amount }).ToList(),
                PaidWith = purchase.PaidWith,
                Paperwork = purchase.Paperwork is Economy.HomePaperwork p ? new HomePaperworkData
                {
                    PromiseWeek = p.PromiseDate.TotalWeeks, ApprovalExpiresWeek = p.ApprovalExpires?.TotalWeeks, PromiseSigned = p.PromiseSigned,
                    SigningDeadlineWeek = p.SigningDeadline?.TotalWeeks, Deposit = p.Deposit, RefundClause = p.RefundClause, AskedClause = p.AskedClause,
                    AnswerWeek = p.AnswerDate?.TotalWeeks, ClauseRefused = p.ClauseRefused, AppraisalWeek = p.AppraisalDate?.TotalWeeks,
                    AppraisalUnit = p.AppraisalUnit, DiscountAsked = p.DiscountAsked, DiscountRefused = p.DiscountRefused,
                    TitlesWeek = p.TitlesDate?.TotalWeeks, TitleProblem = p.TitleProblem, WaitingFix = p.WaitingFix, TitlesDone = p.TitlesDone,
                    Pending = p.Pending, PendingSinceWeek = p.PendingSince?.TotalWeeks,
                    SigningWeek = p.SigningDate?.TotalWeeks, Postponed = p.Postponed, DeadlineWarned = p.DeadlineWarned, Signed = p.Signed,
                    LoanUnits = p.LoanUnits, CostsPaid = p.CostsPaid, RegistryWeek = p.RegistryDate?.TotalWeeks, Registered = p.Registered,
                    Folio = p.Folio, Number = p.Number, KeysWeek = p.KeysDate?.TotalWeeks, DeedChecked = p.DeedChecked, FakeSeller = p.FakeSeller,
                } : null,
                Secret = purchase.Secret,
                NeighborAsked = purchase.NeighborAsked,
                NeighborVisit = purchase.NeighborVisit,
            };
        }

        private static FamilyGroupData FamilyGroup(Devices.FamilyGroup group) => new FamilyGroupData
        {
            JournalCursor = group.JournalCursor,
            Unread = group.Unread,
            Awaiting = group.Awaiting,
            AwaitingFrom = group.AwaitingFrom,
            AwaitingSinceWeek = group.AwaitingSince.TotalWeeks,
            AwaitingSeen = group.AwaitingSeen,
            LastAskedWeek = group.LastAsked?.TotalWeeks,
            Pinned = group.Pinned,
            PinnedBy = group.PinnedBy,
            SwappedWeek = group.SwappedOn?.TotalWeeks,
            AskedSwapWeek = group.AskedSwapOn?.TotalWeeks,
            Messages = group.Messages.Select(m => new GroupMessageData
            {
                Week = m.Date.TotalWeeks,
                TextKey = m.TextKey,
                AuthorId = m.AuthorId,
                Yes = m.Yes.Count == 0 ? null : m.Yes.ToList(),
                No = m.No.Count == 0 ? null : m.No.ToList(),
                PhotoIds = m.PhotoIds.Count == 0 ? null : m.PhotoIds.ToList(),
                PhotoDue = m.PhotoDue,
                AboutId = m.AboutId,
            }).ToList(),
            Sent = group.Sent.Select(p => new GroupSentData { Id = p.Key, Times = p.Value.Times, LastWeek = p.Value.LastWeek }).ToList(),
        };

        /// <summary>El directo de MiTubo en curso o su resumen, para guardarlo.</summary>
        private static MiTuboLiveData? LiveOf(Devices.MiTuboLive? live) => live == null ? null : new MiTuboLiveData
        {
            CategoryId = live.CategoryId,
            Goal = live.Goal,
            Week = live.Date.TotalWeeks,
            Number = live.Number,
            GoalAmount = live.GoalAmount,
            ModeratorId = live.ModeratorId,
            Notify = live.Notify,
            SlowChat = live.SlowChat,
            Step = live.Step,
            Viewers = live.Viewers,
            Peak = live.Peak,
            ViewerSum = live.ViewerSum,
            Mood = live.Mood,
            Visitors = live.Visitors,
            Ask = live.Ask,
            PollFirst = live.PollFirst,
            Raised = live.Raised,
            Paid = live.Paid,
            NewSubscribers = live.NewSubscribers,
            Finished = live.Finished,
            GoalMet = live.GoalMet,
            Present = live.Present.ToList(),
            Done = live.Done.OrderBy(k => k, System.StringComparer.Ordinal).ToList(),
            Poll = live.Poll.ToList(),
            Lines = live.Lines.Select(l => new MiTuboLiveLineData
            {
                Kind = l.Kind,
                TextKey = l.TextKey,
                AuthorId = l.AuthorId,
                ChannelId = l.ChannelId,
                Seed = l.Seed,
                Amount = l.Amount,
            }).ToList(),
        };
    }
}
