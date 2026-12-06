using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Papeles que vencen (idea 29) y tu firma (idea 34), aprobadas por Isaias el 06-12-2026.</summary>
    public class ExpiryAndSignatureTests
    {
        private static (LifePresenter Presenter, int Index) WithLease(int monthsLeft)
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7));
            World world = presenter.Session.World;
            Character player = world.Player;
            player.Lease = new Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, 1, monthsLeft, 0);
            player.Papers.Add(new Paper(PaperRules.Lease, world.Date.TotalWeeks, "vivienda.departamento", player.Residence.CommuneId, 0));
            return (presenter, player.Papers.Count - 1);
        }

        [Fact]
        public void Arriendo_ConDosMesesPorDelante_AvisaQueVenceElMesQueViene()
        {
            (LifePresenter presenter, int index) = WithLease(2);

            PaperView paper = presenter.Paper(index);

            int next = (presenter.Session.World.Date.Month % 12) + 1;
            Assert.StartsWith("Vence en " + presenter.Text("ui.mes." + next), paper.Expires);
            Assert.Equal("1 papel vence pronto", presenter.Folder(null).ExpiringLabel);
            Assert.EndsWith("· 1 papel vence pronto", presenter.FolderCount());
            Assert.DoesNotContain("día", paper.Expires);
        }

        [Fact]
        public void Arriendo_ConMuchosMesesPorDelante_NoAvisa()
        {
            (LifePresenter presenter, int index) = WithLease(10);

            Assert.Equal(string.Empty, presenter.Paper(index).Expires);
            Assert.Equal(string.Empty, presenter.Folder(null).ExpiringLabel);
        }

        [Fact]
        public void Arriendo_LlevaFirma_YLaLicenciaMedicaNo()
        {
            (LifePresenter presenter, int index) = WithLease(10);
            Character player = presenter.Session.World.Player;
            player.Papers.Add(new Paper(PaperRules.SickLeave, presenter.Session.World.Date.TotalWeeks, "diagnostico.apendicitis", null, 123));

            Assert.True(presenter.Paper(index).Signable);
            Assert.False(presenter.Paper(player.Papers.Count - 1).Signable);
        }

        [Fact]
        public void Firma_DibujadaSeGuardaYSeLeeIgual()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7));
            var strokes = new List<IReadOnlyList<(float X, float Y)>>
            {
                new List<(float X, float Y)> { (0.1f, 0.5f), (0.2f, 0.6f), (0.3f, 0.4f), (0.4f, 0.55f) },
                new List<(float X, float Y)> { (0.6f, 0.3f), (0.7f, 0.7f), (0.8f, 0.35f) },
            };

            Assert.False(presenter.HasSignature);
            Assert.True(presenter.SaveSignature(strokes));

            var read = presenter.SignatureStrokes();
            Assert.True(presenter.HasSignature);
            Assert.Equal(2, read.Count);
            Assert.Equal(4, read[0].Count);
            Assert.Equal(0.3f, read[0][2].X, 3);
            Assert.Equal(0.7f, read[1][1].Y, 3);
        }

        [Fact]
        public void Firma_DeUnSoloToque_NoSeGuarda_YTocarFirmarDejaTuNombre()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7));

            Assert.False(presenter.SaveSignature(new List<IReadOnlyList<(float X, float Y)>> { new List<(float X, float Y)> { (0.5f, 0.5f) } }));
            Assert.False(presenter.HasSignature);

            presenter.SignWithName();
            Assert.True(presenter.HasSignature);
            Assert.Empty(presenter.SignatureStrokes());
            Assert.Contains(presenter.Session.World.Player.FirstName, presenter.SignatureName);
        }

        [Fact]
        public void Firma_ConMuchosPuntos_SeAchicaHastaElMaximo()
        {
            var stroke = Enumerable.Range(0, 2000).Select(i => (X: i / 2000f, Y: 0.5f)).ToList();

            string encoded = SignatureRules.Encode(new List<IReadOnlyList<(float X, float Y)>> { stroke })!;

            int points = SignatureRules.Decode(encoded).Sum(s => s.Count);
            Assert.InRange(points, SignatureRules.MinPoints, SignatureRules.MaxPoints + 1);
        }

        [Fact]
        public void Firma_SeGuardaConLaPartida()
        {
            var session = new LifeSession(RepoPacks.Content, 7);
            session.World.Player.Signature = "100,200;300,400";

            Assert.Equal("100,200;300,400", LifeSession.Load(RepoPacks.Content, session.SaveToText()).World.Player.Signature);
        }
    }
}
