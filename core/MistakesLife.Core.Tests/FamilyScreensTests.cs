using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Pantallas de tu familia, parte 1 (núcleo; bocetos aprobados por Isaias el 21-12-2026): con quién vives,
    /// el árbol con sangre y familia que llega, la foto de cada año con "Hace N años", tu ficha del Registro
    /// Civil y la carpeta del caso.
    /// </summary>
    public class FamilyScreensTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida recién nacida en Chile con mamá y papá juntos, criada por ellos.</summary>
        private static LifePresenter BornWithBoth()
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                if (world.Player.Upbringing == Upbringing.Parents && BirthFamilyRules.ParentsTogether(world, world.Player))
                {
                    session.TimeMachine.Enabled = false;
                    return new LifePresenter(session);
                }
            }

            throw new Xunit.Sdk.XunitException("Ninguna vida nace con sus dos papás juntos.");
        }

        private static void Years(World world, int years) => new WeekCycle().AdvanceWeeks(world, years * GameDate.WeeksPerYear, out _);

        private static void Split(World world)
        {
            Character player = world.Player;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            Character father = world.GetCharacter(player.FatherId!.Value);
            mother.PartnerId = null;
            father.PartnerId = null;
            player.LivesWithId = mother.Id;
            world.WriteJournal(player.Id, LifePresenter.ParentsSplitJournal);
        }

        /// <summary>Un adulto del mundo sin pareja ni parentesco con el jugador pasa a vivir con su mamá, con una hija suya de 7.</summary>
        private static (Character Partner, Character StepChild) MotherGetsPartner(World world)
        {
            Character player = world.Player;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            var random = world.Random.Fork("prueba.pareja_mama");
            Character partner = WorldFactory.NewPerson(world, random, "Rodrigo", "Fuentes Díaz", Sex.Male, WorldFactory.BirthDateForAge(world.Date, 40, random));
            partner.Residence = mother.Residence;
            world.AddCharacter(partner);
            mother.PartnerId = partner.Id;
            partner.PartnerId = mother.Id;
            mother.CoupleStage = null;
            partner.CoupleStage = null;
            Character stepChild = WorldFactory.NewPerson(world, random, "Sofía", "Fuentes Rojas", Sex.Female, WorldFactory.BirthDateForAge(world.Date, 7, random));
            stepChild.Residence = mother.Residence;
            world.AddCharacter(stepChild);
            stepChild.FatherId = partner.Id;
            return (partner, stepChild);
        }

        private static void NoKeys(IEnumerable<string> texts)
        {
            foreach (string text in texts)
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("{", text);
            }
        }

        [Fact]
        public void ConTusPapasJuntos_VivesConLosDos()
        {
            World world = BornWithBoth().Session.World;

            IReadOnlyList<Character> home = HouseholdRules.LivingWith(world, world.Player);

            Assert.Contains(home, c => c.Id == world.Player.MotherId);
            Assert.Contains(home, c => c.Id == world.Player.FatherId);
        }

        [Fact]
        public void SeSeparanYTeQuedasConTuMama_TuPapaYaNoViveContigoYElArbolDiceDondeVive()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Split(world);

            IReadOnlyList<Character> home = HouseholdRules.LivingWith(world, world.Player);
            FamilyTreeView tree = presenter.FamilyTree();

            Assert.DoesNotContain(home, c => c.Id == world.Player.FatherId);
            FamilyNodeView father = tree.Parents.Single(n => n.PersonId == world.Player.FatherId);
            Assert.False(father.LivesWithYou);
            Assert.True(father.Blood);
            Assert.NotEqual(string.Empty, father.Note);
            Assert.True(tree.Parents.Single(n => n.PersonId == world.Player.MotherId).LivesWithYou);
            Assert.True(tree.Yours[0].IsYou);
        }

        [Fact]
        public void LlegaLaParejaDeTuMamaConSuHija_EnElArbolSonFamiliaQueLlegaYVivenContigo()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Years(world, 8);
            Split(world);
            (Character partner, Character stepChild) = MotherGetsPartner(world);

            FamilyTreeView tree = presenter.FamilyTree();

            FamilyNodeView step = tree.Parents.Single(n => n.PersonId == partner.Id);
            Assert.False(step.Blood);
            Assert.True(step.LivesWithYou);
            FamilyNodeView sister = tree.Yours.Single(n => n.PersonId == stepChild.Id);
            Assert.False(sister.Blood);
            Assert.True(sister.LivesWithYou);
            // Idea 33: recién llegada, se toleran; si te agarra rencor, compiten.
            Assert.Equal("se_toleran", sister.StageKey);
            Assert.Equal("Se toleran", sister.Stage);
            RelationshipRules.Edit(world, stepChild, world.Player).Resentment = 40;
            Assert.Equal("compiten", presenter.FamilyTree().Yours.Single(n => n.PersonId == stepChild.Id).StageKey);
            Assert.Equal(string.Empty, tree.Parents.Single(n => n.PersonId == partner.Id).Stage);
            Assert.Contains(partner.FirstName, tree.LivingWith);
            NoKeys(new[] { tree.LivingWith }.Concat(tree.Parents.Concat(tree.Yours).Concat(tree.Grandparents).SelectMany(n => new[] { n.Name, n.Relation, n.Note })));
        }

        [Fact]
        public void CadaAnoQuedaLaFotoDeQuienesVivenContigo_YElAlbumMuestraQuienLlegoYQuienSeFue()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Assert.True(FamilyPhotoSystem.Take(world, world.Player));
            Assert.False(FamilyPhotoSystem.Take(world, world.Player));
            Years(world, 6);
            FamilyPhotoSystem.Take(world, world.Player);
            Split(world);
            (Character partner, _) = MotherGetsPartner(world);
            Years(world, 1);
            FamilyPhotoSystem.Take(world, world.Player);

            FamilyAlbumView album = presenter.FamilyAlbum();

            Assert.Equal(new[] { 0, 7 }, album.Photos.Select(p => p.Age).ToArray());
            FamilyPhotoView last = album.Photos[1];
            Assert.Contains(last.Changes, c => c.PersonId == partner.Id && c.Arrived);
            Assert.Contains(last.Changes, c => c.PersonId == world.Player.FatherId && !c.Arrived && c.Why.Length > 0);
            Assert.Contains(last.Between, m => m.Age == 6);
            Assert.Contains(last.People, n => n.IsYou);
            NoKeys(album.Photos.SelectMany(p => new[] { p.Caption }.Concat(p.Changes.Select(c => c.Why)).Concat(p.Between.Select(m => m.Text))));
        }

        [Fact]
        public void HaceNAnos_EsLaFotoMasRecienteDondeTuCasaEraOtra_YSoloSiTieneTresAnosOMas()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Years(world, 5);
            FamilyPhotoSystem.Take(world, world.Player);
            Split(world);
            Years(world, 1);
            FamilyPhotoSystem.Take(world, world.Player);
            Assert.Null(presenter.FamilyAlbum().Flashback);

            Years(world, 3);
            FamilyPhotoSystem.Take(world, world.Player);
            FamilyAlbumView album = presenter.FamilyAlbum();

            Assert.NotNull(album.Flashback);
            Assert.Equal(5, album.Flashback!.Age);
            Assert.Equal(4, album.FlashbackYears);
        }

        [Fact]
        public void TuAbuelaDeLaCasaMuere_LaFotoSiguienteDiceQueMurio()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            if (!mother.MotherId.HasValue)
            {
                return;
            }

            world.Player.Upbringing = Upbringing.WithGrandparents;
            Character grandmother = world.GetCharacter(mother.MotherId.Value);
            FamilyPhotoSystem.Take(world, world.Player);
            Assert.Contains(HouseholdRules.LivingWith(world, world.Player), c => c.Id == grandmother.Id);
            Years(world, 3);
            grandmother.Die(world.Date);
            Years(world, 1);
            FamilyPhotoSystem.Take(world, world.Player);

            FamilyChangeView gone = presenter.FamilyAlbum().Photos.Last().Changes.Single(c => c.PersonId == grandmother.Id);

            Assert.False(gone.Arrived);
            Assert.Contains("3", gone.Why);
            Assert.Contains("3", presenter.FamilyTree().Grandparents.Single(n => n.PersonId == grandmother.Id).Note);
        }

        [Fact]
        public void SinSeparacion_NoHayCarpetaDelCaso()
        {
            Assert.Null(BornWithBoth().FamilyCase());
        }

        [Fact]
        public void TusPapasSeSeparanYLaPensionNoLlega_LaCarpetaTraeTresPapelesYElUltimoConTimbreMalo()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Years(world, 9);
            Split(world);
            world.WriteJournal(world.Player.Id, LifePresenter.PensionSetJournal);
            Years(world, 3);
            world.WriteJournal(world.Player.Id, LifePresenter.PensionMissedJournal);

            FamilyCaseView? folder = presenter.FamilyCase();

            Assert.NotNull(folder);
            Assert.Equal(3, folder!.Papers.Count);
            Assert.False(folder.Papers[0].Bad);
            Assert.Contains("9", folder.Papers[0].Stamp);
            Assert.True(folder.Papers[2].Bad);
            Assert.Contains("12", folder.Papers[2].Stamp);
            NoKeys(new[] { folder.Court, folder.CaseNumber }.Concat(folder.Papers.SelectMany(p => new[] { p.Title, p.Text, p.Stamp })));
        }

        [Fact]
        public void TuFichaDelRegistroCivil_TieneTusPapasYTextosDeChile()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            FamilyPhotoSystem.Take(world, world.Player);

            BirthCertificateView ficha = presenter.BirthCertificate();

            Assert.NotNull(ficha.Mother);
            Assert.NotNull(ficha.Father);
            Assert.Equal("Gratis", ficha.CopyCost);
            Assert.Equal("Certificado de nacimiento", ficha.Title);
            Assert.Contains(world.Player.MotherId!.Value, ficha.AtBirthPeopleIds);
            NoKeys(new[] { ficha.Registry, ficha.Title, ficha.Circumscription, ficha.Inscription, ficha.Name, ficha.Born, ficha.AtBirth, ficha.CopyCost });
        }

        [Fact]
        public void LasFotosFamiliares_SeGuardanYSeCarganIguales()
        {
            LifePresenter presenter = BornWithBoth();
            LifeSession session = presenter.Session;
            FamilyPhotoSystem.Take(session.World, session.World.Player);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            FamilyPhoto photo = Assert.Single(loaded.World.Player.FamilyPhotos);
            Assert.Equal(session.World.Player.FamilyPhotos[0].PeopleIds, photo.PeopleIds);
            Assert.Equal(session.World.Player.FamilyPhotos[0].CommuneId, photo.CommuneId);
        }

        [Fact]
        public void AlJugar_ElSistemaSacaLaFotoDeCadaAno()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            while (session.World.Player.AgeInWeeks(session.World.Date) <= GameDate.WeeksPerYear * 2)
            {
                session.Advance(GameDate.WeeksPerYear);
                foreach (PendingEvent pending in session.World.PendingEvents.ToList())
                {
                    session.World.RemovePendingEvent(pending);
                }
            }

            Assert.Equal(new[] { 0, 1, 2 }, session.World.Player.FamilyPhotos.Select(p => p.Age).ToArray());
        }

        [Fact]
        public void LaFotoDeHaceAnos_TraeLasFigurasConLaEdadDeEseAno()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Years(world, 3);
            FamilyPhotoSystem.Take(world, world.Player);
            Split(world);
            Years(world, 4);
            FamilyPhotoSystem.Take(world, world.Player);

            FamilyAlbumView album = presenter.FamilyAlbum();

            FamilyPhotoView then = Assert.IsType<FamilyPhotoView>(album.Flashback);
            Assert.Equal(then.People.Select(p => p.PersonId), then.Figures.Select(f => f.Id));
            HomeMemberView you = Assert.Single(then.Figures, f => f.IsPlayer);
            Assert.Equal(3, you.AgeInYears);
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Assert.Equal(mother.AgeInYears(world.Date) - 4, then.Figures.Single(f => f.Id == mother.Id).AgeInYears);
            Assert.NotEqual(then.Key, album.Photos[album.Photos.Count - 1].Key);
        }

        [Fact]
        public void EsteMesConTuFamilia_SoloTraeGenteDeTuFamilia_UnaCosaPorPersona()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var presenter = new LifePresenter(session);
            World world = session.World;
            while (world.Player.AgeInYears(world.Date) < 13)
            {
                session.Advance(GameDate.WeeksPerYear);
                foreach (PendingEvent pending in world.PendingEvents.ToList())
                {
                    world.RemovePendingEvent(pending);
                }
            }

            IReadOnlyList<DoableActionView> month = presenter.FamilyThisMonth();

            FamilyTreeView tree = presenter.FamilyTree();
            var family = new HashSet<int>(tree.Grandparents.Concat(tree.Parents).Concat(tree.Yours).Concat(tree.Children).Select(n => n.PersonId));
            Assert.NotEmpty(month);
            Assert.True(month.Count <= LifePresenter.FamilyMonthShown);
            Assert.All(month, a => Assert.Contains(a.PersonId!.Value, family));
            Assert.Equal(month.Count, month.Select(a => a.PersonId).Distinct().Count());
            NoKeys(month.Select(a => a.Title));
        }

        [Fact]
        public void TusPapasNuncaVivieronJuntosPeroFijanPension_LaCarpetaSoloTraeLaPension()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Years(world, 3);
            world.WriteJournal(world.Player.Id, LifePresenter.PensionSetJournal);

            FamilyCaseView familyCase = Assert.IsType<FamilyCaseView>(presenter.FamilyCase());

            FamilyCasePaperView paper = Assert.Single(familyCase.Papers);
            Assert.False(paper.Bad);
        }

        [Fact]
        public void VivesCon_NombraALaGenteConSuRelacion()
        {
            LifePresenter presenter = BornWithBoth();
            World world = presenter.Session.World;
            Split(world);
            (Character partner, Character stepChild) = MotherGetsPartner(world);

            string line = presenter.FamilyTree().LivingWith;

            Assert.Contains(partner.FirstName, line);
            Assert.Contains(presenter.Text("ui.familia.tu_hermanastra") + " " + stepChild.FirstName, line);
        }
}
}
