using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Comprar casa en Argentina, parte 1d-3 (D7b): "¿Cómo la pagás?" con crédito UVA. Tres bancos,
    /// la tasa baja si cobrás el sueldo ahí (o si la casa queda en la Ciudad, en el Banco Porteño) y
    /// la cuota en pesos sube con la inflación.
    /// </summary>
    public class UvaMortgageTests
    {
        private const string Patria = "banco.argentina.patria";

        private const string Porteno = "banco.argentina.porteno";

        private const string Plata = "banco.argentina.plata";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>
        /// Una vida en Argentina a los 30, con celular, trabajo en blanco hace dos años, buen sueldo,
        /// ahorros, la cuenta en ese banco y una propiedad de esa comuna ya elegida.
        /// </summary>
        private static LifeSession WithChosenHome(string accountBank = Patria, string communeId = "comuna.la_matanza", decimal money = 150000000m)
        {
            var session = new LifeSession(Content, 7, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = world.Player;
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            const decimal net = 12000000m;
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 24 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            if (player.Account == null || player.Account.BankId != accountBank)
            {
                player.Account = null;
                Effect.Parse($"jugador.abrir_cuenta('{accountBank}')").Apply(scope);
            }

            player.Account!.CreditScore = 700;
            player.Money = money;
            player.Routine = new Life.Routine("libre");
            SaleListing listing = PurchaseRules.Listings(world, Content, player, communeId)[0];
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, player.Id, world.Date)
            {
                Stage = HomePurchaseStage.Chosen,
            };
            return session;
        }

        private static MortgageBankDefinition Bank(LifeSession session, string id) =>
            MortgageRules.Banks(Content, session.World.Player).First(b => b.BankId == id);

        [Fact]
        public void Argentina_TieneTresBancosConCreditoUva_HastaEl75PorCiento()
        {
            LifeSession session = WithChosenHome();
            PurchaseTermsDefinition terms = PurchaseRules.Terms(Content, session.World.Player)!;

            Assert.Equal(new[] { Patria, Porteno, Plata }, MortgageRules.Banks(Content, session.World.Player).Select(b => b.BankId));
            Assert.Equal(0.25, terms.MinDownPayment);
            Assert.Equal(0.25, terms.MaxPaymentShare);
            Assert.Equal(30, terms.TermsYears.Max());
            Assert.Equal(5, terms.LaterPaymentYears);
        }

        [Fact]
        public void ConElSueldoEnElBanco_LaTasaBaja_YEnLosOtrosNo()
        {
            LifeSession session = WithChosenHome(Patria);
            Character player = session.World.Player;

            Assert.Equal(0.067, MortgageRules.RateOf(player, Bank(session, Patria)));
            Assert.Equal(0.105, MortgageRules.RateOf(player, Bank(session, Plata)));
            Assert.Equal(0.095, MortgageRules.RateOf(player, Bank(session, Porteno)));

            // Con la misma cuenta pero sin recibo de sueldo, no hay rebaja.
            player.Job = new Job(JobKind.Freelance, 12000000m, 1) { MonthsInJob = 24 };
            Assert.Equal(0.12, MortgageRules.RateOf(player, Bank(session, Patria)));
        }

        [Fact]
        public void ElBancoPorteno_CobraMenos_SiLaCasaQuedaEnLaCiudad()
        {
            LifeSession inCity = WithChosenHome(Patria, "comuna.caballito", 400000000m);
            LifeSession outside = WithChosenHome(Patria, "comuna.la_matanza");

            Assert.Equal(0.065, MortgageRules.RateOf(inCity.World.Player, Bank(inCity, Porteno)));
            Assert.Equal(0.095, MortgageRules.RateOf(outside.World.Player, Bank(outside, Porteno)));
        }

        [Fact]
        public void LaCuota_EsMasBajaEnElBancoDondeCobras_YSeVeEnLaPantalla()
        {
            LifeSession session = WithChosenHome(Patria);
            Character player = session.World.Player;
            PurchaseQuote mine = MortgageRules.Quote(session.World, Content, player, Bank(session, Patria), 0.25, 20);
            PurchaseQuote other = MortgageRules.Quote(session.World, Content, player, Bank(session, Plata), 0.25, 20);

            Assert.True(mine.Payment < other.Payment);

            HomePayView pay = new LifePresenter(session).HomePay(0.25, 20)!;
            HomeBankView patria = pay.Banks.First(b => b.BankId == Patria);
            HomeBankView plata = pay.Banks.First(b => b.BankId == Plata);
            Assert.Contains("6,7", patria.RateLabel);
            Assert.Contains("sueldo", patria.RateNote);
            Assert.Contains("7,5", plata.RateNote);
        }

        [Fact]
        public void LaCuotaEnPesos_SubeConLaInflacion_YLaPantallaMuestraElAno1YElAno6()
        {
            LifeSession session = WithChosenHome();
            World world = session.World;
            double inflation = world.EconomyOf("pais.argentina")!.InflationLast12Months;
            Assert.True(inflation > 0);

            decimal later = MortgageRules.PaymentLater(world, world.Player, 1000000m, 5);
            Assert.Equal((double)later, 1000000 * System.Math.Pow(1 + inflation, 5), 0);

            HomePayView pay = new LifePresenter(session).HomePay(0.25, 20)!;
            Assert.All(pay.Banks, b =>
            {
                Assert.StartsWith("Año 1", b.NowLabel);
                Assert.StartsWith("Año 6", b.LaterLabel);
                Assert.True(b.LaterRatio > 1);
            });
            Assert.Contains("UVA", pay.Note);
        }

        [Fact]
        public void Chile_NoMuestraLaCuotaDespues_NiRebajas()
        {
            var session = new LifeSession(Content, 7, "pais.chile");
            PurchaseTermsDefinition terms = PurchaseRules.Terms(Content, session.World.Player)!;

            Assert.Equal(0, terms.LaterPaymentYears);
            Assert.All(terms.Banks, b => Assert.Null(b.SalaryRate));
        }

        [Fact]
        public void LosBancosContestanPorCorreo_YLaPreaprobacionDetieneElTiempoEnTuCasa()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            session.RequestMortgage(0.25, 20);

            PendingEvent? moment = null;
            for (int i = 0; i < 4 && moment == null; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.argentina.casa.preaprobado")
                    {
                        moment = pending;
                        break;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Assert.NotNull(moment);
            Assert.All(player.HomePurchase!.Requests.Where(r => r.Result != null), r =>
                Assert.NotEmpty(Content.MailsForJournal(MortgageRules.Journal(r.BankId, r.Result!))));
            Assert.Equal(MomentSceneView.Home, new LifePresenter(session).MomentScene()!.Scene);

            session.Choose(moment!.AvailableOptions[0]);
            Assert.Equal(HomePurchaseStage.Financed, player.HomePurchase.Stage);
            // Sigue con un banco que ya le dijo que sí.
            Assert.Contains(player.HomePurchase.Requests, r => r.BankId == player.HomePurchase.PaidWith && r.Result == MortgageRules.Approved);
        }

        [Fact]
        public void SiLeApruebanVarios_SigueConElDeMenorTasa()
        {
            LifeSession session = WithChosenHome(Patria);
            Character player = session.World.Player;
            session.RequestMortgage(0.25, 20);
            foreach (MortgageRequest request in player.HomePurchase!.Requests)
            {
                request.Result = MortgageRules.Approved;
            }

            MortgageRules.Accept(Content, player);

            // El banco donde cobra el sueldo: 6,7 % contra 9,5 % y 10,5 %.
            Assert.Equal(Patria, player.HomePurchase.PaidWith);
        }

        [Fact]
        public void TodoMotivoDeRechazo_TieneSuCorreoYSuTexto_EnLosTresBancos()
        {
            foreach (string bank in new[] { Patria, Porteno, Plata })
            {
                foreach (string result in MortgageRules.Refusals.Append(MortgageRules.Approved))
                {
                    string journal = MortgageRules.Journal(bank, result);
                    Assert.NotEqual(journal, Content.Text(journal, "es"));
                    Assert.NotEmpty(Content.MailsForJournal(journal));
                }
            }
        }

        [Fact]
        public void SinAnticipo_ElBancoDiceQueNo_PorElAnticipo()
        {
            LifeSession session = WithChosenHome(money: 0);
            Character player = session.World.Player;

            Assert.Equal("pie", MortgageRules.Evaluate(session.World, Content, player, Bank(session, Patria), 0.25, 20));
        }

        [Fact]
        public void VidasEnArgentina_PidenElCreditoUva_YVenLaPreaprobacion()
        {
            HashSet<string> seen = CareerAreaLives.ArgentinaMortgageEvents(Content, lives: 4);

            Assert.Contains("evento.argentina.casa.preaprobado", seen);
        }

        /// <summary>Le pone a esa vida una pareja con la que vive y que gana eso al mes (con su liquidación).</summary>
        private static Character AddPartner(LifeSession session, decimal net)
        {
            World world = session.World;
            Character player = world.Player;
            if (player.PartnerId is int old && world.TryGetCharacter(old, out Character? before))
            {
                before.PartnerId = null;
            }

            var partner = new Character(world.NextCharacterId(), "Camila", "Prueba", Sex.Female, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = player.Residence,
            };
            world.AddCharacter(partner);
            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            player.CoupleStage = CoupleStage.LivingTogether;
            partner.CoupleStage = CoupleStage.LivingTogether;
            if (net > 0)
            {
                partner.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 24 };
                partner.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            }

            return partner;
        }

        /// <summary>Deja el sueldo del jugador justo bajo lo que pide el banco para esa cuota.</summary>
        private static decimal LowerSalaryBelowNeeded(LifeSession session)
        {
            World world = session.World;
            Character player = world.Player;
            PurchaseQuote quote = MortgageRules.Quote(world, Content, player, Bank(session, Patria), 0.25, 20);
            decimal needed = PurchaseRules.IncomeNeeded(Content, player, quote);
            decimal net = System.Math.Round(needed * 0.6m);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 24 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            return net;
        }

        [Fact]
        public void SiElSueldoNoAlcanza_SumarElDeTuPareja_HaceQueElBancoApruebe()
        {
            LifeSession session = WithChosenHome();
            Character player = session.World.Player;
            decimal net = LowerSalaryBelowNeeded(session);
            AddPartner(session, net);

            Assert.Equal("renta", MortgageRules.Evaluate(session.World, Content, player, Bank(session, Patria), 0.25, 20));

            session.SetMortgagePartner(true);

            Assert.True(player.HomePurchase!.WithPartner);
            Assert.Equal(net, MortgageRules.PartnerIncome(session.World, Content, player));
            Assert.Equal(MortgageRules.Approved, MortgageRules.Evaluate(session.World, Content, player, Bank(session, Patria), 0.25, 20));
            Assert.Contains(session.World.Journal, j => j.TextKey == MortgageRules.WithPartnerJournal);
            Assert.NotEmpty(Content.ChatsForJournal(MortgageRules.WithPartnerJournal));
        }

        [Fact]
        public void SinPareja_OSiNoVivenJuntos_OSiNoGana_NoHayAQuienSumar()
        {
            LifeSession session = WithChosenHome();
            World world = session.World;
            Character player = world.Player;
            if (player.PartnerId is int id)
            {
                world.GetCharacter(id).PartnerId = null;
                player.PartnerId = null;
            }

            Assert.Null(MortgageRules.PartnerToAdd(world, Content, player));
            Assert.Throws<System.InvalidOperationException>(() => session.SetMortgagePartner(true));

            Character partner = AddPartner(session, 0);
            partner.WorkStatus = WorkStatus.Unemployed;
            Assert.Null(MortgageRules.PartnerToAdd(world, Content, player));

            partner.WorkStatus = WorkStatus.Working;
            Assert.NotNull(MortgageRules.PartnerToAdd(world, Content, player));

            player.CoupleStage = CoupleStage.Dating;
            partner.CoupleStage = CoupleStage.Dating;
            Assert.Null(MortgageRules.PartnerToAdd(world, Content, player));
        }

        [Fact]
        public void LaPantalla_OfreceSumarATuPareja_YNoDejaCambiarloMientrasLosBancosRevisan()
        {
            LifeSession session = WithChosenHome();
            var presenter = new LifePresenter(session);
            AddPartner(session, 5000000m);

            HomePayView before = presenter.HomePay(0.25, 20)!;
            Assert.Contains("Camila", before.PartnerLabel);
            Assert.False(before.WithPartner);
            Assert.True(before.CanTogglePartner);

            presenter.SetMortgagePartner(true);
            HomePayView with = presenter.HomePay(0.25, 20)!;
            Assert.True(with.WithPartner);
            Assert.Contains(with.Requirements, r => r.Label.Contains("Entre los dos"));

            presenter.RequestMortgage(0.25, 20);
            Assert.False(presenter.HomePay()!.CanTogglePartner);
            Assert.Throws<System.InvalidOperationException>(() => session.SetMortgagePartner(false));
        }

        [Fact]
        public void SumarATuPareja_SeGuardaYSeCarga()
        {
            LifeSession session = WithChosenHome();
            AddPartner(session, 5000000m);
            session.SetMortgagePartner(true);

            LifeSession again = LifeSession.Load(Content, session.SaveToText());

            Assert.True(again.World.Player.HomePurchase!.WithPartner);
        }

        [Fact]
        public void Chile_TodaviaNoSumaElSueldoDeLaPareja()
        {
            var session = new LifeSession(Content, 7, "pais.chile");

            Assert.False(PurchaseRules.Terms(Content, session.World.Player)!.AddsPartner);
        }
    }
}
