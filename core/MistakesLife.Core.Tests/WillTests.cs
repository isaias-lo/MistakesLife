using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Tu testamento (herencia, idea 18, con las ideas 23 y 26).</summary>
    public class WillTests
    {
        /// <summary>País de prueba sin inflación, con la ley de Chile (cuarta libre y cuarta de mejoras) y su notaría.</summary>
        private static ContentDatabase Content()
        {
            const string economy = @", ""economia"": {
              ""inflacion"": { ""regimen_inicial"": ""economia.inflacion.cero"",
                ""regimenes"": [ { ""id"": ""economia.inflacion.cero"", ""anual_min"": 0, ""anual_max"": 0 } ] },
              ""herencia"": { ""beneficio_inventario"": true, ""porciones_pareja"": 2, ""libre_disposicion"": 0.25, ""mejoras"": 0.25,
                ""testamento"": { ""formas"": [ { ""id"": ""notaria"", ""costo"": 84014 } ], ""fundaciones"": [ ""fundacion.ninez"" ] } }
            } }";
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson.TrimEnd().TrimEnd('}') + economy);
            return content.Build();
        }

        private static Character Person(World world, int age, Character? mother = null)
        {
            var person = new Character(world.NextCharacterId(), "Prueba", "Prueba", Sex.Female, world.Date.AddWeeks(-age * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother?.Id };
            world.AddCharacter(person);
            return person;
        }

        private static void Settle(World world, ContentDatabase content, Character deceased)
        {
            deceased.Die(world.Date);
            InheritanceSettlement.Settle(world, content, deceased);
        }

        /// <summary>Una vida de 20 años con la plata para la notaría.</summary>
        private static World Adult(ContentDatabase content)
        {
            var session = new LifeSession(content, 1);
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, 20 * GameDate.WeeksPerYear, out _);
            session.World.Player.Money = 1000000;
            return session.World;
        }

        private static void Run(World world, ContentDatabase content, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, content, world.Player, null, readOnly: false));

        private static bool Check(World world, ContentDatabase content, string condition) =>
            Expression.Parse(condition).IsTrue(new EventScope(world, content, world.Player, null, readOnly: true));

        [Fact]
        public void CuartaLibreAUnaAmiga_YMejorasAUnHijo_ElRestoComoDiceLaLey()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = Person(world, 75);
            Character son = Person(world, 45, mother);
            Character daughter = Person(world, 42, mother);
            Character friend = Person(world, 70);
            Life.RelationshipRules.SetBond(world, mother, friend, RelationshipBond.Friend);
            mother.Money = 800000;
            mother.Will = new Will(world.Date, "notaria") { FreeToId = friend.Id, BettermentToId = son.Id };

            Settle(world, content, mother);

            // Un cuarto (200.000) a la amiga, que no es heredera; un cuarto de mejoras al hijo; la mitad por ley entre los dos.
            Assert.Equal(200000m, friend.Money);
            Assert.Equal(400000m, son.Money);
            Assert.Equal(200000m, daughter.Money);
        }

        [Fact]
        public void CuartaLibreAUnaFundacion_SaleDeLaFamiliaYQuedaEnTuFicha()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            mother.Money = 800000;
            mother.Will = new Will(world.Date, "notaria") { FreeToFoundation = "fundacion.ninez", Reason = "ayudar", AgeAtSigning = 40 };

            Settle(world, content, mother);

            InheritanceRecord record = world.Player.Inheritances.Last();
            Assert.True(record.HadWill);
            Assert.Equal(200000m, record.FoundationShare);
            Assert.NotNull(record.Will);
            Assert.Equal("fundacion.ninez", record.Will!.FreeToFoundation);
            Assert.Equal("ayudar", record.Will.Reason);
            Assert.Equal(800000m - 200000m, record.Shares.Values.Sum());
        }

        [Fact]
        public void QuienElegisteMurioAntes_SuParteSeRepartePorLey()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = Person(world, 75);
            Character son = Person(world, 45, mother);
            Character daughter = Person(world, 42, mother);
            Character friend = Person(world, 80);
            friend.Die(world.Date);
            mother.Money = 800000;
            mother.Will = new Will(world.Date, "notaria") { FreeToId = friend.Id };

            Settle(world, content, mother);

            Assert.Equal(400000m, son.Money);
            Assert.Equal(400000m, daughter.Money);
        }

        [Fact]
        public void SinHerederosPorLey_QuienElegisteSeLlevaTodo()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character alone = Person(world, 80);
            Character friend = Person(world, 78);
            alone.Money = 500000;
            alone.Will = new Will(world.Date, "notaria") { FreeToId = friend.Id };

            Settle(world, content, alone);

            Assert.Equal(500000m, friend.Money);
        }

        [Fact]
        public void LasMejorasNoPuedenIrAUnaAmistad()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = Person(world, 75);
            Character son = Person(world, 45, mother);
            Character friend = Person(world, 70);
            mother.Money = 800000;
            mother.Will = new Will(world.Date, "notaria") { BettermentToId = friend.Id };

            Settle(world, content, mother);

            Assert.Equal(0m, friend.Money);
            Assert.Equal(800000m, son.Money);
        }

        [Fact]
        public void AntesDeFirmar_VesCuantoRecibiriaCadaUnoConTuPlataDeHoy()
        {
            ContentDatabase content = Content();
            World world = Adult(content);
            Character friend = Person(world, 22);
            Life.RelationshipRules.SetBond(world, world.Player, friend, RelationshipBond.Friend);
            decimal estate = WillRules.EstateToday(world, content, world.Player);

            WillDistribution byLaw = WillRules.Preview(world, content, world.Player, null, string.Empty, null);
            WillDistribution withFriend = WillRules.Preview(world, content, world.Player, friend.Id, string.Empty, null);

            // Sin testamento, tu amiga no recibe nada; con él, la cuarta libre.
            Assert.Equal(0m, byLaw.Of(friend.Id));
            Assert.Equal(estate, byLaw.People.Values.Sum());
            Assert.Equal(System.Math.Round(estate / 4, System.MidpointRounding.AwayFromZero), withFriend.Of(friend.Id));
            Assert.Contains(WillRules.Candidates(world, content, world.Player), c => c.PersonId == friend.Id && !c.IsHeir);
            Assert.Contains(WillRules.Candidates(world, content, world.Player), c => c.Foundation == "fundacion.ninez");
        }

        [Fact]
        public void FirmarEnLaNotaria_PagasYQuedaGuardado()
        {
            ContentDatabase content = Content();
            World world = Adult(content);
            Character friend = Person(world, 22);
            Life.RelationshipRules.SetBond(world, world.Player, friend, RelationshipBond.Friend);

            Assert.True(WillRules.Prepare(world, content, world.Player, "notaria", friend.Id, string.Empty, null));
            Assert.False(WillRules.IsDue(world, world.Player));
            Assert.True(Check(world, content, "jugador.testamento_forma == 'notaria' && !jugador.tiene_testamento"));

            Run(world, content, "jugador.firmar_testamento()");

            Assert.Null(world.Player.WillDraft);
            Assert.NotNull(world.Player.Will);
            Assert.Equal(1000000m - 84014m, world.Player.Money);
            Assert.Equal(84014m, world.Player.Will!.Cost);
            Assert.Equal("amistad", world.Player.Will.Reason);
            Assert.Equal(20, world.Player.Will.AgeAtSigning);
            Assert.True(Check(world, content, "jugador.tiene_testamento"));
            Assert.False(WillRules.CanStart(world, content, world.Player));
        }

        [Fact]
        public void TodaviaNo_ElBorradorSeDescarta()
        {
            ContentDatabase content = Content();
            World world = Adult(content);
            Assert.True(WillRules.Prepare(world, content, world.Player, "notaria", null, "fundacion.ninez", null));

            Run(world, content, "jugador.postergar_testamento()");

            Assert.Null(world.Player.WillDraft);
            Assert.Null(world.Player.Will);
            Assert.Equal(1000000m, world.Player.Money);
            Assert.True(WillRules.CanStart(world, content, world.Player));
        }

        [Fact]
        public void NoSePuedePrepararSinPlataNiConMejorasParaUnaAmistad()
        {
            ContentDatabase content = Content();
            World world = Adult(content);
            Character friend = Person(world, 22);
            Life.RelationshipRules.SetBond(world, world.Player, friend, RelationshipBond.Friend);

            Assert.False(WillRules.Prepare(world, content, world.Player, "notaria", null, string.Empty, friend.Id));
            Assert.False(WillRules.Prepare(world, content, world.Player, "notaria", null, "fundacion.inventada", null));
            Assert.False(WillRules.Prepare(world, content, world.Player, "escribano", friend.Id, string.Empty, null));
            world.Player.Money = 1000;
            Assert.False(WillRules.Prepare(world, content, world.Player, "notaria", friend.Id, string.Empty, null));
        }

        [Fact]
        public void TuTestamento_SeGuardaYSeLeeIgual()
        {
            var session = new LifeSession(RepoPacks.Content, 5);
            session.World.Player.Will = new Will(session.World.Date, "notaria") { FreeToFoundation = "fundacion.mayores", Cost = 84014, Reason = "ayudar", AgeAtSigning = 61 };
            session.World.Player.WillDraft = new Will(session.World.Date.AddWeeks(1), "notaria") { FreeToId = 3, BettermentToId = 4 };

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Will will = loaded.World.Player.Will!;
            Assert.Equal("fundacion.mayores", will.FreeToFoundation);
            Assert.Equal(84014m, will.Cost);
            Assert.Equal("ayudar", will.Reason);
            Assert.Equal(61, will.AgeAtSigning);
            Assert.Equal(3, loaded.World.Player.WillDraft!.FreeToId);
            Assert.Equal(4, loaded.World.Player.WillDraft.BettermentToId);
        }

        [Fact]
        public void Paquetes_NotariaEnChile_EscribanoYDePunoYLetraEnArgentina()
        {
            WillDefinition chile = RepoPacks.Content.GetCountry("pais.chile").Economy!.Inheritance!.Will!;
            WillDefinition argentina = RepoPacks.Content.GetCountry("pais.argentina").Economy!.Inheritance!.Will!;

            // Chile: $55.000 de notaría (estimado) + $29.014 de inscripción en el Registro Civil.
            Assert.Equal(84014m, chile.Form("notaria")!.Cost);
            // Argentina: ológrafo gratis y en casa (CCyC art. 2477).
            Assert.Equal(0m, argentina.Form("olografo")!.Cost);
            Assert.True(argentina.Form("olografo")!.AtHome);
            Assert.True(argentina.Form("escribano")!.Cost > 0);
            Assert.NotEmpty(chile.Foundations);
        }
    }
}
