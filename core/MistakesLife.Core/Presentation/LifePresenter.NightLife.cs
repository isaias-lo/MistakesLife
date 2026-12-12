using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Health;
using MistakesLife.Core.Night;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La invitación del grupo (D8-E2c-3, como carta al centro desde el 11-12-2026): quién invita, el
    /// grupo con sus caras y el mensaje. Las respuestas son las de <see cref="MomentCard"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        private const string GoOutEffect = "jugador.salir_de_noche(";

        /// <summary>
        /// La invitación del grupo, si el momento pendiente es una (sus opciones salen de noche).
        /// Null si no.
        /// </summary>
        public NightInvitationView? NightInvitation()
        {
            PendingEvent? pending = Session.Pending;
            if (pending == null || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition)
                || !definition!.Options.Any(o => o.Effects.Any(e => e.Contains(GoOutEffect))))
            {
                return null;
            }

            World world = Session.World;
            Character player = world.Player;
            Character? from = EventSystem.PersonOf(world, pending);

            // El grupo: quien invita y hasta tres amigos más.
            var group = new List<Character>();
            if (from != null)
            {
                group.Add(from);
            }

            group.AddRange(Devices.ChatSystem.PeopleAs(world, player, "amigo", minAge: 0)
                .Where(c => c.IsAlive && c.Id != from?.Id).Take(4 - group.Count));
            string names = string.Join(", ", group.Select(c => c.FirstName));
            string groupName = names.Length == 0 ? T("ui.noche.grupo.solo") : Text("ui.noche.grupo.nombre", names);

            int nights = NightRules.NightsInMonth(player, world.Date);
            return new NightInvitationView
            {
                Group = groupName,
                Members = Text("ui.noche.grupo.miembros", group.Count + 1),
                FaceIds = group.Select(c => c.Id).ToList(),
                From = from?.FirstName ?? string.Empty,
                FromId = from?.Id,
                Message = Quoted(WithPerson(T(definition.TextKeyFor(world.TimesHappened(definition, pending.CharacterId, pending.PersonId))), from)),
                MonthNights = nights == 0 ? string.Empty : nights == 1 ? T("ui.noche.este_mes.una") : Text("ui.noche.este_mes", nights),
            };
        }

        /// <summary>
        /// Lo que escribe en el grupo: lo que va entre comillas en el texto del momento ("Diego escribe:
        /// "¿Salimos?""), para que la burbuja no repita el titular. Sin comillas, el texto entero.
        /// </summary>
        private static string Quoted(string text)
        {
            // Cada frase entre comillas, juntas ("Hace mil que no salimos", escribe Diego. "Este viernes").
            string[] said = QuotedText.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value.Trim()).Where(t => t.Length > 0).ToArray();
            return said.Length == 0 ? text : string.Join(" ", said);
        }

        private static readonly Regex QuotedText = new Regex("[\"“«]([^\"”»]+)[\"”»]", RegexOptions.CultureInvariant);
    }
}
