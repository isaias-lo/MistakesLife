using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las salidas del remate (D7b-3d-3): repactar con el banco (idea 2), el seguro de cesantía del crédito (idea 3)
    /// y pedirle plata a tu gente (idea 7).
    /// </summary>
    public class HomeForeclosureExitsTests
    {
        private const string MortgageId = "deuda.chile.hipotecario";

        // Paquetes propios: algunas pruebas cambian probabilidades y no deben tocar las de otras clases.
        private static readonly System.Lazy<ContentDatabase> Own = new System.Lazy<ContentDatabase>(() => PackLoader.LoadAll(RepoPacks.Directory));

        private static ContentDatabase Content => Own.Value;

        private static LifeSession Owner()
        {
            var session = new LifeSession(Content, 21, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            ListingRules.MoveTo(world, Content, player, "comuna.maipu");
            var purchase = new HomePurchase("remate.salidas", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
            player.SetFlag(HousingRules.LivesOnOwnFlag);
            double priceIndex = world.EconomyOf("pais.chile")?.PriceIndex ?? 1;
            player.AddDebt(new Debt(MortgageId, 60000000m, 240, priceIndex) { AnnualRate = 0.045 });
            player.Job = null;
            player.Money = 0;
            return session;
        }

        private static void Weeks(World world, int weeks)
        {
            var debts = new DebtSystem(Content);
            var system = new HomeForeclosureSystem(Content);
            for (int i = 0; i < weeks; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                var context = new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks));
                debts.Tick(world, context);
                system.Tick(world, context);
            }
        }

        private static void Until(World world, System.Func<bool> done)
        {
            for (int i = 0; i < 5 * GameDate.WeeksPerYear && !done(); i++)
            {
                Weeks(world, 1);
            }

            Assert.True(done());
        }

        private static Debt Mortgage(Character player) => HomeKeysRules.Mortgage(Content, player)!;

        private static bool Wrote(World world, string key) =>
            world.Journal.Any(e => e.CharacterId == world.Player.Id && e.TextKey == key);

        private static MortgageRescheduleDefinition Reschedule(Character player) => MortgageRescheduleRules.Definition(Content, player)!;

        private static void WithChances(Character player, double accepts, double acceptsSued, System.Action act)
        {
            MortgageRescheduleDefinition definition = Reschedule(player);
            double a = definition.Accepts, b = definition.AcceptsSued;
            definition.Accepts = accepts;
            definition.AcceptsSued = acceptsSued;
            try
            {
                act();
            }
            finally
            {
                definition.Accepts = a;
                definition.AcceptsSued = b;
            }
        }

        [Fact]
        public void Repactar_SinTrabajo_NoSePuede()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => Mortgage(world.Player).MonthsLate >= 2);

            Assert.Equal(MortgageRescheduleRules.Refusal.NoJob, MortgageRescheduleRules.WhyNot(world, Content, world.Player));
            Assert.False(MortgageRescheduleRules.Ask(world, Content, world.Player, 5));
        }

        [Fact]
        public void Repactar_Cotizar_AlargarBajaLaCuota_YCuestaMasEnTotal()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => Mortgage(world.Player).MonthsLate >= 2);

            MortgageRescheduleQuote same = MortgageRescheduleRules.Quote(Content, world.Player, 0)!;
            MortgageRescheduleQuote longer = MortgageRescheduleRules.Quote(Content, world.Player, 10)!;

            Assert.True(longer.Installment < same.Installment);
            Assert.True(longer.ExtraTotal > same.ExtraTotal);
            Assert.Equal(same.Months + 120, longer.Months);
            Assert.Contains(10, MortgageRescheduleRules.Options(world, Content, world.Player));
        }

        [Fact]
        public void Repactar_ConLaEdadMaxima_NoDejaAlargarDeMas()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => Mortgage(world.Player).MonthsLate >= 2);
            Mortgage(world.Player).RemainingInstallments = 12 * 44;

            Assert.Equal(new[] { 0, 5 }, MortgageRescheduleRules.Options(world, Content, world.Player));
        }

        [Fact]
        public void Repactar_SiElBancoAcepta_QuedasAlDia_ConCorreo()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            player.Job = new Job(JobKind.Employee, 900000m, 1);
            int before = Mortgage(player).RemainingInstallments;

            WithChances(player, 1, 1, () => Assert.True(MortgageRescheduleRules.Ask(world, Content, player, 5)));

            Assert.Equal(0, Mortgage(player).MonthsLate);
            Assert.Equal(before + 60, Mortgage(player).RemainingInstallments);
            Assert.Null(player.Home!.Foreclosure);
            Assert.True(Wrote(world, MortgageRescheduleRules.RescheduledJournal));
            Assert.Equal(MortgageRescheduleRules.Refusal.NotLate, MortgageRescheduleRules.WhyNot(world, Content, player));
        }

        [Fact]
        public void Repactar_Demandado_TerminaElJuicio_YLasCostasEntranAlCredito()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.Sued == true);
            player.Job = new Job(JobKind.Employee, 900000m, 1);
            HomeForeclosure lawsuit = player.Home!.Foreclosure!;
            decimal expected = Mortgage(player).Balance + lawsuit.Penalty + lawsuit.Costs;

            WithChances(player, 1, 1, () => Assert.True(MortgageRescheduleRules.Ask(world, Content, player, 10)));

            Assert.Null(player.Home.Foreclosure);
            Assert.Equal(expected, Mortgage(player).Balance);
        }

        [Fact]
        public void Repactar_SiElBancoDiceQueNo_NoPuedesPedirOtraVezEsteMes()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            player.Job = new Job(JobKind.Employee, 900000m, 1);

            WithChances(player, 0, 0, () => Assert.False(MortgageRescheduleRules.Ask(world, Content, player, 5)));

            Assert.True(Mortgage(player).MonthsLate >= 2);
            Assert.True(Wrote(world, MortgageRescheduleRules.RefusedJournal));
            Assert.Equal(MortgageRescheduleRules.Refusal.AskedThisMonth, MortgageRescheduleRules.WhyNot(world, Content, player));
        }

        private static void Fired(World world, Character player, int monthsInJob)
        {
            var job = new Job(JobKind.Employee, 900000m, 1) { MonthsInJob = monthsInJob };
            player.Job = job;
            player.Job = null;
            player.SetFlag("despedido_necesidades");
            player.UnemploymentClaim = new UnemploymentClaim(world.Date, true, true, 900000m);
        }

        [Fact]
        public void Seguro_SoloSeContrataAlDia_YCobraLaPrimaConElDividendo()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.Money = 50000000m;
            Assert.True(MortgageInsuranceRules.Contract(world, Content, player));
            Assert.True(Wrote(world, MortgageInsuranceRules.ContractedJournal));
            decimal premium = MortgageInsuranceRules.Premium(Content, player);
            Assert.True(premium > 0);

            decimal dividend = HomeForeclosureRules.Installment(Content, player);
            Weeks(world, GameDate.WeeksPerYear / 12 + 1);

            Assert.True(50000000m - player.Money >= dividend + premium);
            Assert.True(MortgageInsuranceRules.IsInsured(player));
            Assert.Equal(0, Mortgage(player).MonthsLate);
            Assert.False(MortgageInsuranceRules.CanContract(Content, player));
        }

        [Fact]
        public void Seguro_TeDespiden_PagaHastaSeisDividendos()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.Money = 100000m;
            player.Home!.InsuredSince = world.Date.TotalWeeks - GameDate.WeeksPerYear;
            Fired(world, player, 12);

            Weeks(world, GameDate.WeeksPerYear * 6 / 12 + 2);

            Assert.Equal(0, Mortgage(player).MonthsLate);
            Assert.True(Wrote(world, MortgageInsuranceRules.PaysJournal));
            Assert.Equal(6, player.Home.InsurancePaid);
            Assert.False(MortgageInsuranceRules.Covers(world, Content, player));

            Weeks(world, GameDate.WeeksPerYear * 2 / 12 + 1);
            Assert.True(Mortgage(player).MonthsLate > 0);
        }

        [Fact]
        public void Seguro_EnCarencia_OSinMesesEnLaPega_NoPaga()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.Home!.InsuredSince = world.Date.TotalWeeks;
            Fired(world, player, 12);
            Assert.False(MortgageInsuranceRules.Covers(world, Content, player));

            player.Home.InsuredSince = world.Date.TotalWeeks - GameDate.WeeksPerYear;
            Fired(world, player, 2);
            Assert.False(MortgageInsuranceRules.Covers(world, Content, player));

            Fired(world, player, 12);
            Assert.True(MortgageInsuranceRules.Covers(world, Content, player));
        }

        [Fact]
        public void Seguro_SinPlataParaLaPrima_SeCae()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.Home!.InsuredSince = world.Date.TotalWeeks;
            player.Money = 0;

            Weeks(world, GameDate.WeeksPerYear / 12 + 1);

            Assert.False(MortgageInsuranceRules.IsInsured(player));
            Assert.True(Wrote(world, MortgageInsuranceRules.LapsedJournal));
        }

        private static Character Mother(World world, Character player)
        {
            Character? mother = Devices.ChatSystem.PeopleAs(world, player, "madre", 0).FirstOrDefault(p => p.IsAlive);
            Assert.NotNull(mother);
            // Como la gente que nadie juega: trabaja sin una pega del juego (gana el sueldo mediano del país).
            mother!.Job = null;
            mother.WorkStatus = WorkStatus.Working;
            return mother;
        }

        [Fact]
        public void PedirPlata_TuMamaTeQuiere_TePresta_PagasYQuedaLaDeuda()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            Relationship feelings = RelationshipRules.Edit(world, mother, player);
            feelings.Affection = 90;
            feelings.Trust = 90;
            decimal owed = HomeForeclosureRules.ToCatchUp(Content, player);

            Assert.Contains(HomeLoanRules.Candidates(world, Content, player), p => p.Id == mother.Id);
            Assert.Equal(HomeLoanRules.Answer.Lent, HomeLoanRules.Ask(world, Content, player, mother));

            Assert.Equal(0, Mortgage(player).MonthsLate);
            Assert.Equal(mother.Id, player.HomeLoan!.PersonId);
            Assert.Equal(owed, HomeLoanRules.Owed(world, player));
            Assert.True(Wrote(world, HomeLoanRules.LentJournal));
            Assert.Contains(world.Seeds.Dormant, s => s.TypeId == HomeLoanRules.SeedId);
            Assert.Empty(HomeLoanRules.Candidates(world, Content, player));
        }

        [Fact]
        public void PedirPlata_SinConfianza_DiceQueNo_YNoSeLeVuelveAPedir()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            RelationshipRules.Edit(world, mother, player).Trust = 10;

            Assert.Equal(HomeLoanRules.Answer.NoTrust, HomeLoanRules.Ask(world, Content, player, mother));

            Assert.True(Mortgage(player).MonthsLate >= 2);
            Assert.DoesNotContain(HomeLoanRules.Candidates(world, Content, player), p => p.Id == mother.Id);
        }

        [Fact]
        public void PedirPlata_SiNoTrabajaNiEstaJubilada_NoSeLePuedePedir()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            mother.WorkStatus = WorkStatus.Inactive;
            Relationship feelings = RelationshipRules.Edit(world, mother, player);
            feelings.Affection = 90;
            feelings.Trust = 90;

            Assert.Equal(0, HomeLoanRules.Earns(world, Content, mother));
            Assert.Equal(HomeLoanRules.Answer.NotPossible, HomeLoanRules.WouldAnswer(world, Content, player, mother));
        }

        [Fact]
        public void PedirPlata_SiLoQueGanaNoAlcanza_NoPresta()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            Relationship feelings = RelationshipRules.Edit(world, mother, player);
            feelings.Affection = 90;
            feelings.Trust = 90;
            decimal lends = HomeLoanRules.MostLent(world, Content, player, mother);
            Assert.True(lends > 0);
            Until(world, () => HomeForeclosureRules.ToCatchUp(Content, player) > lends);

            Assert.Equal(HomeLoanRules.Answer.CannotAfford, HomeLoanRules.WouldAnswer(world, Content, player, mother));
        }

        [Fact]
        public void PedirPlata_Devolver_CierraLaDeuda_YSeGuarda()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            Relationship feelings = RelationshipRules.Edit(world, mother, player);
            feelings.Affection = 90;
            feelings.Trust = 90;
            HomeLoanRules.Ask(world, Content, player, mother);
            player.Home!.InsuredSince = world.Date.TotalWeeks;
            player.Home.RescheduledWeek = world.Date.TotalWeeks - 10;

            LifeSession loaded = LifeSession.LoadFromBytes(Content, session.SaveToBytes());
            Character copy = loaded.World.Player;
            Assert.Equal(player.HomeLoan!.Amount, copy.HomeLoan!.Amount);
            Assert.Equal(mother.Id, copy.HomeLoan.PersonId);
            Assert.Equal(player.Home.InsuredSince, copy.Home!.InsuredSince);
            Assert.Equal(player.Home.RescheduledWeek, copy.Home.RescheduledWeek);

            player.Money = HomeLoanRules.Owed(world, player);
            Assert.True(HomeLoanRules.Repay(world, player));
            Assert.Null(player.HomeLoan);
            Assert.Equal(0, player.Money);
        }

        [Fact]
        public void PedirPlata_LosQueTeDijeronQueNo_SeGuardan()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => player.Home!.Foreclosure?.CollectorId != null);
            Character mother = Mother(world, player);
            RelationshipRules.Edit(world, mother, player).Trust = 10;
            HomeLoanRules.Ask(world, Content, player, mother);

            LifeSession loaded = LifeSession.LoadFromBytes(Content, session.SaveToBytes());

            Assert.Contains(mother.Id, loaded.World.Player.Home!.Foreclosure!.AskedIds);
        }

        [Fact]
        public void Pantalla_Atrasado_MuestraRepactarConCuotasTuGenteYElSeguro()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);

            Presentation.HomeExitsView view = new Presentation.LifePresenter(session).HomeExits()!;

            Assert.True(view.ShowReschedule);
            Assert.Equal(new[] { "Mismo plazo", "+5 años", "+10 años" }, view.RescheduleOptions.Select(o => o.Label));
            Assert.StartsWith("Pagas $", view.RescheduleOptions[2].Extra);
            Assert.StartsWith("Baja $", view.RescheduleOptions[2].Change);
            Assert.True(view.RescheduleOptions[2].Lower);
            Assert.StartsWith("Te faltan $", view.PeopleNote);
            Assert.Equal("El banco pide que tengas trabajo para repactar.", view.RescheduleBlocked);
            Assert.True(view.ShowPeople);
            Assert.Contains(view.People, p => p.PersonId == mother.Id && p.Button == "Pedirle a " + mother.FirstName);
            Assert.True(view.ShowInsurance);
            Assert.False(view.CanContract);
        }

        [Fact]
        public void Pantalla_AlDia_SoloElSeguro_YSeContrata()
        {
            LifeSession session = Owner();
            World world = session.World;
            var presenter = new Presentation.LifePresenter(session);

            Presentation.HomeExitsView view = presenter.HomeExits()!;
            Assert.False(view.ShowReschedule);
            Assert.False(view.ShowPeople);
            Assert.True(view.CanContract);
            Assert.StartsWith("Contratarlo por $", view.ContractLabel);

            Assert.True(presenter.ContractHomeInsurance().Done);
            view = presenter.HomeExits()!;
            Assert.True(view.CanCancel);
            Assert.Contains("Empieza a cubrir en 3 meses", view.InsuranceLine);
        }

        [Fact]
        public void LaCartaDeDevolver_MuestraLoQueDebes()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            Until(world, () => Mortgage(player).MonthsLate >= 2);
            Character mother = Mother(world, player);
            Relationship feelings = RelationshipRules.Edit(world, mother, player);
            feelings.Affection = 90;
            feelings.Trust = 90;
            HomeLoanRules.Ask(world, Content, player, mother);
            player.Money = HomeLoanRules.Owed(world, player) + 1000m;
            world.AddPendingEvent(new Events.PendingEvent("evento.devolver_prestamo_casa", world.PlayerId, world.Date, null, new[] { 0, 1, 2 }.ToList(), mother.Id));

            Presentation.MomentCardView card = new Presentation.LifePresenter(session).MomentCard()!;

            Assert.StartsWith("$", card.Choices[0].Price);
        }

        [Fact]
        public void LasSalidas_TienenTexto_YLlegaCorreoOMensaje()
        {
            foreach (string key in new[]
            {
                MortgageRescheduleRules.RescheduledJournal, MortgageRescheduleRules.RefusedJournal,
                MortgageInsuranceRules.ContractedJournal, MortgageInsuranceRules.PaysJournal, MortgageInsuranceRules.LapsedJournal,
                HomeLoanRules.LentJournal,
            })
            {
                Assert.True(Content.HasText(key), key);
            }

            Assert.Contains(Content.Events, e => e.Id == "evento.devolver_prestamo_casa");
        }
    
        [Fact]
        public void PedirPlata_EnUnaVidaQueSigue_MesesDespuesTePidenLaPlata()
        {
            System.Collections.Generic.HashSet<string> seen = CareerAreaLives.HomeLoanEvents(Content, lives: 1);
            Assert.Contains("evento.devolver_prestamo_casa", seen);
        }
    }
}
