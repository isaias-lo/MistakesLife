using System;
using System.IO;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-5c: "Tu embarazo" y "Buscar un hijo" en Salud muestran lo que se sabe, y desde ahí se piden exámenes y se elige camino.</summary>
    public class FertilityScreenTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        [Fact]
        public void SinBuscarNiEmbarazo_NoHayPagina()
        {
            LifeSession session = Couple(trying: false);
            Assert.Null(new LifePresenter(session).Fertility());
        }

        [Fact]
        public void UnEmbarazoQueNoSeSabe_NoSeAdelanta()
        {
            LifeSession session = Couple(trying: false);
            Pregnant(session, weeks: 3, told: false);
            Assert.Null(new LifePresenter(session).Fertility());
        }

        [Fact]
        public void UnaPerdidaQueVieneYUnaDificultadSinExamenes_NoSeAdelantan()
        {
            LifeSession session = Couple();
            session.World.Player.SetFlag(FertilityRules.HardFlag);
            FertilityView search = new LifePresenter(session).Fertility()!;
            Assert.Empty(search.Paths);
            Assert.All(search.Couple.SelectMany(p => p.Causes), c => Assert.DoesNotContain("exámenes", c.Text, StringComparison.OrdinalIgnoreCase));

            Pregnant(session, weeks: 10, told: true);
            FertilityView healthy = new LifePresenter(session).Fertility()!;
            Pregnant(session, weeks: 10, told: true, loss: session.World.Date.AddWeeks(1));
            FertilityView lost = new LifePresenter(session).Fertility()!;
            Assert.Equal(healthy.Note, lost.Note);
            Assert.Equal(healthy.Scan, lost.Scan);
        }

        [Fact]
        public void Embarazo_CadaMes_TieneSuEcografiaYSuPieza_YAmbasImagenesExisten()
        {
            LifeSession session = Couple(trying: false);
            string resources = Path.Combine(RepoPacks.Directory, "..", "unity", "Assets", "MistakesLife", "Resources");
            int last = 0;
            for (int weeks = 1; weeks < Content.Fertility!.BirthWeeks; weeks++)
            {
                Pregnant(session, weeks, told: true);
                FertilityView view = new LifePresenter(session).Fertility()!;
                Assert.InRange(view.Month - last, 0, 1);
                last = view.Month;
                Assert.Equal(view.Month, Assert.Single(view.Months, m => m.Now).Month);
                Assert.Equal(view.Month - 1, view.Months.Count(m => m.Done));
                Assert.Equal(view.Month >= LifePresenter.FirstScanMonth, view.Scan.Length > 0);
                Assert.True(view.Scan.Length == 0 || File.Exists(Path.Combine(resources, view.Scan + ".jpg")), view.Scan);
                Assert.True(File.Exists(Path.Combine(resources, "Modelos", view.RoomModel + ".fbx")), view.RoomModel);
            }

            Assert.Equal(FertilityRules.PregnancyMonths, last);
        }

        [Fact]
        public void EmbarazoQueDaranEnAdopcion_NoMuestraEcografiaNiPieza()
        {
            LifeSession session = Couple(trying: false);
            Pregnant(session, weeks: 24, told: true).Decision = FertilityRules.AdoptionDecision;
            FertilityView view = new LifePresenter(session).Fertility()!;
            Assert.Equal(string.Empty, view.Scan);
            Assert.Equal(string.Empty, view.RoomModel);
            Assert.NotEqual(string.Empty, view.Note);
        }

        [Fact]
        public void PedirExamenes_SoloDespuesDeUnAno_GastaUnTiempoLibre_YUnaSolaVez()
        {
            LifeSession session = Couple();
            World world = session.World;
            Assert.False(new LifePresenter(session).Fertility()!.CanAskExams);
            Assert.Throws<InvalidOperationException>(() => session.AskFertilityExams());

            SearchedForAYear(world);
            UsedFreeTime(world, FreeTimeRules.Total(world, Content, world.Player));
            Assert.False(new LifePresenter(session).Fertility()!.CanAskExams);
            Assert.NotEqual(string.Empty, new LifePresenter(session).Fertility()!.AskExamsNote);

            UsedFreeTime(world, FreeTimeRules.Total(world, Content, world.Player) - 2);
            Assert.True(new LifePresenter(session).Fertility()!.CanAskExams);
            int left = FreeTimeRules.Left(world, Content, world.Player);
            session.AskFertilityExams();
            Assert.Equal(left - 1, FreeTimeRules.Left(world, Content, world.Player));
            Assert.False(new LifePresenter(session).Fertility()!.CanAskExams);
        }

        [Fact]
        public void ConLosExamenes_CadaUnoTieneLoSuyo_YLosCaminosDicenPorQueNo()
        {
            LifeSession session = Couple();
            World world = session.World;
            Character player = world.Player;
            player.SetFlag(FertilityTreatmentRules.ExaminedFlag);
            player.SetFlag(FertilityTreatmentRules.FindingFlag(FertilityTreatmentRules.SpermFinding));
            player.Money = 0;
            HealthCareDefinition health = HealthCareRules.RulesFor(Content, player)!;
            player.HealthPlanId = health.Plans.First().Id;

            FertilityView view = new LifePresenter(session).Fertility()!;
            Assert.Equal(FertilityRules.TreatmentCarrier(world, player)!.Id, view.Couple[0].PersonId);
            Assert.False(view.Couple[0].Causes[0].Active);
            Assert.True(view.Couple[1].Causes[0].Active);
            Assert.NotEmpty(view.Paths);
            Assert.All(view.Paths, p => Assert.False(p.CanChoose));
            Assert.All(view.Paths, p => Assert.NotEqual(string.Empty, p.Why));
            Assert.DoesNotContain(view.Paths, p => p.Recommended);
            Assert.Throws<InvalidOperationException>(() => session.StartFertilityTreatment("tratamiento.chile.particular"));
        }

        [Fact]
        public void ElegirCaminoDesdeSalud_LoEmpieza_YSePuedeDejar()
        {
            LifeSession session = Couple();
            Character player = session.World.Player;
            Assert.Throws<InvalidOperationException>(() => session.StartFertilityTreatment("tratamiento.chile.particular"));
            player.SetFlag(FertilityTreatmentRules.ExaminedFlag);

            var presenter = new LifePresenter(session);
            FertilityPathView best = Assert.Single(presenter.Fertility()!.Paths, p => p.Recommended);
            Assert.True(best.CanChoose);
            presenter.StartFertilityTreatment(best.Id);
            FertilityView view = presenter.Fertility()!;
            Assert.NotEqual(string.Empty, view.TreatmentTitle);
            Assert.Empty(view.Paths);

            presenter.StopFertilityTreatment();
            Assert.Null(player.FertilityTreatment);
            Assert.NotEmpty(presenter.Fertility()!.Paths);
        }

        [Fact]
        public void UnaParejaDeHombreYMujer_NoVeLosCaminosConDonante()
        {
            LifeSession session = Couple();
            session.World.Player.SetFlag(FertilityTreatmentRules.ExaminedFlag);
            Assert.All(new LifePresenter(session).Fertility()!.Paths, p => Assert.DoesNotContain("donante", p.Id, StringComparison.Ordinal));
        }

        private static LifeSession Couple(bool trying = true)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (33 * GameDate.WeeksPerYear) + 2);
            Character player = world.Player;
            if (player.PartnerId.HasValue)
            {
                Run(world, "jugador.terminar_pareja()");
            }

            Run(world, player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')");
            CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
            player.Money = 20_000_000;
            player.HealthPlanId = null;
            player.Pregnancy = null;
            if (trying)
            {
                FertilityRules.StartTrying(world, Content, player);
            }

            return session;
        }

        /// <summary>Deja usado ese tiempo libre este mes, para que la prueba no dependa de cuánto trabaja en esa partida.</summary>
        private static void UsedFreeTime(World world, int used) =>
            world.Player.FreeTime = new FreeTime(FreeTimeRules.MonthKey(world.Date)) { Used = used };

        private static void SearchedForAYear(World world) =>
            world.Player.TryingSince = world.Date.AddWeeks(-GameDate.WeeksPerYear - 5);

        private static Pregnancy Pregnant(LifeSession session, int weeks, bool told, GameDate? loss = null)
        {
            World world = session.World;
            Character player = world.Player;
            Character partner = FertilityRules.Partner(world, player)!;
            Character mother = player.Sex == Sex.Female ? player : partner;
            Character father = mother.Id == player.Id ? partner : player;
            player.Pregnancy = new Pregnancy(mother.Id, father.Id, world.Date.AddWeeks(-weeks), true, loss) { Told = told };
            return player.Pregnancy;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));
    }
}
