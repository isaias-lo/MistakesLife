using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Saving
{
    /// <summary>Arma un mundo a partir de los datos guardados.</summary>
    internal static class WorldReader
    {
        public static World Read(WorldData data, ContentDatabase content)
        {
            var world = new World(data.Seed, Date(data.Week), data.RandomState);

            // Los personajes se agregan en el mismo orden en que se guardaron:
            // los sistemas los recorren en ese orden, y así la vida sigue igual.
            foreach (CharacterData c in data.Characters)
            {
                world.AddCharacter(ReadCharacter(c));
            }

            if (!world.TryGetCharacter(data.PlayerId, out _))
            {
                throw new SaveFormatException($"La partida guardada no tiene al jugador (personaje {data.PlayerId}).");
            }

            world.RestoreState(data.PlayerId, data.NextCharacterId, data.FormerPlayers);

            foreach (SeedData s in data.Seeds)
            {
                ReadSeed(world.Seeds, s, content);
            }

            world.Seeds.RestoreCounters(data.NextSeedId, data.SeedAwakenings.Select(Date));

            foreach (CompanyData co in data.Companies)
            {
                var company = new Company(co.Id, co.CountryId, co.CareerId, co.SizeId, co.NameId, Date(co.FoundedWeek))
                {
                    ClosedDate = co.ClosedWeek.HasValue ? Date(co.ClosedWeek.Value) : (GameDate?)null,
                };
                world.RestoreCompany(company);
            }

            world.NextCompanyIdValue = System.Math.Max(world.NextCompanyIdValue, data.NextCompanyId);

            foreach (StockMarketData m in data.StockMarkets)
            {
                var market = new StockMarket(m.CountryId, m.Index) { PhaseId = m.PhaseId };
                market.Restore(m.IndexDays, m.IndexWeeks);
                foreach (StockQuoteData q in m.Quotes)
                {
                    var quote = new StockQuote(q.InstrumentId, q.Price) { CompanyId = q.CompanyId, GeneralManagerId = q.GeneralManagerId, ChairId = q.ChairId, LastDividend = q.LastDividend };
                    quote.Restore(q.DayCloses, q.WeekCloses);
                    if (q.Succession is ManagerSuccessionData s)
                    {
                        quote.Succession = new ManagerSuccession(s.CandidateId, s.RivalId, s.OutgoingId, new GameDate(s.InterviewWeek), new GameDate(s.DecisionWeek), s.ViaContacts)
                        {
                            Answer = s.Answer, Decided = s.Decided, Won = s.Won,
                        };
                    }

                    market.Add(quote);
                }

                market.RestoreEvents(m.DaysClosed, m.Events.Select(e => new StockMarketEvent(Date(e.Week), e.Day, e.InstrumentId, e.EventId, e.Change)));
                market.RestoreTips(
                    m.Upcoming.Select(u => new StockUpcomingEvent(Date(u.Week), u.WeekDay, u.InstrumentId, u.EventId, u.Effect)),
                    m.Tips.Select(t => new StockTip(Date(t.Week), t.ToId, t.FromId, t.InstrumentId, t.Up, t.Inside, t.Real)
                    {
                        Gain = t.Gain, Checked = t.Checked, CaseOpened = t.CaseOpenedWeek.HasValue ? Date(t.CaseOpenedWeek.Value) : (GameDate?)null, Questioned = t.Questioned, Fine = t.Fine,
                    }));
                market.RestoreMeetings(m.Meetings.Select(j => new StockMeeting(j.CharacterId, j.InstrumentId, Date(j.Week), j.Dividend)
                {
                    Vote = (StockMeetingVote)j.Vote, Director = (StockMeetingDirector)j.Director, Held = j.Held, Units = j.Units, InFavor = j.InFavor, InPerson = j.InPerson, Question = j.Question,
                }));

                world.AddStockMarket(market);
            }

            foreach (EconomyData e in data.Economies)
            {
                var economy = new CountryEconomy(e.CountryId, e.RegimeId, e.AnnualInflation) { PhaseId = e.PhaseId };
                economy.Restore(e.PriceIndex, e.IndexHistory);
                world.AddEconomy(economy);
            }

            foreach (LawChangeData law in data.LawChanges)
            {
                world.RestoreLawChange(law.CountryId + "|" + law.LawId, ReadLaw(law));
            }

            foreach (JournalData j in data.Journal)
            {
                world.RestoreJournal(new JournalEntry(Date(j.Week), j.CharacterId, j.TextKey));
            }

            foreach (NewsData n in data.News)
            {
                world.AddNews(new NewsRecord(Date(n.Week), n.NewsId, n.CountryId, n.CityId, n.TextKey));
            }

            foreach (CourtCaseData c in data.CourtCases)
            {
                var courtCase = new Courts.CourtCase(c.Id, c.TypeId, c.Rit, c.OwnerId, c.OtherPartyId, Date(c.OpenedWeek));
                courtCase.Restore(c.StageIndex, Date(c.StageStartedWeek), c.ClosedWeek.HasValue ? Date(c.ClosedWeek.Value) : (GameDate?)null, c.Outcome, c.Amount);
                world.AddCourtCase(courtCase);
            }

            foreach (PendingEventData p in data.PendingEvents)
            {
                // Un evento que ya no está en los paquetes (se retiró) no se puede
                // mostrar: se descarta y la vida sigue.
                if (!content.TryGetEvent(p.EventId, out _))
                {
                    continue;
                }

                world.AddPendingEvent(new PendingEvent(p.EventId, p.CharacterId, Date(p.Week), p.SeedId, p.AvailableOptions.ToList(), p.PersonId));
            }

            foreach (PendingEventData p in data.Cards ?? new List<PendingEventData>())
            {
                // Una carta de un evento retirado, o que ya no es carta, se descarta.
                if (!content.TryGetEvent(p.EventId, out Content.EventDefinition? card) || card == null || !card.Card)
                {
                    continue;
                }

                world.AddCard(new PendingEvent(p.EventId, p.CharacterId, Date(p.Week), p.SeedId, p.AvailableOptions.ToList(), p.PersonId));
            }

            foreach (EventRecordData e in data.EventHistory)
            {
                world.RecordEvent(new EventRecord(Date(e.Week), e.EventId, e.CharacterId, e.ChosenOption, e.PersonId, e.ByHabit));
            }

            world.Pace = data.Pace == (int)LifePace.Agile ? LifePace.Agile : LifePace.Intense;
            world.NextPace = data.NextPace.HasValue ? (data.NextPace.Value == (int)LifePace.Agile ? LifePace.Agile : LifePace.Intense) : (LifePace?)null;
            foreach (string eventId in data.DecideYourself ?? new List<string>())
            {
                world.SetDecideYourself(eventId, true);
            }

            foreach (int personId in data.PausePeople ?? new List<int>())
            {
                world.SetPausePerson(personId, true);
            }

            foreach (string topic in data.QuietTopics ?? new List<string>())
            {
                world.SetQuietTopic(topic, true);
            }

            world.TookOverDate = data.TookOverWeek.HasValue ? Date(data.TookOverWeek.Value) : (GameDate?)null;

            return world;
        }

        private static Character ReadCharacter(CharacterData d)
        {
            if (d.Personality.Count != 5)
            {
                throw new SaveFormatException($"El personaje {d.Id} no tiene sus cinco rasgos de personalidad.");
            }

            var p = d.Personality;
            var character = new Character(
                d.Id,
                d.FirstName,
                d.LastName,
                Parse<Sex>(d.Sex),
                Date(d.BirthWeek),
                new Personality(p[0], p[1], p[2], p[3], p[4]),
                new Stats(d.Health, d.Happiness, d.Smarts, d.Energy ?? Stats.StartingEnergy, d.Looks ?? Stats.UnknownLooks))
            {
                Gender = Parse<Gender>(d.Gender),
                GenderIdentity = Parse<Gender>(d.GenderIdentity),
                Orientation = Parse<Orientation>(d.Orientation),
                MotherId = d.MotherId,
                FatherId = d.FatherId,
                SecondParentId = d.SecondParentId,
                Adopted = d.Adopted,
                PartnerId = d.PartnerId,
                SpouseId = d.SpouseId,
                UnionTypeId = d.UnionTypeId,
                WeddingDate = d.WeddingWeek.HasValue ? Date(d.WeddingWeek.Value) : (GameDate?)null,
                PropertyRegime = d.PropertyRegime,
                MoneyAtUnion = d.MoneyAtUnion,
                LivesWithId = d.LivesWithId,
                InheritedLooks = d.InheritedLooks,
                Face = FaceOf(d.Face),
                SharedCustody = d.SharedCustody,
                Upbringing = d.Upbringing == null ? Upbringing.Parents : Parse<Upbringing>(d.Upbringing),
                HouseholdLevel = d.HouseholdLevel,
                Money = d.Money,
                MonthsInRed = d.MonthsInRed,
                SadMonths = d.SadMonths,
                WeakMonths = d.WeakMonths,
                LastCheckup = d.LastCheckupWeek.HasValue ? Date(d.LastCheckupWeek.Value) : (GameDate?)null,
                Untreated = d.Untreated == null ? null : new Health.UntreatedIllness(d.Untreated.DiagnosisId, Date(d.Untreated.SinceWeek))
                {
                    Months = d.Untreated.Months, Serious = d.Untreated.Serious,
                },
                UnpaidBills = d.UnpaidBills,
                Lease = d.Lease == null ? null : new Lease(d.Lease.TypeId, d.Lease.CommuneId, d.Lease.BaseRent, d.Lease.AdjustedPriceIndex, d.Lease.MonthsLeft, d.Lease.Deposit)
                {
                    MonthsSinceAdjustment = d.Lease.MonthsSinceAdjustment,
                    BaseCommonFees = d.Lease.BaseCommonFees,
                    PrepaidMonths = d.Lease.PrepaidMonths,
                    GuarantorId = d.Lease.GuarantorId,
                    NoticeGivenOn = Week(d.Lease.NoticeWeek),
                    RoommateAdWeek = d.Lease.RoommateAdWeek,
                }.WithRoommates(d.Lease.RoommateIds, d.Lease.AdRoommateIds, d.Lease.ApplicantIds),
                GroceryBasketId = d.GroceryBasketId,
                HealthPlanId = d.HealthPlanId,
                LastHealthCareDate = d.LastHealthCareWeek.HasValue ? Date(d.LastHealthCareWeek.Value) : (GameDate?)null,
                PensionFund = d.PensionFund,
                ContributedMonths = d.ContributedMonths,
                PensionSalaryBase = d.PensionSalaryBase,
                Pension = d.Pension,
                ReceivesUniversalPension = d.ReceivesUniversalPension,
                LastPensionPayment = d.LastPensionPayment,
                UnemploymentFund = d.UnemploymentFund,
                UnemploymentContributions = d.UnemploymentContributions,
                UnemploymentSalaryBase = d.UnemploymentSalaryBase,
                LastDebtPayment = d.LastDebtPayment,
                Delinquent = d.Delinquent,
                EducationStageId = d.EducationStageId,
                LastExpenses = ReadLines(d.LastExpenses),
            };

            if (d.CountryId != null && d.CityId != null && d.CommuneId != null)
            {
                character.Residence = new Residence(d.CountryId, d.CityId, d.CommuneId);
            }

            // El último trabajo va primero: al poner el actual no debe cambiar.
            character.LastJob = JobOf(d.LastJob);
            character.Job = JobOf(d.Job);
            character.PendingInheritance = d.PendingInheritance;
            character.HeldInheritance = d.HeldInheritance;
            character.InheritedHomeShare = d.InheritedHomeShare;
            character.Will = WillData.To(d.Will);
            character.WillDraft = WillData.To(d.WillDraft);
            foreach (FamilyPhotoData f in d.FamilyPhotos ?? new List<FamilyPhotoData>())
            {
                character.FamilyPhotos.Add(new FamilyPhoto(new GameDate(f.Week), f.Age, f.People ?? new List<int>(), f.CommuneId ?? string.Empty));
            }

            foreach (InheritanceRecordData i in d.Inheritances ?? new List<InheritanceRecordData>())
            {
                var inheritance = new InheritanceRecord(i.DeceasedId, new GameDate(i.Week))
                {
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
                    PriceIndex = i.PriceIndex > 0 ? i.PriceIndex : 1,
                    HomeShare = i.HomeShare,
                    HomeChoice = i.HomeChoice ?? string.Empty,
                    Keepsake = i.Keepsake ?? string.Empty,
                    Will = WillData.To(i.Will),
                    FoundationShare = i.FoundationShare,
                    SharedWithLeftOut = i.SharedWithLeftOut,
                };
                foreach (KeyValuePair<int, decimal> share in i.Shares ?? new Dictionary<int, decimal>())
                {
                    inheritance.Shares[share.Key] = share.Value;
                }

                character.Inheritances.Add(inheritance);
            }

            foreach (MedicalEntryData entry in d.MedicalRecord ?? new List<MedicalEntryData>())
            {
                character.MedicalRecord.Add(new Health.MedicalEntry(entry.DiagnosisId, Date(entry.Week), entry.State, entry.DoctorId, entry.PlaceId, entry.Causes)
                {
                    MedicineForm = entry.MedicineForm,
                    MedicinePaid = entry.MedicinePaid,
                });
            }

            if (d.HomePurchase is HomePurchaseData home)
            {
                character.HomePurchase = Purchase(home);
            }

            if (d.Home is OwnedHomeData owned)
            {
                character.Home = new Economy.OwnedHome(Purchase(owned.Purchase), Date(owned.KeysWeek))
                {
                    LivesThere = owned.LivesThere,
                    LastTenantId = owned.LastTenantId,
                    RescheduledWeek = owned.RescheduledWeek,
                    RescheduleAskedWeek = owned.RescheduleAskedWeek,
                    InsuredSince = owned.InsuredSince,
                    InsuranceClaimWeek = owned.InsuranceClaimWeek,
                    InsurancePaid = owned.InsurancePaid,
                    PartnerPaysId = owned.PartnerPaysId,
                    PartnerRefusedWeek = owned.PartnerRefusedWeek,
                    MoveDate = Week(owned.MoveWeek),
                    MovedOn = Week(owned.MovedWeek),
                };
                if (owned.Rental is HomeRentalData rental)
                {
                    var homeRental = new Economy.HomeRental
                    {
                        BaseRent = rental.BaseRent,
                        AdjustedPriceIndex = rental.AdjustedPriceIndex,
                        MonthsSinceAdjustment = rental.MonthsSinceAdjustment,
                        PriceStep = rental.PriceStep,
                        DepositMonths = rental.DepositMonths,
                        ByBroker = rental.ByBroker,
                        ListedWeek = rental.ListedWeek,
                        TenantId = rental.TenantId,
                        StartedOn = Week(rental.StartedWeek),
                        Deposit = rental.Deposit,
                        EndsOn = Week(rental.EndsWeek),
                        StopsPayingMonth = rental.StopsPayingMonth,
                        MonthsIn = rental.MonthsIn,
                        Trouble = Enum.TryParse(rental.Trouble, out Economy.RentTroubleStage trouble) ? trouble : Economy.RentTroubleStage.None,
                        MonthsOwed = rental.MonthsOwed,
                        Owed = rental.Owed,
                        InstallmentsOffered = rental.InstallmentsOffered,
                        Installment = rental.Installment,
                        InstallmentsLeft = rental.InstallmentsLeft,
                        SuedOn = Week(rental.SuedWeek),
                        EvictionOn = Week(rental.EvictionWeek),
                        EarlyRestitution = rental.EarlyRestitution,
                        CopiedRent = rental.CopiedRent,
                        CopyVictimId = rental.CopyVictimId,
                        CopyReported = rental.CopyReported,
                        CopyFiled = rental.CopyFiled,
                        AdjustAskIndex = rental.AdjustAskIndex,
                        AdjustFromIndex = rental.AdjustFromIndex,
                    };
                    homeRental.ApplicantIds.AddRange(rental.ApplicantIds ?? new List<int>());
                    character.Home.Rental = homeRental;
                }

                if (owned.Sale is HomeSaleData sold)
                {
                    var sale = new Economy.HomeSale
                    {
                        AskedUnits = sold.AskedUnits,
                        PriceStep = sold.PriceStep,
                        ByBroker = sold.ByBroker,
                        ListedWeek = sold.ListedWeek,
                        OffersWeek = sold.OffersWeek,
                        Lowered = sold.Lowered,
                        FirstAskedUnits = sold.FirstAskedUnits,
                        Unsolicited = sold.Unsolicited,
                        BuyerId = sold.BuyerId,
                        AgreedUnits = sold.AgreedUnits,
                        AgreedOn = Week(sold.AgreedWeek),
                        Step = sold.Step,
                        StepEndsOn = Week(sold.StepEndsWeek),
                        WillFall = sold.WillFall,
                        DepositReceived = sold.DepositReceived,
                        Falls = sold.Falls,
                    };
                    sale.OfferIds.AddRange(sold.OfferIds ?? new List<int>());
                    character.Home.Sale = sale;
                }

                if (owned.Foreclosure is HomeForeclosureData lawsuit)
                {
                    character.Home.Foreclosure = new Economy.HomeForeclosure
                    {
                        CollectorId = lawsuit.CollectorId,
                        SuedWeek = lawsuit.SuedWeek,
                        ReceptorId = lawsuit.ReceptorId,
                        Owed = lawsuit.Owed,
                        MonthsOwed = lawsuit.MonthsOwed,
                        Penalty = lawsuit.Penalty,
                        Costs = lawsuit.Costs,
                        AuctionWeek = lawsuit.AuctionWeek,
                        Minimum = lawsuit.Minimum,
                        NoticeSent = lawsuit.NoticeSent,
                        Deserted = lawsuit.Deserted,
                        Step = lawsuit.Step ?? string.Empty,
                        StepWeek = lawsuit.StepWeek,
                        HandoverWeek = lawsuit.HandoverWeek,
                    };
                    character.Home.Foreclosure.AskedIds.AddRange(lawsuit.AskedIds ?? new System.Collections.Generic.List<int>());
                }
            }

            if (d.Appointment != null)
            {
                character.Appointment = new Health.MedicalVisit(Date(d.Appointment.Week), d.Appointment.PlaceId, d.Appointment.DoctorId);
            }

            foreach (MedicalVisitData visit in d.MedicalVisits ?? new List<MedicalVisitData>())
            {
                character.MedicalVisits.Add(new Health.MedicalVisit(Date(visit.Week), visit.PlaceId, visit.DoctorId));
            }

            foreach (SickLeaveData leave in d.SickLeaves ?? new List<SickLeaveData>())
            {
                if (!Enum.TryParse(leave.Status, out Health.SickLeaveStatus status))
                {
                    throw new SaveFormatException($"Estado de licencia médica desconocido: '{leave.Status}'.");
                }

                var sickLeave = new Health.SickLeave(Date(leave.Week), leave.Days, leave.CauseId, leave.Folio, leave.PrivatePlan, leave.DailyPay, status, leave.WorkRelated);
                sickLeave.Restore(leave.DecidedWeek.HasValue ? Date(leave.DecidedWeek.Value) : (GameDate?)null,
                    leave.AppealWeek.HasValue ? Date(leave.AppealWeek.Value) : (GameDate?)null, leave.AppealWithReport, leave.PaidDays, leave.Ended);
                character.SickLeaves.Add(sickLeave);
            }

            foreach (TherapyData data in d.Therapies ?? new List<TherapyData>())
            {
                var therapy = new Health.Therapy(data.FormId, data.TherapistId, data.DiagnosisId, Date(data.StartWeek))
                {
                    Sessions = data.Sessions,
                    Progress = data.Progress,
                    End = data.EndWeek.HasValue ? Date(data.EndWeek.Value) : (GameDate?)null,
                    EndReason = data.EndReason,
                };
                foreach (int[] month in data.Months ?? new List<int[]>())
                {
                    if (month.Length == 3)
                    {
                        therapy.Months.Add(new Health.TherapyMonth(Date(month[0]), month[1], month[2]));
                    }
                }

                character.Therapies.Add(therapy);
            }

            if (d.Pregnancy != null)
            {
                PregnancyData pregnancy = d.Pregnancy;
                character.Pregnancy = new Pregnancy(pregnancy.CarrierId, pregnancy.OtherParentId, Date(pregnancy.ConceivedWeek), pregnancy.Planned,
                    pregnancy.LossWeek.HasValue ? Date(pregnancy.LossWeek.Value) : (GameDate?)null)
                {
                    Told = pregnancy.Told,
                    Decision = pregnancy.Decision,
                };
            }

            character.TryingSince = d.TryingSinceWeek.HasValue ? Date(d.TryingSinceWeek.Value) : (GameDate?)null;
            character.LastPregnancyLoss = d.LastPregnancyLossWeek.HasValue ? Date(d.LastPregnancyLossWeek.Value) : (GameDate?)null;
            character.LastUnprotected = d.LastUnprotectedWeek.HasValue ? Date(d.LastUnprotectedWeek.Value) : (GameDate?)null;
            if (d.FertilityTreatment != null)
            {
                FertilityTreatmentData treatment = d.FertilityTreatment;
                character.FertilityTreatment = new FertilityTreatment(treatment.PathId, Date(treatment.StartedWeek))
                {
                    NextAttempt = treatment.NextAttemptWeek.HasValue ? Date(treatment.NextAttemptWeek.Value) : (GameDate?)null,
                    Attempts = treatment.Attempts,
                    Failed = treatment.Failed,
                };
            }
            character.NightStep = d.NightStep ?? string.Empty;
            character.NightRide = d.NightRide ?? string.Empty;
            character.LandlordReview = d.LandlordReview ?? string.Empty;
            if (d.SoldHome is HomeSaleRecordData soldRecord)
            {
                character.SoldHome = new Economy.HomeSaleRecord
                {
                    CountryId = soldRecord.CountryId,
                    TypeId = soldRecord.TypeId,
                    CommuneId = soldRecord.CommuneId,
                    SoldOn = Date(soldRecord.SoldWeek),
                    BuyerId = soldRecord.BuyerId,
                    Units = soldRecord.Units,
                    BoughtUnits = soldRecord.BoughtUnits,
                    Price = soldRecord.Price,
                    Mortgage = soldRecord.Mortgage,
                    Prepayment = soldRecord.Prepayment,
                    Broker = soldRecord.Broker,
                    Costs = soldRecord.Costs,
                    Tax = soldRecord.Tax,
                    Net = soldRecord.Net,
                    LivedThere = soldRecord.LivedThere,
                };
            }

            if (d.HomeLoan is HomeLoanData loan)
            {
                character.HomeLoan = new Economy.HomeLoan(loan.PersonId, loan.Amount, loan.Week);
            }

            if (d.ForeclosedHome is HomeForeclosureRecordData auctioned)
            {
                character.ForeclosedHome = new Economy.HomeForeclosureRecord
                {
                    CountryId = auctioned.CountryId,
                    TypeId = auctioned.TypeId,
                    CommuneId = auctioned.CommuneId,
                    AuctionedOn = Date(auctioned.AuctionedWeek),
                    Price = auctioned.Price,
                    ToBank = auctioned.ToBank,
                    Mortgage = auctioned.Mortgage,
                    Penalty = auctioned.Penalty,
                    Costs = auctioned.Costs,
                    Surplus = auctioned.Surplus,
                    Leftover = auctioned.Leftover,
                    Value = auctioned.Value,
                    LivedThere = auctioned.LivedThere,
                };
            }

            foreach (KeyValuePair<int, int> month in d.NightsByMonth ?? new Dictionary<int, int>())
            {
                character.NightsByMonth[month.Key] = month.Value;
            }

            foreach (PoliceReportData report in d.PoliceReports ?? new List<PoliceReportData>())
            {
                character.PoliceReports.Add(new Night.PoliceReport(report.Kind, Date(report.Week), report.Filed));
            }

            if (d.Fraud is FraudCaseData fraud)
            {
                character.Fraud = new Night.FraudCase(Date(fraud.Week))
                {
                    Transfer = fraud.Transfer,
                    Loan = fraud.Loan,
                    LoanDebt = fraud.LoanDebt,
                    Stocks = fraud.Stocks,
                    Family = fraud.Family,
                    FamilyId = fraud.FamilyId,
                    HadSomeCare = fraud.HadSomeCare,
                    HadLock = fraud.HadLock,
                    HadKeys = fraud.HadKeys,
                    BlockedInTime = fraud.BlockedInTime,
                    JudgeId = fraud.JudgeId,
                    Claimed = fraud.Claimed,
                    Refunded = fraud.Refunded,
                    GraveFault = fraud.GraveFault,
                    Outcome = fraud.Outcome ?? string.Empty,
                };
            }

            if (d.Disability is DisabilityData disability)
            {
                if (!Enum.TryParse(disability.Status, out Health.DisabilityStatus disabilityStatus) || !Enum.TryParse(disability.Degree, out Health.DisabilityDegree degree))
                {
                    throw new SaveFormatException($"Invalidez desconocida: '{disability.Status}', '{disability.Degree}'.");
                }

                GameDate? Week(int? week) => week.HasValue ? Date(week.Value) : (GameDate?)null;
                character.Disability = new Health.Disability(Date(disability.ProposedWeek), disability.CauseId, disability.SequelId, disabilityStatus)
                {
                    Degree = degree, SecondOpinion = disability.SecondOpinion, ProposalDate = Week(disability.ProposalWeek), Applied = Week(disability.AppliedWeek),
                    Statement = disability.Statement, Hearing = Week(disability.HearingWeek), Decided = Week(disability.DecidedWeek),
                    AppealDate = Week(disability.AppealWeek), AppealWithExam = disability.AppealWithExam, Folio = disability.Folio,
                    LossPercent = disability.LossPercent, Pension = disability.Pension, Payer = disability.Payer, Step = disability.Step,
                    JobSettled = disability.JobSettled, BoardDoctorId = disability.BoardDoctorId,
                };
                foreach (DisabilityAidData aid in disability.Aids ?? new List<DisabilityAidData>())
                {
                    if (!Enum.TryParse(aid.Status, out Health.DisabilityAidStatus aidStatus))
                    {
                        throw new SaveFormatException($"Ayuda técnica desconocida: '{aid.Status}'.");
                    }

                    character.Disability.Aids.Add(new Health.DisabilityAid(aid.AidId, aid.Way, Date(aid.RequestedWeek), aidStatus)
                    {
                        Applied = Week(aid.AppliedWeek), Got = Week(aid.GotWeek), RejectionReason = aid.RejectionReason,
                    });
                }
            }

            foreach (GriefData grief in d.Griefs ?? new List<GriefData>())
            {
                character.Griefs.Add(new Grief(grief.PersonId, Date(grief.SinceWeek), grief.Relation, grief.Weight) { ReliefWeeks = grief.ReliefWeeks });
            }

            if (d.UnemploymentClaim != null)
            {
                var claim = new UnemploymentClaim(Date(d.UnemploymentClaim.StartWeek), d.UnemploymentClaim.HasRight, d.UnemploymentClaim.Solidarity, d.UnemploymentClaim.SalaryBase)
                {
                    Finished = d.UnemploymentClaim.Finished,
                };
                foreach (UnemploymentPaymentData payment in d.UnemploymentClaim.Payments)
                {
                    claim.Add(new UnemploymentPayment(Date(payment.Week), payment.Number, payment.Amount, payment.FromSolidarityFund));
                }

                character.UnemploymentClaim = claim;
            }

            if (d.Account != null)
            {
                var account = new BankAccount(d.Account.BankId, Date(d.Account.OpenedWeek));
                foreach (BankMovementData movement in d.Account.Movements)
                {
                    account.Add(new BankMovement(Date(movement.Week), movement.Id, movement.Amount, movement.Detail));
                }

                // Al volver a anotar la cartola se contaron avisos: vale lo que estaba guardado.
                account.UnreadNotices = d.Account.UnreadNotices;
                foreach (int score in d.Account.ScoreHistory)
                {
                    account.RecordScore(score);
                }

                account.CreditScore = d.Account.CreditScore;
                account.MonthsOnTime = d.Account.MonthsOnTime;
                account.Card = d.Account.Card;
                account.CardLimit = d.Account.CardLimit;
                account.CardPaysFull = !d.Account.CardPaysMinimum;
                account.CardUnbilled = d.Account.CardUnbilled;
                account.CardStatement = d.Account.CardStatement;
                account.CardStatementPaid = d.Account.CardStatementPaid;
                foreach (string key in d.Account.CardExpenses)
                {
                    account.SetCardExpense(key, true);
                }

                foreach (BankMovementData movement in d.Account.CardMovements)
                {
                    account.AddCardMovement(new BankMovement(Date(movement.Week), movement.Id, movement.Amount, movement.Detail));
                }

                foreach (SavingsGoalData goal in d.Account.Goals)
                {
                    account.AddGoal(new SavingsGoal(goal.Id, goal.KindId, goal.Target, goal.ProductId)
                    {
                        Balance = goal.Balance,
                        TermDays = goal.TermDays,
                        Maturity = goal.MaturityWeek.HasValue ? Date(goal.MaturityWeek.Value) : (GameDate?)null,
                        FixedRate = goal.FixedRate,
                        WithdrawAtMaturity = goal.WithdrawAtMaturity,
                        Met = goal.Met,
                    });
                }

                account.NextGoalId = d.Account.NextGoalId;
                account.AsideRate = d.Account.AsideRate;
                character.Account = account;
            }

            if (d.Venture != null)
            {
                character.Venture = new Venture(d.Venture.PartnerId, d.Venture.Formal, d.Venture.Contribution, d.Venture.Luck)
                {
                    MonthsOpen = d.Venture.MonthsOpen,
                    LastShare = d.Venture.LastShare,
                    TotalShare = d.Venture.TotalShare,
                };
            }

            if (d.JobSearch != null)
            {
                character.JobSearch = new JobSearch(d.JobSearch.Target)
                {
                    Kind = Parse<JobKind>(d.JobSearch.Kind),
                    MethodId = d.JobSearch.MethodId,
                    ContactId = d.JobSearch.ContactId,
                    Stage = Parse<JobSearchStage>(d.JobSearch.Stage),
                    Weeks = d.JobSearch.Weeks,
                    Applications = d.JobSearch.Applications,
                    Interviews = d.JobSearch.Interviews,
                    Rejections = d.JobSearch.Rejections,
                    Negotiated = d.JobSearch.Negotiated,
                    Raise = d.JobSearch.Raise,
                    CompanyNameId = d.JobSearch.CompanyNameId,
                    LastCompanyNameId = d.JobSearch.LastCompanyNameId,
                    PositionId = d.JobSearch.PositionId,
                    PostingSalary = d.JobSearch.PostingSalary,
                    OfferInPerson = d.JobSearch.OfferInPerson,
                    OfferByMail = d.JobSearch.OfferByMail,
                    MailPending = d.JobSearch.MailPending,
                };
                if (d.JobSearch.Meeting is JobMeetingData meeting)
                {
                    character.JobSearch.Meeting = new JobMeeting(meeting.InterviewerId, meeting.Week, meeting.Day, meeting.MinuteOfDay, meeting.SizeId)
                    {
                        Points = meeting.Points,
                        AskedRaise = meeting.AskedRaise,
                        Attended = meeting.Attended,
                    };
                }

                if (d.JobSearch.Call is JobCallData call)
                {
                    character.JobSearch.Call = new JobCall(call.CallerName, call.CallerFemale, call.PostingId, call.AppliedWeek, call.Week, call.Day, call.MinuteOfDay)
                    {
                        Missed = call.Missed,
                        CallbackUntilWeek = call.CallbackUntilWeek,
                        Returned = call.Returned,
                        Points = call.Points,
                        Seconds = call.Seconds,
                    };
                }

                foreach (JobApplicationData a in d.JobSearch.PortalApplications ?? new List<JobApplicationData>())
                {
                    character.JobSearch.PortalApplications.Add(new JobApplication(a.PostingId, a.CompanyNameId, a.Target, a.PositionId, a.Salary,
                        a.AppliedWeek, a.AnswerWeek, Parse<JobApplicationOutcome>(a.Outcome)) { Answered = a.Answered });
                }
            }

            if (d.Phone != null)
            {
                var phone = new Devices.Phone(Date(d.Phone.SinceWeek));
                foreach (string app in d.Phone.Apps)
                {
                    phone.Install(app);
                }

                foreach (PhoneCallData call in d.Phone.Calls ?? new List<PhoneCallData>())
                {
                    phone.AddCall(new Devices.PhoneCall(call.CallerName, call.CompanyNameId, call.PositionId, call.Week, call.Day, call.MinuteOfDay,
                        Parse<Devices.PhoneCallStatus>(call.Status), call.Seconds));
                }

                phone.SetOrder(d.Phone.Order ?? new List<string>());
                if (d.Phone.Known != null)
                {
                    phone.Know(d.Phone.Known);
                }

                character.Phone = phone;
            }

            if (d.Mail != null)
            {
                var mail = new Devices.MailAccount(Date(d.Mail.SinceWeek), d.Mail.JournalCursor);
                foreach (MailMessageData message in d.Mail.Messages)
                {
                    mail.Add(new Devices.MailMessage(Date(message.Week), message.MailId, message.Read));
                }

                character.Mail = mail;
            }

            if (d.Chats != null)
            {
                var inbox = new Devices.ChatInbox(d.Chats.JournalCursor);
                foreach (ChatData chatData in d.Chats.Chats)
                {
                    var chat = new Devices.Chat(chatData.OtherId)
                    {
                        Unread = chatData.Unread,
                        AwaitingReply = chatData.AwaitingReply,
                        AwaitingSince = Date(chatData.AwaitingSinceWeek),
                        PlayerWrote = chatData.PlayerWrote,
                        PlayerWroteOn = Date(chatData.PlayerWroteWeek),
                    };
                    foreach (ChatMessageData message in chatData.Messages)
                    {
                        chat.Add(new Devices.ChatMessage(Date(message.Week), message.TextKey, message.FromPlayer));
                    }

                    foreach (KeyValuePair<string, int> sent in chatData.LimitedSent ?? new Dictionary<string, int>())
                    {
                        chat.CountLimited(sent.Key, sent.Value);
                    }

                    inbox.Add(chat);
                }

                if (d.Chats.Family != null)
                {
                    inbox.Family = FamilyGroup(d.Chats.Family);
                }

                character.Chats = inbox;
            }

            if (d.Portfolio != null)
            {
                var portfolio = new Portfolio(Date(d.Portfolio.OpenedWeek));
                foreach (StockHoldingData h in d.Portfolio.Holdings)
                {
                    StockHolding holding = portfolio.Edit(h.InstrumentId);
                    holding.Units = h.Units;
                    holding.Cost = h.Cost;
                }

                foreach (StockTradeData t in d.Portfolio.Trades)
                {
                    portfolio.Add(new StockTrade(Date(t.Week), Parse<StockTradeKind>(t.Kind), t.InstrumentId, t.Units, t.Price, t.Fees, t.Gain));
                }

                foreach (StockOrderData o in d.Portfolio.Orders)
                {
                    portfolio.AddOrder(new StockOrder(Date(o.Week), Parse<StockTradeKind>(o.Kind), o.InstrumentId, o.Units, o.LimitPrice));
                }

                character.Portfolio = portfolio;
            }

            if (d.Flechazo != null)
            {
                var account = new Devices.FlechazoAccount(Parse<Devices.FlechazoShow>(d.Flechazo.Show), d.Flechazo.MinAge, d.Flechazo.MaxAge)
                {
                    ProfilesWeek = d.Flechazo.ProfilesWeek,
                    LastDatePersonId = d.Flechazo.LastDatePersonId,
                };
                foreach (FlechazoProfileData pd in d.Flechazo.Profiles)
                {
                    var profile = new Devices.FlechazoProfile(pd.Key, pd.FirstName, pd.LastName, Parse<Sex>(pd.Sex), Parse<Gender>(pd.Gender), pd.Age, pd.CommuneId,
                        Parse<WorkStatus>(pd.Work), pd.CareerId, pd.Interests, pd.LookingFor, pd.Looks)
                    {
                        State = Parse<Devices.FlechazoProfileState>(pd.State),
                        PersonId = pd.PersonId,
                    };
                    account.Restore(profile, null);
                }

                foreach (FlechazoMatchData m in d.Flechazo.Matches)
                {
                    var match = new Devices.FlechazoMatch(m.PersonId, Date(m.SinceWeek), m.Interests)
                    {
                        Stage = Parse<Devices.FlechazoMatchStage>(m.Stage),
                        LastActivity = Date(m.LastActivityWeek),
                        PendingInterest = m.PendingInterest,
                        PlaceId = m.PlaceId,
                        When = m.WhenWeek.HasValue ? Date(m.WhenWeek.Value) : (GameDate?)null,
                        Seen = m.Seen,
                    };
                    foreach (string interest in m.TalkedAbout)
                    {
                        match.Talked(interest);
                    }

                    foreach (string line in m.Lines)
                    {
                        bool mine = line.StartsWith("yo:", System.StringComparison.Ordinal);
                        match.Add(new Devices.FlechazoLine(mine, line.Substring(mine ? 3 : 5)));
                    }

                    account.Restore(null, match);
                }

                character.Flechazo = account;
            }

            if (d.Instante != null)
            {
                var account = new Devices.InstantAccount(d.Instante.JournalCursor) { LikesSeen = d.Instante.LikesSeen };
                foreach (InstantOfferData offer in d.Instante.Offers)
                {
                    account.Restore(new Devices.InstantOffer(offer.PhotoId, Date(offer.Week)), null);
                }

                foreach (InstantPostData postData in d.Instante.Posts)
                {
                    var post = new Devices.InstantPost(postData.PhotoId, Date(postData.Week), postData.CaptionIndex, postData.IsPublic) { Archived = postData.Archived };
                    foreach (InstantLikeData like in postData.Likes)
                    {
                        post.Add(new Devices.InstantLike(like.PersonId, Date(like.Week)));
                    }

                    account.Restore(null, post);
                }

                character.Instante = account;
            }

            if (d.MiTubo != null)
            {
                var account = new Devices.MiTuboAccount
                {
                    WatchMonthKey = d.MiTubo.WatchMonthKey,
                    WatchMinutes = d.MiTubo.WatchMinutes,
                    LockSeen = d.MiTubo.LockSeen,
                    LastOpenedWeek = d.MiTubo.LastOpenedWeek,
                };
                account.Checked.UnionWith(d.MiTubo.Checked);
                account.Subscriptions.UnionWith(d.MiTubo.Subscriptions);
                account.Likes.UnionWith(d.MiTubo.Likes);
                account.Shared.UnionWith(d.MiTubo.Shared);
                foreach (KeyValuePair<string, decimal> pair in d.MiTubo.Supported)
                {
                    account.Supported[pair.Key] = pair.Value;
                }

                foreach (KeyValuePair<string, string> pair in d.MiTubo.Comments)
                {
                    account.Comments[pair.Key] = pair.Value;
                }

                foreach (KeyValuePair<string, string> pair in d.MiTubo.Replies)
                {
                    account.Replies[pair.Key] = pair.Value;
                }

                foreach (KeyValuePair<string, int> pair in d.MiTubo.Watched)
                {
                    account.Watched[pair.Key] = pair.Value;
                }

                if (d.MiTubo.Studio != null)
                {
                    MiTuboStudioData sd = d.MiTubo.Studio;
                    var studio = new Devices.MiTuboStudio(sd.NameKey, Date(sd.OpenedWeek))
                    {
                        Subscribers = sd.Subscribers,
                        Streak = sd.Streak,
                        LastUploadMonth = sd.LastUploadMonth,
                        Live = LiveOf(sd.Live),
                        Lives = sd.Lives,
                        BestLive = sd.BestLive,
                        Asked = sd.Asked,
                        HasMicrophone = sd.HasMicrophone,
                        ShowedStreet = sd.ShowedStreet,
                    };
                    foreach (MiTuboOwnVideoData v in sd.Videos)
                    {
                        var video = new Devices.MiTuboOwnVideo(v.IdeaId, v.CategoryId, v.Form, v.Part, Date(v.Week))
                        {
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
                        };
                        foreach (MiTuboCommentData m in v.Thread)
                        {
                            video.Thread.Add(new Devices.MiTuboComment(m.Kind, m.TextKey, Date(m.Week))
                            {
                                AuthorId = m.AuthorId,
                                ChannelId = m.ChannelId,
                                Seed = m.Seed,
                                Likes = m.Likes,
                                Hearted = m.Hearted,
                                Pinned = m.Pinned,
                                Reply = m.Reply,
                                Deleted = m.Deleted,
                                Blocked = m.Blocked,
                            });
                        }

                        foreach (MiTuboNewsData n in v.News)
                        {
                            video.News.Add(new Devices.MiTuboNews(n.Kind, Date(n.Week))
                            {
                                PersonId = n.PersonId,
                                ChannelId = n.ChannelId,
                                Number = n.Number,
                                Seen = n.Seen,
                            });
                        }

                        if (video.ClickRate <= 0)
                        {
                            // Guardados de la versión 118-120: el porcentaje de clics sale del título y la miniatura, sin suerte.
                            video.ClickRate = Devices.MiTuboStudioRules.ClickRate(video, 0.5);
                        }

                        video.SharedWith.AddRange(v.SharedWith);
                        studio.Add(video);
                    }

                    studio.Blocked.UnionWith(sd.Blocked);
                    studio.Found.UnionWith(sd.Found);
                    studio.Stars.UnionWith(sd.Stars);
                    foreach (KeyValuePair<int, int> pair in sd.MonthMinutes)
                    {
                        studio.MonthMinutes[pair.Key] = pair.Value;
                    }

                    account.Studio = studio;
                }

                character.MiTubo = account;
            }

            if (d.MiTuboChannel != null)
            {
                var channel = new Devices.MiTuboChannel(d.MiTuboChannel.CategoryId, Date(d.MiTuboChannel.OpenedWeek), d.MiTuboChannel.Subscribers);
                foreach (MiTuboVideoData video in d.MiTuboChannel.Videos)
                {
                    channel.Add(new Devices.MiTuboVideo(video.TemplateId, Date(video.Week), video.TargetViews)
                    {
                        Views = video.Views,
                        Likes = video.Likes,
                        Comments = video.Comments,
                    });
                }

                character.MiTuboChannel = channel;
            }

            if (d.LastAreaId != null && d.LastPositionId != null)
            {
                character.LastPosition = new CareerPosition(d.LastAreaId, d.LastPositionId);
            }

            if (d.LastPayslip != null)
            {
                character.LastPayslip = new Payslip(
                    Date(d.LastPayslip.Week),
                    Parse<JobKind>(d.LastPayslip.Kind),
                    d.LastPayslip.Gross,
                    ReadLines(d.LastPayslip.Lines),
                    d.LastPayslip.Taxable);
            }

            foreach (IncomeData i in d.Incomes)
            {
                character.RestoreIncome(new AnnualIncome(i.Year)
                {
                    EmployeeTaxable = i.EmployeeTaxable,
                    TaxWithheld = i.TaxWithheld,
                    FreelanceGross = i.FreelanceGross,
                    FreelanceRetention = i.FreelanceRetention,
                    StockGains = i.StockGains,
                });
            }

            if (d.PendingTaxReturn != null)
            {
                TaxReturnData t = d.PendingTaxReturn;
                character.PendingTaxReturn = new TaxReturn(t.Year, t.TaxableIncome, t.Tax, t.Contributions, t.Credits);
            }

            foreach (DebtData debt in d.Debts)
            {
                character.AddDebt(new Debt(debt.TypeId, debt.Balance, debt.RemainingInstallments, debt.PriceIndex) { MonthsLate = debt.MonthsLate, AnnualRate = debt.AnnualRate, TotalInstallments = debt.TotalInstallments });
            }

            foreach (RelationshipData r in d.Relationships)
            {
                if (!Enum.TryParse(r.Bond, out RelationshipBond bond) || !Enum.IsDefined(typeof(RelationshipBond), bond))
                {
                    throw new SaveFormatException($"El guardado tiene un lazo que no existe: '{r.Bond}'.");
                }

                character.SetRelationship(new Relationship(r.OtherId, r.Affection, r.Trust, r.Respect, r.Resentment, bond) { LastTogetherWeek = r.LastTogetherWeek });
            }

            foreach (KeyValuePair<string, string> service in d.Services ?? new Dictionary<string, string>())
            {
                character.Services[service.Key] = service.Value;
            }

            foreach (KeyValuePair<string, string> change in d.PendingBudget ?? new Dictionary<string, string>())
            {
                character.PendingBudget[change.Key] = change.Value;
            }

            foreach (KeyValuePair<string, int> since in d.BudgetSince ?? new Dictionary<string, int>())
            {
                character.BudgetSince[since.Key] = since.Value;
            }

            foreach (KeyValuePair<string, int> since in d.StatusSince ?? new Dictionary<string, int>())
            {
                character.StatusSince[since.Key] = since.Value;
            }

            foreach (KeyValuePair<string, int> bar in d.BarsLastMonth ?? new Dictionary<string, int>())
            {
                character.BarsLastMonth[bar.Key] = bar.Value;
            }

            if (d.Ledger != null)
            {
                character.Ledger = LedgerOf(d.Ledger);
            }

            character.YearEarned = d.YearEarned;
            character.YearSpent = d.YearSpent;
            foreach (YearRecordData year in d.YearBook ?? new List<YearRecordData>())
            {
                character.YearBook.Add(new YearRecord(year.Year, year.Earned, year.Spent, year.MonthlyPay, year.PriceIndex));
            }

            foreach (KeyValuePair<int, int> feeling in d.FeelingsLastMonth ?? new Dictionary<int, int>())
            {
                character.FeelingsLastMonth[feeling.Key] = feeling.Value;
            }

            foreach (PaperData paper in d.Papers ?? new List<PaperData>())
            {
                character.Papers.Add(new Paper(paper.Kind, paper.Week, paper.Subject, paper.Issuer, paper.Number));
            }

            character.Signature = d.Signature;
            if (d.PaperTrail != null)
            {
                character.PaperTrail = new PaperTrail
                {
                    ContractOpen = d.PaperTrail.ContractOpen,
                    ContractCompany = d.PaperTrail.ContractCompany,
                    Degrees = d.PaperTrail.Degrees,
                    Lease = d.PaperTrail.Lease,
                    Home = d.PaperTrail.Home,
                    Disability = d.PaperTrail.Disability,
                    SchoolStage = d.PaperTrail.SchoolStage,
                };
            }

            foreach (string flag in d.Flags)
            {
                character.SetFlag(flag);
            }

            character.WorkStatus = d.WorkStatus == null ? (WorkStatus?)null : Parse<WorkStatus>(d.WorkStatus);
            character.CoupleStage = d.CoupleStage == null ? (CoupleStage?)null : Parse<CoupleStage>(d.CoupleStage);
            character.CoupleSince = d.CoupleSinceWeek.HasValue ? Date(d.CoupleSinceWeek.Value) : (GameDate?)null;
            character.LatePartnerId = d.LatePartnerId;
            foreach (InterestingPersonData seen in d.InterestingPeople ?? new System.Collections.Generic.List<InterestingPersonData>())
            {
                character.InterestingPeople.Add(new InterestingPerson(seen.PersonId, seen.Source, Date(seen.SinceWeek)) { Declines = seen.Declines });
            }

            if (d.Studies != null)
            {
                StudiesData s = d.Studies;
                character.Studies = new CareerStudies(s.CareerId, s.LevelId, s.Institution, s.RequiredSemesters)
                {
                    CompletedSemesters = s.CompletedSemesters,
                    WeeksIntoSemester = s.WeeksIntoSemester,
                    GradedSemesters = s.GradedSemesters,
                    Preparation = s.Preparation,
                    LastMarksSemester = s.LastMarksSemester,
                    SemestersTaken = s.SemestersTaken,
                };
                foreach (KeyValuePair<string, double> mark in s.LastMarks)
                {
                    character.Studies.LastMarks[mark.Key] = mark.Value;
                }

                character.Studies.SemesterAverages.AddRange(s.SemesterAverages);
                foreach (KeyValuePair<string, List<int>> project in s.ProjectDeliveries ?? new SortedDictionary<string, List<int>>())
                {
                    character.Studies.ProjectDeliveries[project.Key] = new List<int>(project.Value);
                }
            }

            foreach (string degree in d.Degrees)
            {
                character.RestoreDegree(degree);
            }

            if (d.Routine != null)
            {
                var routine = new Life.Routine(d.Routine.StageKey) { Confirmed = d.Routine.Confirmed };
                for (int i = 0; i < d.Routine.Slots.Count && i < Life.Routine.Days * Life.Routine.BlocksPerDay; i++)
                {
                    routine.Set(i / Life.Routine.BlocksPerDay, (Life.RoutineBlock)(i % Life.Routine.BlocksPerDay), d.Routine.Slots[i]);
                }

                character.Routine = routine;
            }

            if (d.FreeTime != null)
            {
                var freeTime = new Life.FreeTime(d.FreeTime.MonthKey) { Used = d.FreeTime.Used };
                freeTime.Done.AddRange(d.FreeTime.Done);
                character.FreeTime = freeTime;
            }

            foreach (OwnRuleData r in d.OwnRules ?? new List<OwnRuleData>())
            {
                character.OwnRules.Add(new Life.OwnRule(r.Key, r.Choice)
                {
                    TimesUsed = r.TimesUsed,
                    LastUsed = r.LastUsedWeek.HasValue ? Date(r.LastUsedWeek.Value) : (GameDate?)null,
                });
            }

            foreach (WishData w in d.Wishes ?? new List<WishData>())
            {
                character.Wishes.Add(new Life.Wish(w.WishId, w.StageKey, Date(w.SinceWeek), w.PersonId)
                {
                    Highlighted = w.Highlighted,
                    State = (Life.WishState)w.State,
                    Closed = w.ClosedWeek.HasValue ? Date(w.ClosedWeek.Value) : (GameDate?)null,
                });
            }

            if (d.SchoolClass != null)
            {
                var cls = new Education.SchoolClass(d.SchoolClass.StageId, d.SchoolClass.Level, d.SchoolClass.Letter, d.SchoolClass.SchoolYear, d.SchoolClass.Students)
                {
                    TeacherId = d.SchoolClass.TeacherId,
                };
                cls.ClassmateIds.AddRange(d.SchoolClass.ClassmateIds);
                cls.LeftIds.AddRange(d.SchoolClass.LeftIds);
                character.SchoolClass = cls;
            }

            if (d.Team != null)
            {
                var team = new Work.WorkTeam { BossId = d.Team.BossId, MonthsInJob = d.Team.MonthsInJob };
                team.ColleagueIds.AddRange(d.Team.ColleagueIds);
                team.LeftIds.AddRange(d.Team.LeftIds);
                team.RecommendedIds.AddRange(d.Team.RecommendedIds ?? new System.Collections.Generic.List<int>());
                character.Team = team;
            }

            if (d.SchoolRecord != null)
            {
                var record = new Education.SchoolRecord
                {
                    RepeatedYears = d.SchoolRecord.RepeatedYears,
                    TestSubjectId = d.SchoolRecord.TestSubjectId,
                    TestWeek = d.SchoolRecord.TestWeek,
                    TestPreparation = d.SchoolRecord.TestPreparation,
                    TestMark = d.SchoolRecord.TestMark,
                    TestReturnedWeek = d.SchoolRecord.TestReturnedWeek,
                    TestMakeup = d.SchoolRecord.TestMakeup,
                    TestCheating = d.SchoolRecord.TestCheating,
                    TestCaught = d.SchoolRecord.TestCaught,
                    Absences = d.SchoolRecord.Absences,
                    WorkshopId = d.SchoolRecord.WorkshopId,
                    CouncilRole = d.SchoolRecord.CouncilRole,
                    CouncilVoteWeek = d.SchoolRecord.CouncilVoteWeek,
                    CouncilResult = d.SchoolRecord.CouncilResult,
                    MasteryYear = d.SchoolRecord.MasteryYear,
                    StudySessions = d.SchoolRecord.StudySessions,
                    AdmissionNem = d.SchoolRecord.AdmissionNem,
                    AdmissionRanking = d.SchoolRecord.AdmissionRanking,
                    AdmissionAttempts = d.SchoolRecord.AdmissionAttempts,
                };
                foreach (var pair in d.SchoolRecord.AdmissionTests ?? new Dictionary<string, int>())
                {
                    record.AdmissionTests[pair.Key] = pair.Value;
                }

                foreach (var pair in d.SchoolRecord.LastAdmissionTests ?? new Dictionary<string, int>())
                {
                    record.LastAdmissionTests[pair.Key] = pair.Value;
                }

                foreach (var pair in d.SchoolRecord.Mastery ?? new Dictionary<string, int>())
                {
                    record.Mastery[pair.Key] = pair.Value;
                }

                foreach (var pair in d.SchoolRecord.LastMastery ?? new Dictionary<string, int>())
                {
                    record.LastMastery[pair.Key] = pair.Value;
                }

                foreach (var pair in d.SchoolRecord.LastStudiedWeek ?? new Dictionary<string, int>())
                {
                    record.LastStudiedWeek[pair.Key] = pair.Value;
                }

                foreach (string id in d.SchoolRecord.SeenQuestions ?? new List<string>())
                {
                    record.SeenQuestions.Add(id);
                }
                foreach (var marks in d.SchoolRecord.Marks ?? new Dictionary<string, List<double>>())
                {
                    record.Marks[marks.Key] = marks.Value.ToList();
                }

                record.YearAverages.AddRange(d.SchoolRecord.YearAverages ?? new List<double>());
                foreach (var final in d.SchoolRecord.LastFinals ?? new Dictionary<string, double>())
                {
                    record.LastFinals[final.Key] = final.Value;
                }

                character.SchoolRecord = record;
            }

            if (!d.IsAlive)
            {
                character.RestoreDeath(Date(d.DeathWeek ?? d.BirthWeek), d.DeathCauseId ?? Character.CauseNatural);
            }

            return character;
        }

        private static IReadOnlyList<PayslipLine> ReadLines(IEnumerable<MoneyLineData> lines) =>
            lines.Select(l => new PayslipLine(l.Id, l.Amount)).ToList();

        private static void ReadSeed(SeedBook book, SeedData s, ContentDatabase content)
        {
            var definition = new SeedDefinition(s.TypeId, Parse<SeedPolarity>(s.Polarity), s.Strength, s.ExpiresAfterWeeks)
            {
                MinWeeksDormant = s.MinWeeksDormant,
                Heritable = s.Heritable,

                // La condición para despertar no se guarda: sale del paquete, así un
                // arreglo en el paquete también llega a las partidas ya empezadas.
                Condition = content.HasSeedType(s.TypeId) ? content.GetSeedType(s.TypeId).ToSeedDefinition(content).Condition : null,
            };
            foreach (string eventId in s.PossibleEvents)
            {
                definition.PossibleEvents.Add(eventId);
            }

            Seed seed = book.Restore(s.Id, definition, s.OwnerId, Date(s.PlantedWeek), s.OwnerAgeAtPlanting, s.ParentSeedId);
            foreach (int witness in s.Witnesses)
            {
                seed.AddWitness(witness);
            }

            seed.Restore(
                Parse<SeedState>(s.State),
                s.AwakenedWeek.HasValue ? Date(s.AwakenedWeek.Value) : (GameDate?)null,
                s.ClosedWeek.HasValue ? Date(s.ClosedWeek.Value) : (GameDate?)null);
            seed.Origin = s.OriginEventId == null
                ? null
                : new SeedOrigin(s.OriginEventId, s.OriginOption, s.OriginPlace, s.OriginPersonId);
        }

        private static Value ReadLaw(LawChangeData law)
        {
            switch (law.Kind)
            {
                case "bool" when law.Bool.HasValue:
                    return Value.FromBool(law.Bool.Value);
                case "number" when law.Number.HasValue:
                    return Value.FromNumber(law.Number.Value);
                case "text" when law.Text != null:
                    return Value.FromText(law.Text);
                default:
                    throw new SaveFormatException($"La ley '{law.LawId}' guardada no tiene un valor válido.");
            }
        }

        private static GameDate? Week(int? week) => week.HasValue ? Date(week.Value) : (GameDate?)null;

        private static LifeLedger LedgerOf(LifeLedgerData d)
        {
            var ledger = new LifeLedger(new GameDate(d.Since));
            foreach (KeyValuePair<string, int> bar in d.Before)
            {
                ledger.Before[bar.Key] = bar.Value;
            }

            foreach (StatCauseData saved in d.Causes)
            {
                var cause = new StatCause(saved.Kind, saved.Subject, saved.Choice, saved.PersonId);
                foreach (KeyValuePair<string, int> points in saved.Points)
                {
                    cause.Points[points.Key] = points.Value;
                }

                ledger.Restore(cause);
            }

            foreach (BankMovementData m in d.Money)
            {
                ledger.Record(new BankMovement(new GameDate(m.Week), m.Id, m.Amount, m.Detail));
            }

            return ledger;
        }

        private static GameDate Date(int week)
        {
            if (week < 0)
            {
                throw new SaveFormatException($"Fecha no válida en la partida guardada (semana {week}).");
            }

            return new GameDate(week);
        }

        private static T Parse<T>(string text)
            where T : struct
        {
            if (!Enum.TryParse(text, false, out T value) || !Enum.IsDefined(typeof(T), value))
            {
                throw new SaveFormatException($"Valor '{text}' no válido para {typeof(T).Name} en la partida guardada.");
            }

            return value;
        }

        /// <summary>La cara desde su lista de números (ver <see cref="CharacterData.Face"/>).</summary>
        private static Face? FaceOf(List<int>? f)
        {
            if (f == null || f.Count < 18)
            {
                return null;
            }

            return new Face
            {
                SkinTone = f[0],
                EyesFromMother = (EyeColor)f[1],
                EyesFromFather = (EyeColor)f[2],
                HairFromMother = (HairColor)f[3],
                HairFromFather = (HairColor)f[4],
                Width = f[5],
                Chin = f[6],
                Nose = f[7],
                Lips = f[8],
                Cheekbones = f[9],
                EyeSize = f[10],
                ThickBrows = f[11] == 1,
                GrayFromAge = f[12],
                GlassesFromAge = f[13] < 0 ? (int?)null : f[13],
                HairStyle = (HairStyle)f[14],
                Beard = (BeardStyle)f[15],
                GlassesChoice = f[16] < 0 ? (bool?)null : f[16] == 1,
                Chosen = f[17] == 1,
            };
        }

        private static Job? JobOf(JobData? data)
        {
            if (data == null)
            {
                return null;
            }

            CareerPosition? position = data.AreaId != null && data.PositionId != null ? new CareerPosition(data.AreaId, data.PositionId) : null;
            var job = new Job(Parse<JobKind>(data.Kind), data.BaseSalary, data.AdjustedPriceIndex, position);
            job.Restore(data.AdjustedPriceIndex, data.MonthsSinceAdjustment);
            job.MonthsInPosition = data.MonthsInPosition;
            job.MonthsInJob = data.MonthsInJob;
            job.Performance = data.Performance;
            job.GoalPercent = data.GoalPercent;
            job.MonthsUnderGoal = data.MonthsUnderGoal;
            job.MonthsOnGoal = data.MonthsOnGoal;
            job.Warnings = data.Warnings;
            job.VariablePay = data.VariablePay;
            job.Tips = data.Tips;
            job.Challenge = data.Challenge;
            job.VacationDays = data.VacationDays;
            job.LeavingWeek = data.LeavingWeek;
            job.CompanyId = data.CompanyId;
            job.HalfTime = data.HalfTime;
            job.ContractSet = !data.ContractPending;
            job.ContractEndMonth = data.ContractEndMonth;
            job.ContractRenewals = data.ContractRenewals;
            job.TasksWeek = data.TasksWeek;
            foreach (WorkTaskData task in data.Tasks ?? new System.Collections.Generic.List<WorkTaskData>())
            {
                job.Tasks.Add(new Work.WorkTask(task.Id, task.DueWeek) { Postponed = task.Postponed, Result = task.Result });
            }

            return job;
        }

        /// <summary>Una compra de casa leída de un guardado.</summary>
        private static Economy.HomePurchase Purchase(HomePurchaseData home)
        {
            var purchase = new Economy.HomePurchase(home.ListingId, home.CommuneId, home.TypeId, home.UnitPrice, home.BaseCommonFees, home.Floor, home.AgentId, Date(home.VisitWeek))
            {
                Stage = (Economy.HomePurchaseStage)Enum.Parse(typeof(Economy.HomePurchaseStage), home.Stage),
                OfferUnitPrice = home.OfferUnitPrice,
                AnswerDate = home.AnswerWeek.HasValue ? Date(home.AnswerWeek.Value) : (GameDate?)null,
                AgreedUnitPrice = home.AgreedUnitPrice,
                DownShare = home.DownShare,
                Years = home.Years,
                WithPartner = home.WithPartner,
                PartnerAnswerDate = home.PartnerAnswerWeek.HasValue ? Date(home.PartnerAnswerWeek.Value) : (GameDate?)null,
                PartnerAgreed = home.PartnerAgreed,
                PaidWith = home.PaidWith,
                Secret = home.Secret,
                NeighborAsked = home.NeighborAsked,
                NeighborVisit = home.NeighborVisit,
            };
            foreach (MortgageRequestData request in home.Requests ?? new List<MortgageRequestData>())
            {
                purchase.Requests.Add(new Economy.MortgageRequest(request.BankId, Date(request.AnswerWeek)) { Result = request.Result, Seen = request.Seen });
            }

            foreach (FamilyHelpRequestData help in home.FamilyHelp ?? new List<FamilyHelpRequestData>())
            {
                purchase.FamilyHelp.Add(new Economy.FamilyHelpRequest(help.PersonId, help.Role, Date(help.AnswerWeek), help.Asked) { Amount = help.Amount });
            }

            if (home.Paperwork is HomePaperworkData papers)
            {
                purchase.Paperwork = new Economy.HomePaperwork(Date(papers.PromiseWeek))
                {
                    ApprovalExpires = Week(papers.ApprovalExpiresWeek), PromiseSigned = papers.PromiseSigned, SigningDeadline = Week(papers.SigningDeadlineWeek),
                    Deposit = papers.Deposit, RefundClause = papers.RefundClause, AskedClause = papers.AskedClause, AnswerDate = Week(papers.AnswerWeek),
                    ClauseRefused = papers.ClauseRefused, AppraisalDate = Week(papers.AppraisalWeek), AppraisalUnit = papers.AppraisalUnit,
                    DiscountAsked = papers.DiscountAsked, DiscountRefused = papers.DiscountRefused, TitlesDate = Week(papers.TitlesWeek),
                    TitleProblem = papers.TitleProblem, WaitingFix = papers.WaitingFix, TitlesDone = papers.TitlesDone,
                    Pending = papers.Pending, PendingSince = Week(papers.PendingSinceWeek),
                    SigningDate = Week(papers.SigningWeek), Postponed = papers.Postponed, DeadlineWarned = papers.DeadlineWarned, Signed = papers.Signed,
                    LoanUnits = papers.LoanUnits, CostsPaid = papers.CostsPaid, RegistryDate = Week(papers.RegistryWeek), Registered = papers.Registered,
                    Folio = papers.Folio, Number = papers.Number, KeysDate = Week(papers.KeysWeek),
                    DeedChecked = papers.DeedChecked, FakeSeller = papers.FakeSeller,
                };
            }

            return purchase;
        }

        private static Devices.FamilyGroup FamilyGroup(FamilyGroupData d)
        {
            var group = new Devices.FamilyGroup(d.JournalCursor)
            {
                Unread = d.Unread,
                Awaiting = d.Awaiting,
                AwaitingFrom = d.AwaitingFrom,
                AwaitingSince = Date(d.AwaitingSinceWeek),
                AwaitingSeen = d.AwaitingSeen,
                LastAsked = d.LastAskedWeek.HasValue ? Date(d.LastAskedWeek.Value) : (GameDate?)null,
                Pinned = d.Pinned,
                PinnedBy = d.PinnedBy,
                SwappedOn = d.SwappedWeek.HasValue ? Date(d.SwappedWeek.Value) : (GameDate?)null,
                AskedSwapOn = d.AskedSwapWeek.HasValue ? Date(d.AskedSwapWeek.Value) : (GameDate?)null,
            };
            foreach (GroupMessageData data in d.Messages)
            {
                var message = new Devices.GroupMessage(Date(data.Week), data.TextKey, data.AuthorId) { PhotoDue = data.PhotoDue, AboutId = data.AboutId };
                message.Yes.AddRange(data.Yes ?? new List<int>());
                message.No.AddRange(data.No ?? new List<int>());
                message.PhotoIds.AddRange(data.PhotoIds ?? new List<int>());
                group.Add(message);
            }

            foreach (GroupSentData sent in d.Sent)
            {
                group.SetSent(sent.Id, new Devices.GroupSent(sent.Times, sent.LastWeek));
            }

            return group;
        }

        /// <summary>El directo de MiTubo guardado (en curso o su resumen), o null.</summary>
        private static Devices.MiTuboLive? LiveOf(MiTuboLiveData? d)
        {
            if (d == null)
            {
                return null;
            }

            var live = new Devices.MiTuboLive(d.CategoryId, d.Goal, Date(d.Week), d.Number)
            {
                GoalAmount = d.GoalAmount,
                ModeratorId = d.ModeratorId,
                Notify = d.Notify,
                SlowChat = d.SlowChat,
                Step = d.Step,
                Viewers = d.Viewers,
                Peak = d.Peak,
                ViewerSum = d.ViewerSum,
                Mood = d.Mood,
                Visitors = d.Visitors,
                Ask = d.Ask,
                PollFirst = d.PollFirst,
                Raised = d.Raised,
                Paid = d.Paid,
                NewSubscribers = d.NewSubscribers,
                Finished = d.Finished,
                GoalMet = d.GoalMet,
            };
            live.Present.AddRange(d.Present);
            live.Done.UnionWith(d.Done);
            live.Poll.AddRange(d.Poll);
            live.Lines.AddRange(d.Lines.Select(l => new Devices.MiTuboLiveLine(l.Kind, l.TextKey)
            {
                AuthorId = l.AuthorId,
                ChannelId = l.ChannelId,
                Seed = l.Seed,
                Amount = l.Amount,
            }));
            return live;
        }
    }
}
