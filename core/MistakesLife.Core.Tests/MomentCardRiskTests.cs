using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Work;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La carta del momento con el sello de su lugar y el resultado con riesgo (ronda 2 del hilo de
    /// pantallas sin vida, ideas 15 y 16, aprobadas por Isaias el 13-12-2026).
    /// </summary>
    public class MomentCardRiskTests
    {
        private const string Bug = "tarea.software.bug_produccion";

        /// <summary>Una vida en la pega de software con la tarea del error en producción esperando respuesta.</summary>
        private static LifeSession AtBugMoment()
        {
            LifeSession session = WorkTaskTests.WorkingIn("carrera.software.area.desarrollo");
            World world = session.World;
            Character player = world.Player;
            player.Job!.Tasks.Clear();
            // Este mes ya empezó: la tarea puesta a mano es la suya.
            player.Job.TasksWeek = world.Date.TotalWeeks;
            player.Job.Tasks.Add(new WorkTask(Bug, world.Date.TotalWeeks));
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            // Calma, rápido, con ayuda y dejarla (las cuatro primeras opciones del paquete).
            world.AddPendingEvent(new PendingEvent("evento.software.tarea.bug_produccion", world.PlayerId, world.Date, null, new[] { 0, 1, 2, 3 }.ToList(), null));
            return session;
        }

        [Fact]
        public void LaCartaDeLaPega_LlevaElSelloDeSuLugar()
        {
            MomentCardView card = new LifePresenter(AtBugMoment()).MomentCard()!;

            Assert.Equal("Tu pega", card.Seal);
            Assert.Equal("\U0001F4BC", card.SealIcon);
            Assert.Equal(MomentSeals.Work, card.SealKind);
        }

        [Theory]
        [InlineData("lugar.trabajo", MomentSeals.Work)]
        [InlineData("lugar.casa_amigo", MomentSeals.Home)]
        [InlineData("lugar.sala_u", MomentSeals.School)]
        [InlineData("lugar.notaria", MomentSeals.Money)]
        [InlineData("lugar.salud.chile.cesfam", MomentSeals.Health)]
        [InlineData("lugar.barrio.bar", MomentSeals.Street)]
        public void CadaLugar_TieneSuSello(string place, string seal)
        {
            Assert.Equal(seal, MomentSeals.Of(place));
        }

        [Fact]
        public void TodosLosLugaresDeLosMomentos_TienenSello_YCadaSelloTieneTexto()
        {
            var places = RepoPacks.Content.Events.Where(e => e.Place != null).Select(e => e.Place!).Distinct();
            Assert.All(places, p => Assert.NotNull(MomentSeals.Of(p)));
            var life = new LifePresenter(AtBugMoment());
            Assert.All(MomentSeals.All, s => Assert.NotEqual("ui.carta.sello." + s, life.Text("ui.carta.sello." + s)));
        }

        [Fact]
        public void CadaFormaDeHacerLaTarea_MuestraLoBuenoYLoMalo_YSoloLaRapidaTieneRiesgo()
        {
            MomentCardView card = new LifePresenter(AtBugMoment()).MomentCard()!;

            Assert.Contains("Sale bien y se nota en la pega", card.Choices[0].Gains);
            Assert.Equal(string.Empty, card.Choices[0].Risk);
            Assert.Equal("Puede salir con errores: depende de lo que sabes", card.Choices[1].Risk);
            Assert.Contains("Si no, sale con errores y se nota", card.Choices[1].Losses);
            Assert.Contains("Se nota que no fue solo tuyo", card.Choices[2].Losses);
            // Dejarla descansa (energía y ánimo), pero se nota: ninguna respuesta es solo buena.
            Assert.Contains("Atrasarla ya se nota en la pega", card.Choices[3].Losses);
            Assert.NotEmpty(card.Choices[3].Gains);
            Assert.Equal(string.Empty, card.Choices[2].Risk);
            Assert.Equal(string.Empty, card.Choices[3].Risk);
        }

        [Fact]
        public void DespuesDeResponderRapido_ElResultadoDiceComoSalio_IgualQueLaTarea()
        {
            LifeSession session = AtBugMoment();
            var life = new LifePresenter(session);
            string? task = life.PendingTaskId();
            Assert.Equal(Bug, task);

            life.Choose(1);

            MomentOutcomeView outcome = life.TaskOutcome(task!)!;
            int result = session.World.Player.Job!.Tasks.Single(t => t.Id == Bug).Result!.Value;
            Assert.Equal(result > 0, outcome.Good);
            Assert.Equal(result > 0 ? "Entregada" : "Con errores", outcome.Stamp);
        }

        [Fact]
        public void DejarlaParaLaOtraSemana_QuedaAplazada()
        {
            LifeSession session = AtBugMoment();
            var life = new LifePresenter(session);

            life.Choose(3);

            MomentOutcomeView outcome = life.TaskOutcome(Bug)!;
            Assert.False(outcome.Good);
            Assert.Equal("Aplazada", outcome.Stamp);
        }
        /// <summary>El nombre de la imagen de un emoji: sus códigos en hexadecimal sin el FE0F, unidos por "-".</summary>
        private static string IconFile(string icon)
        {
            var codes = new System.Collections.Generic.List<string>();
            for (int i = 0; i < icon.Length; i += char.IsSurrogatePair(icon, i) ? 2 : 1)
            {
                int code = char.ConvertToUtf32(icon, i);
                if (code != 0xFE0F)
                {
                    codes.Add(code.ToString("x"));
                }
            }

            return string.Join("-", codes) + ".png";
        }

        [Fact]
        public void CadaIconoDeRespuestaYDeSello_TieneSuImagen()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!, "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            var used = RepoPacks.Content.Events.SelectMany(e => e.Options).Where(o => !string.IsNullOrEmpty(o.Icon)).Select(o => (o.TextKey, o.Icon!))
                .Concat(MomentSeals.All.Select(s => ("sello." + s, MomentSeals.Icon(s))));
            foreach ((string what, string icon) in used)
            {
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(folder, IconFile(icon))), $"Falta la imagen Resources/Iconos/{IconFile(icon)} del ícono de {what}.");
            }
        }

        [Fact]
        public void LosTitulosCortos_SonCortos()
        {
            var life = new LifePresenter(AtBugMoment());
            var keys = RepoPacks.Content.Events.SelectMany(e => e.Options).Select(o => o.TextKey + ".corta").Distinct();
            foreach (string key in keys)
            {
                string text = life.Text(key);
                if (text != key)
                {
                    Assert.True(text.Length <= 45, $"El título corto {key} tiene {text.Length} letras: \"{text}\".");
                }
            }
        }
    }
}
