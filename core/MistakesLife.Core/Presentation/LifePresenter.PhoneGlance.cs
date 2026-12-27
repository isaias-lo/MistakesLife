using System.Linq;
using MistakesLife.Core.Economy;

namespace MistakesLife.Core.Presentation
{
    public sealed partial class LifePresenter
    {
        /// <summary>El celular visto desde la pantalla principal; null si todavía no tienes celular ni correo.</summary>
        public PhoneGlanceView? PhoneGlance()
        {
            PhoneView phone = Phone();
            if (!phone.HasPhone && !phone.HasMail)
            {
                return null;
            }

            // Solo cuenta lo que alguien te mandó: las novedades de MiTubo o de Vitrina se ven al abrirlo.
            int waiting = phone.UnreadMail;
            int? writer = null;
            if (phone.HasPhone)
            {
                waiting += phone.UnreadChats
                    + phone.Apps.Where(a => a.IsBank || a.AppId == JobCallRules.AppId).Sum(a => a.Unread);
                writer = Chats().FirstOrDefault(c => c.Unread > 0 && !c.LastFromPlayer)?.OtherId;
            }

            return new PhoneGlanceView(phone.HasPhone, waiting, writer);
        }
    }
}
