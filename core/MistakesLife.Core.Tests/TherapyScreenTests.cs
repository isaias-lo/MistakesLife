using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// "Tu terapia" y elegir psicóloga (D8-4b, bocetos C y E e ideas 72, 73, 74, 76 y 78 aprobados por
    /// Isaias el 21-12-2026): el ánimo mes a mes, cambiarse de psicóloga sin perder lo avanzado, lo que
    /// aprendiste y lo que te ayuda.
    /// </summary>
    public class TherapyScreenTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static LifeSession ReferredSession()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            World world = session.World;
            Run(world, "jugador.anotar_ficha('diagnostico.depresion')");
            Run(world, "jugador.marcar('terapia.derivado')");
            world.Player.Move(world.Date, "movimiento.prueba", 5_000_000m);
            return session;
        }

        [Fact]
        public void Derivado_VeTresPsicologasConCara_YLaMasBarataLlevaLaFranja()
        {
            LifeSession session = ReferredSession();
            var presenter = new LifePresenter(session);

            TherapyView view = presenter.Therapy()!;
            Assert.True(view.Referred);
            Assert.False(view.Active);

            var choices = presenter.TherapistChoices();
            Assert.Equal(3, choices.Count);
            Assert.All(choices, c => Assert.True(session.World.GetCharacter(c.PersonId).IsAlive));
            Assert.All(choices, c => Assert.InRange(c.Stars, 3, 5));
            Assert.Single(choices, c => c.Recommended);
            Assert.True(choices.First(c => c.Recommended).FormId == "terapia.ges");
        }

        [Fact]
        public void SinDerivacionNiTerapia_NoHayTuTerapia()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, 30 * GameDate.WeeksPerYear);

            Assert.Null(new LifePresenter(session).Therapy());
        }

        [Fact]
        public void ElegirDesdeSalud_EmpiezaLaTerapia_SinEsperarUnMomento()
        {
            LifeSession session = ReferredSession();
            var presenter = new LifePresenter(session);

            presenter.ChooseTherapist("terapia.particular");

            Therapy therapy = TherapyRules.Current(session.World.Player)!;
            Assert.Equal("terapia.particular", therapy.FormId);
            TherapyView view = presenter.Therapy()!;
            Assert.True(view.Active);
            Assert.Equal(therapy.TherapistId, view.TherapistId);
            Assert.True(view.CanChange);
        }

        [Fact]
        public void CadaMes_QuedaEnLaTira_ConSusSesionesYSuAnimo()
        {
            LifeSession session = ReferredSession();
            World world = session.World;
            TherapyRules.Start(world, Content, world.Player, "terapia.particular");

            world.Player.Stats.Happiness = 20;
            TherapyRules.Month(world, Content, world.Player);
            world.Player.Stats.Happiness = 70;
            TherapyRules.Month(world, Content, world.Player);

            TherapyView view = new LifePresenter(session).Therapy()!;
            Assert.Equal(2, view.Months.Count);
            Assert.Equal(TherapyMonthView.Low, view.Months[0].Mood);
            Assert.Equal(TherapyMonthView.Good, view.Months[1].Mood);
            Assert.True(view.Months[1].Now);
            Assert.False(view.Months[0].Now);
            Assert.All(view.Months, m => Assert.NotEqual(string.Empty, m.MoodWord));
        }

        [Fact]
        public void Cambiarse_DePsicologa_SigueLoAvanzado_YNoQuedaComoDejarla()
        {
            LifeSession session = ReferredSession();
            World world = session.World;
            Therapy first = TherapyRules.Start(world, Content, world.Player, "terapia.particular");
            TherapyRules.Month(world, Content, world.Player);
            int progress = first.Progress;

            new LifePresenter(session).ChooseTherapist("terapia.ges");

            Therapy now = TherapyRules.Current(world.Player)!;
            Assert.Equal("terapia.ges", now.FormId);
            Assert.NotEqual(first.TherapistId, now.TherapistId);
            Assert.Equal(progress, now.Progress);
            Assert.Single(now.Months);
            Assert.Equal(Therapy.Changed, first.EndReason);
            Assert.False(world.Player.HasFlag(TherapyRules.QuitFlag));
        }

        [Fact]
        public void LoQueAprendiste_SeVe_YTerminarLaTerapiaProtegeDeLaDepresion()
        {
            LifeSession session = ReferredSession();
            World world = session.World;
            Therapy therapy = TherapyRules.Start(world, Content, world.Player, "terapia.ges");
            double before = MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.depresion");
            Run(world, "jugador.marcar('terapia.aprendio.limites')");

            TherapyRules.Advance(world, world.Player, therapy, 100);

            double after = MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.depresion");
            Assert.True(after < before);
            TherapyView view = new LifePresenter(session).Therapy()!;
            Assert.Equal(Content.Text("terapia.aprendio.limites"), Assert.Single(view.Learned));
            Assert.NotEqual(string.Empty, view.Stamp);
            Assert.False(view.StampBad);
            // Lo que protege se nombra con ✓, y no frena las sesiones.
            Assert.Contains(view.Causes, c => !c.Active && c.Text == Content.Text("causa.aprendio_terapia"));
            Assert.DoesNotContain(TherapyRules.Brakes(world, Content, world.Player, therapy), c => c.Protects);
        }

        [Fact]
        public void LosMesesDeLaTerapia_SeGuardan()
        {
            LifeSession session = ReferredSession();
            World world = session.World;
            TherapyRules.Start(world, Content, world.Player, "terapia.particular");
            TherapyRules.Month(world, Content, world.Player);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            TherapyMonth month = Assert.Single(TherapyRules.Current(loaded.World.Player)!.Months);
            Assert.Equal(4, month.Sessions);
            Assert.Equal(world.Player.Therapies[0].Months[0].Mood, month.Mood);
        }
    }
}
