using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Arrendar tu casa, parte 2 de cuando sale mal (D7b-3b-2): el aviso copiado (idea 10), el reajuste con
    /// contraoferta (idea 13) y tu referencia del arrendatario que se fue (idea 8). Ver
    /// <see cref="CopiedListingRules"/>, <see cref="RentAdjustmentRules"/> y <see cref="TenantReviewRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Agrega a la pantalla del arriendo el aviso copiado, la contraoferta y la referencia pendiente.</summary>
        private void DecorateExtras(HomeRentalView view, Character player)
        {
            World world = Session.World;
            HomeRental? rental = player.Home?.Rental;
            view.Copy = CopiedListing(world, player, rental);
            view.Adjust = RentAdjustment(world, player, rental);
            view.Review = TenantReview(world, player);
        }

        private CopiedListingView? CopiedListing(World world, Character player, HomeRental? rental)
        {
            if (rental == null || rental.CopiedRent <= 0 || (rental.CopyReported && !CopiedListingRules.CanReport(player)))
            {
                return null;
            }

            decimal mine = rental.MonthlyRent;
            decimal fake = PayrollCalculator.ToToday(rental.CopiedRent, rental.AdjustedPriceIndex);
            Character? victim = CopiedListingRules.Victim(world, player);
            var view = new CopiedListingView
            {
                Title = T(victim == null ? "ui.arrendar.copia.titulo" : "ui.arrendar.copia.titulo_victima"),
                Stamp = T("ui.arrendar.copia.timbre"),
                FakeLine = T(player.Home!.TypeId) + " · " + T(player.Home.CommuneId),
                FakeBy = T("ui.arrendar.copia.por"),
                MineTitle = T("ui.arrendar.copia.tuyo"),
                Mine = MoneyLabel(mine),
                FakeTitle = T("ui.arrendar.copia.falso"),
                Fake = MoneyLabel(fake),
                FakeShare = mine <= 0 ? 0 : (double)(fake / mine),
                CanTakeDown = CopiedListingRules.IsUp(player),
                TakeDownLabel = T("ui.arrendar.copia.bajar"),
                CanReport = CopiedListingRules.CanReport(player),
                ReportLabel = T("ui.arrendar.copia.denunciar"),
            };

            view.Note = victim != null ? Text("ui.arrendar.copia.nota_victima", victim.FirstName)
                : T("ui.arrendar.copia.nota");
            if (rental.CopyReported)
            {
                view.Note += " " + T("ui.arrendar.copia.nota_bajado");
            }

            if (rental.CopyFiled)
            {
                view.Note += " " + T("ui.arrendar.copia.denunciado");
            }

            if (victim != null)
            {
                view.VictimName = FullName(victim);
                Devices.Chat? chat = player.Chats?.Chats.FirstOrDefault(c => c.OtherId == victim.Id);
                Devices.ChatMessage? message = chat?.Messages.LastOrDefault(m => !m.FromPlayer);
                if (message != null)
                {
                    view.VictimMessage = ChatText(player, victim.Id, message);
                    view.VictimWhen = WhenLabel(world.Date.WeeksSince(message.Date));
                }
            }

            return view;
        }

        private RentAdjustView? RentAdjustment(World world, Character player, HomeRental? rental)
        {
            if (rental == null || !RentAdjustmentRules.IsAsking(player) || HomeRentalRules.Tenant(world, player) is not Character tenant)
            {
                return null;
            }

            decimal from = PayrollCalculator.ToToday(rental.BaseRent, rental.AdjustFromIndex);
            decimal ask = PayrollCalculator.ToToday(rental.BaseRent, rental.AdjustAskIndex);
            string asked = MoneyLabel(ask);
            return new RentAdjustView
            {
                Title = Text("ui.arrendar.reajuste.titulo", MonthLabel(world.Date)),
                From = MoneyLabel(from),
                To = MoneyLabel(rental.MonthlyRent),
                Note = Text("ui.arrendar.reajuste.nota", tenant.FirstName, asked),
                HalfwayLabel = Text("ui.arrendar.reajuste.medio", asked),
                FullLabel = T("ui.arrendar.reajuste.completo"),
            };
        }

        private TenantReviewView? TenantReview(World world, Character player)
        {
            if (TenantReviewRules.Pending(world, player) is not Character tenant)
            {
                return null;
            }

            return new TenantReviewView
            {
                PersonId = tenant.Id,
                Title = Text("ui.arrendar.resena.titulo", tenant.FirstName),
                Note = T("ui.arrendar.resena.nota"),
                Options = new List<HomeRentalOptionView>
                {
                    new HomeRentalOptionView(0, T("ui.arrendar.resena.buena"), T("ui.arrendar.referencia.buena")),
                    new HomeRentalOptionView(1, T("ui.arrendar.resena.tarde"), T("ui.arrendar.referencia.tarde")),
                    new HomeRentalOptionView(2, T("ui.arrendar.resena.mala"), T("ui.arrendar.referencia.mala")),
                },
            };
        }

        /// <summary>Avisas a Mi Techo o Mudate del aviso falso: lo bajan.</summary>
        public HousingAnswerView TakeDownCopiedListing()
        {
            bool done = CopiedListingRules.TakeDown(Session.World, Session.World.Player);
            return done ? new HousingAnswerView(true, T("ui.arrendar.copia.respuesta.bajado"), T("ui.arrendar.copia.respuesta.bajado_nota"))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.copia.respuesta.ya"));
        }

        /// <summary>Pones la denuncia por el aviso copiado: solo queda la marca para el módulo de Justicia.</summary>
        public HousingAnswerView ReportCopiedListing()
        {
            bool done = CopiedListingRules.Report(Session.World, Session.World.Player);
            return done ? new HousingAnswerView(true, T("ui.arrendar.copia.respuesta.denuncia"), T("ui.arrendar.copia.respuesta.denuncia_nota"))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.copia.respuesta.ya"));
        }

        /// <summary>Respondes la contraoferta del reajuste: cedes a la mitad o cobras el reajuste completo.</summary>
        public HousingAnswerView AnswerRentAdjustment(bool meetHalfway)
        {
            bool done = RentAdjustmentRules.Answer(Session.World, Session.World.Player, meetHalfway);
            return !done ? new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.reajuste.respuesta.ya"))
                : meetHalfway ? new HousingAnswerView(true, T("ui.arrendar.reajuste.respuesta.medio"), T("ui.arrendar.reajuste.respuesta.medio_nota"))
                : new HousingAnswerView(true, T("ui.arrendar.reajuste.respuesta.completo"), T("ui.arrendar.reajuste.respuesta.completo_nota"));
        }

        /// <summary>Dejas tu referencia del arrendatario que se fue (0 buena, 1 tarde, 2 mala).</summary>
        public HousingAnswerView ReviewTenant(int review)
        {
            HomeRentalRules.Reference reference = review == 0 ? HomeRentalRules.Reference.Good : review == 1 ? HomeRentalRules.Reference.Late : HomeRentalRules.Reference.Bad;
            bool done = TenantReviewRules.Review(Session.World, Session.World.Player, reference);
            return done ? new HousingAnswerView(true, T("ui.arrendar.resena.respuesta"), T("ui.arrendar.resena.respuesta_nota"))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.resena.respuesta.ya"));
        }
    }
}
