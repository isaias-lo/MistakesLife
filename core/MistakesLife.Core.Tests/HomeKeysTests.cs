using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las llaves y la mudanza de la casa en Chile (D7b-2a-3): el dividendo desde la firma, el día de las
    /// llaves en la casa vacía, el aviso al arrendador y la casa que pasa a ser tuya.
    /// </summary>
    public class HomeKeysTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private const string Mortgage = "deuda.chile.hipotecario";
        private const string Keys = "evento.chile.casa.llaves";

        /// <summary>Una compra con crédito con la escritura firmada, con o sin arriendo.</summary>
        private static LifeSession Signed(bool renting)
        {
            LifeSession session = SigningTests.AtSigning();
            Character player = session.World.Player;
            HousingRules.Leave(session.World.Date, player);
            if (renting)
            {
                HousingRules.Sign(session.World, Content, player, "vivienda.departamento");
            }

            SigningRules.Sign(session.World, Content, player);
            return session;
        }

        /// <summary>Con el INSCRITO recién llegado y el día de las llaves adelantado a hoy.</summary>
        private static LifeSession AtKeys(bool renting)
        {
            LifeSession session = Signed(renting);
            World world = session.World;
            HomePaperwork papers = world.Player.HomePurchase!.Paperwork!;
            papers.RegistryDate = world.Date;
            SigningRules.Advance(world, Content, world.Player);
            Assert.True(papers.Registered);
            papers.KeysDate = world.Date;
            papers.PendingSince = world.Date;
            Assert.Equal(HomeKeysRules.KeysStep, PaperworkRules.Due(world, world.Player));
            return session;
        }

        private static bool Is(LifeSession session, string condition) =>
            Scripting.Expression.Parse(condition).IsTrue(new EventScope(session.World, Content, session.World.Player, null, readOnly: true));

        [Fact]
        public void AlFirmarConCredito_EmpiezaElDividendo_ConLaTasaDeSuBancoYLosAnosQueEligio()
        {
            LifeSession session = Signed(renting: false);
            Character player = session.World.Player;
            Debt debt = Assert.Single(player.Debts, d => d.TypeId == Mortgage);
            HomePaperwork papers = player.HomePurchase!.Paperwork!;

            decimal unit = PurchaseRules.UnitValue(session.World, Content, player);
            Assert.Equal(System.Math.Round(papers.LoanUnits * unit, System.MidpointRounding.AwayFromZero), debt.Balance);
            Assert.Equal(25 * 12, debt.RemainingInstallments);
            Assert.Equal(0.043, debt.AnnualRate);
        }

        [Fact]
        public void ElDividendo_CalzaConLoQueMostrabaElBanco_YSeCobraElMesSiguiente()
        {
            LifeSession session = Signed(renting: false);
            Character player = session.World.Player;
            HomePaperwork papers = player.HomePurchase!.Paperwork!;
            decimal unit = PurchaseRules.UnitValue(session.World, Content, player);
            // La cotización del banco: la cuota fija en UF con la tasa dividida en 12, más los seguros.
            decimal quoted = (PurchaseRules.Annuity(papers.LoanUnits, 0.043, 25 * 12) + (papers.LoanUnits * 0.0004m)) * unit;

            decimal dividend = HomeKeysRules.Dividend(session.World, Content, player);

            Assert.InRange((double)(dividend / quoted), 0.995, 1.01);

            decimal before = player.Debts.Single(d => d.TypeId == Mortgage).Balance;
            for (int week = 0; week < 6; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.Contains(player.Account!.Movements, m => m.Id == "movimiento.pago_deuda" && m.Detail == Mortgage);
            Assert.True(player.Debts.Single(d => d.TypeId == Mortgage).Balance < before * 1.01m);
        }

        [Fact]
        public void AlContado_NoHayDividendo()
        {
            LifeSession session = SigningTests.AtSigning();
            Character player = session.World.Player;
            player.HomePurchase!.PaidWith = MortgageRules.Cash;

            SigningRules.Sign(session.World, Content, player);

            Assert.DoesNotContain(player.Debts, d => d.TypeId == Mortgage);
            Assert.Equal(0, HomeKeysRules.Dividend(session.World, Content, player));
        }

        [Fact]
        public void ConElInscrito_ElCorredorDaElDiaDeLasLlaves()
        {
            LifeSession session = Signed(renting: false);
            World world = session.World;
            HomePaperwork papers = world.Player.HomePurchase!.Paperwork!;
            papers.RegistryDate = world.Date;

            SigningRules.Advance(world, Content, world.Player);

            Assert.Equal(HomeKeysRules.KeysStep, papers.Pending);
            Assert.NotNull(papers.KeysDate);
            Assert.InRange(papers.KeysDate!.Value.WeeksSince(world.Date), 1, 2);
        }

        [Fact]
        public void SinArriendo_AlRecibirLasLlaves_SeMuda_YLaCasaEsSuya()
        {
            LifeSession session = AtKeys(renting: false);
            World world = session.World;
            Character player = world.Player;
            string commune = player.HomePurchase!.CommuneId;

            Assert.False(HomeKeysRules.CanWaitForNotice(world, Content, player));
            HomeKeysRules.TakeKeys(world, Content, player, moveNow: true);

            Assert.Null(player.HomePurchase);
            Assert.NotNull(player.Home);
            Assert.True(player.Home!.LivesThere);
            Assert.Equal(commune, player.Residence!.CommuneId);
            Assert.True(player.HasFlag(HousingRules.LivesOnOwnFlag));
            Assert.True(Is(session, "jugador.casa_propia"));
            Assert.Contains(world.Journal, j => j.CharacterId == player.Id && j.TextKey == HomeKeysRules.KeysJournal);
            Assert.Contains(world.Journal, j => j.CharacterId == player.Id && j.TextKey == HomeKeysRules.MovedJournal);
            // Con casa propia no se piden visitas a otras casas (vender llega después).
            Assert.False(HomeVisitRules.CanSchedule(world, Content, player));
        }

        [Fact]
        public void ConArriendoSinAviso_MudarseYaPagaLosMesesDeAviso_YDevuelvenLaGarantia()
        {
            LifeSession session = AtKeys(renting: true);
            World world = session.World;
            Character player = world.Player;
            Lease lease = player.Lease!;
            decimal rent = ExpenseSystem.RentShare(world, Content, player, world.EconomyOf("pais.chile")!.PriceIndex);
            decimal deposit = lease.Deposit;
            decimal before = player.Money;

            Assert.Equal(2, HomeKeysRules.MonthsToPay(world, Content, player));
            HomeKeysRules.TakeKeys(world, Content, player, moveNow: true);

            Assert.Null(player.Lease);
            Assert.True(player.Home!.LivesThere);
            Assert.Equal(before - (2 * rent) + deposit, player.Money);
            Assert.Contains(player.Account!.Movements, m => m.Id == HomeKeysRules.NoticeMovement);
        }

        [Fact]
        public void ConArriendoSinAviso_EsperarElAviso_AvisaHoy_YSeMudaSoloCuandoSeCumple()
        {
            LifeSession session = AtKeys(renting: true);
            World world = session.World;
            Character player = world.Player;

            HomeKeysRules.TakeKeys(world, Content, player, moveNow: false);

            OwnedHome home = player.Home!;
            Assert.False(home.LivesThere);
            Assert.NotNull(player.Lease);
            Assert.Equal(world.Date, player.Lease!.NoticeGivenOn);
            Assert.Equal(HomeKeysRules.NoticeEnds(Content, player), home.MoveDate);
            Assert.False(Is(session, "jugador.casa_propia"));
            Assert.True(Is(session, "jugador.tiene_casa_propia"));

            int weeks = home.MoveDate!.Value.WeeksSince(world.Date);
            for (int week = 0; week < weeks + 1 && !home.LivesThere; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.True(home.LivesThere);
            Assert.Null(player.Lease);
            Assert.DoesNotContain(player.Account!.Movements, m => m.Id == HomeKeysRules.NoticeMovement);
        }

        [Fact]
        public void SiAvisoATiempo_SeMudaSinPagarDeMas()
        {
            LifeSession session = AtKeys(renting: true);
            World world = session.World;
            Character player = world.Player;
            player.Lease!.NoticeGivenOn = world.Date.AddWeeks(-HomeKeysRules.NoticeWeeks(Content, player));

            Assert.Equal(0, HomeKeysRules.MonthsToPay(world, Content, player));
            Assert.False(Is(session, "jugador.puede_esperar_aviso"));
            HomeKeysRules.TakeKeys(world, Content, player, moveNow: true);

            Assert.DoesNotContain(player.Account!.Movements, m => m.Id == HomeKeysRules.NoticeMovement);
            Assert.True(player.Home!.LivesThere);
        }

        [Fact]
        public void AvisarAlArrendador_SoloDespuesDeLaPromesa_YLlegaUnCorreo()
        {
            LifeSession session = PaperworkTests.WithLoan(60000000m);
            World world = session.World;
            Character player = world.Player;
            HousingRules.Leave(world.Date, player);
            HousingRules.Sign(world, Content, player, "vivienda.departamento");

            Assert.False(HomeKeysRules.CanGiveNotice(player));
            PaperworkTests.SignNow(session);
            Assert.True(HomeKeysRules.CanGiveNotice(player));

            HomeKeysRules.GiveNotice(world, Content, player);

            Assert.Equal(world.Date, player.Lease!.NoticeGivenOn);
            Assert.False(HomeKeysRules.CanGiveNotice(player));
            Assert.NotEmpty(Content.MailsForJournal(HomeKeysRules.NoticeJournal));
            // Si después se echa atrás con la casa, el aviso no sigue corriendo.
            PaperworkRules.Desist(world, Content, player);
            Assert.Null(player.Lease.NoticeGivenOn);
        }

        [Fact]
        public void AlFirmarArrendandoSinAvisar_ElCorredorLeRecuerdaAvisar()
        {
            LifeSession session = Signed(renting: true);

            Assert.Contains(session.World.Journal, j => j.TextKey == HomeKeysRules.NoticeReminderJournal);
            Assert.NotEmpty(Content.ChatsForJournal(HomeKeysRules.NoticeReminderJournal));
        }

        [Fact]
        public void ConLasLlaves_PagaLosGastosComunes_AunqueTodaviaNoViva()
        {
            LifeSession session = AtKeys(renting: true);
            World world = session.World;
            Character player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            decimal before = ExpenseSystem.CommonFeesShare(world, player, index);
            decimal fees = player.HomePurchase!.BaseCommonFees;

            HomeKeysRules.TakeKeys(world, Content, player, moveNow: false);

            decimal after = ExpenseSystem.CommonFeesShare(world, player, index);
            Assert.Equal(before + (fees <= 0 ? 0 : Economy.PayrollCalculator.ToToday(fees, index)), after);
        }

        [Fact]
        public void ElMomentoDeLasLlaves_PasaEnLaCasaVacia_ConElCorredor()
        {
            EventDefinition keys = Content.GetEvent(Keys);

            Assert.Equal(HomeVisitRules.VisitPlace, keys.Place);
            Assert.Equal("corredor", keys.With);
            Assert.All(keys.Options, o => Assert.NotEqual(o.TextKey, Content.Text(o.TextKey, "es")));
        }

        [Fact]
        public void ElDiaDeLasLlaves_ElMomentoLlegaSolo_YElegirMudarseLaDejaTuya()
        {
            LifeSession session = Signed(renting: false);
            HomePaperwork papers = session.World.Player.HomePurchase!.Paperwork!;
            papers.RegistryDate = session.World.Date;
            PendingEvent? moment = null;
            for (int week = 0; week < 8 && moment == null; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == Keys)
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            EventDefinition definition = Content.GetEvent(Keys);
            int move = moment!.AvailableOptions.First(i => definition.Options[i].TextKey == "opcion.chile.casa.llaves.mudarse_sin_arriendo");
            session.Choose(move);

            Assert.True(session.World.Player.Home!.LivesThere);
            // El año queda con el título de las llaves (idea 11: la foto del capítulo es la casa vacía con el corredor).
            Assert.Contains(session.World.Journal, j => j.TextKey == HomeKeysRules.KeysJournal);
        }

        [Fact]
        public void MisTramites_MuestraLasLlaves_ElArriendo_YElDividendo()
        {
            LifeSession session = AtKeys(renting: true);
            var presenter = new LifePresenter(session);
            HomePaperworkView view = presenter.HomeProcedures()!;

            Assert.Contains(view.Steps, s => s.State == PaperworkStepView.Decide && s.Title == Content.Text("ui.tramites.llaves", "es"));
            Assert.NotEmpty(view.Dividend);
            Assert.NotEmpty(view.Lease);
            Assert.NotEmpty(view.NoticeLabel);

            HomeKeysRules.TakeKeys(session.World, Content, session.World.Player, moveNow: true);
            view = presenter.HomeProcedures()!;

            Assert.Equal(1, view.Progress);
            Assert.Empty(view.Lease);
            Assert.Empty(view.NoticeLabel);
            Assert.Equal(3, view.Papers.Count);
            Assert.Equal("tuya", presenter.HomeVisit()!.Stage);
        }

        [Fact]
        public void LaCasaPropia_SeGuardaYSeLee()
        {
            LifeSession session = AtKeys(renting: true);
            Character player = session.World.Player;
            HomeKeysRules.TakeKeys(session.World, Content, player, moveNow: false);
            OwnedHome home = player.Home!;

            Character again = LifeSession.Load(Content, session.SaveToText()).World.Player;

            Assert.NotNull(again.Home);
            Assert.Equal(home.KeysDate, again.Home!.KeysDate);
            Assert.Equal(home.MoveDate, again.Home.MoveDate);
            Assert.False(again.Home.LivesThere);
            Assert.Equal(home.Purchase.Paperwork!.Folio, again.Home.Purchase.Paperwork!.Folio);
            Assert.Equal(home.Purchase.Paperwork.KeysDate, again.Home.Purchase.Paperwork.KeysDate);
            Assert.Equal(player.Lease!.NoticeGivenOn, again.Lease!.NoticeGivenOn);
            Assert.Equal(player.Debts.Single(d => d.TypeId == Mortgage).AnnualRate, again.Debts.Single(d => d.TypeId == Mortgage).AnnualRate);
        }

        [Fact]
        public void LasLineasDeLasLlaves_LleganPorCorreoMensajitoOCapitulo()
        {
            foreach (string key in HomeKeysRules.Journals)
            {
                Assert.True(Content.MailsForJournal(key).Count > 0 || Content.ChatsForJournal(key).Count > 0, key + " no llega a ningún correo ni mensaje");
                Assert.NotEqual(key, Content.Text(key, "es"));
            }
        }
    }
}
