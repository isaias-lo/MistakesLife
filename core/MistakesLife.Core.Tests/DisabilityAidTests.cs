using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las ayudas técnicas de la invalidez (D8-3b parte 3, bocetos aprobados por Isaias el 05-12-2026):
    /// comprar nueva o usada, postular a Senadis, lo que cambia al tenerlas y "Tu pieza".
    /// </summary>
    public class DisabilityAidTests
    {
        private const string Mobility = "secuela.movilidad_reducida";
        private const string Vision = "secuela.vision_reducida";
        private const string Wheelchair = "ayuda.silla_ruedas";
        private const string Rail = "ayuda.barra_apoyo";
        private const string Magnifier = "ayuda.lupa_luz";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una persona de 40 años en Chile con invalidez aprobada, celular, correo y algo de plata.</summary>
        private static LifePresenter Disabled(string sequel, DisabilityDegree degree, decimal salary = 0)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (40 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            player.Routine = new Routine("libre");
            player.Job = salary > 0 ? new Job(JobKind.Employee, salary, 1) { MonthsInJob = 12 } : null;
            player.Money = 1000000;
            GameDate today = session.World.Date;
            player.Disability = new Disability(today.AddWeeks(-14), "diagnostico.accidente_transito", sequel, DisabilityStatus.Approved)
            {
                Applied = today.AddWeeks(-12),
                Hearing = today.AddWeeks(-9),
                Decided = today.AddWeeks(-1),
                Degree = degree,
                LossPercent = degree == DisabilityDegree.Total ? 72 : 55,
                Pension = 250000,
                Payer = DisabilityRules.StatePayer,
                JobSettled = true,
            };
            var presenter = new LifePresenter(session);
            Run(presenter, "jugador.dar_celular()");
            Run(presenter, "jugador.crear_correo()");
            return presenter;
        }

        private static void Run(LifePresenter presenter, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(presenter.Session.World, Content, presenter.Session.World.Player, null, readOnly: false));

        private static bool Check(LifePresenter presenter, string condition) =>
            Expression.Parse(condition).IsTrue(new EventScope(presenter.Session.World, Content, presenter.Session.World.Player, null, readOnly: true));

        private static void Weeks(LifePresenter presenter, int weeks) =>
            new WeekCycle().Register(new DisabilitySystem(Content)).Register(new MailSystem(Content)).AdvanceWeeks(presenter.Session.World, weeks);

        /// <summary>Avanza hasta la primera semana de ese mes.</summary>
        private static void UntilMonth(LifePresenter presenter, int month)
        {
            do
            {
                Weeks(presenter, 1);
            }
            while (!(presenter.Session.World.Date.Month == month && presenter.Session.World.Date.IsFirstWeekOfMonth));
        }

        [Fact]
        public void Ayudas_MovilidadTotal_TraeSillaYBarraPeroNoBaston()
        {
            Character player = Disabled(Mobility, DisabilityDegree.Total).Session.World.Player;
            var ids = DisabilityAidRules.Options(Content, player).Select(a => a.Id).ToList();
            Assert.Contains(Wheelchair, ids);
            Assert.Contains(Rail, ids);
            Assert.DoesNotContain("ayuda.baston", ids);
        }

        [Fact]
        public void Ayudas_MovilidadParcial_TraeBastonEnVezDeSilla()
        {
            Character player = Disabled(Mobility, DisabilityDegree.Partial).Session.World.Player;
            var ids = DisabilityAidRules.Options(Content, player).Select(a => a.Id).ToList();
            Assert.Contains("ayuda.baston", ids);
            Assert.DoesNotContain(Wheelchair, ids);
        }

        [Fact]
        public void Ayudas_SinInvalidezAprobada_NoHay()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            presenter.Session.World.Player.Disability!.Status = DisabilityStatus.Evaluated;
            Assert.Empty(DisabilityAidRules.Options(Content, presenter.Session.World.Player));
            Assert.Null(presenter.DisabilityHome());
        }

        [Fact]
        public void ComprarNueva_PagaElPrecioDeHoy_LaTieneYLlegaLaBoleta()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            Character player = presenter.Session.World.Player;
            DisabilityAidDefinition chair = DisabilityAidRules.Options(Content, player).First(a => a.Id == Wheelchair);
            decimal price = DisabilityAidRules.PriceToday(presenter.Session.World, player, chair, used: false);
            Assert.True(price > 0);

            presenter.BuyDisabilityAid(Wheelchair, used: false);

            Assert.Equal(1000000 - price, player.Money);
            Assert.True(DisabilityAidRules.Has(player, Wheelchair));
            Assert.True(Check(presenter, "jugador.tiene_ayuda('ayuda.silla_ruedas')"));
            Assert.Contains(presenter.Session.World.Journal, j => j.CharacterId == player.Id && j.TextKey == DisabilityAidRules.BoughtJournal);
            Weeks(presenter, 1);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.invalidez.ayuda.boleta");
        }

        [Fact]
        public void ComprarUsada_CuestaMenosQueNueva()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            Character player = presenter.Session.World.Player;
            presenter.BuyDisabilityAid(Wheelchair, used: true);
            DisabilityAidDefinition chair = DisabilityAidRules.Options(Content, player).First(a => a.Id == Wheelchair);
            Assert.True(1000000 - player.Money < DisabilityAidRules.PriceToday(presenter.Session.World, player, chair, used: false));
            Assert.Equal(DisabilityAid.Used, DisabilityAidRules.Find(player, Wheelchair)!.Way);
        }

        [Fact]
        public void Comprar_SinPlata_NoSePuede()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            presenter.Session.World.Player.Money = 1000;
            Assert.False(DisabilityAidRules.CanBuy(presenter.Session.World, Content, presenter.Session.World.Player, Wheelchair, used: false));
            DisabilityAidSheetView sheet = presenter.DisabilityAidSheet(Wheelchair)!;
            Assert.False(sheet.Ways.First(w => w.Way == DisabilityAid.New).Enabled);
            Assert.NotEmpty(sheet.Ways.First(w => w.Way == DisabilityAid.New).DisabledNote);
        }

        [Fact]
        public void Postular_FueraDeConvocatoria_EsperaMarzo_YEnAgostoLlegaLaRespuesta()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            UntilMonth(presenter, 9);
            Character player = presenter.Session.World.Player;
            presenter.ApplyDisabilityAid(Wheelchair);
            Assert.Equal(DisabilityAidStatus.WaitingCall, DisabilityAidRules.Find(player, Wheelchair)!.Status);

            UntilMonth(presenter, 3);
            Weeks(presenter, 1);
            DisabilityAid aid = DisabilityAidRules.Find(player, Wheelchair)!;
            Assert.Equal(DisabilityAidStatus.Applied, aid.Status);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.invalidez.ayuda.postulacion");

            UntilMonth(presenter, 8);
            Weeks(presenter, 1);
            Assert.True(aid.Status == DisabilityAidStatus.Have || aid.RejectionReason == DisabilityAidRules.QuotaReason);
            Weeks(presenter, 1);
            Assert.Contains(player.Mail!.Messages, m => m.MailId == "correo.invalidez.ayuda.aprobada" || m.MailId == "correo.invalidez.ayuda.rechazada");
        }

        [Fact]
        public void Postular_ConIngresosAltos_LaRechazanPorElTramo()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total, salary: 4000000);
            UntilMonth(presenter, 3);
            presenter.ApplyDisabilityAid(Wheelchair);
            UntilMonth(presenter, 8);
            Weeks(presenter, 1);
            DisabilityAid aid = DisabilityAidRules.Find(presenter.Session.World.Player, Wheelchair)!;
            Assert.Equal(DisabilityAidStatus.Rejected, aid.Status);
            Assert.Equal(DisabilityAidRules.IncomeReason, aid.RejectionReason);
            Assert.Contains("ingresos", presenter.DisabilityAidSheet(Wheelchair)!.Status);

            // La respuesta llega por correo con la resolución adjunta, que abre la hoja de la silla.
            Weeks(presenter, 1);
            var messages = presenter.Session.World.Player.Mail!.Messages.ToList();
            int answer = messages.FindIndex(m => m.MailId == "correo.invalidez.ayuda.rechazada");
            Assert.True(answer >= 0);
            Assert.Equal(Wheelchair, presenter.MailStateAid(answer));
            Assert.Null(presenter.MailStateAid(messages.FindIndex(m => m.MailId == "correo.invalidez.ayuda.postulacion")));
        }

        [Fact]
        public void Postular_LaBarraNoLaFinanciaElEstado()
        {
            Character player = Disabled(Mobility, DisabilityDegree.Total).Session.World.Player;
            Assert.False(DisabilityAidRules.CanApply(Content, player, Rail));
        }

        [Fact]
        public void SinSilla_LosMomentosDeLaPlazaNoPasan_ConSillaVuelven()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            Character player = presenter.Session.World.Player;
            var plaza = new EventDefinition { Id = "evento.prueba.plaza", Place = "lugar.plaza" };
            var home = new EventDefinition { Id = "evento.prueba.casa", Place = "lugar.casa" };
            Assert.True(DisabilityAidRules.Holds(Content, player, plaza));
            Assert.False(DisabilityAidRules.Holds(Content, player, home));

            presenter.BuyDisabilityAid(Wheelchair, used: false);
            Assert.False(DisabilityAidRules.Holds(Content, player, plaza));
        }

        [Fact]
        public void VisionSinLupa_RindeMenosEnLaPega_ConLupaComoAntes()
        {
            LifePresenter presenter = Disabled(Vision, DisabilityDegree.Partial, salary: 600000);
            Character player = presenter.Session.World.Player;
            Assert.True(DisabilityAidRules.WorkPenalty(Content, player) > 0);
            presenter.BuyDisabilityAid(Magnifier, used: false);
            Assert.Equal(0, DisabilityAidRules.WorkPenalty(Content, player));
        }

        [Fact]
        public void LaBarraDeApoyo_BajaElRiesgoDeCaerseEnLaCasa()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            Character player = presenter.Session.World.Player;
            double before = DisabilityAidRules.HomeFallRisk(Content, player);
            Assert.True(before > 0);
            presenter.BuyDisabilityAid(Rail, used: false);
            Assert.True(DisabilityAidRules.HomeFallRisk(Content, player) < before);
            Assert.True(Check(presenter, "jugador.riesgo_caida_casa < " + before.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        [Fact]
        public void TuPieza_ConLaSilla_SalirAlBarrioVuelve()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            DisabilityHomeView before = presenter.DisabilityHome()!;
            Assert.False(before.Changed);
            Assert.Contains(before.Chips, c => c.Label == "Salir al barrio" && c.Kind == DisabilityChipView.Cannot);
            Assert.Empty(before.ChipsNote);

            presenter.BuyDisabilityAid(Wheelchair, used: false);
            DisabilityHomeView after = presenter.DisabilityHome()!;
            Assert.True(after.Changed);
            Assert.Contains(after.Chips, c => c.Label == "Salir al barrio" && c.Kind == DisabilityChipView.Restored);
            Assert.NotEmpty(after.ChipsNote);
            Assert.True(after.Aids.First(a => a.Id == Wheelchair).Have);
            foreach (string text in after.Chips.Select(c => c.Label).Concat(after.Aids.SelectMany(a => new[] { a.Name, a.Detail, a.Stamp })))
            {
                Assert.DoesNotContain("ayuda.", text);
                Assert.DoesNotContain("ficha.", text);
                Assert.DoesNotContain("ui.", text);
            }
        }

        [Fact]
        public void HojaDeLaAyuda_TraeLasTresFormasYLosRequisitos()
        {
            DisabilityAidSheetView sheet = Disabled(Mobility, DisabilityDegree.Total, salary: 500000).DisabilityAidSheet(Wheelchair)!;
            Assert.Equal(new[] { DisabilityAid.New, DisabilityAid.Used, DisabilityAid.State }, sheet.Ways.Select(w => w.Way));
            Assert.Contains("Senadis", sheet.Ways.Last().Title);
            Assert.Equal(4, sheet.Requirements.Count);
            Assert.Contains("%", sheet.Weight);
            foreach (string text in sheet.Ways.SelectMany(w => new[] { w.Title, w.Detail, w.Price }).Concat(sheet.Requirements).Append(sheet.Weight))
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("programa.", text);
                Assert.DoesNotContain("días", text);
            }
        }

        [Fact]
        public void LasAyudas_SeGuardanYSeLeen()
        {
            LifePresenter presenter = Disabled(Mobility, DisabilityDegree.Total);
            presenter.BuyDisabilityAid(Rail, used: false);
            presenter.ApplyDisabilityAid(Wheelchair);
            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());
            Character player = loaded.World.Player;
            Assert.True(DisabilityAidRules.Has(player, Rail));
            DisabilityAid chair = DisabilityAidRules.Find(player, Wheelchair)!;
            Assert.Equal(DisabilityAid.State, chair.Way);
            Assert.Equal(DisabilityAidRules.Find(presenter.Session.World.Player, Wheelchair)!.Status, chair.Status);
        }

        [Fact]
        public void CadaAyuda_TieneSuObjetoEnLaEscenaDeLaCasa()
        {
            var scene = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoPacks.Directory, "countries", "chile", "scene", "salud.json"));
            foreach (DisabilityAidDefinition aid in Content.DisabilityRules("pais.chile")!.Aids)
            {
                string id = LifePresenter.AidSceneId(aid.Id);
                Assert.Contains("\"" + id + "\"", scene);
                Assert.Contains("tiene_ayuda('" + aid.Id + "')", scene);
            }
        }
    }
}
