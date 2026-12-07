using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class InheritanceTests
    {
        /// <summary>
        /// País de prueba sin inflación: un crédito que pasa a la herencia y otro que
        /// se extingue al morir; la pareja recibe el doble que cada hijo.
        /// </summary>
        private static ContentDatabase Content(bool limitedToEstate = true, string will = "")
        {
            string economy = @", ""economia"": {
              ""inflacion"": { ""regimen_inicial"": ""economia.inflacion.cero"",
                ""regimenes"": [ { ""id"": ""economia.inflacion.cero"", ""anual_min"": 0, ""anual_max"": 0 } ] },
              ""deudas"": { ""tipos"": [
                { ""id"": ""deuda.prueba.consumo"", ""tasa_anual"": 0, ""cuotas"": 10 },
                { ""id"": ""deuda.prueba.estudios"", ""tasa_anual"": 0, ""cuotas"": 10, ""se_extingue_al_morir"": true }
              ] },
              ""herencia"": { ""beneficio_inventario"": " + (limitedToEstate ? "true" : "false") + @", ""porciones_pareja"": 2" + will + @" }
            } }";
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson.TrimEnd().TrimEnd('}') + economy);
            return content.Build();
        }

        private static void Run(World world, ContentDatabase content, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, content, world.Player, null, readOnly: false));

        /// <summary>El jugador muere y se reparte su herencia.</summary>
        private static void Die(World world, ContentDatabase content)
        {
            world.Player.Die(world.Date);
            InheritanceSettlement.Settle(world, content, world.Player);
        }

        private static (World World, Character Partner, Character[] Children) Family(ContentDatabase content)
        {
            World world = new LifeSession(content, 1).World;
            Run(world, content, "jugador.formar_pareja()");
            Run(world, content, "jugador.tener_hijo()");
            Run(world, content, "jugador.tener_hijo()");
            Character partner = world.GetCharacter(world.Player.PartnerId!.Value);
            return (world, partner, world.ChildrenOf(world.PlayerId).ToArray());
        }

        [Fact]
        public void LoAhorradoEnElBanco_TambienSeHereda()
        {
            ContentDatabase content = Content();
            var (world, partner, children) = Family(content);
            world.Player.Money = 100000;
            world.Player.Account = new BankAccount("banco.prueba", world.Date);
            world.Player.Account.AddGoal(new SavingsGoal(1, "meta.prueba", 0, "ahorro.prueba") { Balance = 300000 });

            Die(world, content);

            Assert.Equal(200000m, partner.Money);
            Assert.All(children, c => Assert.Equal(100000m, c.HeldInheritance));
            Assert.Empty(world.Player.Account.Goals);
        }

        [Fact]
        public void Bienes_SeRepartenEntreHijosYPareja_ConElDobleParaLaPareja()
        {
            ContentDatabase content = Content();
            var (world, partner, children) = Family(content);
            world.Player.Money = 400000;

            Die(world, content);

            // Los hijos son guaguas: lo suyo lo guarda quien los cría hasta que cumplan 18.
            Assert.Equal(200000m, partner.Money);
            Assert.All(children, c => Assert.Equal(100000m, c.HeldInheritance));
            Assert.All(children, c => Assert.Equal(0m, c.Money));
            Assert.Equal(0m, world.Player.Money);
            Assert.Contains(world.Journal, e => e.CharacterId == partner.Id && e.TextKey == InheritanceSettlement.ReceivedJournal);
            Assert.Contains(world.Journal, e => e.CharacterId == children[0].Id && e.TextKey == InheritanceSettlement.HeldJournal);
        }

        [Fact]
        public void SinHijosNiPareja_HeredanLosPadres()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Character father = world.GetCharacter(world.Player.FatherId!.Value);
            decimal before = mother.Money + father.Money;
            world.Player.Money = 300000;

            Die(world, content);

            Assert.Equal(before + 300000m, mother.Money + father.Money);
        }

        [Fact]
        public void FondoDePension_EsParteDeLaHerencia()
        {
            ContentDatabase content = Content();
            var (world, partner, children) = Family(content);
            world.Player.PensionFund = 400000;

            Die(world, content);

            Assert.Equal(200000m, partner.Money);
            Assert.Equal(0m, world.Player.PensionFund);
        }

        [Fact]
        public void DeudasMayoresQueBienes_ConBeneficioDeInventario_NadieHeredaNiPaga()
        {
            ContentDatabase content = Content();
            var (world, partner, children) = Family(content);
            Run(world, content, "jugador.endeudarse('deuda.prueba.consumo', 500000)");
            world.Player.Money = 100000;

            Die(world, content);

            Assert.Equal(0m, partner.Money);
            Assert.All(children, c => Assert.Equal(0m, c.Money));
            Assert.Empty(world.Player.Debts);
            Assert.False(world.Player.Delinquent);
        }

        [Fact]
        public void DeudasMayoresQueBienes_SinBeneficioDeInventario_LosHerederosPaganSuParte()
        {
            ContentDatabase content = Content(limitedToEstate: false);
            var (world, partner, children) = Family(content);
            Run(world, content, "jugador.endeudarse('deuda.prueba.consumo', 500000)");
            world.Player.Money = 100000;

            Die(world, content);

            // Faltan 400.000: la pareja paga 200.000 y cada hijo 100.000.
            Assert.Equal(-200000m, partner.Money);
            Assert.All(children, c => Assert.Equal(-100000m, c.Money));
            Assert.Contains(world.Journal, e => e.CharacterId == partner.Id && e.TextKey == InheritanceSettlement.DebtsJournal);
        }

        [Fact]
        public void DeudaQueSeExtingueAlMorir_NoPasaALaHerencia()
        {
            ContentDatabase content = Content();
            var (world, partner, children) = Family(content);
            world.Player.Money = 400000;
            Run(world, content, "jugador.endeudarse('deuda.prueba.estudios', 1000000)");
            world.Player.Money = 400000;

            Die(world, content);

            Assert.Equal(200000m, partner.Money);
        }

        [Fact]
        public void Chile_ElCaeSeExtingueYLaParejaRecibeElDoble()
        {
            EconomyDefinition chile = RepoPacks.Content.GetCountry("pais.chile").Economy!;

            Assert.True(chile.Debts!.Type("deuda.chile.cae")!.EndsAtDeath);
            Assert.True(chile.Inheritance!.LimitedToEstate);
            Assert.Equal(2, chile.Inheritance.PartnerShares);
        }

        /// <summary>Alguien de la familia que nadie juega, nacido hace tantos años, que vive donde el jugador.</summary>
        private static Character Relative(World world, int yearsAgo, Character? mother = null)
        {
            var person = new Character(world.NextCharacterId(), "Prueba", "Prueba", Sex.Female, world.Date.AddWeeks(-yearsAgo * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother?.Id };
            world.AddCharacter(person);
            return person;
        }

        [Fact]
        public void HijoQueMurioAntes_SusHijosHeredanSuParte()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character grandmother = Relative(world, 80);
            Character alive = Relative(world, 50, grandmother);
            Character dead = Relative(world, 48, grandmother);
            Character grandchild1 = Relative(world, 25, dead);
            Character grandchild2 = Relative(world, 22, dead);
            dead.Die(world.Date);
            grandmother.Money = 400000;

            grandmother.Die(world.Date);
            InheritanceSettlement.Settle(world, content, grandmother);

            Assert.Equal(200000m, alive.Money);
            Assert.Equal(100000m, grandchild1.Money);
            Assert.Equal(100000m, grandchild2.Money);
        }

        [Fact]
        public void ConTestamento_ElHijoQueMasQuiereRecibeLaLibreDisposicionYLasMejoras()
        {
            ContentDatabase content = Content(will: @", ""libre_disposicion"": 0.25, ""mejoras"": 0.25, ""con_testamento"": 1");
            World world = new LifeSession(content, 1).World;
            Character mother = Relative(world, 75);
            Character distant = Relative(world, 45, mother);
            Character loved = Relative(world, 40, mother);
            Life.RelationshipRules.Edit(world, mother, distant).Affection = 20;
            Life.RelationshipRules.Edit(world, mother, loved).Affection = 95;
            mother.Money = 400000;

            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, content, mother);

            // La mitad se reparte por igual (100.000 cada uno) y la otra mitad es para quien eligió.
            Assert.Equal(100000m, distant.Money);
            Assert.Equal(300000m, loved.Money);
        }

        [Fact]
        public void TuMamaMuereCuandoEresGuagua_LoTuyoSeGuardaYSeAnotaEnTuFicha()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            decimal before = world.Player.Money;
            mother.Money = 900000;

            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, content, mother);

            Assert.Equal(before, world.Player.Money);
            Assert.True(world.Player.HeldInheritance > 0);
            InheritanceRecord record = Assert.Single(world.Player.Inheritances);
            Assert.Equal(mother.Id, record.DeceasedId);
            Assert.Equal(900000m, record.Cash);
            Assert.True(record.HeldUntilAdult);
            Assert.Equal(world.Player.HeldInheritance, record.YourShare);
            Assert.Equal(0m, InheritanceSettlement.ReleaseHeld(world, world.Player));
        }

        [Fact]
        public void AlCumplir18_TeEntreganLoQueHeredasteDeChico()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character heir = Relative(world, 18);
            heir.HeldInheritance = 250000;

            Assert.Equal(250000m, InheritanceSettlement.ReleaseHeld(world, heir));
            Assert.Equal(250000m, heir.Money);
            Assert.Equal(0m, heir.HeldInheritance);
            Assert.Contains(world.Journal, e => e.CharacterId == heir.Id && e.TextKey == InheritanceSettlement.AdultJournal);
        }

        [Fact]
        public void DeudasMayoresQueBienes_TuFichaDiceQueNoHeredasteNada()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Run(world, content, "jugador.endeudarse('deuda.prueba.consumo', 500000)");
            mother.AddDebt(world.Player.Debts.First());
            world.Player.RemoveDebt(world.Player.Debts.First());
            mother.Money = 0;

            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, content, mother);

            InheritanceRecord record = Assert.Single(world.Player.Inheritances);
            Assert.Equal(0m, record.YourShare);
            Assert.True(record.Estate < 0);
            Assert.Contains(world.Journal, e => e.CharacterId == world.PlayerId && e.TextKey == InheritanceSettlement.EmptyJournal);
        }

        [Fact]
        public void Chile_LosPapasDeLaCasaDeLaFamilia_DejanLaMitadDeLaCasa()
        {
            ContentDatabase content = RepoPacks.Content;
            World world = new LifeSession(content, 7).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Character father = world.GetCharacter(world.Player.FatherId!.Value);
            Assert.True(Life.CoupleRules.LivesWithPartner(world, mother));
            mother.SetFlag(InheritanceSettlement.OwnsHomeFlag);
            InheritanceDefinition rules = content.GetCountry("pais.chile").Economy!.Inheritance!;
            CommuneDefinition commune = ListingRules.Commune(content, mother, mother.Residence!.CommuneId)!;
            decimal full = commune.SalePriceOf(commune.FamilyHomeFor(mother.HouseholdLevel)!)!.Value * PurchaseRules.UnitValue(world, content, mother);

            decimal half = InheritanceSettlement.HomeShare(world, content, mother, rules);

            Assert.Equal(System.Math.Round(full / 2, 0, System.MidpointRounding.AwayFromZero), half, 0);
            Assert.True(father.HasFlag(InheritanceSettlement.OwnsHomeFlag));
        }

        [Fact]
        public void QuienArrienda_NoDejaCasa()
        {
            ContentDatabase content = RepoPacks.Content;
            World world = new LifeSession(content, 7).World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            mother.SetFlag(InheritanceSettlement.RentsHomeFlag);

            Assert.Equal(0m, InheritanceSettlement.HomeShare(world, content, mother, content.GetCountry("pais.chile").Economy!.Inheritance!));
        }

        [Fact]
        public void Paquetes_TestamentoYCasaPropia_ConLaLeyYLosDatosDeCadaPais()
        {
            InheritanceDefinition chile = RepoPacks.Content.GetCountry("pais.chile").Economy!.Inheritance!;
            InheritanceDefinition argentina = RepoPacks.Content.GetCountry("pais.argentina").Economy!.Inheritance!;

            // Chile: cuarta de libre disposición + cuarta de mejoras; Argentina: un tercio con hijos (CCyC art. 2445).
            Assert.Equal(0.5, chile.WillPortion, 3);
            Assert.Equal(1.0 / 3, argentina.WillPortion, 3);
            // Casen 2022: jefes de hogar de 60 y más dueños de su vivienda 75,7 %; de 18 a 59, 48,4 %.
            Assert.Equal(0.757, chile.HomeOwnershipAt(65), 3);
            Assert.Equal(0.484, chile.HomeOwnershipAt(45), 3);
            Assert.Equal(0, chile.HomeOwnershipAt(20), 3);
        }
    }
}
