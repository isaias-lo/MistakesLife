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
    /// Mercado, parte 3c-2: los datos de tu gente. Los hechos de las empresas se deciden una
    /// semana antes; quien trabaja ahí y te quiere te lo puede contar por Mensajito, y un amigo
    /// te puede pasar un rumor (que a veces no es nada). Usar un dato de adentro es usar
    /// información privilegiada: la CMF te puede mandar un oficio y después multarte.
    /// </summary>
    public class StockTipTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        /// <summary>Las reglas de los datos de Chile, cambiando solo las probabilidades (para que pase seguro).</summary>
        private static StockMarketDefinition Sure(double inside, double rumor, double rumorTrue, double watchdog)
        {
            StockTipDefinition chile = Chile.Tips!;
            return new StockMarketDefinition
            {
                Phases = Chile.Phases,
                Instruments = Chile.Instruments,
                Events = Chile.Events,
                Tips = new StockTipDefinition
                {
                    MinAffection = chile.MinAffection,
                    Inside = inside,
                    RumorPerWeek = rumor,
                    RumorTrue = rumorTrue,
                    WatchdogChance = watchdog,
                    QuestionWeeks = chile.QuestionWeeks,
                    FineWeeks = chile.FineWeeks,
                    FineTimesGain = chile.FineTimesGain,
                },
            };
        }

        /// <summary>Una vida en Chile a los 26 años, con cuenta en el banco, correo, Mensajito y plata.</summary>
        private static LifeSession Investor()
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

            if (!player.Phone!.Has(ChatSystem.AppId))
            {
                player.Phone.Install(ChatSystem.AppId);
            }

            player.Phone.Install(StockMarketRules.AppId);

            PhoneRules.CreateMail(world, player);
            player.Chats ??= new ChatInbox(world.Journal.Count);
            player.Money = 5000000m;
            return session;
        }

        /// <summary>Su mamá, que lo quiere mucho y trabaja en una empresa de la bolsa.</summary>
        private static (Character Mother, StockQuote Quote) MotherAtListedCompany(World world)
        {
            Character player = world.Player;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            Assert.True(mother.IsAlive);
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockQuote quote = market.Quotes.Values.First(q => q.CompanyId.HasValue && Chile.Instrument(q.InstrumentId)!.IsShare);
            mother.Job = new Job(JobKind.Employee, 900000m, 1) { CompanyId = quote.CompanyId };
            RelationshipRules.Edit(world, mother, player).Affection = 90;
            return (mother, quote);
        }

        [Fact]
        public void QuienTrabajaEnLaEmpresa_TeCuentaElHechoQueViene_PorMensajito_ConElNombreDeLaEmpresa()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            (Character mother, StockQuote quote) = MotherAtListedCompany(world);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            GameDate week = world.Date;
            market.AddUpcoming(new StockUpcomingEvent(week.AddWeeks(1), 2, quote.InstrumentId, "bolsa.hecho.resultados_buenos", 0.05));

            StockTipRules.TellTips(world, Content, market, Sure(inside: 1, rumor: 0, rumorTrue: 0, watchdog: 0), week, new GameRandom(1));

            StockTip tip = Assert.Single(market.Tips);
            Assert.True(tip.Inside);
            Assert.True(tip.Up);
            Assert.True(tip.Real);
            Assert.Equal(mother.Id, tip.FromId);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == StockTipRules.InsideUpJournal);

            new ChatSystem(Content).Tick(world, new WeekContext(week, new GameRandom(2)));
            Assert.Equal("chat.dato_bolsa.adentro_sube", player.Chats!.With(mother.Id)!.AwaitingReply);

            // Lo ve por Mensajito con el nombre de la empresa, y en Mercado como tarjeta con la advertencia.
            ChatView chat = new LifePresenter(session).Chat(mother.Id)!;
            string company = Content.Text(quote.InstrumentId);
            Assert.Contains(company, chat.Messages.Last().Text);
            MercadoTipView card = new LifePresenter(session).MercadoCard(quote.InstrumentId)!.Tip!;
            Assert.True(card.Inside);
            Assert.Contains("18.045", card.Warning);
            Assert.Single(new LifePresenter(session).Mercado()!.Tips);
        }

        [Fact]
        public void UsarUnDatoDeAdentro_LaCmfTeMandaUnOficio_YDespuesTeMultaElDobleDeLoQueGanaste()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            (Character mother, StockQuote quote) = MotherAtListedCompany(world);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            StockMarketDefinition rules = Sure(inside: 1, rumor: 0, rumorTrue: 0, watchdog: 1);

            // Te lo contaron la semana pasada; compras ahora, antes de que se informe.
            market.AddTip(new StockTip(world.Date.AddWeeks(-1), player.Id, mother.Id, quote.InstrumentId, up: true, inside: true, real: true));
            decimal before = quote.Price;
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, quote.InstrumentId, 10));

            // Se informa el hecho y el precio sube 10 %.
            quote.Price = before * 1.1m;
            StockTipRules.CheckTrades(world, market, rules, world.Date, new GameRandom(3));
            StockTip tip = market.Tips.Single();
            Assert.True(tip.Checked);
            Assert.Equal(System.Math.Round(10 * ((before * 1.1m) - before), System.MidpointRounding.AwayFromZero), tip.Gain);
            Assert.Equal(world.Date, tip.CaseOpened);

            StockTipRules.FollowCases(world, market, rules, world.Date.AddWeeks(rules.Tips!.QuestionWeeks));
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == StockTipRules.QuestionJournal);
            Assert.Equal(0, tip.Fine);

            decimal money = player.Money;
            StockTipRules.FollowCases(world, market, rules, world.Date.AddWeeks(rules.Tips.FineWeeks));
            Assert.Equal(tip.Gain * 2, tip.Fine);
            Assert.Equal(money - tip.Fine, player.Money);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == StockTipRules.FineJournal);

            // El caso queda guardado.
            StockTip loaded = LifeSession.Load(Content, session.SaveToText()).World.StockMarketOf("pais.chile")!.Tips.Single();
            Assert.Equal(tip.Fine, loaded.Fine);
            Assert.Equal(tip.CaseOpened, loaded.CaseOpened);
            Assert.True(loaded.Inside && loaded.Questioned && loaded.Checked);
        }

        [Fact]
        public void SiNoUsasElDato_NoPasaNada()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            (Character mother, StockQuote quote) = MotherAtListedCompany(world);
            StockMarket market = world.StockMarketOf("pais.chile")!;
            market.AddTip(new StockTip(world.Date.AddWeeks(-1), player.Id, mother.Id, quote.InstrumentId, up: true, inside: true, real: true));

            StockTipRules.CheckTrades(world, market, Sure(1, 0, 0, watchdog: 1), world.Date, new GameRandom(3));

            Assert.Null(market.Tips.Single().CaseOpened);
        }

        [Fact]
        public void UnRumorDeUnAmigo_PuedeSerPuroCuento_YUsarloNoEsDelito()
        {
            LifeSession session = Investor();
            World world = session.World;
            Character player = world.Player;
            Effect.Parse("jugador.conocer('amistad')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            Character friend = RelationshipRules.WithBond(world, player, RelationshipBond.Friend).OrderBy(c => c.Id).Last();
            RelationshipRules.Edit(world, friend, player).Affection = 90;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            GameDate week = world.Date;

            StockTipRules.TellTips(world, Content, market, Sure(inside: 0, rumor: 1, rumorTrue: 0, watchdog: 1), week, new GameRandom(4));

            StockTip tip = Assert.Single(market.Tips);
            Assert.False(tip.Inside);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && StockTipRules.TipJournals.Contains(e.TextKey));
            Assert.Contains(friend, StockTipRules.Tippers(world, player));

            // Compra con el rumor la semana siguiente y gana: no es un dato de adentro, nadie lo investiga.
            new WeekCycle().AdvanceWeek(world);
            StockQuote quote = market.Quote(tip.InstrumentId)!;
            StockMarketRules.Buy(world, Content, player, tip.InstrumentId, 10);
            quote.Price *= tip.Up ? 1.2m : 0.8m;
            StockTipRules.CheckTrades(world, market, Sure(0, 1, 0, watchdog: 1), world.Date, new GameRandom(5));
            Assert.Null(tip.CaseOpened);
        }

        [Fact]
        public void LosDatosDeChile_TienenSusReglasYTextos()
        {
            StockTipDefinition tips = Chile.Tips!;
            Assert.InRange(tips.RumorTrue, 0.01, 0.99);
            Assert.True(tips.FineWeeks > tips.QuestionWeeks);
            foreach (string key in StockTipRules.TipJournals.Concat(new[] { StockTipRules.QuestionJournal, StockTipRules.FineJournal, StockTipRules.FineMovement }))
            {
                Assert.True(Content.HasText(key), key);
            }
        }
    }
}
