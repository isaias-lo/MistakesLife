using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La foto del carrete en Instante (D8-E2d-2, ideas 38, 64 y 65 aprobadas por Isaias el 13-12-2026):
    /// al llegar bien después de quedarte hasta que cierran, decides en la carta si la subes para
    /// todos, solo para tu gente o te la guardas. Si es para todos, tu jefa la ve.
    /// </summary>
    public class NightPhotoTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static bool Check(World world, string condition) =>
            Expression.Parse(condition).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(condition);

        /// <summary>Una persona de 25 años en Chile con celular e Instante; con pega y jefa si se pide.</summary>
        private static LifeSession Adult(bool withBoss)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (25 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Settle(session);
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.instalar_app('app.instante')");
            Run(world, "jugador.dejar_trabajo()");
            if (withBoss)
            {
                Run(world, "jugador.trabajar(sueldo_minimo(), 'dependiente')");
                Settle(session);
                session.Advance(1);
                Settle(session);
            }

            world.Player.Routine = new Routine("libre");
            world.Player.Move(world.Date, "movimiento.prueba", 500000);
            return session;
        }

        private static void Settle(LifeSession session)
        {
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        /// <summary>Vuelve donde un amigo (sin riesgo): llega bien y queda la foto por decidir.</summary>
        private static void NightOut(World world)
        {
            Run(world, "jugador.salir_de_noche('tarde')");
            Run(world, "jugador.volver_de_noche('vuelta.quedarse')");
        }

        private static PendingEvent? WaitForPhoto(LifeSession session)
        {
            for (int i = 0; i < 4; i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == "evento.chile.noche.foto")
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        private static int OptionOf(PendingEvent pending, string key)
        {
            EventDefinition ev = Content.GetEvent(pending.EventId);
            return pending.AvailableOptions.First(i => ev.Options[i].TextKey == key);
        }

        [Fact]
        public void Chile_TieneLaFotoDeLaNoche_EnElBar_YPesaEnUnaEntrevista()
        {
            string id = Content.GetCountry("pais.chile").Night!.Photo!;
            InstantPhotoDefinition photo = Content.InstantPhoto(id)!;

            Assert.Equal("lugar.bar", photo.Place);
            Assert.True(photo.WeighsOnHiring);
            Assert.Equal(InstantPhotoDefinition.Captions, photo.CaptionKeys.Count);
            Assert.Contains("madre", photo.Comments.Keys);
        }

        [Fact]
        public void LlegarBien_DejaLaFotoPorDecidir_YSaleSuCartaConLaFoto3D()
        {
            LifeSession session = Adult(withBoss: false);
            NightOut(session.World);

            Assert.Equal(NightRules.PhotoStep, session.World.Player.NightStep);
            Assert.True(Check(session.World, "jugador.noche_paso == 'foto'"));
            Assert.NotNull(WaitForPhoto(session));

            MomentCardView card = new LifePresenter(session).MomentCard()!;
            Assert.NotNull(card.Photo);
            Assert.Equal("bar", card.Photo!.Scene!.Shape);
            Assert.Equal(3, card.Choices.Count);
            Assert.All(card.Choices, c => Assert.NotEmpty(c.Losses));
            Assert.All(card.Choices, c => Assert.NotEmpty(c.Gains));
        }

        [Fact]
        public void SinInstante_NoHayFoto_YLaNocheTermina()
        {
            LifeSession session = Adult(withBoss: false);
            Run(session.World, "jugador.desinstalar_app('app.instante')");
            NightOut(session.World);

            Assert.Equal(string.Empty, session.World.Player.NightStep);
        }

        [Fact]
        public void SubirlaSoloParaTuGente_QuedaEnInstante_YTuJefaNoLaVe()
        {
            LifeSession session = Adult(withBoss: true);
            World world = session.World;
            Character boss = Work.WorkRules.Boss(world, world.Player)!;
            int respect = RelationshipRules.Feelings(world, boss, world.Player).Respect;
            NightOut(world);
            PendingEvent pending = WaitForPhoto(session)!;

            session.Choose(OptionOf(pending, "opcion.chile.noche.foto.tuyos"));

            InstantPost post = world.Player.Instante!.Posts.Last();
            Assert.Equal("foto.chile.carrete", post.PhotoId);
            Assert.False(post.IsPublic);
            Assert.Equal(string.Empty, world.Player.NightStep);
            Assert.Equal(respect, RelationshipRules.Feelings(world, boss, world.Player).Respect);
            Assert.Empty(InstanteSystem.Footprint(Content, world.Player));
        }

        [Fact]
        public void SubirlaParaTodos_ConJefa_ElLaVe_YTePierdeUnPocoDeRespeto()
        {
            LifeSession session = Adult(withBoss: true);
            World world = session.World;
            Character boss = Work.WorkRules.Boss(world, world.Player)!;
            int respect = RelationshipRules.Feelings(world, boss, world.Player).Respect;
            NightOut(world);
            PendingEvent pending = WaitForPhoto(session)!;

            // Con jefa, la carta avisa que en la pega la van a ver.
            MomentCardView card = new LifePresenter(session).MomentCard()!;
            Assert.Contains(card.Choices, c => c.Losses.Contains(Content.Text("opcion.chile.noche.foto.todos_jefe.ojo", "es")));

            session.Choose(OptionOf(pending, "opcion.chile.noche.foto.todos_jefe"));

            Assert.True(world.Player.Instante!.Posts.Last().IsPublic);
            Assert.Equal(respect - NightRules.BossRespectLoss, RelationshipRules.Feelings(world, boss, world.Player).Respect);
            Assert.Single(InstanteSystem.Footprint(Content, world.Player));

            InstanteView view = new LifePresenter(session).Instante()!;
            InstantPostView shown = view.Posts.First();
            Assert.NotEqual(string.Empty, view.Boss);
            Assert.StartsWith(view.Boss, shown.BossSaw);
            Assert.NotNull(shown.Scene);
        }

        [Fact]
        public void GuardarlaParaTi_NoSubeNada()
        {
            LifeSession session = Adult(withBoss: false);
            NightOut(session.World);
            PendingEvent pending = WaitForPhoto(session)!;
            int before = session.World.Player.Instante?.Posts.Count ?? 0;

            session.Choose(OptionOf(pending, "opcion.chile.noche.foto.guardar"));

            Assert.Equal(before, session.World.Player.Instante?.Posts.Count ?? 0);
            Assert.Equal(string.Empty, session.World.Player.NightStep);
        }

        [Fact]
        public void QuienLeDaMeGusta_Comenta_SegunQuienEsParaTi()
        {
            LifeSession session = Adult(withBoss: false);
            World world = session.World;
            InstantPost post = InstanteSystem.Post(world, world.Player, "foto.chile.carrete", true);
            Character? mother = ChatSystem.PeopleAs(world, world.Player, "madre", InstanteSystem.MinAge).FirstOrDefault();
            Assert.NotNull(mother);
            post.Add(new InstantLike(mother!.Id, world.Date));

            InstantPostView shown = new LifePresenter(session).Instante()!.Posts.First();

            InstantCommentView comment = Assert.Single(shown.Comments);
            Assert.Equal(mother.Id, comment.PersonId);
            Assert.Equal(Content.Text("foto.chile.carrete.comentario.madre", "es"), comment.Text);
        }
    }
}
