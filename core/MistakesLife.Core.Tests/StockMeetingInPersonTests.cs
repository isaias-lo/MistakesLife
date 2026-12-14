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
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Mercado, parte 4b: ir a la junta de accionistas en persona. Es opcional (se puede votar por
    /// celular o no votar); si vas, esa semana el tiempo se detiene en el salón del hotel, con quien
    /// preside el directorio, y lo que haces ahí (pedir la palabra, saludar) queda en el acta, en tu
    /// gente y en tu carpeta.
    /// </summary>
    public class StockMeetingInPersonTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        private const string Bank = "accion.chile.banco_nacional";

        private const string Hotel = "accion.chile.hotel_cordillera";

        private const string Moment = "evento.chile.bolsa.junta_en_persona";

        /// <summary>Una vida en Chile a los 26 años, con celular, correo, cuenta y acciones de dos empresas.</summary>
        private static LifeSession Shareholder()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent old)
            {
                session.Choose(old.AvailableOptions[0]);
            }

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
            player.Phone!.Install(ChatSystem.AppId);
            player.Phone.Install(StockMarketRules.AppId);
            player.Money = 20000000m;
            StockMarketRules.Ensure(world, Content, "pais.chile");
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, Bank, 3000));
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, Hotel, 500));
            return session;
        }

        /// <summary>Juega semana a semana (eligiendo la primera opción de otros momentos) hasta la citación.</summary>
        private static void AdvanceToCall(LifeSession session)
        {
            World world = session.World;
            for (int i = 0; i < 2 * GameDate.WeeksPerYear && StockMeetingRules.Pending(world, world.Player, Bank) == null; i++)
            {
                if (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(1);
            }

            Assert.NotNull(StockMeetingRules.Pending(world, world.Player, Bank));
        }

        /// <summary>Juega hasta que se detiene el tiempo en la junta; null si no pasó en el plazo.</summary>
        private static PendingEvent? AdvanceToMoment(LifeSession session)
        {
            for (int i = 0; i < 6; i++)
            {
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == Moment)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }

            return session.Pending is PendingEvent last && last.EventId == Moment ? last : null;
        }

        private static int Option(PendingEvent pending, string textKey) =>
            pending.AvailableOptions.Single(i => Content.GetEvent(pending.EventId).Options[i].TextKey == textKey);

        [Fact]
        public void IrEnPersona_LlegaQuienPresideElDirectorio_YSeVaAUnaSolaJunta()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            Character player = world.Player;
            AdvanceToCall(session);
            var presenter = new LifePresenter(session);

            Assert.True(presenter.MercadoCard(Bank)!.Meeting!.CanGoInPerson);
            Assert.True(presenter.GoToStockMeeting(Bank, true));
            StockMarket market = world.StockMarketOf("pais.chile")!;
            Character chair = StockMeetingRules.ChairOf(world, market, Bank)!;
            Assert.NotNull(chair);
            Assert.Null(chair.Job);
            Assert.True(chair.AgeInYears(world.Date) >= StockMeetingRules.ChairMinAge);
            Assert.True(StockMeetingRules.Pending(world, player, Bank)!.InPerson);
            Assert.NotEmpty(presenter.MercadoCard(Bank)!.Meeting!.InPersonLabel);

            // Todas las juntas son la misma semana: elegir otra deja la primera por celular.
            Assert.True(presenter.GoToStockMeeting(Hotel, true));
            Assert.False(StockMeetingRules.Pending(world, player, Bank)!.InPerson);
            Assert.True(StockMeetingRules.Pending(world, player, Hotel)!.InPerson);

            // Y quien preside sigue siendo la misma persona si vuelves a elegir esa empresa.
            Assert.True(presenter.GoToStockMeeting(Bank, true));
            Assert.Equal(chair.Id, StockMeetingRules.ChairOf(world, market, Bank)!.Id);
        }

        [Fact]
        public void SinIrEnPersona_LaJuntaNoDetieneElTiempo()
        {
            LifeSession session = Shareholder();
            AdvanceToCall(session);

            Assert.Null(AdvanceToMoment(session));
            Assert.True(StockMeetingRules.Of(session.World, session.World.Player).First(m => m.InstrumentId == Bank).Held);
        }

        [Fact]
        public void EnLaJunta_ElTiempoSeDetieneEnElSalon_YSaludarATuPresidenciaLaHaceTuGente()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            Character player = world.Player;
            AdvanceToCall(session);
            var presenter = new LifePresenter(session);
            Assert.True(presenter.GoToStockMeeting(Bank, true));
            int chairId = StockMeetingRules.ChairOf(world, world.StockMarketOf("pais.chile")!, Bank)!.Id;

            PendingEvent pending = AdvanceToMoment(session)!;

            Assert.NotNull(pending);
            Assert.Equal(chairId, EventSystem.PersonOf(world, pending)!.Id);
            MomentSceneView scene = presenter.MomentScene()!;
            Assert.Equal(MomentSceneView.Out, scene.Scene);
            Assert.Equal(StockMeetingRules.MeetingShape, scene.Outing!.Shape);
            Assert.Equal(chairId, scene.Outing.Companion!.Id);
            Assert.Contains(Content.Text(Bank), scene.Caption);

            session.Choose(Option(pending, "opcion.bolsa.junta.saludar"));

            Assert.NotNull(player.RelationshipWith(chairId));
            Character chair = world.Characters.Single(c => c.Id == chairId);
            Assert.True(chair.RelationshipWith(player.Id)!.Trust > 0);
            Assert.Contains(presenter.People().Acquaintances, r => r.Id == chairId);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == "diario.bolsa.junta.saludo");

            // La credencial queda en tu carpeta (idea 14) y quien preside te escribe por Mensajito.
            session.Advance(1);
            Paper credential = Assert.Single(player.Papers, p => p.Kind == PaperRules.Meeting);
            Assert.Equal(Bank, credential.Subject);
            Assert.Equal(3000, credential.Number);
            Assert.Equal("dinero", PaperRules.GroupOf(PaperRules.Meeting));
            Assert.NotNull(player.Chats?.With(chairId));
        }

        [Fact]
        public void PedirLaPalabra_QuedaEnElActa_ConElGerenteQueResponde()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            AdvanceToCall(session);
            var presenter = new LifePresenter(session);
            Assert.True(presenter.GoToStockMeeting(Bank, true));
            PendingEvent pending = AdvanceToMoment(session)!;
            Assert.NotNull(pending);

            session.Choose(Option(pending, "opcion.bolsa.junta.palabra_trabajadores"));

            StockMeeting meeting = StockMeetingRules.Of(world, world.Player).First(m => m.InstrumentId == Bank);
            Assert.Equal(StockMeetingRules.QuestionWorkers, meeting.Question);
            Assert.Equal(StockMeetingVote.InFavor, meeting.Vote);
            MercadoMeetingView card = presenter.MercadoCard(Bank)!.Meeting!;
            Assert.Contains(world.Player.FirstName, card.SpokeLabel);
            Assert.False(card.CanGoInPerson);
            Assert.NotEmpty(card.InPersonLabel);
        }

        [Fact]
        public void IrEnPersona_SeGuarda_ConQuienPresideYTuPregunta()
        {
            LifeSession session = Shareholder();
            World world = session.World;
            AdvanceToCall(session);
            Assert.True(StockMeetingRules.GoInPerson(world, Content, world.Player, Bank, true));
            int chairId = StockMeetingRules.ChairOf(world, world.StockMarketOf("pais.chile")!, Bank)!.Id;

            World loaded = LifeSession.Load(Content, session.SaveToText()).World;

            StockMarket market = loaded.StockMarketOf("pais.chile")!;
            Assert.True(market.Meetings.Single(m => m.InstrumentId == Bank).InPerson);
            Assert.Equal(chairId, market.Quote(Bank)!.ChairId);
        }

        [Fact]
        public void JuntaPalabra_ConOtraPregunta_EsUnError()
        {
            World world = Shareholder().World;
            Assert.Throws<System.ArgumentException>(() => StockMeetingRules.Speak(world, world.Player, "chisme"));
        }
    }
}
