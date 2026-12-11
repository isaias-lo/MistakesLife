using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las pantallas de la noche (D8-E2c, bocetos aprobados por Isaias el 09-12-2026): la vuelta
    /// como cajas que se comparan, el robo con sus pasos, el recibo del seguro, lo que hicieron con
    /// tu celular dentro de la app de tu banco, tu reclamo, tus escudos y el comprobante de tu mamá.
    /// </summary>
    public class NightScreenTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static FraudDefinition Chile => Content.GetCountry("pais.chile").Night!.Fraud!;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        /// <summary>Una persona de 30 años en Chile con contrato, cuenta en el banco y celular, sin cuidados.</summary>
        private static LifeSession Worker()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            Settle(session);
            World world = session.World;
            Character player = world.Player;
            player.Routine = new Routine("libre");
            player.Job = new Job(JobKind.Employee, 1200000, 1) { MonthsInJob = 36 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 1200000, new System.Collections.Generic.List<PayslipLine>(), 1200000);
            if (player.Account == null)
            {
                Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            Run(world, "jugador.dar_celular()");
            player.Move(world.Date, "movimiento.prueba", 600000 - player.Money);
            player.ClearFlag(FraudRules.LockFlag);
            player.ClearFlag(FraudRules.KeysFlag);
            player.ClearFlag(FraudRules.SecondKeyFlag);
            player.ClearFlag(FraudRules.BlockedInTimeFlag);
            return session;
        }

        private static void Settle(LifeSession session)
        {
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        /// <summary>Avanza semana a semana (respondiendo lo demás) hasta que llega ese momento.</summary>
        private static PendingEvent? WaitFor(LifeSession session, string eventId, int weeks = 4)
        {
            for (int i = 0; i <= weeks; i++)
            {
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == eventId)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }

            return session.Pending?.EventId == eventId ? session.Pending : null;
        }

        [Fact]
        public void LaVuelta_SeVeComoCajasQueSeComparan_ConPrecioYTimbres()
        {
            LifeSession session = Worker();
            Run(session.World, "jugador.salir_de_noche('tarde')");
            Assert.NotNull(WaitFor(session, "evento.chile.noche.vuelta"));

            NightCardView card = new LifePresenter(session).NightCard()!;

            Assert.Equal(NightCardKind.Ride, card.Kind);
            Assert.Equal(session.Pending!.AvailableOptions.Count, card.Rides.Count);
            Assert.DoesNotContain(card.Rides, r => r.Name == "Tu auto");
            NightRideView cabify = card.Rides.Single(r => r.Name == "Cabify");
            Assert.Equal("📱", cabify.Icon);
            Assert.Contains("Puerta a puerta", cabify.Pros);
            Assert.NotEmpty(cabify.Cons);
            Assert.StartsWith("$", cabify.Price);
            Assert.Contains("noches", card.Chip);
        }

        [Fact]
        public void ElRobo_MuestraLosPasos_BloquearYPonerLaDenuncia()
        {
            LifeSession session = Worker();
            session.World.Player.NightStep = NightRules.Theft;
            Assert.NotNull(WaitFor(session, "evento.chile.noche.hurto"));

            NightCardView card = new LifePresenter(session).NightCard()!;

            Assert.Equal(NightCardKind.Theft, card.Kind);
            Assert.Equal(3, card.TheftOptions.Count);
            Assert.All(card.TheftOptions[0].Steps, s => Assert.True(s.Done));
            Assert.All(card.TheftOptions[2].Steps, s => Assert.False(s.Done));
            Assert.True(card.TheftOptions[1].Steps[0].Done && !card.TheftOptions[1].Steps[1].Done);
            Assert.Single(card.TheftNotes);
        }

        [Fact]
        public void ElSeguroDelCelular_SinDenuncia_SaleRechazado_YConDenuncia_Cubierto()
        {
            LifeSession session = Worker();
            World world = session.World;
            Run(world, "jugador.contratar('servicio.seguro_celular.robo')");
            Run(world, "jugador.perder_celular()");
            Run(world, "jugador.no_denunciar('denuncia.robo_celular')");
            world.Player.NightStep = FraudRules.InsuranceStep;
            Assert.NotNull(WaitFor(session, "evento.chile.noche.seguro_celular"));

            NightCardView rejected = new LifePresenter(session).NightCard()!;
            Assert.Equal(NightCardKind.Insurance, rejected.Kind);
            Assert.False(rejected.Covered);
            Assert.Equal("$0", rejected.Amount);

            Run(world, "jugador.denunciar('denuncia.robo_celular')");
            NightCardView covered = new LifePresenter(session).NightCard()!;
            Assert.True(covered.Covered);
            Assert.NotEqual("$0", covered.Amount);
        }

        [Fact]
        public void LoQueHicieron_UnaLineaPorApp_ConElLogoDeTuBanco_YLoQueDiceLaLey()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            player.NightStep = FraudRules.FraudStep;
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude"));

            NightCardView card = new LifePresenter(session).NightCard()!;

            Assert.Equal(NightCardKind.Fraud, card.Kind);
            Assert.Equal(player.Account!.BankId, card.BankLogoId);
            Assert.Equal(player.Account.BankId, card.Lines[0].LogoId);
            Assert.StartsWith("-$", card.Lines[0].Amount);
            Assert.Contains(card.Lines, l => l.Title.Contains("Crédito"));
            Assert.NotNull(card.LoanNote);
            Assert.Contains("35 UF", card.LawNote);
            Assert.Equal(2, card.Cares.Count);
            Assert.All(card.Cares, c => Assert.False(c.Done));
            Assert.Equal(record.Total > 0, card.Total.StartsWith("-$"));
        }

        [Fact]
        public void TuReclamo_SinCuidados_ElRestoQuedaSuspendido_YSiGanasDiceGanaste()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            FraudRules.Commit(world, Content, player, Chile);
            Assert.Null(new LifePresenter(session).FraudClaim());

            FraudRules.Claim(world, Content, player);
            FraudClaimView claim = new LifePresenter(session).FraudClaim()!;
            Assert.Equal("Devuelto", claim.RefundedStamp);
            Assert.NotNull(claim.Rest);
            Assert.Equal("Suspendido", claim.RestStamp);
            Assert.False(claim.RestGood);
            Assert.Contains("Juzgado de Policía Local", claim.Next);
            Assert.Equal("Reclamo por fraude · Ley 21.673", claim.Law);

            FraudRules.Win(world, Content, player);
            FraudClaimView won = new LifePresenter(session).FraudClaim()!;
            Assert.Equal("Ganaste", won.RestStamp);
            Assert.True(won.RestGood);
        }

        [Fact]
        public void TuReclamo_ConCuidados_TeDevuelvenTodo_EnUnSoloRecibo()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            player.SetFlag(FraudRules.LockFlag);
            player.SetFlag(FraudRules.KeysFlag);
            FraudRules.Commit(world, Content, player, Chile);
            FraudRules.Claim(world, Content, player);

            FraudClaimView claim = new LifePresenter(session).FraudClaim()!;

            Assert.Null(claim.Rest);
            Assert.Equal("Te devolvieron todo", claim.RefundedLabel);
            Assert.All(claim.Cares, c => Assert.True(c.Done));
        }

        [Fact]
        public void TusEscudos_LosDosSegurosConSuPrecio_YElReciboDelAno()
        {
            LifeSession session = Worker();
            World world = session.World;
            ShieldsView none = new LifePresenter(session).Shields()!;
            Assert.Equal(3, none.Shields.Count);
            Assert.All(none.Shields, s => Assert.False(s.Active));
            Assert.Equal(string.Empty, none.Stamp);
            Assert.Equal("$0", none.YearCost);

            Run(world, "jugador.contratar('servicio.seguro_banco.apoyo')");
            ShieldsView insured = new LifePresenter(session).Shields()!;
            Assert.True(insured.Shields[1].Active);
            Assert.Equal("Este año no lo usaste", insured.Stamp);
            Assert.NotEqual("$0", insured.YearCost);

            Run(world, "jugador.cobrar_seguro_banco(20000)");
            ShieldsView used = new LifePresenter(session).Shields()!;
            Assert.Equal("Lo usaste", used.Stamp);
            Assert.True(used.StampGood);
            Assert.Equal("$20.000", used.Saved);
        }

        [Fact]
        public void TuMama_TeMandaElComprobante_DeLoQueLePidieron()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            if (!mother.IsAlive)
            {
                return;
            }

            mother.Money = 1000000;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            player.Chats ??= new Devices.ChatInbox(0);
            player.Chats.Receive(mother.Id, world.Date, "chat.madre.fraude_plata", expectsReply: true);

            ChatView chat = new LifePresenter(session).Chat(mother.Id)!;
            ChatBubbleView bubble = chat.Messages.Last(b => !b.FromPlayer);

            Assert.NotNull(bubble.Receipt);
            Assert.Equal(new LifePresenter(session).MoneyText(record.Family), bubble.Receipt!.Amount);
            Assert.Equal("A una cuenta que no es la tuya", bubble.Receipt.Detail);
        }

        [Fact]
        public void CadaVueltaConIcono_TieneSuImagen_YLosCuidadosTambien()
        {
            string icons = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!,
                "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            var used = Content.GetCountry("pais.chile").Night!.Rides.Where(r => r.Icon != null).Select(r => (r.Id, r.Icon!)).ToList();
            used.Add(("cuidados", "🔐"));
            foreach ((string id, string icon) in used)
            {
                var codes = new System.Collections.Generic.List<string>();
                for (int i = 0; i < icon.Length; i += char.IsSurrogatePair(icon, i) ? 2 : 1)
                {
                    int code = char.ConvertToUtf32(icon, i);
                    if (code != 0xFE0F)
                    {
                        codes.Add(code.ToString("x"));
                    }
                }

                string file = string.Join("-", codes);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(icons, file + ".png")), $"Falta la imagen Resources/Iconos/{file}.png del ícono de {id}.");
            }
        }
    }
}
