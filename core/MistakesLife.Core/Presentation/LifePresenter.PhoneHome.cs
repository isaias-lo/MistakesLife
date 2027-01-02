using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos años atrás se busca una foto para el fondo antes de usar la de tu casa.</summary>
        public const int WallpaperYearsBack = 3;

        /// <summary>Cuántas caras más van bajo el mensaje del widget de Mensajito.</summary>
        public const int WidgetOtherWriters = 2;

        /// <summary>
        /// El inicio del celular (opción A del 27-12-2026): la foto de tu vida de fondo y los dos
        /// avisos de arriba. Null si no tienes celular (sin celular se ve solo el correo).
        /// </summary>
        public PhoneHomeView? PhoneHome()
        {
            World world = Session.World;
            Character player = world.Player;
            if (player.Phone == null)
            {
                return null;
            }

            PhoneView phone = Phone();
            YearPhotoView? photo = null;
            for (int back = 0; back <= WallpaperYearsBack && photo == null; back++)
            {
                // La foto de tu casa por fuera con el letrero no sirve de fondo: se busca un lugar con gente.
                YearPhotoView? year = YearPhoto(world.Date.Year - back);
                photo = year?.Scene != null ? year : null;
            }

            string where = photo?.Caption ?? T("ui.celular.fondo_casa");
            photo ??= HomeWallpaper();

            List<ChatSummaryView> writers = phone.Apps.Any(a => a.AppId == ChatSystem.AppId)
                ? Chats().Where(c => c.Unread > 0 && !c.LastFromPlayer).ToList()
                : new List<ChatSummaryView>();
            List<MailView> unread = player.Mail == null ? new List<MailView>() : Mail().Where(m => !m.Read).ToList();
            bool welcome = phone.Apps.Any(a => a.AppId == AppStoreRules.AppId && a.IsNew);

            return new PhoneHomeView(
                photo,
                where,
                writers.FirstOrDefault(),
                writers.Skip(1).Take(WidgetOtherWriters).ToList(),
                writers.Count,
                unread.FirstOrDefault(),
                player.Mail?.UnreadCount ?? 0,
                welcome);
        }

        /// <summary>Tu casa por dentro contigo, de hoy: el fondo cuando todavía no hay un momento con lugar.</summary>
        private YearPhotoView HomeWallpaper()
        {
            Character player = Session.World.Player;
            string caption = T("ui.celular.fondo_casa");
            var outing = new OutingView(HomePhotoShape, HomePhotoShape, caption, MemberYearsAgo(player, true, 0), null);
            return new YearPhotoView(outing, caption);
        }
    }
}
