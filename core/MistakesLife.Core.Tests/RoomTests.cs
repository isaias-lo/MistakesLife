using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Tu pieza (boceto 5 de las pantallas de tu familia): con quién la compartes.</summary>
    public class RoomTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida chilena que nace con hermanos y con sus papás juntos.</summary>
        private static LifeSession WithSiblings(int siblings)
        {
            for (ulong seed = 1; ; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (SiblingRules.All(session.World, session.World.Player).Count >= siblings
                    && BirthFamilyRules.ParentsTogether(session.World, session.World.Player))
                {
                    return session;
                }
            }
        }

        private static bool Check(World world, string condition, Character? person = null) =>
            Expression.Parse(condition).IsTrue(new EventScope(world, Content, world.Player, null, readOnly: true, person));

        [Fact]
        public void CompartesPieza_ElLenguajeLoSabeYTuHermanoEsQuienDuermeContigo()
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                if (!RoomRules.SharesRoom(world, Content, world.Player))
                {
                    continue;
                }

                Character roommate = RoomRules.SharesRoomWith(world, Content, world.Player)[0];
                Assert.True(SiblingRules.IsSibling(world, world.Player, roommate));
                Assert.True(Check(world, "jugador.comparte_pieza"));
                Assert.True(Check(world, "persona.comparte_pieza_contigo", roommate));
                Assert.False(Check(world, "persona.comparte_pieza_contigo", world.GetCharacter(world.Player.MotherId!.Value)));
                return;
            }

            Assert.Fail("No salió ninguna vida que comparta pieza.");
        }

        [Fact]
        public void HijoUnico_TienePiezaPropia()
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (SiblingRules.All(session.World, session.World.Player).Count == 0)
                {
                    Assert.False(RoomRules.SharesRoom(session.World, Content, session.World.Player));
                    Assert.Null(new LifePresenter(session).FamilyRoom());
                    return;
                }
            }

            Assert.Fail("No salió ninguna vida sin hermanos.");
        }

        [Fact]
        public void TresHermanosEnUnaCasaDeDosDormitorios_DuermenJuntos_YTuPiezaLosNombra()
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                Character player = world.Player;
                Content.HousingTypeDefinition? home = RoomRules.FamilyHome(Content, player);
                var atHome = SiblingRules.All(world, player).Where(s => HouseholdRules.LivingWith(world, player).Any(h => h.Id == s.Id)).ToList();
                if (home == null || home.Bedrooms != 2 || atHome.Count < 2 || !BirthFamilyRules.ParentsTogether(world, player)
                    || HouseholdRules.LivingWith(world, player).Count != atHome.Count + 2)
                {
                    continue;
                }

                // Tus papás en una pieza; tú y tus hermanos, en la otra.
                Assert.Equal(atHome.Select(s => s.Id).OrderBy(i => i), RoomRules.SharesRoomWith(world, Content, player).Select(s => s.Id).OrderBy(i => i));
                SharedRoomView room = new LifePresenter(session).FamilyRoom()!;
                Assert.Equal(atHome.Count, room.Roommates.Count);
                Assert.Contains(atHome[0].FirstName, room.SharedWith);
                Assert.Contains("2 dormitorios", room.Home);
                Assert.DoesNotContain("ui.", room.Home + room.SharedWith + room.OwnRoom);
                Assert.All(room.Actions, a => Assert.Contains(a.PersonId!.Value, atHome.Select(s => s.Id)));
                return;
            }

            Assert.Fail("No salió ninguna vida con dos hermanos en casa de dos dormitorios.");
        }

        [Fact]
        public void YaVivesPorTuCuenta_NoCompartesPiezaConTusHermanos()
        {
            LifeSession session = WithSiblings(1);
            World world = session.World;
            world.Player.SetFlag(HouseholdRules.IndependentFlag);
            Assert.Null(RoomRules.FamilyHome(Content, world.Player));
            Assert.False(RoomRules.SharesRoom(world, Content, world.Player));
        }
    }
}
