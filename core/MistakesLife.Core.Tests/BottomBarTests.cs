using System;
using System.IO;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La barra de abajo, Ciudad, Tiempo libre y las salidas de cada estadística (D16c-B2).</summary>
    public class BottomBarTests
    {
        private static LifeSession Played(ulong seed, int years, string country = "pais.chile")
        {
            var session = new LifeSession(RepoPacks.Content, seed, country);
            var decider = new AutoDecider(RepoPacks.Content);
            GameRandom random = new GameRandom(seed).Fork("decisiones");
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < years * GameDate.WeeksPerYear)
            {
                if (session.Pending is PendingEvent pending)
                {
                    session.Choose(decider.Choose(session.World, pending, random));
                    continue;
                }

                session.Advance(4);
            }

            while (session.World.Player.IsAlive && session.Pending is PendingEvent last)
            {
                session.Choose(decider.Choose(session.World, last, random));
            }

            return session;
        }

        /// <summary>La primera vida que llega viva a esa edad y cumple lo pedido.</summary>
        private static LifeSession First(int years, Func<LifeSession, bool> wanted, string country = "pais.chile")
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LifeSession session = Played(seed, years, country);
                if (session.World.Player.IsAlive && wanted(session))
                {
                    return session;
                }
            }

            throw new InvalidOperationException("Ninguna vida sirvió para la prueba.");
        }

        private static string[] Ids(LifePresenter presenter) => presenter.BottomBar().Select(b => b.Id).ToArray();

        [Fact]
        public void Guagua_SoloTieneATuGente_YNadaApagado()
        {
            Assert.Equal(new[] { BarButtonView.People }, Ids(new LifePresenter(new LifeSession(RepoPacks.Content, 3))));
        }

        [Theory]
        [InlineData("pais.chile")]
        [InlineData("pais.argentina")]
        public void ALosCatorce_UnaAmistadTeMuestraTiempoLibre_UnaSolaVez(string country)
        {
            var presenter = new LifePresenter(First(14, s => new LifePresenter(s).Guide(_ => false) != null, country));

            GuideView guide = presenter.Guide(_ => false)!;

            Assert.Equal(BarButtonView.FreeTime, guide.BarId);
            Assert.True(guide.Plan!.Activity.CanAfford);
            Assert.Equal(guide.PersonId, guide.Plan.PersonId);
            Assert.StartsWith(guide.Name, guide.News);
            int before = presenter.FreeTime()!.Left;
            presenter.DoAction(guide.Plan.Activity.Id, guide.PersonId);
            Assert.Equal(before - guide.Plan.Activity.FreeTimeCost, presenter.FreeTime()!.Left);
            Assert.Null(presenter.Guide(id => id == BarButtonView.FreeTime));
        }

        [Fact]
        public void AntesDeLosCatorce_NadieInterrumpe()
        {
            Assert.Null(new LifePresenter(Played(2, 10)).Guide(_ => false));
        }

        [Theory]
        [InlineData("pais.chile")]
        [InlineData("pais.argentina")]
        public void ALosDieciocho_TuMamaOTuPapaTeMandaALaCiudad_YAhiSePuedeAbrirLaCuenta(string country)
        {
            LifeSession life = First(18, s => s.World.Player.Account == null && (new LifePresenter(s).BankOffers().Any(o => o.CanOpen)), country);
            var presenter = new LifePresenter(life);

            GuideView guide = presenter.Guide(id => id == BarButtonView.FreeTime)!;

            Assert.Equal(BarButtonView.City, guide.BarId);
            Assert.Contains(presenter.BottomBar(), b => b.Id == guide.BarId);
            Assert.Contains("18", guide.Text);
            Assert.Contains(presenter.City().Needs, n => n.Id == "banco");
            Assert.Null(presenter.Guide(_ => true));
        }

        [Fact]
        public void ADiezAnios_LaBarraEsGenteTiempoLibreYColegio()
        {
            var presenter = new LifePresenter(Played(2, 10));

            Assert.Equal(new[] { BarButtonView.People, BarButtonView.FreeTime, BarButtonView.Daily }, Ids(presenter));
            Assert.Equal(presenter.FreeTime()!.Left, presenter.BottomBar()[1].Count);
        }

        [Fact]
        public void Adulto_TieneTiempoLibreAlMedio_YDineroYCiudad()
        {
            LifeSession session = First(30, s => s.World.Player.Job != null);

            Assert.Equal(new[] { BarButtonView.People, BarButtonView.Daily, BarButtonView.FreeTime, BarButtonView.Money, BarButtonView.City }, Ids(new LifePresenter(session)));
        }

        [Fact]
        public void Jubilado_VeSaludDondeEstabaLaPega()
        {
            LifeSession session = First(30, s => s.World.Player.Job != null);
            Character player = session.World.Player;
            player.Job = null;
            player.Studies = null;
            player.Pension = 300000m;

            Assert.Equal(BarButtonView.Health, new LifePresenter(session).BottomBar()[1].Id);
        }

        [Theory]
        [InlineData("pais.chile", "Cesfam o consulta")]
        [InlineData("pais.argentina", "Consulta o centro de salud")]
        public void Ciudad_DiceQueHaces_YNoMuestraJuzgadoSinCausas(string country, string doctor)
        {
            LifeSession session = First(30, s => s.World.CourtCases.Count == 0 && s.World.Player.Appointment == null, country);
            CityView city = new LifePresenter(session).City();

            Assert.Equal(doctor, city.Needs.Single(n => n.Id == "salud").Line);
            Assert.DoesNotContain(city.Needs, n => n.Id == "tramites");
            Assert.InRange(city.Needs.Count, 3, 6);
            Assert.Equal(0, city.Badge);
            Assert.NotEmpty(city.Commune);
            Assert.All(city.Needs, n =>
            {
                Assert.DoesNotContain("ui.", n.Verb);
                Assert.DoesNotContain("ui.", n.Line);
            });
        }

        [Fact]
        public void TiempoLibre_NoMuestraGruposVacios_YTodoTieneNombreYPrecio()
        {
            LeisureView view = new LifePresenter(First(30, s => FreeTimeLeft(s) > 0)).Leisure()!;

            Assert.NotEmpty(view.Groups);
            Assert.All(view.Groups, g =>
            {
                Assert.NotEmpty(g.Activities);
                Assert.DoesNotContain("ui.", g.Label);
            });
            Assert.All(view.Groups.SelectMany(g => g.Activities), a =>
            {
                Assert.DoesNotContain("accion.", a.Label);
                Assert.NotEmpty(a.Price);
                Assert.Equal(a.CanAfford, a.Blocked == null);
                Assert.True(a.FreeTimeCost > 0);
            });
        }

        [Fact]
        public void LosPlanes_SonConPersonasDistintas_YDicenPorQue()
        {
            LifeSession session = First(25, s => new LifePresenter(s).Leisure()?.Plans.Count > 0);
            LeisureView view = new LifePresenter(session).Leisure()!;

            Assert.InRange(view.Plans.Count, 1, LifePresenter.MaxPlans);
            Assert.Equal(view.Plans.Count, view.Plans.Select(p => p.PersonId).Distinct().Count());
            Assert.All(view.Plans, p =>
            {
                Assert.True(session.World.Characters.Single(c => c.Id == p.PersonId).IsAlive);
                Assert.NotEmpty(p.Reason);
                Assert.True(p.Activity.CanAfford);
                Assert.NotNull(p.Activity.Outing);
            });
        }

        [Fact]
        public void HacerAlgoEnCasa_GastaUnTiempoLibre()
        {
            LifeSession session = First(30, s => FreeTimeLeft(s) > 0);
            var presenter = new LifePresenter(session);
            int before = FreeTimeLeft(session);

            presenter.DoAction("accion.casa.leer", null);

            Assert.Equal(before - 1, FreeTimeLeft(session));
        }

        [Fact]
        public void CadaEstadistica_DiceDondeSeSube_ConHastaTresSalidas()
        {
            LifeSession session = First(30, s => FreeTimeLeft(s) > 0 && s.World.Player.Job != null);
            var presenter = new LifePresenter(session);
            foreach (LifeBarView bar in presenter.LifeBars())
            {
                var exits = presenter.StatExits(bar.Id);
                Assert.InRange(exits.Count, 1, LifePresenter.MaxStatExits);
                Assert.All(exits, e =>
                {
                    Assert.DoesNotContain("ui.", e.Verb + e.Line + e.Where);
                    Assert.Equal(e.Target == "accion", e.Activity != null);
                });
            }

            Assert.Contains(presenter.StatExits("salud"), e => e.Target == "salud" && e.Where == "Ciudad");
        }

        [Fact]
        public void TodaActividadDeTiempoLibre_TieneNombreCorto_YSuDibujo()
        {
            string icons = Path.Combine(RepoPacks.Directory, "..", "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            foreach (ActionDefinition action in RepoPacks.Content.Actions.Where(a => a.Leisure != null))
            {
                string file = string.Join("-", action.Leisure!.Icon.EnumerateRunes().Where(r => r.Value != 0xFE0F).Select(r => r.Value.ToString("x")));
                Assert.True(File.Exists(Path.Combine(icons, file + ".png")), $"Falta el dibujo {file}.png de {action.Id}.");
            }
        }

        private static int FreeTimeLeft(LifeSession session) => FreeTimeRules.Left(session.World, session.Content, session.World.Player);
    }
}
