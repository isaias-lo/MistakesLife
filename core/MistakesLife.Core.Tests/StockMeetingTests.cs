using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Mercado, parte 4a: la junta de accionistas. Si tienes acciones, te citan por correo dos
    /// semanas antes; votas desde el celular (cada acción es un voto) o no votas; la junta se hace
    /// en abril, queda marcada en el gráfico de cada empresa y te llega el acta con lo que salió.
    /// </summary>
    public class StockMeetingTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        private const string Bank = "accion.chile.banco_nacional";

        /// <summary>Una vida en Chile a los 26 años, con cuenta en el banco, correo y plata, que compró acciones y un fondo.</summary>
        private static LifeSession Shareholder(int bankShares = 20000)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            decimal net = PayrollCalculator.ToToday(850000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            foreach (Debt debt in player.Debts.ToList())
            {
                player.RemoveDebt(debt);
            }

            player.Delinquent = false;
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            if (player.Phone == null)
            {
                PhoneRules.GivePhone(world, Content, player);
            }

            PhoneRules.CreateMail(world, player);
            player.Phone!.Install(StockMarketRules.AppId);
            player.Money = 20000000m;
            StockMarketRules.Ensure(world, Content, "pais.chile");
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, Bank, bankShares));
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, "fondo.chile.acciones_chile", 10));
            return session;
        }

        /// <summary>La semana de este año (o del próximo) que cae en esa semana del año.</summary>
        private static GameDate WeekOfYear(World world, int weekOfYear)
        {
            GameDate date = world.Date;
            while (date.WeekOfYear != weekOfYear)
            {
                date = date.AddWeeks(1);
            }

            return date;
        }

        [Fact]
        public void Citacion_LlegaDosSemanasAntes_SoloPorLasAcciones_ConElDividendoPropuesto()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMeetingDefinition rules = Chile.Meeting!;
            GameDate notice = WeekOfYear(world, rules.Week - rules.NoticeWeeks);

            StockMeetingRules.Call(world, Content, market, Chile, notice.AddWeeks(-1));
            Assert.Empty(market.Meetings);

            StockMeetingRules.Call(world, Content, market, Chile, notice);

            StockMeeting meeting = Assert.Single(market.Meetings);
            Assert.Equal(Bank, meeting.InstrumentId);
            Assert.Equal(notice.AddWeeks(rules.NoticeWeeks), meeting.Date);
            Assert.True(meeting.Dividend > 0);
            Assert.Single(world.Journal, e => e.CharacterId == world.Player.Id && e.TextKey == StockMeetingRules.CallJournal);

            StockMeetingRules.Call(world, Content, market, Chile, notice);
            Assert.Single(market.Meetings);
        }

        [Fact]
        public void VotarEnContra_SeCuentaConTusAcciones_YLlegaElActa()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMeetingDefinition rules = Chile.Meeting!;
            GameDate notice = WeekOfYear(world, rules.Week - rules.NoticeWeeks);
            StockMeetingRules.Call(world, Content, market, Chile, notice);

            Assert.True(StockMeetingRules.Vote(world, player, Bank, StockMeetingVote.Against, StockMeetingDirector.Independent));
            StockMeetingRules.Hold(world, market, Chile, notice.AddWeeks(rules.NoticeWeeks), new GameRandom(3));

            StockMeeting meeting = Assert.Single(market.Meetings);
            Assert.True(meeting.Held);
            Assert.Equal(20000, meeting.Units);
            double mine = StockMeetingRules.Share(Chile, Bank, 20000);
            Assert.True(mine > 0);
            Assert.True(meeting.InFavor <= 1 - mine);
            Assert.True(meeting.InFavor >= 1 - rules.MaxAgainst - mine);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == StockMeetingRules.MinutesJournal);
            foreach (StockInstrumentDefinition share in Chile.Instruments.Where(i => i.IsShare))
            {
                Assert.Contains(market.Events, e => e.InstrumentId == share.Id && e.EventId == StockMeetingRules.MeetingEvent);
            }

            Assert.DoesNotContain(market.Events, e => e.InstrumentId == "fondo.chile.acciones_chile" && e.EventId == StockMeetingRules.MeetingEvent);
            Assert.False(StockMeetingRules.Vote(world, player, Bank, StockMeetingVote.InFavor, StockMeetingDirector.None));
        }

        [Fact]
        public void SiVendesAntesDeLaJunta_NoVotas()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            Character player = world.Player;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMeetingDefinition rules = Chile.Meeting!;
            GameDate notice = WeekOfYear(world, rules.Week - rules.NoticeWeeks);
            StockMeetingRules.Call(world, Content, market, Chile, notice);
            Assert.True(StockMeetingRules.Vote(world, player, Bank, StockMeetingVote.InFavor, StockMeetingDirector.Controller));
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Sell(world, Content, player, Bank, 20000));

            StockMeetingRules.Hold(world, market, Chile, notice.AddWeeks(rules.NoticeWeeks), new GameRandom(3));

            StockMeeting meeting = Assert.Single(market.Meetings);
            Assert.Equal(0, meeting.Units);
            Assert.False(meeting.Voted);
        }

        [Fact]
        public void Mercado_MuestraLaJunta_QuienVota_YTuParteQueNoSaleComoCero()
        {
            LifeSession session = Shareholder(bankShares: 1200);
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMeetingDefinition rules = Chile.Meeting!;
            StockMeetingRules.Call(world, Content, market, Chile, WeekOfYear(world, rules.Week - rules.NoticeWeeks));
            var presenter = new LifePresenter(session);

            MercadoMeetingView card = presenter.MercadoCard(Bank)!.Meeting!;

            Assert.True(card.CanVote);
            Assert.False(card.Held);
            Assert.Equal(5, card.Agenda.Count);
            Assert.Equal(4, card.Owners.Count);
            MercadoOwnerView me = card.Owners.Single(o => o.IsPlayer);
            Assert.Contains("1.200", me.Label);
            Assert.NotEqual("0 %", me.ShareLabel);
            Assert.Contains("8", card.SeatLabel);
            Assert.Single(presenter.Mercado()!.Meetings);

            Assert.True(presenter.VoteStockMeeting(Bank, StockMeetingVote.Abstain, StockMeetingDirector.Independent));
            MercadoMeetingView voted = presenter.MercadoCard(Bank)!.Meeting!;
            Assert.Equal(StockMeetingVote.Abstain, voted.Vote);
            Assert.Equal(StockMeetingDirector.Independent, voted.Director);
        }

        [Fact]
        public void LaJunta_SeGuarda_ConTuVoto()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMeetingDefinition rules = Chile.Meeting!;
            StockMeetingRules.Call(world, Content, market, Chile, WeekOfYear(world, rules.Week - rules.NoticeWeeks));
            StockMeetingRules.Vote(world, world.Player, Bank, StockMeetingVote.Against, StockMeetingDirector.Independent);

            StockMeeting loaded = LifeSession.Load(Content, session.SaveToText()).World.StockMarketOf("pais.chile")!.Meetings.Single();

            Assert.Equal(Bank, loaded.InstrumentId);
            Assert.Equal(StockMeetingVote.Against, loaded.Vote);
            Assert.Equal(StockMeetingDirector.Independent, loaded.Director);
            Assert.Equal(market.Meetings[0].Dividend, loaded.Dividend);
        }

        [Fact]
        public void EnUnaVidaQueSigue_LaCitacionYElActaLleganSolas()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            StockMeetingDefinition rules = Chile.Meeting!;
            GameDate junta = WeekOfYear(world, rules.Week);
            var system = new StockMarketSystem(Content);
            for (GameDate week = world.Date; week.TotalWeeks <= junta.TotalWeeks; week = week.AddWeeks(1))
            {
                system.Tick(world, new WeekContext(week, new GameRandom((ulong)week.TotalWeeks)));
            }

            Assert.Contains(world.Journal, e => e.CharacterId == world.Player.Id && e.TextKey == StockMeetingRules.CallJournal);
            Assert.Contains(world.Journal, e => e.CharacterId == world.Player.Id && e.TextKey == StockMeetingRules.MinutesJournal);
            Assert.True(world.StockMarketOf("pais.chile")!.Meetings.Single().Held);
        }
    }
}
