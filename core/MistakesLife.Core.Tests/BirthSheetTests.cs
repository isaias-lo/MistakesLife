using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La ficha de Nueva vida (P4b): lo que dice el acta y dónde se nace al azar.</summary>
    public class BirthSheetTests
    {
        [Fact]
        public void Ficha_DiceRegistroDelPaisMesComunaYFamilia()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7, "pais.chile"));
            Character player = presenter.Session.World.Player;

            BirthView birth = presenter.Birth();

            Assert.Equal("Registro Civil · Chile", birth.Registry);
            Assert.Equal(presenter.Session.Content.Text("ui.mes." + player.BirthDate.Month), birth.BornMonth);
            Assert.Equal(presenter.Session.Content.Text(player.Residence!.CommuneId), birth.Commune);
            Assert.False(string.IsNullOrEmpty(birth.Family));
        }

        [Fact]
        public void Ficha_EnArgentina_DiceSuRegistro()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7, "pais.argentina"));

            Assert.Equal("Registro Civil · Argentina", presenter.Birth().Registry);
        }

        [Fact]
        public void Ficha_ConSusDosPapas_DiceMamaYPapa()
        {
            var presenter = new LifePresenter(SessionWith(s => s.Home == BirthFamilyDefinition.Both && !s.WithGrandparents && s.OlderSiblings == 0));

            Assert.Equal("Mamá y papá", presenter.Birth().Family);
        }

        [Fact]
        public void Ficha_SoloConSuMama_LoDice()
        {
            var presenter = new LifePresenter(SessionWith(s => s.Home == BirthFamilyDefinition.MotherOnly && !s.WithGrandparents && s.OlderSiblings == 0));

            Assert.Equal("Solo su mamá", presenter.Birth().Family);
        }

        [Fact]
        public void Ficha_EnUnaResidencia_LoDice()
        {
            var presenter = new LifePresenter(SessionWith(s => s.Home == BirthFamilyDefinition.Residence));

            Assert.StartsWith("Una residencia", presenter.Birth().Family);
        }

        [Fact]
        public void Ficha_ConHermanosMayores_LosCuenta()
        {
            var presenter = new LifePresenter(SessionWith(s => s.Home == BirthFamilyDefinition.Both && !s.WithGrandparents && s.OlderSiblings >= 2));
            World world = presenter.Session.World;
            int older = world.Characters.Count(c => c.Id != world.Player.Id && c.MotherId == world.Player.MotherId && c.BirthDate < world.Player.BirthDate);

            string family = presenter.Birth().Family;

            Assert.StartsWith("Mamá y papá", family);
            if (older >= 2)
            {
                Assert.EndsWith(older + " hermanos mayores", family);
            }
            else
            {
                Assert.Contains("mayor", family);
            }
        }

        [Fact]
        public void AlAzar_EnChile_SeNaceEnCadaComunaSegunSusNacimientosReales()
        {
            CityDefinition city = RepoPacks.Content.GetCountry("pais.chile").Cities.Single(c => c.Id == "ciudad.santiago");
            Dictionary<string, double> expected = city.Communes.Where(c => c.BirthWeight > 0)
                .ToDictionary(c => c.Id, c => c.BirthWeight / (double)city.Communes.Sum(x => System.Math.Max(0, x.BirthWeight)));
            const int lives = 2000;

            var counts = Enumerable.Range(0, lives)
                .Select(i => WorldFactory.CreateNewLife((ulong)(i * 104729 + 3), RepoPacks.Content, "pais.chile").Player.Residence!.CommuneId)
                .GroupBy(id => id)
                .ToDictionary(g => g.Key, g => g.Count() / (double)lives);

            foreach (KeyValuePair<string, double> commune in expected)
            {
                Assert.InRange(counts.TryGetValue(commune.Key, out double share) ? share : 0, commune.Value - 0.04, commune.Value + 0.04);
            }
        }

        [Fact]
        public void AlAzar_ChileYArgentina_SalenMitadYMitad()
        {
            const int lives = 1000;

            int argentina = Enumerable.Range(0, lives).Count(i => BirthLottery.PickCountry(RepoPacks.Content, (ulong)(i * 7919 + 1)) == "pais.argentina");

            Assert.InRange(argentina / (double)lives, 0.45, 0.55);
        }

        [Fact]
        public void AlAzar_LaMismaPartida_NaceSiempreEnElMismoPais()
        {
            Assert.Equal(BirthLottery.PickCountry(RepoPacks.Content, 99), BirthLottery.PickCountry(RepoPacks.Content, 99));
            Assert.Equal(BirthLottery.PickCountry(RepoPacks.Content, 99), BirthLottery.NewLife(RepoPacks.Content, 99).World.Player.Residence!.CountryId);
        }

        private static LifeSession SessionWith(System.Func<BirthStart, bool> wanted)
        {
            BirthFamilyDefinition data = RepoPacks.Content.GetCountry("pais.chile").BirthFamily!;
            for (ulong seed = 1; seed < 2_000_000; seed++)
            {
                var world = new World(seed);
                if (wanted(BirthFamilyRules.Choose(data, world.Random.Fork("mundo.familia_al_nacer"))))
                {
                    return new LifeSession(RepoPacks.Content, seed, "pais.chile");
                }
            }

            throw new System.InvalidOperationException("No hay semilla con esa familia.");
        }
    }
}
