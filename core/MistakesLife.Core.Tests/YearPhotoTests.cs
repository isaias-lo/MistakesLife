using System.Linq;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-6g, idea 26 aprobada por Isaias el 06-12-2026 (de los recuerdos de Google Fotos): cada
    /// año de la línea de tu vida trae la foto en 3D del momento que más lo marcó.
    /// </summary>
    public class YearPhotoTests
    {
        private static LifePresenter Lived(int age, ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            var life = new LifePresenter(session);
            for (int step = 0; step < 6000 && life.Phase != LifePhase.Over && session.PlayerAgeInYears < age; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                }
                else if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                }
                else
                {
                    break;
                }
            }

            return life;
        }

        [Fact]
        public void UnaVidaVivida_TieneFotosDeSusAnos_EnLosHitos()
        {
            LifePresenter presenter = Lived(30);

            LifeLineView line = presenter.LifeLine();

            Assert.Contains(line.Entries, e => e.Photo != null);
            Assert.All(line.Entries.Where(e => e.Photo != null), e => Assert.Equal(LifePresenter.LineMilestone, e.Kind));
        }

        [Fact]
        public void EnLaFoto_TuYTuGenteTienenLaEdadDeEseAno()
        {
            LifePresenter presenter = Lived(30);
            int now = presenter.Session.World.Date.Year;

            foreach (LifeLineEntryView entry in presenter.LifeLine().Entries.Where(e => e.Photo != null))
            {
                OutingView scene = entry.Photo!.Scene!;
                Assert.True(scene.Player.IsPlayer);
                Assert.Equal(presenter.Session.World.Player.AgeInYears(presenter.Session.World.Date) - (now - entry.Year), scene.Player.AgeInYears);
                if (scene.Companion != null)
                {
                    Assert.True(presenter.Session.World.TryGetCharacter(scene.Companion.Id, out var person));
                    Assert.Equal(person!.AgeInYears(presenter.Session.World.Date) - (now - entry.Year), scene.Companion.AgeInYears);
                }
            }
        }

        [Fact]
        public void LaFoto_EsElMismoLugarQueLaEscenaDelCapitulo()
        {
            LifePresenter presenter = Lived(30);

            foreach (LifeLineEntryView entry in presenter.LifeLine().Entries.Where(e => e.Photo != null))
            {
                MomentSceneView chapterScene = presenter.ChapterScene(presenter.Chapter(entry.Year));
                Assert.Equal(chapterScene.Caption, entry.Photo!.Caption);
                string expected = chapterScene.Scene == MomentSceneView.Out ? chapterScene.Outing!.Shape
                    : chapterScene.Scene == MomentSceneView.Section ? LifePresenter.WorkPhotoShape
                    : LifePresenter.HomePhotoShape;
                Assert.Equal(expected, entry.Photo.Scene!.Shape);
            }
        }

        [Fact]
        public void DosAnosSeguidosEnElMismoLugarConLaMismaPersona_LaFotoNoSeRepite()
        {
            LifePresenter presenter = Lived(30);
            string? last = null;

            foreach (LifeLineEntryView entry in presenter.LifeLine().Entries.Where(e => e.Photo != null))
            {
                string place = entry.Photo!.Scene!.Shape + "|" + (entry.Photo.Scene.Companion?.Id.ToString() ?? "-");
                Assert.NotEqual(last, place);
                last = place;
            }
        }

        [Fact]
        public void UnAnoSinMomentosConLugar_NoTieneFoto_NoSeInventa()
        {
            LifePresenter presenter = Lived(30);

            foreach (LifeLineEntryView entry in presenter.LifeLine().Entries.Where(e => e.Kind == LifePresenter.LineMilestone && e.Photo == null))
            {
                MomentSceneView chapterScene = presenter.ChapterScene(presenter.Chapter(entry.Year));
                if (chapterScene.Scene == MomentSceneView.Out)
                {
                    // Solo puede faltar si repite la foto del año anterior.
                    Assert.NotNull(presenter.YearPhoto(entry.Year));
                }
            }
        }

        [Fact]
        public void UnAnoSinNadaConLugar_NoTieneFoto()
        {
            LifePresenter presenter = Lived(30);
            int future = presenter.Session.World.Date.Year + 5;

            Assert.Null(presenter.YearPhoto(future));
        }
    }
}
