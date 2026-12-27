using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// El canal de MiTubo del jugador (paquete Creador de contenido, boceto v3 aprobado por Isaias
    /// el 11-12-2026): su nombre, suscriptores, videos, lo que ha descubierto (cortos, series,
    /// colaborar), las combinaciones que le funcionaron (★) y su racha de meses subiendo. Ver
    /// <see cref="MiTuboStudioRules"/>.
    /// </summary>
    public sealed class MiTuboStudio
    {
        private readonly List<MiTuboOwnVideo> _videos = new List<MiTuboOwnVideo>();

        public MiTuboStudio(string nameKey, GameDate openedOn)
        {
            NameKey = nameKey;
            OpenedOn = openedOn;
        }

        /// <summary>La clave del nombre del canal (se escribe con tu nombre: <c>mitubo.nombre_canal.cocina</c>).</summary>
        public string NameKey { get; }

        /// <summary>Cuándo lo abrió.</summary>
        public GameDate OpenedOn { get; }

        /// <summary>Cuántos suscriptores tiene.</summary>
        public int Subscribers { get; internal set; }

        /// <summary>Sus videos, del más viejo al más nuevo (los programados también).</summary>
        public IReadOnlyList<MiTuboOwnVideo> Videos => _videos;

        /// <summary>Lo que ya descubrió (<see cref="MiTuboStudioRules.FoundShorts"/> y los demás).</summary>
        public HashSet<string> Found { get; } = new HashSet<string>();

        /// <summary>Las combinaciones de categoría y con quién que le funcionaron (★): <c>mitubo.cat.cocina|familia</c>.</summary>
        public HashSet<string> Stars { get; } = new HashSet<string>();

        /// <summary>Cuántos meses seguidos ha subido al menos un video.</summary>
        public int Streak { get; internal set; }

        /// <summary>El último mes (año y mes en un número) en que subió.</summary>
        public int LastUploadMonth { get; internal set; }

        /// <summary>Los minutos que vio la gente sus videos, por mes (los últimos doce cuentan para el programa de socios).</summary>
        public Dictionary<int, int> MonthMinutes { get; } = new Dictionary<int, int>();

        /// <summary>Los desconocidos que bloqueaste (con qué se arma su nombre de usuario): no vuelven a comentar.</summary>
        public HashSet<string> Blocked { get; } = new HashSet<string>();

        /// <summary>El directo en curso o su resumen, o null (parte 4). Ver <see cref="MiTuboLiveRules"/>.</summary>
        public MiTuboLive? Live { get; internal set; }

        /// <summary>Cuántos directos ha hecho.</summary>
        public int Lives { get; internal set; }

        /// <summary>Lo más que ha tenido mirando a la vez en un directo.</summary>
        public int BestLive { get; internal set; }

        /// <summary>La idea que ganó la última encuesta (se gasta al publicar ese video), o null.</summary>
        public string? Asked { get; internal set; }

        /// <summary>Si compró el micrófono: sus videos salen mejor.</summary>
        public bool HasMicrophone { get; internal set; }

        /// <summary>Si mostró su calle en un directo: llegan más pesados a los siguientes.</summary>
        public bool ShowedStreet { get; internal set; }

        internal void Add(MiTuboOwnVideo video) => _videos.Add(video);
    }
}
