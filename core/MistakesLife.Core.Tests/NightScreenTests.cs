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

        private static void ChooseText(LifeSession session, string eventId, string optionKey)
        {
            Content.TryGetEvent(eventId, out EventDefinition? ev);
            int index = ev!.Options.FindIndex(o => o.TextKey == optionKey);
            Assert.True(index >= 0, optionKey);
            session.Choose(index);
        }

        /// <summary>Una persona sin cuidados a la que le vaciaron la cuenta y que reclamó: el banco la lleva al juzgado.</summary>
        private static LifeSession InCourt()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            MistakesLife.Core.Devices.PhoneRules.CreateMail(world, player);
            Run(world, "jugador.denunciar('denuncia.robo_celular')");
            FraudRules.Commit(world, Content, player, Chile);
            player.NightStep = FraudRules.FraudStep;
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude"));
            ChooseText(session, "evento.chile.noche.fraude", "opcion.chile.noche.fraude.reclamar_culpa");
            return session;
        }

        [Fact]
        public void LaCitacion_LlegaPorCorreo_ConElRolLasPartesYElMesDeLaAudiencia()
        {
            LifeSession session = InCourt();
            session.Advance(1);
            var presenter = new LifePresenter(session);
            MailView mail = presenter.Mail().First(m => m.MailId == "correo.chile.juzgado.fraude_citacion");

            CourtSummonsView summons = presenter.MailCourtSummons(mail.Index)!;

            Assert.NotNull(summons);
            Assert.Equal("Juzgado de Policía Local", summons.Court);
            Assert.StartsWith("Rol R-", summons.Rit);
            Assert.Contains(" con " + session.World.Player.FirstName, summons.Parties);
            Assert.StartsWith("Se cita a las partes a audiencia en ", summons.When);
            Assert.Contains("Ley 20.009", summons.Matter);
            Assert.Equal("Citado", summons.Stamp);

            // El mes de la citación es el mes en que de verdad llega la audiencia.
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_audiencia", 20));
            string month = new LifePresenter(session).Header().Date.Split(' ')[0].ToLowerInvariant();
            Assert.Contains(" " + month + ".", summons.When.ToLowerInvariant());
        }

        [Fact]
        public void LaAudiencia_ConJuezaOJuezConNombre_TusPruebas_YTresFormasDeDefenderte()
        {
            LifeSession session = InCourt();
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_audiencia", 20));
            var presenter = new LifePresenter(session);

            CourtHearingView hearing = presenter.FraudHearing()!;

            Assert.NotNull(hearing);
            Assert.NotNull(hearing.JudgeId);
            Assert.Matches("^(Jueza|Juez) ", hearing.Judge);
            Assert.Contains("Rol R-", hearing.Court);
            Assert.StartsWith("Se juega $", hearing.AtStake);
            Assert.Equal(4, hearing.Evidence.Count);
            Assert.True(hearing.Evidence[0].Done);
            Assert.False(hearing.Evidence[2].Done);
            Assert.False(hearing.Evidence[3].Done);
            Assert.Equal(new[] { "Con abogado", "Defenderte solo", "Aceptar lo del banco" }, hearing.Options.Select(o => o.Title));
            Assert.NotEqual("$0", hearing.Options[0].Price);
            Assert.Equal("$0", hearing.Options[1].Price);

            MomentSceneView scene = presenter.MomentScene()!;
            Assert.Equal(MomentSceneView.Out, scene.Scene);
            Assert.Equal(FraudRules.CourtShape, scene.Outing!.Shape);
            Assert.Equal(hearing.JudgeId, scene.Outing.Companion!.Id);
            Assert.Null(presenter.FraudVerdict());
        }

        [Fact]
        public void LaSentencia_SinCuidados_DicePerdiste_DevuelvesYElCreditoSigue()
        {
            LifeSession session = InCourt();
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_audiencia", 20));
            ChooseText(session, "evento.chile.noche.fraude_audiencia", "opcion.chile.noche.fraude_audiencia.solo");
            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_sentencia", 20));
            var presenter = new LifePresenter(session);

            CourtVerdictView verdict = presenter.FraudVerdict()!;

            Assert.NotNull(verdict);
            Assert.False(verdict.Won);
            Assert.Equal("Perdiste", verdict.Stamp);
            Assert.Contains("Rol R-", verdict.Heading);
            Assert.Contains(verdict.Lines, l => l.Text == "Devuelves lo que te habían devuelto" && !l.Good);
            Assert.Matches("^(Jueza|Juez)$", verdict.SignatureRole);
            Assert.DoesNotContain("·", verdict.Signature);
            Assert.Null(presenter.FraudHearing());
        }

        [Fact]
        public void UnaPartidaGuardada_RecuerdaQuienJuzga_YTusCuidadosDeEsaNoche()
        {
            LifeSession session = InCourt();
            FraudCase before = session.World.Player.Fraud!;

            LifeSession loaded = LifeSession.LoadFromBytes(Content, session.SaveToBytes());
            FraudCase after = loaded.World.Player.Fraud!;

            Assert.NotNull(before.JudgeId);
            Assert.Equal(before.JudgeId, after.JudgeId);
            Assert.Equal(before.HadLock, after.HadLock);
            Assert.Equal(before.HadKeys, after.HadKeys);
            Assert.Equal(before.BlockedInTime, after.BlockedInTime);
        }

        /// <summary>Deja pendiente la invitación del grupo con un amigo del jugador (o sin nadie).</summary>
        private static Character? Invite(LifeSession session)
        {
            World world = session.World;
            Character? friend = MistakesLife.Core.Devices.ChatSystem.PeopleAs(world, world.Player, "amigo", minAge: 0).FirstOrDefault(c => c.IsAlive);
            world.AddPendingEvent(new PendingEvent("evento.chile.noche.invitacion", world.PlayerId, world.Date, null, new[] { 0, 1, 2 }.ToList(), friend?.Id));
            return friend;
        }

        [Fact]
        public void LaInvitacion_EnElGrupo_TraeTresCajasConPrecioYLoQueGanasOPierdes()
        {
            LifeSession session = Worker();
            NightRules.AddNights(session.World.Player, session.World.Date, 2);
            Character? friend = Invite(session);
            var presenter = new LifePresenter(session);

            NightInvitationView invitation = presenter.NightInvitation()!;

            Assert.NotNull(invitation);
            Assert.Equal("Este mes: 2 noches afuera", invitation.MonthNights);
            Assert.Equal(3, invitation.Options.Count);
            Assert.Equal("\U0001F389", invitation.Options[0].Icon);
            Assert.Equal("\U0001F68C", invitation.Options[1].Icon);
            Assert.Equal("\U0001F6CB", invitation.Options[2].Icon);
            Assert.Equal("$0", invitation.Options[2].Price);
            Assert.NotEqual("$0", invitation.Options[0].Price);
            Assert.Contains("Más ánimo", invitation.Options[0].Gains);
            Assert.Contains("Vuelves de madrugada: hay que ver cómo", invitation.Options[0].Losses);
            Assert.Contains("Descansas", invitation.Options[2].Gains);
            Assert.False(string.IsNullOrEmpty(invitation.Message));
            Assert.DoesNotContain("\"", invitation.Message);
            if (friend != null)
            {
                Assert.Equal(friend.Id, invitation.FaceIds[0]);
                Assert.EndsWith(" y tú", invitation.Group);
                Assert.Contains(friend.FirstName + " lo nota", invitation.Options[2].Losses);
            }
        }

        [Fact]
        public void SinInvitacion_NoHayCartaDelGrupo()
        {
            Assert.Null(new LifePresenter(Worker()).NightInvitation());
        }

        [Fact]
        public void TusNoches_MuestraSeisMeses_ElMesConMas_YLoQueTeDejaron()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            NightRules.AddNights(player, world.Date, 5);
            NightRules.AddNights(player, world.Date.AddWeeks(-6), 2);
            world.WriteJournal(player.Id, "diario.chile.noche.hurto");
            world.WriteJournal(player.Id, "diario.chile.noche.cierre");

            NightsView nights = new LifePresenter(session).Nights()!;

            Assert.Equal(LifePresenter.NightMonths, nights.Months.Count);
            Assert.Equal(5, nights.Months[nights.Months.Count - 1].Nights);
            Assert.True(nights.Months[nights.Months.Count - 1].Most);
            Assert.Single(nights.Months, m => m.Most);
            Assert.Equal("7 noches afuera en seis meses", nights.Total);
            NightMemoryView memory = Assert.Single(nights.Memories);
            Assert.Equal("\U0001F4F1", memory.Icon);
            Assert.True(memory.Bad);
            Assert.Equal(string.Empty, nights.DoctorSays);
        }

        [Fact]
        public void SinNoches_NoHayTusNoches()
        {
            LifeSession session = Worker();
            session.World.Player.NightsByMonth.Clear();
            Assert.Null(new LifePresenter(session).Nights());
        }
    }
}
