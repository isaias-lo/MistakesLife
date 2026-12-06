using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Con quién nace el jugador (familias distintas, parte 1).</summary>
    public class BirthFamilyTests
    {
        private const int Lives = 3000;

        private static List<World> Births(string country) =>
            Enumerable.Range(0, Lives).Select(i => WorldFactory.CreateNewLife((ulong)(i * 7919 + 13), RepoPacks.Content, country)).ToList();

        private static bool FatherAtHome(World w) => w.Player.FatherId.HasValue && w.Player.Upbringing != Upbringing.Relatives && w.Player.Upbringing != Upbringing.Residence
            && (w.Player.LivesWithId == null || w.Player.LivesWithId == w.Player.FatherId);

        [Fact]
        public void NacerEnChile_SigueLasProporcionesReales()
        {
            List<World> births = Births("pais.chile");
            double both = births.Count(w => w.Player.LivesWithId == null && w.Player.FatherId.HasValue && w.Player.Upbringing != Upbringing.Residence) / (double)Lives;
            double motherOnly = births.Count(w => w.Player.LivesWithId == w.Player.MotherId) / (double)Lives;
            double noFather = births.Count(w => !w.Player.FatherId.HasValue) / (double)Lives;
            double withGrandparents = births.Count(w => w.Player.Upbringing == Upbringing.WithGrandparents) / (double)Lives;

            // 81 % con ambos, 18 % solo con mamá, ~11 % sin papá reconocido, 23 % en la casa de los abuelos.
            Assert.InRange(both, 0.78, 0.84);
            Assert.InRange(motherOnly, 0.155, 0.205);
            Assert.InRange(noFather, 0.09, 0.13);
            Assert.InRange(withGrandparents, 0.20, 0.26);
        }

        [Fact]
        public void NacerEnChile_HermanosMayores_SiguenLaFecundidad()
        {
            List<World> births = Births("pais.chile");
            double onlyOrFirst = births.Count(w => OlderSiblings(w).Count == 0) / (double)Lives;
            double threeOrMore = births.Count(w => OlderSiblings(w).Count >= 3) / (double)Lives;

            // 45 % sin hermanos mayores (o algo más: una mamá muy joven tiene menos), 8 % con tres o más (o menos).
            Assert.InRange(onlyOrFirst, 0.42, 0.55);
            Assert.InRange(threeOrMore, 0.02, 0.10);
        }

        [Fact]
        public void HermanosMayores_SonHijosDeSuMama_YNacieronCuandoElla_TeniaEdadDeSerMadre()
        {
            CountryDefinition chile = RepoPacks.Content.GetCountry("pais.chile");
            foreach (World w in Births("pais.chile").Take(500))
            {
                Character mother = w.GetCharacter(w.Player.MotherId!.Value);
                foreach (Character sibling in OlderSiblings(w))
                {
                    Assert.Equal(w.Player.MotherId, sibling.MotherId);
                    Assert.Equal(w.Player.FatherId, sibling.FatherId);
                    Assert.Equal(w.Player.LastName, sibling.LastName);
                    Assert.True(sibling.BirthDate.TotalWeeks < w.Player.BirthDate.TotalWeeks);
                    Assert.True((sibling.BirthDate.TotalWeeks - mother.BirthDate.TotalWeeks) / Time.GameDate.WeeksPerYear >= chile.MotherAgeMin);
                }
            }
        }

        [Fact]
        public void SinPapaReconocido_LlevaLosApellidosDeSuMama_YNoHayPapaEnElMundo()
        {
            World w = Births("pais.chile").First(x => !x.Player.FatherId.HasValue);
            Character mother = w.GetCharacter(w.Player.MotherId!.Value);
            Assert.Equal(mother.LastName, w.Player.LastName);
            Assert.DoesNotContain(w.Characters, c => c.Sex == Sex.Male && w.Player.IsChildOf(c.Id));
        }

        [Fact]
        public void ConMamaYPapa_SonPareja_YViveConLosDos()
        {
            World w = Births("pais.chile").First(x => x.Player.LivesWithId == null && x.Player.FatherId.HasValue && x.Player.Upbringing == Upbringing.Parents);
            Character mother = w.GetCharacter(w.Player.MotherId!.Value);
            Assert.Equal(w.Player.FatherId, mother.PartnerId);
            Assert.True(CustodyRules.LivesWith(w, w.Player, mother));
            Assert.True(CustodyRules.LivesWith(w, w.Player, w.GetCharacter(w.Player.FatherId!.Value)));
        }

        [Fact]
        public void SoloConPapa_ViveConEl_YNoConSuMama()
        {
            World w = BirthWith(b => b.Home == BirthFamilyDefinition.FatherOnly);
            Character father = w.GetCharacter(w.Player.FatherId!.Value);
            Assert.Equal(father.Id, w.Player.LivesWithId);
            Assert.False(CustodyRules.LivesWith(w, w.Player, w.GetCharacter(w.Player.MotherId!.Value)));
        }

        [Fact]
        public void ConSuFamilia_LoCriaSuAbuela_LaMamaDeSuMama()
        {
            World w = BirthWith(b => b.Home == BirthFamilyDefinition.Relatives);
            Character mother = w.GetCharacter(w.Player.MotherId!.Value);
            Assert.Equal(Upbringing.Relatives, w.Player.Upbringing);
            Assert.Equal(mother.MotherId, w.Player.LivesWithId);
            Character grandmother = w.GetCharacter(mother.MotherId!.Value);
            Assert.True(grandmother.AgeInYears(w.Date) > mother.AgeInYears(w.Date) + 10);
            Assert.Equal(mother.FatherId, grandmother.PartnerId);
        }

        [Fact]
        public void EnUnaResidencia_QuedaMarcado_YSusPapasNoSonPareja()
        {
            World w = BirthWith(b => b.Home == BirthFamilyDefinition.Residence);
            Assert.Equal(Upbringing.Residence, w.Player.Upbringing);
            Assert.Null(w.GetCharacter(w.Player.MotherId!.Value).PartnerId);
        }

        [Fact]
        public void EnLaCasaDeLosAbuelos_ExistenLosPapasDeQuienLoCria()
        {
            World w = BirthWith(b => b.WithGrandparents && b.Home == BirthFamilyDefinition.MotherOnly);
            Character mother = w.GetCharacter(w.Player.MotherId!.Value);
            Assert.Equal(Upbringing.WithGrandparents, w.Player.Upbringing);
            Assert.NotNull(mother.MotherId);
            Assert.NotNull(mother.FatherId);
        }

        [Fact]
        public void AlArmarSuCara_SusAbuelosTambienSeLeParecen()
        {
            LifeSession session = SessionWith(b => b.Home == BirthFamilyDefinition.Relatives);
            Face chosen = session.RandomFace(1);
            chosen.SetEyes(EyeColor.Green);
            session.ChooseFace(chosen);

            World w = session.World;
            Character mother = w.GetCharacter(w.Player.MotherId!.Value);
            Face grandmother = w.GetCharacter(mother.MotherId!.Value).Face!;
            Face grandfather = w.GetCharacter(mother.FatherId!.Value).Face!;
            Assert.Contains(EyeColor.Green, new[] { mother.Face!.EyesFromMother, mother.Face.EyesFromFather });
            Assert.Contains(mother.Face.EyesFromMother, new[] { grandmother.EyesFromMother, grandmother.EyesFromFather });
            Assert.Contains(mother.Face.EyesFromFather, new[] { grandfather.EyesFromMother, grandfather.EyesFromFather });
        }

        [Fact]
        public void PaisSinFamiliaAlNacer_NaceComoAntes()
        {
            BirthStart start = BirthFamilyRules.Choose(null, new Randomness.GameRandom(1));
            Assert.Same(BirthFamilyRules.Classic, start);
        }

        [Fact]
        public void ConLaMismaSemilla_NaceLaMismaFamilia()
        {
            World a = WorldFactory.CreateNewLife(4242, RepoPacks.Content, "pais.chile");
            World b = WorldFactory.CreateNewLife(4242, RepoPacks.Content, "pais.chile");
            Assert.Equal(a.Characters.Select(c => c.FirstName + c.LastName), b.Characters.Select(c => c.FirstName + c.LastName));
            Assert.Equal(a.Player.Upbringing, b.Player.Upbringing);
            Assert.Equal(a.Player.LivesWithId, b.Player.LivesWithId);
        }

        [Fact]
        public void Guardar_ConservaConQuienSeCria()
        {
            LifeSession session = SessionWith(b => b.Home == BirthFamilyDefinition.Relatives);
            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());
            Assert.Equal(Upbringing.Relatives, loaded.World.Player.Upbringing);
            Assert.Equal(session.World.Player.LivesWithId, loaded.World.Player.LivesWithId);
        }

        [Fact]
        public void NacerEnArgentina_TambienTieneFamiliasDistintas()
        {
            List<World> births = Births("pais.argentina");
            Assert.Contains(births, w => w.Player.LivesWithId == w.Player.MotherId);
            Assert.Contains(births, w => OlderSiblings(w).Count > 0);
        }

        private static List<Character> OlderSiblings(World w) =>
            w.Characters.Where(c => c.Id != w.Player.Id && c.MotherId == w.Player.MotherId && c.BirthDate.TotalWeeks < w.Player.BirthDate.TotalWeeks).ToList();

        /// <summary>La primera vida chilena cuya familia, decidida al nacer, cumple la condición.</summary>
        private static World BirthWith(System.Func<BirthStart, bool> wanted) =>
            WorldFactory.CreateNewLife(SeedWith(wanted), RepoPacks.Content, "pais.chile");

        private static LifeSession SessionWith(System.Func<BirthStart, bool> wanted) =>
            new LifeSession(RepoPacks.Content, SeedWith(wanted), "pais.chile");

        private static ulong SeedWith(System.Func<BirthStart, bool> wanted)
        {
            BirthFamilyDefinition data = RepoPacks.Content.GetCountry("pais.chile").BirthFamily!;
            for (ulong seed = 1; seed < 2_000_000; seed++)
            {
                var world = new World(seed);
                var random = world.Random.Fork("mundo.familia_al_nacer");
                if (wanted(BirthFamilyRules.Choose(data, random)))
                {
                    return seed;
                }
            }

            throw new System.InvalidOperationException("No hay semilla con esa familia.");
        }
    }
}
