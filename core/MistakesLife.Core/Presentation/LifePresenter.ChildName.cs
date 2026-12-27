using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Health;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El nombre de la guagua, entre los dos (D8-5c-2). Las reglas están en <see cref="ChildNameRules"/>.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>La hoja para inscribir a la guagua recién nacida, o null si no hay ninguna por inscribir.</summary>
        public ChildNameView? ChildName()
        {
            World world = Session.World;
            Character player = world.Player;
            Character? child = player.IsAlive && Session.Pending == null ? ChildNameRules.Newborn(world, player) : null;
            if (child == null)
            {
                return null;
            }

            var view = new ChildNameView
            {
                ChildId = child.Id,
                Title = T(child.Sex == Sex.Female ? "ui.nombre_hijo.hija" : "ui.nombre_hijo.hijo"),
                Born = Text("ui.nombre_hijo.nace", T("ui.mes." + child.BirthDate.Month)),
                Surnames = child.LastName,
                Suggestions = ChildNameRules.Suggestions(world, Session.Content, player, child),
            };
            Character? partner = ChildNameRules.Partner(world, player, child);
            if (partner != null)
            {
                view.PartnerId = partner.Id;
                view.PartnerName = partner.FirstName;
                view.PartnerProposal = ChildNameRules.PartnerProposal(Session.Content, partner, child);
                view.PartnerQuote = Text("ui.nombre_hijo.propone", view.PartnerProposal);
            }

            return view;
        }

        /// <summary>Lo que dice su pareja de ese nombre.</summary>
        public ChildNameVoteView ChildNameVote(string name)
        {
            World world = Session.World;
            Character child = ChildNameRules.Newborn(world, world.Player) ?? throw new InvalidOperationException("No hay ninguna guagua por inscribir.");
            Character? partner = ChildNameRules.Partner(world, world.Player, child);
            string clean = ChildNameRules.Clean(name);
            if (partner == null || clean.Length == 0)
            {
                return new ChildNameVoteView(true, string.Empty, string.Empty);
            }

            bool own = string.Equals(clean, ChildNameRules.PartnerProposal(Session.Content, partner, child), StringComparison.OrdinalIgnoreCase);
            bool likes = ChildNameRules.PartnerLikes(Session.Content, partner, child, clean);
            string key = own ? "suyo" : likes ? "si" : "no";
            return new ChildNameVoteView(likes, Text("ui.nombre_hijo.voto." + key, clean), Text("ui.nombre_hijo.pasa." + key, partner.FirstName));
        }

        /// <summary>Si ese nombre se puede inscribir (de 1 a 30 letras, sin números ni signos raros).</summary>
        public bool CanRegisterName(string name) => FertilityRules.IsValidName(ChildNameRules.Clean(name));

        /// <summary>Inscriben a la guagua con ese nombre. Devuelve cómo quedó, con las palabras del diario.</summary>
        public string RegisterChildName(int childId, string name) => T(Session.RegisterChildName(childId, name));
    }
}
