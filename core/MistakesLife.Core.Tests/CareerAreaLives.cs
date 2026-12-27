using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Vidas que empiezan a trabajar en cada área de cada carrera a los 25 años y siguen
    /// hasta los 60, decidiendo solas. Sirven para revisar que los eventos de áreas poco
    /// comunes (por ejemplo, peritajes forenses) se puedan vivir: en vidas al azar casi
    /// nadie llega a ellas.
    /// </summary>
    internal static class CareerAreaLives
    {
        /// <summary>Marcas que piden las áreas especializadas de los paquetes.</summary>
        private static readonly string[] RequirementFlags =
        {
            "certificacion_ciberseguridad", "certificacion_datos", "diplomado_tributacion", "curso_legislacion_laboral", "especialidad_forense",
        };

        /// <summary>Ids de los eventos que aparecieron en alguna de esas vidas.</summary>
        public static HashSet<string> SeenEvents(ContentDatabase content, int livesPerArea, int startAge = 25, int finalAge = 60)
        {
            var seen = new HashSet<string>();
            foreach (CareerDefinition career in content.Careers)
            {
                // Un oficio no se estudia: se entra directo al área.
                CareerLevelDefinition? best = career.Levels.OrderByDescending(l => l.SalaryRelative).FirstOrDefault();
                string workFlag = career.WorkFlag ?? "trabaja_" + career.Id.Substring(career.Id.IndexOf('.') + 1);
                foreach (CareerAreaDefinition area in career.Areas)
                {
                    for (int i = 0; i < livesPerArea; i++)
                    {
                        var session = new LifeSession(content, 500 + (ulong)i);
                        Play(session, startAge);
                        if (!session.World.Player.IsAlive)
                        {
                            continue;
                        }

                        var effects = new List<string>();
                        if (session.World.Player.Studies != null)
                        {
                            effects.Add("jugador.desertar()");
                        }

                        if (best != null)
                        {
                            effects.Add($"estudiar('{best.Id}')");
                            effects.Add("jugador.titularse()");
                        }

                        effects.AddRange(RequirementFlags.Select(f => $"jugador.marcar('{f}')"));
                        effects.Add("jugador.desmarcar('buscando_trabajo')");
                        effects.Add("jugador.marcar('trabajando')");
                        effects.Add($"jugador.marcar('{workFlag}')");
                        effects.Add($"jugador.trabajar_en('{area.Id}')");
                        var scope = new EventScope(session.World, content, session.World.Player, null, readOnly: false);
                        foreach (string effect in effects)
                        {
                            Effect.Parse(effect).Apply(scope);
                        }

                        Play(session, finalAge);
                        seen.UnionWith(session.World.EventHistory.Select(r => r.EventId));
                    }
                }
            }

            return seen;
        }

        /// <summary>
        /// Una vida por carrera que se titula a los 25 con todas las semillas de su carrera
        /// plantadas (por ejemplo, haber roto la confidencialidad de un paciente en la
        /// práctica). Sirve para los eventos que vienen de una semilla que se planta en
        /// cerca del 1 % de las vidas: sin esto, que aparezcan depende de la suerte.
        /// </summary>
        public static HashSet<string> CareerSeedEvents(ContentDatabase content, int startAge = 25, int finalAge = 40)
        {
            var seen = new HashSet<string>();
            ulong lifeSeed = 900;
            foreach (CareerDefinition career in content.Careers.Where(c => !c.IsOccupation))
            {
                var session = new LifeSession(content, lifeSeed++);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                CareerLevelDefinition best = career.Levels.OrderByDescending(l => l.SalaryRelative).First();
                string shortName = career.Id.Substring("carrera.".Length);
                var effects = new List<string>();
                if (session.World.Player.Studies != null)
                {
                    effects.Add("jugador.desertar()");
                }

                effects.Add($"estudiar('{best.Id}')");
                effects.Add("jugador.titularse()");
                effects.Add("jugador.desmarcar('buscando_trabajo')");
                effects.Add("jugador.marcar('trabajando')");
                effects.Add($"jugador.marcar('trabaja_{shortName}')");
                effects.Add($"jugador.trabajar_en('{career.Areas[0].Id}')");
                effects.AddRange(content.SeedTypes
                    .Where(s => s.Id.StartsWith("semilla." + shortName + "."))
                    .Select(s => $"plantar('{s.Id}')"));
                var scope = new EventScope(session.World, content, session.World.Player, null, readOnly: false);
                foreach (string effect in effects)
                {
                    Effect.Parse(effect).Apply(scope);
                }

                Play(session, finalAge);
                seen.UnionWith(session.World.EventHistory.Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de personas que trabajan con la salud muy baja a los 40 años, para los eventos
        /// de dejar el trabajo por salud y volver al recuperarse, que en una vida al azar le
        /// pasan a cerca del 1 %.
        /// </summary>
        public static HashSet<string> SickWorkerEvents(ContentDatabase content, int lives, int startAge = 40, int finalAge = 55)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 700 + (ulong)i);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                var scope = new EventScope(session.World, content, session.World.Player, null, readOnly: false);
                foreach (string effect in new[] { "jugador.desmarcar('buscando_trabajo')", "jugador.marcar('trabajando')", "jugador.trabajar(sueldo_titulo())", "jugador.salud = 30" })
                {
                    Effect.Parse(effect).Apply(scope);
                }

                int before = session.World.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de personas que trabajan por su cuenta (a honorarios) desde los 30, para los
        /// eventos de quien trabaja sin equipo (conocer a alguien del rubro), que en una vida al
        /// azar le pasan a menos del 1 %: casi todos trabajan con jefe y colegas.
        /// </summary>
        public static HashSet<string> FreelanceWorkerEvents(ContentDatabase content, int lives, int startAge = 30, int finalAge = 40)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 750 + (ulong)i);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                var scope = new EventScope(session.World, content, session.World.Player, null, readOnly: false);
                foreach (string effect in new[] { "jugador.desmarcar('buscando_trabajo')", "jugador.marcar('trabajando')", "jugador.marcar('trabaja_honorarios')", "jugador.trabajar(sueldo_titulo(), 'honorarios')" })
                {
                    Effect.Parse(effect).Apply(scope);
                }

                int before = session.World.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de maestros de primera de la construcción con años en el cargo y rindiendo bien, para
        /// el desafío de quedar de capataz: en vidas al azar casi nadie llega a ese cargo de un oficio
        /// y se queda lo bastante, así que salía o no según la suerte de las vidas.
        /// </summary>
        public static HashSet<string> MasterBuilderEvents(ContentDatabase content, int lives, int startAge = 30, int years = 3)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1900 + (ulong)i, "pais.chile");
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                Apply(session, new[]
                {
                    "jugador.dejar_trabajo()", "jugador.desmarcar('buscando_trabajo')", "jugador.marcar('trabajando')",
                    "jugador.trabajar_en('oficio.maestro.area.obra_gruesa')", "jugador.marcar('desafio_maestro_primera')",
                });

                if (session.World.Player.Job?.Position == null)
                {
                    continue;
                }

                // Sube de jornal a maestro de segunda y de primera con los meses y el desempeño que piden los cargos,
                // y se queda años de maestro de primera.
                foreach (string? position in new[] { "oficio.maestro.cargo.maestro_segunda", "oficio.maestro.cargo.maestro_primera", null })
                {
                    for (int month = 0; month < 36; month++)
                    {
                        Economy.CareerLadder.AdvanceMonth(session.World.Player);
                    }

                    if (session.World.Player.Job?.Position == null)
                    {
                        break;
                    }

                    Apply(session, new[] { "jugador.desempeno = 70" });
                    // Con oficio de antes puede entrar ya de maestro de segunda: solo sube si ese cargo
                    // le queda por delante.
                    if (position != null && Expression.Parse($"jugador.puede_ascender_a('{position}')")
                        .IsTrue(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: true)))
                    {
                        Apply(session, new[] { $"jugador.ascender('{position}')" });
                    }
                }

                if (session.World.Player.Job?.Position?.PositionId != "oficio.maestro.cargo.maestro_primera")
                {
                    continue;
                }

                int before = session.World.EventHistory.Count;
                // Mientras siga en la obra (una obra se puede terminar), rinde bien mes a mes.
                for (int week = 0; week < years * GameDate.WeeksPerYear && session.World.Player.IsAlive && session.World.Player.Job?.Position != null; week += 4)
                {
                    Apply(session, new[] { "jugador.desempeno = 70" });
                    PlayUntilWeek(session, session.World.Player.AgeInWeeks(session.World.Date) + 4);
                }

                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de maîtres de restorán con años en el cargo y rindiendo bien, para el desafío de
        /// quedar de administrador: en vidas al azar casi nadie llega a ese cargo y se queda lo
        /// bastante, así que salía o no según la suerte de las vidas (igual que el capataz).
        /// </summary>
        public static HashSet<string> HeadWaiterEvents(ContentDatabase content, int lives, int startAge = 30, int years = 3)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1900 + (ulong)i, "pais.chile");
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                Apply(session, new[]
                {
                    "jugador.dejar_trabajo()", "jugador.desmarcar('buscando_trabajo')", "jugador.marcar('trabajando')",
                    "jugador.trabajar_en('oficio.garzon.area.restoran')", "jugador.marcar('desafio_garzon_jefe_salon')", "jugador.marcar('desafio_garzon_maitre')",
                });

                if (session.World.Player.Job?.Position == null)
                {
                    continue;
                }

                // Sube de ayudante a garzón, jefe de salón y maître con los meses y el desempeño que piden los
                // cargos, y se queda años de maître.
                foreach (string? position in new[] { "oficio.garzon.cargo.garzon", "oficio.garzon.cargo.jefe_salon", "oficio.garzon.cargo.maitre", null })
                {
                    for (int month = 0; month < 36; month++)
                    {
                        Economy.CareerLadder.AdvanceMonth(session.World.Player);
                    }

                    if (session.World.Player.Job?.Position == null)
                    {
                        break;
                    }

                    Apply(session, new[] { "jugador.desempeno = 70" });
                    // Con oficio de antes puede entrar ya más arriba: solo sube si ese cargo
                    // le queda por delante.
                    if (position != null && Expression.Parse($"jugador.puede_ascender_a('{position}')")
                        .IsTrue(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: true)))
                    {
                        Apply(session, new[] { $"jugador.ascender('{position}')" });
                    }
                }

                if (session.World.Player.Job?.Position?.PositionId != "oficio.garzon.cargo.maitre")
                {
                    continue;
                }

                int before = session.World.EventHistory.Count;
                // Mientras siga en el restorán, rinde bien mes a mes.
                for (int week = 0; week < years * GameDate.WeeksPerYear && session.World.Player.IsAlive && session.World.Player.Job?.Position != null; week += 4)
                {
                    Apply(session, new[] { "jugador.desempeno = 70" });
                    PlayUntilWeek(session, session.World.Player.AgeInWeeks(session.World.Date) + 4);
                }

                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de personas que ya ascendieron una vez y andan mal en el trabajo (desempeño
        /// bajo y en la mira de su jefatura) después de ascender, para el evento de bajar de cargo,
        /// que en una vida al azar le pasa a menos del 1 %.
        /// </summary>
        public static HashSet<string> StrugglingWorkerEvents(ContentDatabase content, int lives, int startAge = 30, int finalAge = 42)
        {
            var seen = new HashSet<string>();
            CareerDefinition career = content.Careers.First(c => !c.IsOccupation);
            CareerLevelDefinition best = career.Levels.OrderByDescending(l => l.SalaryRelative).First();
            string shortName = career.Id.Substring("carrera.".Length);
            CareerAreaDefinition area = career.Areas.First();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 800 + (ulong)i);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                var effects = new List<string>();
                if (session.World.Player.Studies != null)
                {
                    effects.Add("jugador.desertar()");
                }

                effects.Add($"estudiar('{best.Id}')");
                effects.Add("jugador.titularse()");
                effects.Add("jugador.desmarcar('buscando_trabajo')");
                effects.Add("jugador.marcar('trabajando')");
                effects.Add($"jugador.marcar('trabaja_{shortName}')");
                effects.Add($"jugador.trabajar_en('{area.Id}')");
                Apply(session, effects);

                // Trabaja bien unos años, hasta que puede ascender; después de ascender, le va mal.
                for (int year = startAge + 1; year < finalAge && session.World.Player.IsAlive && session.World.Player.Job?.Position != null; year++)
                {
                    Apply(session, new[] { "jugador.desempeno = 95" });
                    Play(session, year);
                    var check = new EventScope(session.World, content, session.World.Player, null, readOnly: true);
                    if (session.World.Player.IsAlive && session.World.Player.Job?.Position != null
                        && Expression.Parse("jugador.puede_ascender").Evaluate(check).AsBool("prueba"))
                    {
                        Apply(session, new[] { "jugador.ascender()", "jugador.desempeno = 30", "jugador.marcar('en_la_mira')" });
                        int before = session.World.EventHistory.Count;
                        Play(session, finalAge);
                        seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
                        break;
                    }
                }
            }

            return seen;
        }

        /// <summary>
        /// Vidas que trabajan muy bien y ascienden cada vez que pueden, hasta llegar a lo más
        /// alto de la carrera (en vidas al azar, pocas llegan): para el evento de la cima. Con
        /// <paramref name="careerId"/>, en esa carrera (por defecto, la primera). Si el cargo
        /// siguiente tiene dos caminos, no asciende sola: deja que llegue el momento de elegir
        /// (como "dos caminos" en Software, que pide la barra de tu jefa en 100).
        /// </summary>
        public static HashSet<string> TopOfCareerEvents(ContentDatabase content, int lives, int startAge = 28, int finalAge = 60, string? careerId = null)
        {
            var seen = new HashSet<string>();
            CareerDefinition career = careerId == null ? content.Careers.First(c => !c.IsOccupation) : content.GetCareer(careerId);
            CareerLevelDefinition best = career.Levels.OrderByDescending(l => l.SalaryRelative).First();
            string shortName = career.Id.Substring("carrera.".Length);
            CareerAreaDefinition area = career.Areas.First();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1300 + (ulong)i);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                var effects = new List<string>();
                if (session.World.Player.Studies != null)
                {
                    effects.Add("jugador.desertar()");
                }

                effects.Add($"estudiar('{best.Id}')");
                effects.Add("jugador.titularse()");
                effects.AddRange(RequirementFlags.Select(f => $"jugador.marcar('{f}')"));
                effects.Add("jugador.desmarcar('buscando_trabajo')");
                effects.Add("jugador.marcar('trabajando')");
                effects.Add($"jugador.marcar('trabaja_{shortName}')");
                effects.Add($"jugador.trabajar_en('{area.Id}')");
                Apply(session, effects);

                int before = session.World.EventHistory.Count;
                string? waitedAt = null;
                for (int year = startAge + 1; year < finalAge && session.World.Player.IsAlive; year++)
                {
                    // Con la barra de tu jefa en 100 (D5b), ella misma ofrece el ascenso cuando se puede.
                    // En el año de espera (dos caminos), la barra se mantiene en 100 todo el año, mes a
                    // mes: si solo parte en 100, baja en pocas semanas y el momento de elegir (que puede
                    // llegar cualquier semana del año) casi nunca alcanza a llegar; dependía de la suerte.
                    bool waiting = waitedAt != null && waitedAt == session.World.Player.Job?.Position?.PositionId;
                    int step = waiting ? 4 : GameDate.WeeksPerYear;
                    for (int week = (year - 1) * GameDate.WeeksPerYear + step; week <= year * GameDate.WeeksPerYear && session.World.Player.IsAlive; week += step)
                    {
                        KeepWorking(session, area.Id, shortName);
                        Apply(session, new[] { "jugador.desempeno = 100" });
                        PlayUntilWeek(session, System.Math.Min(week, year * GameDate.WeeksPerYear));
                    }

                    var check = new EventScope(session.World, content, session.World.Player, null, readOnly: true);
                    if (session.World.Player.IsAlive && session.World.Player.Job?.Position != null
                        && Expression.Parse("jugador.puede_ascender").Evaluate(check).AsBool("prueba"))
                    {
                        // Con un solo camino asciende; con dos (jefatura o especialista), espera un
                        // año: parte con la barra en 100 y llega el momento de elegir, si la carrera
                        // lo tiene. Si no llegó, toma el primero.
                        var paths = Economy.CareerLadder.EligiblePromotions(content, session.World.Player.Job!, check);
                        string here = session.World.Player.Job!.Position!.PositionId;
                        if (paths.Count == 1 || waitedAt == here)
                        {
                            Apply(session, new[] { $"jugador.ascender('{paths[0].Id}')" });
                        }
                        else
                        {
                            waitedAt = here;
                        }
                    }

                    if (session.World.Player.IsAlive && Expression.Parse("jugador.en_la_cima").Evaluate(check).AsBool("prueba"))
                    {
                        Play(session, System.Math.Min(finalAge, year + 2));
                        break;
                    }
                }

                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de personas de 30 años con dos hijos chicos que se separan de su pareja,
        /// hasta los 50, para los caminos poco comunes de la pensión de alimentos y el
        /// cuidado personal (el juicio por los niños, el registro de deudores): en una vida
        /// al azar, pocas personas se separan con hijos chicos. En la mitad, los niños se van
        /// a vivir con su otro papá o mamá.
        /// </summary>
        public static HashSet<string> SeparatedParentEvents(ContentDatabase content, int lives, int startAge = 30, int finalAge = 50)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                seen.UnionWith(SeparatedParentEventsFrom(content, 1100 + (ulong)i, startAge, finalAge));
            }

            return seen;
        }

        /// <summary>Una de esas vidas (vacía si no nace en Chile o muere antes).</summary>
        public static HashSet<string> SeparatedParentEventsFrom(ContentDatabase content, ulong lifeSeed, int startAge = 30, int finalAge = 50)
        {
            var session = new LifeSession(content, lifeSeed);
            Play(session, startAge);
            // Si quedó un evento por decidir (por ejemplo, con la pareja), se decide antes de
            // separarse: si no, su opción hablaría de una pareja que ya no está.
            var decider = new AutoDecider(content);
            var chooser = new GameRandom(session.World.Seed).Fork("prueba.separados");
            while (session.World.Player.IsAlive && session.Pending != null)
            {
                session.Choose(decider.Choose(session.World, session.Pending, chooser));
            }

            if (!session.World.Player.IsAlive || session.World.Player.Residence?.CountryId != "pais.chile")
            {
                return new HashSet<string>();
            }

            var effects = new List<string>();
            if (session.World.Player.PartnerId == null)
            {
                effects.Add("jugador.formar_pareja()");
            }

            effects.AddRange(new[] { "jugador.tener_hijo()", "jugador.tener_hijo()", "jugador.terminar_pareja()" });
            if (lifeSeed % 2 == 1)
            {
                // La mitad deja a los niños con su otro papá o mamá: así también hay vidas que pagan la pensión.
                effects.Add("jugador.hijos_con_el_otro()");
            }

            Apply(session, effects);
            int before = session.World.EventHistory.Count;
            Play(session, finalAge);
            return new HashSet<string>(session.World.EventHistory.Skip(before).Select(r => r.EventId));
        }

        /// <summary>
        /// Vidas en Chile cuyos papás tienen ahorros cuando el jugador cumple 40, hasta los
        /// 75, para la posesión efectiva de una herencia: en vidas al azar los papás (que no
        /// llevan sus cuentas) casi nunca dejan dinero.
        /// </summary>
        public static HashSet<string> InheritanceEvents(ContentDatabase content, int lives, int startAge = 40, int finalAge = 75)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1300 + (ulong)i);
                Play(session, startAge);
                Character player = session.World.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                foreach (int? parentId in new[] { player.MotherId, player.FatherId })
                {
                    if (parentId.HasValue && session.World.TryGetCharacter(parentId.Value, out Character? parent) && parent.IsAlive)
                    {
                        parent.Money = 20000000;
                    }
                }

                int before = session.World.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(session.World.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de 12 años con celular que quieren bajar Instante sin la edad (Vitrina parte 2): el
        /// momento de crear la cuenta mintiendo solo lo abre el botón de Vitrina, que el simulador no aprieta.
        /// </summary>
        public static HashSet<string> VitrinaLieEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3300 + (ulong)i, "pais.chile");
                Play(session, 12);
                Character player = session.World.Player;
                if (!player.IsAlive || session.Pending != null)
                {
                    continue;
                }

                if (player.Phone == null)
                {
                    Devices.PhoneRules.GivePhone(session.World, content, player);
                }

                Content.AppDefinition instante = content.App("app.instante")!;
                if (!Devices.AppStoreRules.CanLie(session.World, session.Content, player, instante) || !session.AskToLieForApp(instante.Id))
                {
                    continue;
                }

                seen.Add(session.Pending!.EventId);
            }

            return seen;
        }

        /// <summary>
        /// Vitrina parte 3: lo que solo pasa cuando el jugador toca un botón de Vitrina (el simulador no
        /// lo hace). Un niño de 13 con mamá estricta pide permiso para Instante; alguien de 16 borra
        /// Instante y vive el mes sin ella; y alguien con pareja borra Flechazo y vive el año.
        /// </summary>
        public static HashSet<string> VitrinaLifeEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            int asked = 0;
            for (ulong seed = 3400; seed < 3480 && asked < lives; seed++)
            {
                var session = new LifeSession(content, seed, "pais.chile");
                Character? parent = Devices.AppStoreRules.Guardian(session.World, session.World.Player);
                if (parent == null || parent.Personality.Conscientiousness < Devices.AppStoreRules.StrictParent)
                {
                    continue;
                }

                Play(session, 13);
                Character kid = session.World.Player;
                if (!kid.IsAlive || session.Pending != null)
                {
                    continue;
                }

                if (kid.Phone == null)
                {
                    Devices.PhoneRules.GivePhone(session.World, content, kid);
                }

                Content.AppDefinition instante = content.App("app.instante")!;
                if (Devices.AppStoreRules.NeedsPermission(session.World, content, kid, instante) && session.AskParentForApp(instante.Id))
                {
                    seen.Add(session.Pending!.EventId);
                    asked++;
                }
            }

            // Sigue probando vidas hasta ver a la pareja notar que borró Flechazo: si la vida a los 28 queda
            // con un momento pendiente o la pareja se va ese año, no se ve (pasaba al sumar momentos nuevos).
            int played = 0;
            for (int i = 0; i < lives * 6 && (played < lives || !seen.Contains("evento.vitrina.borraste_flechazo")); i++)
            {
                var session = new LifeSession(content, 3500 + (ulong)i, "pais.chile");
                Play(session, 28);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || session.Pending != null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(scope);
                }

                if (!Expression.Parse("jugador.pareja != nada").IsTrue(scope))
                {
                    Effect.Parse("jugador.formar_pareja()").Apply(scope);
                }

                Effect.Parse("jugador.instalar_app('app.instante')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.flechazo')").Apply(scope);
                session.UninstallApp("app.instante");
                session.UninstallApp("app.flechazo");
                played++;
                int before = world.EventHistory.Count;
                // La pareja lo nota con 80 % al año: se juega año a año, hasta 3 años, hasta que salga
                // (con un solo año, 2 vidas fallaban 1 de cada 25 veces según cómo cayera el azar).
                for (int age = 29; age <= 31; age++)
                {
                    PlayUntilWeek(session, age * GameDate.WeeksPerYear);
                    if (world.EventHistory.Skip(before).Any(r => r.EventId == "evento.vitrina.borraste_flechazo"))
                    {
                        break;
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            // Parte 3b: la app falsa del banco (sale con su probabilidad de cada año; aquí se fuerza), poner la
            // clave y la denuncia de la semana siguiente; y los permisos al abrir Instante por primera vez.
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3520 + (ulong)i, "pais.chile");
                Play(session, 28);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || session.Pending != null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(scope);
                }

                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
                }

                player.Phone!.Uninstall(Devices.AppStoreRules.BankAppId);
                player.SetFlag(Devices.AppStoreRules.FakeAskedPrefix + "app.banco_falso");
                int before = world.EventHistory.Count;
                if (session.DownloadFakeApp("app.banco_falso"))
                {
                    seen.Add(session.Pending!.EventId);
                    session.Choose(0);
                }

                Effect.Parse("jugador.instalar_app('app.instante')").Apply(scope);
                if (session.AskAppPermissions("app.instante"))
                {
                    seen.Add(session.Pending!.EventId);
                    session.Choose(0);
                }

                PlayUntilWeek(session, 29 * GameDate.WeeksPerYear);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de 30 años en Chile y Argentina que dejan listo su testamento (idea 18: el simulador no lo hace), para
        /// los momentos de firmarlo en la notaría o escribanía y de puño y letra.
        /// </summary>
        public static HashSet<string> WillEvents(ContentDatabase content, int lives, int startAge = 30)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                string country = i % 3 == 0 ? "pais.chile" : "pais.argentina";
                var session = new LifeSession(content, 3100 + (ulong)i, country);
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                Economy.WillCandidate? candidate = Economy.WillRules.Candidates(world, content, player).FirstOrDefault();
                Content.WillDefinition? rules = Economy.WillRules.Rules(content, player);
                if (!player.IsAlive || candidate == null || rules == null || rules.Forms.Count == 0)
                {
                    continue;
                }

                // En Argentina, una de cada dos lo escribe de puño y letra.
                string form = rules.Forms[(i / 3) % rules.Forms.Count].Id;
                player.Money += Economy.WillRules.CostToday(world, content, player, form);
                if (!Economy.WillRules.Prepare(world, content, player, form, candidate.PersonId, candidate.Foundation, null))
                {
                    continue;
                }

                int before = world.EventHistory.Count;
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 3);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Si perdió el trabajo (por ejemplo, la empresa quebró), entra a otra empresa de su
        /// carrera en el mismo cargo que tenía, como pasa con la experiencia. Si no, la vida
        /// dejaba de subir y llegar a lo más alto de la carrera dependía de la suerte.
        /// </summary>
        private static void KeepWorking(LifeSession session, string firstAreaId, string shortName)
        {
            if (session.World.Player.Job?.Position != null)
            {
                return;
            }

            string areaId = session.World.Player.LastPosition?.AreaId ?? firstAreaId;
            Apply(session, new[]
            {
                "jugador.desmarcar('buscando_trabajo')", "jugador.marcar('trabajando')",
                $"jugador.marcar('trabaja_{shortName}')", $"jugador.trabajar_en('{areaId}')",
            });
        }

        private static void Apply(LifeSession session, IEnumerable<string> effects)
        {
            var scope = new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false);
            foreach (string effect in effects)
            {
                Effect.Parse(effect).Apply(scope);
            }
        }

        /// <summary>
        /// Vidas que viven con un amigo (rediseño R6d): a los 26 arriendan un departamento y le
        /// proponen a una amistad vivir juntos, con o sin permiso del dueño, para los caminos que
        /// salen de compartir el arriendo (que no le alcance, el préstamo, que el dueño se entere).
        /// En una vida al azar casi nadie lo pide.
        /// </summary>
        public static HashSet<string> RoommateEvents(ContentDatabase content, int lives, int startAge = 26, int finalAge = 40)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 900 + (ulong)i);
                Play(session, startAge);
                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                World world = session.World;
                var scope = new EventScope(world, content, world.Player, null, readOnly: false);
                var friendsBefore = RelationshipRules.WithBond(world, world.Player, RelationshipBond.Friend).Select(c => c.Id).ToList();
                foreach (string effect in new[] { "jugador.dejar_de_compartir()", "jugador.marcar('vive_independiente')", "jugador.arrendar('vivienda.departamento')", "jugador.conocer('amistad')" })
                {
                    Effect.Parse(effect).Apply(scope);
                }

                int friend = RelationshipRules.WithBond(world, world.Player, RelationshipBond.Friend).Select(c => c.Id).Except(friendsBefore).First();
                int before = world.EventHistory.Count;
                if (session.Request("evento.futuro.vivir_juntos", friend))
                {
                    // La mitad con permiso del dueño y la otra mitad sin.
                    session.Choose(session.Pending!.AvailableOptions[i % 2]);
                }

                Play(session, finalAge);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas donde la amistad se enfría (poco cariño con el mejor amigo), para que el
        /// amigo se aleje: en una vida al azar casi nunca pasa, porque las amistades se cuidan solas.
        /// Devuelve los eventos que pasaron después.
        /// </summary>
        public static HashSet<string> FriendDriftEvents(ContentDatabase content, int lives, int startAge = 14, int finalAge = 18)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1300 + (ulong)i);
                Play(session, startAge);
                World world = session.World;
                var scope = new EventScope(world, content, world.Player, null, readOnly: false);
                if (!world.Player.IsAlive || !Expression.Parse("jugador.amigo != nada").IsTrue(scope))
                {
                    continue;
                }

                // "jugador.amigo" es el amigo más cercano: se enfrían todas, una por una. Y cada mes,
                // porque el horario (la plaza con los amigos) vuelve a subir el cariño: si se enfriaban
                // una sola vez, que el amigo se alejara dependía de la suerte.
                int before = world.EventHistory.Count;
                for (int week = startAge * GameDate.WeeksPerYear; week < finalAge * GameDate.WeeksPerYear && world.Player.IsAlive; week += 4)
                {
                    int friends = RelationshipRules.WithBond(world, world.Player, RelationshipBond.Friend).Count();
                    for (int f = 0; f < friends; f++)
                    {
                        Effect.Parse("jugador.amigo.carino -= 100").Apply(new EventScope(world, content, world.Player, null, readOnly: false));
                    }

                    PlayUntilWeek(session, week + 4);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas donde la pareja acumula rencor (y le queda poco cariño), para que se vaya: en
        /// una vida al azar le pasa a menos del 1 %, y en las pruebas dependía de la suerte.
        /// Devuelve los eventos que pasaron después.
        /// </summary>
        public static HashSet<string> PartnerLeavesEvents(ContentDatabase content, int lives, int startAge = 35, int finalAge = 38)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1400 + (ulong)i);
                Play(session, startAge);
                World world = session.World;
                var scope = new EventScope(world, content, world.Player, null, readOnly: false);
                if (!world.Player.IsAlive || !Expression.Parse("jugador.pareja != nada").IsTrue(scope))
                {
                    continue;
                }

                Effect.Parse("jugador.pareja.rencor += 60").Apply(scope);
                Effect.Parse("jugador.pareja.carino -= 60").Apply(scope);
                int before = world.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas que le piden plata prestada a la mamá (una acción de Tu gente, que el simulador
        /// no hace), para que despierte la semilla de devolverla. Devuelve los eventos que pasaron después.
        /// </summary>
        public static HashSet<string> BorrowedMoneyEvents(ContentDatabase content, int lives, int startAge = 30, int finalAge = 34)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1500 + (ulong)i);
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || !player.MotherId.HasValue || !world.TryGetCharacter(player.MotherId.Value, out Character? mother) || !mother.IsAlive)
                {
                    continue;
                }

                mother.WorkStatus = WorkStatus.Retired;
                Relationship theirs = RelationshipRules.Edit(world, mother, player);
                theirs.Affection = 80;
                theirs.Trust = 70;
                // Una tarde libre para pedirla.
                player.Routine?.Set(6, RoutineBlock.Afternoon, null);
                player.FreeTime = null;
                if (!ActionRules.Available(world, content, player, "gente").Any(o => o.Definition.Id == "accion.pedir_plata" && o.Person?.Id == mother.Id)
                    || !ActionRules.CanAfford(world, content, player, content.Action("accion.pedir_plata")!))
                {
                    continue;
                }

                // La mitad gasta la plata altiro, para no tener cómo devolverla.
                ActionRules.Do(world, content, player, "accion.pedir_plata", mother.Id);
                if (i % 2 == 1)
                {
                    player.Money = 0;
                }

                int before = world.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Lo que pasa en vidas de Chile que trabajan con contrato y a las que les dan una licencia
        /// médica que les rechazan (D8-2a): en una vida al azar, la licencia sale de una enfermedad
        /// grave después de los 50 y el rechazo le pasa a pocas, así que casi nunca se ve el reclamo.
        /// </summary>
        public static HashSet<string> RejectedSickLeaveEvents(ContentDatabase content, int lives, int startAge = 35, int finalAge = 36)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1700 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive)
                {
                    continue;
                }

                player.Job ??= new Economy.Job(Economy.JobKind.Employee, 600000, 1) { MonthsInJob = 12 };
                player.Job.MonthsInJob = System.Math.Max(player.Job.MonthsInJob, 12);
                player.FreeTime = null;
                Health.SickLeave? leave = Health.SickLeaveRules.Give(world, content, player, "diagnostico.cancer", 45);
                if (leave == null || leave.Status != Health.SickLeaveStatus.Pending)
                {
                    continue;
                }

                leave.Status = Health.SickLeaveStatus.Rejected;
                leave.DecidedDate = world.Date;
                int before = world.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Los momentos de la pensión de invalidez (D8-3a): en una vida al azar nacen de una licencia
        /// por algo grave que deja secuela, y eso le pasa a muy pocas. Acá cada vida de Chile con
        /// contrato parte en un paso distinto del trámite: la propuesta de su médico, la citación de la
        /// comisión, el rechazo y qué hacer con la pega (con invalidez parcial y con total).
        /// </summary>
        public static HashSet<string> DisabilityEvents(ContentDatabase content, int lives, int startAge = 40)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2600 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Pension.HasValue)
                {
                    continue;
                }

                player.Job ??= new Economy.Job(Economy.JobKind.Employee, 600000, 1) { MonthsInJob = 12 };
                player.FreeTime = null;
                var disability = new Health.Disability(world.Date, "diagnostico.cancer", "secuela.fatiga_cronica", Health.DisabilityStatus.Proposed);
                switch (i % 5)
                {
                    case 0:
                        disability.Step = Health.DisabilityRules.ProposalStep;
                        break;
                    case 1:
                        disability.Status = Health.DisabilityStatus.Applied;
                        disability.Applied = world.Date;
                        break;
                    case 2:
                        disability.Status = Health.DisabilityStatus.Rejected;
                        disability.Decided = world.Date;
                        disability.Step = Health.DisabilityRules.RejectionStep;
                        break;
                    default:
                        disability.Status = Health.DisabilityStatus.Approved;
                        disability.Degree = i % 5 == 3 ? Health.DisabilityDegree.Partial : Health.DisabilityDegree.Total;
                        disability.Decided = world.Date;
                        disability.Pension = 300000;
                        disability.Payer = Health.DisabilityRules.InsuredPayer;
                        disability.Step = Health.DisabilityRules.JobStep;
                        break;
                }

                player.Disability = disability;
                int before = world.EventHistory.Count;
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 10);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            // La caída en la casa (D8-3b parte 3) pasa unas 0,3 veces al año con la secuela: en 10
            // semanas dependía de la suerte (y de cuántos momentos más tenía esa vida). Se siguen
            // vidas con la pensión aprobada, hasta dos años cada una, hasta que pase.
            for (int i = 0; i < 20 && !seen.Contains(HomeFallEvent); i++)
            {
                var session = new LifeSession(content, 2700 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Pension.HasValue)
                {
                    continue;
                }

                player.Disability = new Health.Disability(world.Date, "diagnostico.cancer", "secuela.movilidad_reducida", Health.DisabilityStatus.Approved)
                {
                    Degree = Health.DisabilityDegree.Total,
                    Decided = world.Date,
                    Pension = 300000,
                    Payer = Health.DisabilityRules.InsuredPayer,
                    Step = Health.DisabilityRules.JobStep,
                };
                int before = world.EventHistory.Count;
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + (2 * GameDate.WeeksPerYear));
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        private const string HomeFallEvent = "evento.chile.invalidez.caida_casa";

        /// <summary>
        /// Vidas de 25 años con Flechazo que hacen match, conversan e invitan a una cita en cada
        /// lugar (café, bar y parque), para los momentos de la primera cita: el simulador no usa la app.
        /// </summary>
        public static HashSet<string> FlechazoDateEvents(ContentDatabase content, int lives, int startAge = 25)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2100 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(scope);
                }

                Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
                Effect.Parse("jugador.instalar_app('" + Devices.FlechazoRules.AppId + "')").Apply(scope);
                for (int place = 0; place < Devices.FlechazoRules.DatePlaces.Length; place++)
                {
                    for (int week = 0; week < 12; week++)
                    {
                        PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 1);
                        if (!player.IsAlive || player.Flechazo == null)
                        {
                            break;
                        }

                        if (Invite(session, player, place))
                        {
                            int before = world.EventHistory.Count;
                            PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 3);
                            seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
                            break;
                        }
                    }
                }
            }

            return seen;
        }

        /// <summary>Da me gusta, conversa con quien conteste y la invita a ese lugar, con cariño para que diga que sí. True si invitó.</summary>
        private static bool Invite(LifeSession session, Character player, int place)
        {
            Devices.FlechazoAccount account = player.Flechazo!;
            for (int i = 0; i < account.Profiles.Count; i++)
            {
                if (account.Profiles[i].State == Devices.FlechazoProfileState.New)
                {
                    session.LikeFlechazo(i);
                }
            }

            for (int m = 0; m < account.Matches.Count; m++)
            {
                Devices.FlechazoMatch match = account.Matches[m];
                if (match.Stage == Devices.FlechazoMatchStage.New)
                {
                    session.WriteFlechazo(m);
                }

                while (match.PendingInterest != null)
                {
                    session.ReplyFlechazo(m, 0);
                }

                if (Devices.FlechazoRules.CanInvite(player, match))
                {
                    RelationshipRules.Edit(session.World, session.World.GetCharacter(match.PersonId), player).Affection = 90;
                    session.InviteFlechazo(m, place);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Vidas con celular a las que una empresa del portal llama por un aviso (D15-3e): el
        /// simulador no postula en Vacante ni Laburo, así que la llamada no sale en vidas al azar.
        /// Se juegan 12 semanas: el celular suena en una semana con momento al azar (una de cada
        /// cinco), y con 6 semanas dependía de la suerte de cada vida.
        /// </summary>
        public static HashSet<string> JobCallEvents(ContentDatabase content, int lives, int startAge = 25, int weeks = 12)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1900 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.marcar('" + Economy.JobSearchRules.SearchingFlag + "')").Apply(scope);
                IReadOnlyList<Economy.JobPosting> postings = Economy.JobPortalRules.Postings(world, content, player.Residence.CountryId);
                if (postings.Count == 0)
                {
                    continue;
                }

                Economy.JobPosting posting = postings[i % postings.Count];
                // Una búsqueda nueva, por si ya tenía una entrevista u oferta pendiente.
                var search = new Economy.JobSearch(posting.Target);
                player.JobSearch = search;
                search.MethodId = "busqueda.forma.portales";
                int week = world.Date.TotalWeeks;
                search.PortalApplications.Add(new Economy.JobApplication(posting.Id, posting.CompanyNameId, posting.Target, posting.PositionId, posting.Salary, week, week, Economy.JobApplicationOutcome.Call));
                Economy.JobPortalRules.DeliverAnswers(world, content, player);

                int before = world.EventHistory.Count;
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + weeks);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// D15-3f: lo que pasa en vidas que, después de una llamada que salió bien, tienen una cita en
        /// la oficina: en una empresa chica (la oferta en persona) o grande (la carta oferta por
        /// correo). Según la vida, piden más ahí mismo o por correo, o eligen como siempre. Si no
        /// quedan, las citan de nuevo (hasta tres veces), para que se vean todos los momentos.
        /// </summary>
        public static HashSet<string> JobMeetingEvents(ContentDatabase content, int lives, int startAge = 27)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2100 + (ulong)i, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.marcar('" + Economy.JobSearchRules.SearchingFlag + "')").Apply(scope);
                bool small = i % 2 == 0;
                bool askMore = i % 4 < 2;
                var decider = new AutoDecider(content);
                var chooser = new GameRandom(world.Seed).Fork("prueba.entrevista");
                int before = world.EventHistory.Count;
                int journal = world.Journal.Count;
                for (int attempt = 0; attempt < 3 && player.IsAlive && !world.Journal.Skip(journal).Any(e => e.TextKey == Economy.JobSearchRules.HiredJournal); attempt++)
                {
                    Cite(world, content, player, small ? "empresa.tamano.micro" : "empresa.tamano.grande", chooser);
                    int until = world.Date.TotalWeeks + 4;
                    while (player.IsAlive && (world.Date.TotalWeeks < until || session.Pending != null)
                        && (player.JobSearch?.Stage ?? Economy.JobSearchStage.Searching) != Economy.JobSearchStage.Searching)
                    {
                        PendingEvent? pending = session.Pending;
                        if (pending == null)
                        {
                            session.Advance(1);
                            continue;
                        }

                        EventDefinition definition = content.GetEvent(pending.EventId);
                        string? wanted = pending.EventId == Economy.JobMeetingRules.MeetingEventId ? Economy.JobMeetingRules.GoOptionKey
                            : askMore && pending.EventId == Economy.JobMeetingRules.OfferInPersonEventId ? "opcion.busqueda.oferta_en_persona.negociar"
                            : askMore && pending.EventId == Economy.JobMeetingRules.LetterEventId ? "opcion.busqueda.carta_oferta.pedir_mas"
                            : null;
                        int option = wanted == null ? -1 : pending.AvailableOptions.FirstOrDefault(o => definition.Options[o].TextKey == wanted, -1);
                        session.Choose(option >= 0 ? option : decider.Choose(world, pending, chooser));
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>Lo deja citado a una entrevista en la oficina esta semana, por un aviso de una carrera con título.</summary>
        private static void Cite(World world, ContentDatabase content, Character player, string sizeId, GameRandom random)
        {
            IReadOnlyList<Economy.JobPosting> postings = Economy.JobPortalRules.Postings(world, content, player.Residence!.CountryId);
            Economy.JobPosting posting = postings.First(p => p.Target != Economy.JobSearch.AnyJob && !content.GetCareer(content.GetCareerArea(p.Target).CareerId).IsOccupation);
            var search = new Economy.JobSearch(posting.Target)
            {
                MethodId = "busqueda.forma.portales",
                Stage = Economy.JobSearchStage.Interview,
                CompanyNameId = posting.CompanyNameId,
                PositionId = posting.PositionId,
                PostingSalary = posting.Salary,
            };
            Character interviewer = Work.WorkRules.NewInterviewer(world, content, player, random);
            search.Meeting = new Economy.JobMeeting(interviewer.Id, world.Date.TotalWeeks, 2, 10 * 60, sizeId);
            player.JobSearch = search;
        }

        /// <summary>
        /// Lo que pasa en vidas que conocen a alguien interesante que manda en su área (D4b2) y le
        /// piden que las recomiende para un ascenso: dos acciones que el simulador no hace.
        /// </summary>
        public static HashSet<string> RecommendedPromotionEvents(ContentDatabase content, int lives, int startAge = 30, int finalAge = 32)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 1700 + (ulong)i);
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                Character? manager = InterestingPeopleRules.Shown(world, content, player)
                    .FirstOrDefault(p => InterestingPeopleRules.ManagesYourArea(content, player, p));
                if (!player.IsAlive || manager == null)
                {
                    continue;
                }

                Relationship theirs = RelationshipRules.Edit(world, manager, player);
                theirs.Affection = 80;
                theirs.Trust = 70;
                // Tardes libres para acercarse y pedirlo.
                player.Routine?.Set(5, RoutineBlock.Afternoon, null);
                player.Routine?.Set(6, RoutineBlock.Afternoon, null);
                player.FreeTime = null;
                // Si no le alcanza la plata para acercarse (o no tiene la opción), esa vida no sirve.
                ActionOption? approach = ActionRules.Available(world, content, player, "gente").FirstOrDefault(o => o.Definition.Id == "accion.acercarte" && o.Person?.Id == manager.Id);
                if (approach == null || !ActionRules.CanAfford(world, content, player, approach.Definition))
                {
                    continue;
                }

                ActionRules.Do(world, content, player, "accion.acercarte", manager.Id);
                // Con años en el cargo y rindiendo bien, para que pueda ascender.
                for (int month = 0; month < 36; month++)
                {
                    Economy.CareerLadder.AdvanceMonth(player);
                }

                Effect.Parse("jugador.desempeno = 90").Apply(new EventScope(world, content, player, null, readOnly: false));
                // Otro mes: vuelve a tener sus tardes libres (acercarse ya gastó una). Si igual no le alcanzan, esa vida no sirve.
                player.FreeTime = null;
                ActionOption? ask = ActionRules.Available(world, content, player, "gente").FirstOrDefault(o => o.Definition.Id == "accion.recomendacion_ascenso" && o.Person?.Id == manager.Id);
                if (ask == null || !ActionRules.CanAfford(world, content, player, ask.Definition))
                {
                    continue;
                }

                ActionRules.Do(world, content, player, "accion.recomendacion_ascenso", manager.Id);
                int before = world.EventHistory.Count;
                Play(session, finalAge);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Los eventos del banco en Argentina (D7b-1d-1). Las vidas al azar nacen en Chile, así que
        /// acá se juegan vidas en Argentina hasta los 20, sin cuenta: una pide abrirla desde Tu dinero
        /// y a la otra le llega un laburo en blanco, donde el jefe le pide el CBU.
        /// </summary>
        public static HashSet<string> ArgentinaBankEvents(ContentDatabase content, int lives, int startAge = 20)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2300 + (ulong)i, "pais.argentina");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null || player.Account != null)
                {
                    continue;
                }

                int before = world.EventHistory.Count;
                if (i % 2 == 0)
                {
                    session.Request("evento.argentina.banco.abrir_cuenta");
                }
                else
                {
                    player.Job = new Economy.Job(Economy.JobKind.Employee, 800000m, 1);
                }

                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 4);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Los accidentes del trabajo de Argentina (D8-2d). Las vidas al azar nacen en Chile, así que
        /// acá se juegan vidas en Argentina hasta los 25, entran a un laburo en blanco con su equipo
        /// y les pasa el accidente en el laburo o el in itinere (StartNow revisa sus condiciones).
        /// </summary>
        public static HashSet<string> ArgentinaAccidentEvents(ContentDatabase content, int lives, int startAge = 25)
        {
            var seen = new HashSet<string>();
            string[] accidents = { "evento.argentina.accidente.trabajo", "evento.argentina.accidente.in_itinere" };
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2400 + (ulong)i, "pais.argentina");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null || Health.SickLeaveRules.OnLeave(player, world.Date))
                {
                    continue;
                }

                player.Job = new Economy.Job(Economy.JobKind.Employee, 800000m, 1);
                player.SetFlag(Economy.JobSearchRules.WorkingFlag);
                // Unas semanas para que se arme su equipo (el accidente en el laburo es con su jefa).
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 3);
                int before = world.EventHistory.Count;
                if (player.IsAlive && session.Pending == null && session.Events.StartNow(world, accidents[i % 2]))
                {
                    PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Jóvenes en Argentina con un laburo en relación de dependencia (paso 1b): el fin de contrato de
        /// los jóvenes quedó solo en Argentina (falta su período de prueba), y las vidas al azar nacen en
        /// Chile. Se juega desde los 19 hasta que salga o se cumplan 3 años.
        /// </summary>
        public static HashSet<string> ArgentinaYoungContractEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives && !seen.Contains("evento.fin_contrato_joven"); i++)
            {
                var session = new LifeSession(content, 2600 + (ulong)i, "pais.argentina");
                Play(session, 19);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                player.Job = new Economy.Job(Economy.JobKind.Employee, 800000m, 1);
                player.SetFlag(Economy.JobSearchRules.WorkingFlag);
                int before = world.EventHistory.Count;
                PlayUntilWeek(session, 22 * GameDate.WeeksPerYear);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// La familia que cambia en la infancia (familias F2): un hermano menor, la separación de
        /// los papás, sus parejas nuevas, un medio hermano y quedarse sin papás. Las vidas al azar
        /// nacen en Chile y casi nunca se quedan sin papás siendo menores, así que acá se juegan
        /// niños hasta los 8 en ese país y les pasa cada momento en orden (StartNow revisa sus
        /// condiciones); a un tercio se le mueren los dos papás.
        /// </summary>
        public static HashSet<string> ChildhoodFamilyEvents(ContentDatabase content, string country, int lives, int startAge = 8)
        {
            var seen = new HashSet<string>();
            string prefix = "evento." + country.Substring("pais.".Length) + ".familia.";
            string[] steps = { "nuevo_hermano", "separacion_papas", "pension_fijada", "pension_no_llego", "pareja_mama", "pareja_papa", "hermanastros", "hermano_papa" };
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2500 + (ulong)i, country);
                Play(session, startAge);
                World world = session.World;
                if (!world.Player.IsAlive || session.Pending != null)
                {
                    continue;
                }

                int before = world.EventHistory.Count;
                foreach (string step in steps)
                {
                    if (world.Player.IsAlive && session.Pending == null && session.Events.StartNow(world, prefix + step))
                    {
                        PlayUntilWeek(session, world.Player.AgeInWeeks(world.Date) + 1);
                    }
                }

                if (i % 3 == 0 && world.Player.IsAlive && session.Pending == null)
                {
                    foreach (int? id in new[] { world.Player.MotherId, world.Player.FatherId })
                    {
                        if (id.HasValue && world.TryGetCharacter(id.Value, out Character? parent) && parent.IsAlive)
                        {
                            int? partnerBefore = parent.PartnerId;
                            parent.Die(world.Date);
                            GriefRules.Register(world, world.Player, parent, world.Date, partnerBefore);
                        }
                    }

                    if (session.Events.StartNow(world, prefix + "sin_papas"))
                    {
                        PlayUntilWeek(session, world.Player.AgeInWeeks(world.Date) + 1);
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// La visita a una propiedad en Argentina (D7b-1d-2), con y sin pareja. Las vidas al azar nacen
        /// en Chile, así que acá se juegan vidas en Argentina hasta los 30 y piden una visita en Mudate.
        /// </summary>
        public static HashSet<string> ArgentinaHomeVisitEvents(ContentDatabase content, int lives, int startAge = 30)
        {
            var seen = new HashSet<string>();
            // Se siguen más vidas si con esas todavía no salió la visita sola y la con pareja (cuántas
            // llegan sin pareja a los 19 cambia con el azar de cada contenido nuevo).
            for (int i = 0; i < lives * 3 && (i < lives || !seen.Contains("evento.argentina.casa.visita") || !seen.Contains("evento.argentina.casa.visita.con_pareja")); i++)
            {
                var session = new LifeSession(content, 2400 + (ulong)i, "pais.argentina");
                // La mitad va más joven, cuando casi nadie tiene pareja todavía.
                Play(session, i % 2 == 0 ? startAge : 19);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(scope);
                }

                Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                player.Routine = new Life.Routine("libre");
                Economy.SaleListing? listing = Economy.PurchaseRules.Listings(world, content, player, "comuna.la_matanza").FirstOrDefault();
                if (listing == null || !Economy.HomeVisitRules.CanSchedule(world, content, player))
                {
                    continue;
                }

                int before = world.EventHistory.Count;
                session.ScheduleHomeVisit(listing.Id);
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 3);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas en Argentina que ya eligieron una propiedad y le piden el crédito UVA a los bancos
        /// (D7b-1d-3): con trabajo en blanco, sueldo y ahorros, para ver el momento de la preaprobación.
        /// </summary>
        public static HashSet<string> ArgentinaMortgageEvents(ContentDatabase content, int lives, int startAge = 30)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 2500 + (ulong)i, "pais.argentina");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null || player.Delinquent || player.Debts.Any(d => d.MonthsLate > 0))
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.argentina.patria')").Apply(scope);
                }

                player.Account!.CreditScore = 700;
                player.Routine = new Life.Routine("libre");
                Economy.SaleListing? listing = Economy.PurchaseRules.Listings(world, content, player, "comuna.la_matanza").FirstOrDefault();
                if (listing == null)
                {
                    continue;
                }

                player.HomePurchase = new Economy.HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, player.Id, world.Date)
                {
                    Stage = Economy.HomePurchaseStage.Chosen,
                };
                // Con la inflación de cada vida los precios cambian: la plata y el sueldo van según el precio.
                decimal price = Economy.MortgageRules.CashPrice(world, content, player);
                player.Money = price;
                decimal net = price / 10;
                player.Job = new Economy.Job(Economy.JobKind.Employee, net, 1) { MonthsInJob = 24 };
                player.LastPayslip = new Economy.Payslip(world.Date, Economy.JobKind.Employee, net, new List<Economy.PayslipLine>(), net);
                int before = world.EventHistory.Count;
                session.RequestMortgage(0.25, 20);
                PlayUntilWeek(session, player.AgeInWeeks(world.Date) + 4);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas de Chile de 30 años con una casa propia y un dividendo que no les alcanza (D7b-3d): no pagan, les
        /// llama cobranza, el banco demanda, llega el receptor, sale el aviso y se remata. Eligen siempre no pagar
        /// (la última opción) para ver los cuatro momentos.
        /// </summary>
        public static HashSet<string> ForeclosureEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3900 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                ListingRules.MoveTo(world, content, player, "comuna.maipu");
                var purchase = new HomePurchase("remate.vidas", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
                player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
                player.SetFlag(HousingRules.LivesOnOwnFlag);
                double priceIndex = world.EconomyOf("pais.chile")?.PriceIndex ?? 1;
                player.AddDebt(new Debt("deuda.chile.hipotecario", 50000000000m, 240, priceIndex) { AnnualRate = 0.045 });
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (3 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && !world.EventHistory.Skip(before).Any(r => r.EventId == "evento.chile.remate.videollamada"))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        bool foreclosure = pending.EventId.StartsWith("evento.chile.remate.", StringComparison.Ordinal);
                        session.Choose(foreclosure ? pending.AvailableOptions[pending.AvailableOptions.Count - 1] : pending.AvailableOptions[0]);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// La subasta en Argentina (D7b-3d-4): vidas con casa propia y un crédito UVA que no pueden pagar, para la
        /// carta documento, el oficial de justicia, el edicto y la subasta.
        /// </summary>
        public static HashSet<string> ArgentinaForeclosureEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3920 + (ulong)i, "pais.argentina");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.argentina")
                {
                    continue;
                }

                ListingRules.MoveTo(world, content, player, "comuna.caballito");
                var purchase = new HomePurchase("remate.vidas_argentina", "comuna.caballito", PurchaseRules.Listings(world, content, player, "comuna.caballito")[0].TypeId, 80000, 0, 0, 0, world.Date);
                player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
                player.SetFlag(HousingRules.LivesOnOwnFlag);
                double priceIndex = world.EconomyOf("pais.argentina")?.PriceIndex ?? 1;
                player.AddDebt(new Debt("deuda.argentina.hipotecario_uva", 50000000000m, 240, priceIndex) { AnnualRate = 0.067 });
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (4 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && !world.EventHistory.Skip(before).Any(r => r.EventId == "evento.argentina.remate.subasta"))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        bool foreclosure = pending.EventId.StartsWith("evento.argentina.remate.", StringComparison.Ordinal);
                        session.Choose(foreclosure ? pending.AvailableOptions[pending.AvailableOptions.Count - 1] : pending.AvailableOptions[0]);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Remate parte 3 (D7b-3d-3): vidas con casa propia que atrasan el dividendo y le piden la plata
        /// a alguien de su gente que les tiene cariño y confianza. Meses después esa persona les pide
        /// que se la devuelvan (evento.devolver_prestamo_casa), que solo nace de ese botón.
        /// </summary>
        public static HashSet<string> HomeLoanEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3950 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                ListingRules.MoveTo(world, content, player, "comuna.maipu");
                var purchase = new HomePurchase("prestamo.vidas", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
                player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
                player.SetFlag(HousingRules.LivesOnOwnFlag);
                double priceIndex = world.EconomyOf("pais.chile")?.PriceIndex ?? 1;
                player.AddDebt(new Debt("deuda.chile.hipotecario", 60000000m, 240, priceIndex) { AnnualRate = 0.045 });
                player.Job = null;
                player.Money = 0;
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (4 * GameDate.WeeksPerYear);
                bool asked = false;
                while (player.IsAlive && world.Date.TotalWeeks < target && !world.EventHistory.Skip(before).Any(r => r.EventId == "evento.devolver_prestamo_casa"))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        bool foreclosure = pending.EventId.StartsWith("evento.chile.remate.", StringComparison.Ordinal);
                        session.Choose(foreclosure ? pending.AvailableOptions[pending.AvailableOptions.Count - 1] : pending.AvailableOptions[0]);
                        continue;
                    }

                    if (!asked && HomeForeclosureRules.ToCatchUp(content, player) > 0)
                    {
                        foreach (Character person in HomeLoanRules.Candidates(world, content, player))
                        {
                            Relationship feelings = RelationshipRules.Edit(world, person, player);
                            feelings.Affection = 90;
                            feelings.Trust = 90;
                            if (HomeLoanRules.WouldAnswer(world, content, player, person) == HomeLoanRules.Answer.Lent
                                && HomeLoanRules.Ask(world, content, player, person) == HomeLoanRules.Answer.Lent)
                            {
                                asked = true;
                                break;
                            }
                        }
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// La noche (D8-E2a): vidas en Chile con auto propio (la marca que pondrá el módulo de autos)
        /// que vuelven manejando después del carrete, para el momento del choque. El simulador no
        /// tiene autos, así que en vidas al azar no sale.
        /// </summary>
        public static HashSet<string> NightCarEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3700 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (25 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                Effect.Parse("jugador.marcar('tiene_auto')").Apply(new EventScope(world, content, player, null, readOnly: false));
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (8 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && !world.EventHistory.Skip(before).Any(r => r.EventId == "evento.chile.noche.choque"))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[0]);
                        continue;
                    }

                    if (!Night.NightRules.IsDue(player) && !Health.SickLeaveRules.OnLeave(player, world.Date))
                    {
                        Night.NightRules.ComeHome(world, content, player, "vuelta.auto");
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// D8-E2d-3b: vidas con pega e Instante a las que les abren una cuenta falsa con sus fotos y no
        /// hacen nada, para el rumor en la pega (en vidas al azar casi todas tienen clave en el celular o
        /// no tienen Instante, y la cadena no despierta).
        /// </summary>
        /// <summary>
        /// Vidas que cada semana vuelven a estar sin condón con alguien nuevo (D8-5a), para los contagios: en vidas al
        /// azar solo se arriesgan una vez por pareja y la sífilis sale en menos de 1 de cada 300 vidas.
        /// </summary>
        /// <summary>
        /// Parejas de 34 años que llevan un año buscando con dificultad y van a la médica (D8-5b): en vidas al azar
        /// solo 1 de cada 100 llega a los exámenes, así que cada hallazgo y el intento que no resulta casi no salen.
        /// </summary>
        public static HashSet<string> FertilityTreatmentEvents(ContentDatabase content, int lives)
        {
            string[] wanted = new[] { "normal", "ovulos", "semen", "los_dos", "sin_causa" }.Select(f => "evento.chile.fertilidad.resultado." + f)
                .Concat(new[] { "evento.chile.fertilidad.examenes", "evento.chile.fertilidad.intento_negativo" }).ToArray();
            var seen = new HashSet<string>();
            for (int i = 0; i < lives && !wanted.All(seen.Contains); i++)
            {
                var session = new LifeSession(content, 4000 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (34 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.PartnerId.HasValue)
                {
                    Effect.Parse("jugador.terminar_pareja()").Apply(scope);
                }

                Effect.Parse(player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')").Apply(scope);
                CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
                player.HealthPlanId = null;
                player.Money += 30_000_000;
                Health.FertilityRules.StartTrying(world, content, player);
                // La mitad de las vidas con dificultad, para que salgan todos los hallazgos; y van a la médica.
                if (i % 5 != 0)
                {
                    player.SetFlag(Health.FertilityRules.HardFlag);
                }
                else
                {
                    player.ClearFlag(Health.FertilityRules.HardFlag);
                }

                player.SetFlag("fertilidad.consultar");
                player.SetFlag(Health.FertilityRules.WarnedFlag);
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (2 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && player.Pregnancy == null)
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        // Ante los caminos, la clínica (para llegar al intento); en lo demás, la primera.
                        EventDefinition shown = content.GetEvent(pending.EventId);
                        int choice = pending.AvailableOptions.FirstOrDefault(o => shown.Options[o].TextKey.EndsWith(".particular", StringComparison.Ordinal) || shown.Options[o].TextKey.EndsWith(".otra_vez", StringComparison.Ordinal), pending.AvailableOptions[0]);
                        session.Choose(choice);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId).Where(wanted.Contains));
            }

            return seen;
        }

        /// <summary>
        /// Parejas a las que les piden matrimonio en cada lugar, con quien quiere mucho, a medias y poco (JD2a):
        /// en vidas al azar casi nadie se lo pide a quien le va a decir que no.
        /// </summary>
        public static HashSet<string> ProposalEvents(ContentDatabase content)
        {
            var seen = new HashSet<string>();
            foreach (int feeling in new[] { 95, 65, 25 })
            {
                foreach (int place in new[] { 0, 1, 2 })
                {
                    var session = new LifeSession(content, 5, "pais.chile");
                    session.TimeMachine.Enabled = false;
                    World world = session.World;
                    new Simulation.WeekCycle().AdvanceWeeks(world, 30 * GameDate.WeeksPerYear);
                    Character player = world.Player;
                    player.Money = 1_000_000_000;
                    Character partner = FamilyFactory.CreateStranger(world, content, player);
                    CoupleRules.StartDating(world, player, partner);
                    CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
                    Relationship feels = RelationshipRules.Feelings(world, partner, player);
                    feels.Affection = feeling;
                    feels.Trust = feeling;
                    feels.Resentment = 0;
                    int before = world.EventHistory.Count;
                    session.Request("evento.pareja.pedir_matrimonio", partner.Id);
                    session.Choose(place); // dónde
                    session.Choose(0); // sin anillo
                    session.Choose(0); // a solas
                    session.Choose(0); // lo que haces con la respuesta
                    seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
                }
            }

            return seen;
        }

        /// <summary>
        /// Parejas del mismo sexo de 32 años que buscan un hijo (D8-5b-2): dos mamás eligen quién lo lleva y van
        /// a la clínica con donante; dos papás se enteran de que en Chile solo pueden adoptar.
        /// </summary>
        public static HashSet<string> SameSexFertilityEvents(ContentDatabase content, int lives)
        {
            string[] wanted = { "evento.chile.fertilidad.dos_mamas", "evento.chile.fertilidad.donante", "evento.chile.fertilidad.dos_papas" };
            var seen = new HashSet<string>();
            for (int i = 0; i < lives && !wanted.All(seen.Contains); i++)
            {
                var session = new LifeSession(content, 5000 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (32 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date));
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                if (player.PartnerId.HasValue)
                {
                    Effect.Parse("jugador.terminar_pareja()").Apply(scope);
                }

                Effect.Parse(player.Sex == Sex.Female ? "jugador.formar_pareja('femenino')" : "jugador.formar_pareja('masculino')").Apply(scope);
                CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
                player.HealthPlanId = null;
                player.Money += 30_000_000;
                Health.FertilityRules.StartTrying(world, content, player);
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + GameDate.WeeksPerYear;
                while (player.IsAlive && world.Date.TotalWeeks < target && player.FertilityTreatment == null && player.HasFlag(Health.FertilityRules.TryingFlag))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[0]);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId).Where(wanted.Contains));
            }

            return seen;
        }

        public static HashSet<string> InfectionEvents(ContentDatabase content, int lives)
        {
            string[] wanted = { "evento.chile.enfermedad.clamidia", "evento.chile.enfermedad.gonorrea", "evento.chile.enfermedad.sifilis" };
            var seen = new HashSet<string>();
            for (int i = 0; i < lives && !wanted.All(seen.Contains); i++)
            {
                var session = new LifeSession(content, 3900 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                Character player = world.Player;
                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (50 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && !wanted.All(seen.Contains))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[0]);
                        continue;
                    }

                    player.LastUnprotected = world.Date;
                    session.Advance(1);
                    seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId).Where(wanted.Contains));
                }
            }

            return seen;
        }

        public static HashSet<string> LeakedPhotoEvents(ContentDatabase content, int lives)
        {
            const string Seed = "semilla.chile.noche.fotos_filtradas";
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3800 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (25 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                foreach (string effect in new[]
                {
                    "jugador.dar_celular()", "jugador.instalar_app('app.instante')", "jugador.trabajar(sueldo_minimo(), 'dependiente')",
                    "plantar('" + Seed + "')", "semilla('" + Seed + "').fuerza = 100",
                })
                {
                    Effect.Parse(effect).Apply(new EventScope(world, content, player, null, readOnly: false));
                }

                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (2 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target && !world.EventHistory.Skip(before).Any(r => r.EventId == "evento.chile.noche.rumor_pega"))
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        // Ante la cuenta falsa no hace nada (así corre el rumor); en lo demás, la primera.
                        EventDefinition shown = content.GetEvent(pending.EventId);
                        int choice = pending.EventId == "evento.chile.noche.fotos_filtradas"
                            ? pending.AvailableOptions.FirstOrDefault(o => shown.Options[o].TextKey.EndsWith(".nada", StringComparison.Ordinal))
                            : pending.AvailableOptions[0];
                        session.Choose(choice);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Mercado 4b: vidas en Chile con acciones que deciden ir en persona a la junta de
        /// accionistas (el simulador no usa Mercado), para el momento en el salón del hotel.
        /// </summary>
        public static HashSet<string> StockMeetingEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3500 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                Devices.PhoneRules.CreateMail(world, player);
                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
                }

                player.Money = 3000000m;
                Economy.StockMarketRules.Ensure(world, content, "pais.chile");
                Content.StockMarketDefinition definition = content.GetCountry("pais.chile").Economy!.StockMarket!;
                string share = definition.Instruments.Where(d => d.IsShare).OrderBy(d => d.Id).ElementAt(i % 5).Id;
                Economy.StockMarketRules.Buy(world, content, player, share, 100);

                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (2 * GameDate.WeeksPerYear);
                while (player.IsAlive && world.Date.TotalWeeks < target)
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[i % pending.AvailableOptions.Count]);
                        continue;
                    }

                    // Apenas llega la citación, decide ir en persona.
                    if (Economy.StockMeetingRules.Pending(world, player, share) is Economy.StockMeeting meeting && !meeting.InPerson)
                    {
                        Economy.StockMeetingRules.GoInPerson(world, content, player, share, true);
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Mercado 4c: vidas en Chile que trabajan en el cargo más alto de contabilidad en una empresa
        /// de la bolsa cuando su gerente general se va: el directorio las llama a la entrevista.
        /// </summary>
        public static HashSet<string> GeneralManagerEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3600 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (42 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                Economy.StockMarket market = Economy.StockMarketRules.Ensure(world, content, "pais.chile")!;
                Content.StockMarketDefinition definition = content.GetCountry("pais.chile").Economy!.StockMarket!;
                Content.StockInstrumentDefinition instrument = definition.Instruments.Where(d => d.IsShare && d.Careers.Contains("carrera.contabilidad")).OrderBy(d => d.Id).ElementAt(i % 5);
                Economy.StockQuote quote = market.Quote(instrument.Id)!;
                CareerAreaDefinition area = content.GetCareer("carrera.contabilidad").Areas[0];
                Economy.Job job = Economy.CareerLadder.Place(player, Economy.JobKind.Employee, 3000000m, world.EconomyOf("pais.chile")!.PriceIndex, area, area.BoardPosition!.Previous!);
                job.CompanyId = quote.CompanyId;
                job.MonthsInPosition = 36;
                job.Performance = 80;
                player.Job = job;
                player.WorkStatus = WorkStatus.Working;

                // El gerente general se va: el directorio abre la búsqueda.
                Character manager = Economy.StockMarketRules.ManagerFor(world, content, world.CompanyById(quote.CompanyId)!)!;
                manager.Job = null;
                Economy.StockMarketRules.EnsureManagers(world, content, market, definition);

                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + 8;
                while (player.IsAlive && world.Date.TotalWeeks < target)
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[i % pending.AvailableOptions.Count]);
                        continue;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Mercado 3d: vidas en Chile que trabajan en una empresa de la bolsa (con algunas acciones
        /// suyas) y a la que cada trimestre le pasa algo: malos resultados, que traen el rumor de
        /// recorte y después la lista (despido o te salvaste), y buenos resultados, que traen el bono.
        /// Cada vida elige otra opción del rumor. El simulador no sabe dónde cae una empresa de la
        /// bolsa, así que estos momentos casi no salen al azar.
        /// </summary>
        public static HashSet<string> StockEmployerEvents(ContentDatabase content, int lives, int years = 3)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3400 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile")
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                Economy.StockMarket market = Economy.StockMarketRules.Ensure(world, content, "pais.chile")!;
                Content.StockMarketDefinition definition = content.GetCountry("pais.chile").Economy!.StockMarket!;
                Economy.StockQuote quote = market.Quotes.Values.Where(q => q.CompanyId.HasValue && definition.Instrument(q.InstrumentId)!.IsShare).OrderBy(q => q.InstrumentId).ElementAt(i % 5);
                player.Job = new Economy.Job(Economy.JobKind.Employee, 1500000m, 1) { MonthsInJob = 24, CompanyId = quote.CompanyId };
                player.LastPayslip = new Economy.Payslip(world.Date, Economy.JobKind.Employee, 1500000m, new List<Economy.PayslipLine>(), 1500000m);
                Effect.Parse("jugador.marcar('trabajando')").Apply(scope);
                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
                }

                player.Money = 3000000m;
                Economy.StockMarketRules.Buy(world, content, player, quote.InstrumentId, 100);

                int before = world.EventHistory.Count;
                int target = world.Date.TotalWeeks + (years * GameDate.WeeksPerYear);
                int week = 0;
                while (player.IsAlive && world.Date.TotalWeeks < target)
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[i % pending.AvailableOptions.Count]);
                        continue;
                    }

                    // Cada trimestre la empresa informa algo la semana siguiente: malos resultados y
                    // buenos, uno y uno. Si ya no trabaja ahí, se le da la pega de nuevo.
                    if (week % 13 == 0)
                    {
                        if (player.Job?.CompanyId != quote.CompanyId)
                        {
                            player.Job = new Economy.Job(Economy.JobKind.Employee, 1500000m, 1) { MonthsInJob = 24, CompanyId = quote.CompanyId };
                            Effect.Parse("jugador.marcar('trabajando')").Apply(new EventScope(world, content, player, null, readOnly: false));
                        }

                        bool bad = (week / 13) % 2 == 0;
                        market.AddUpcoming(new Economy.StockUpcomingEvent(world.Date, 1, quote.InstrumentId, bad ? "bolsa.hecho.resultados_malos" : "bolsa.hecho.resultados_buenos", bad ? -0.05 : 0.05));
                    }

                    week++;
                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Mercado 3c-1: vidas en Chile que tienen algo en la bolsa cuando el país entra en recesión,
        /// para el momento del desplome (el simulador no compra acciones, así que no sale al azar).
        /// Cada vida elige otra opción del momento: aguantar, vender o comprar más.
        /// </summary>
        public static HashSet<string> StockCrashEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3300 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                Economy.CountryEconomy? economy = world.EconomyOf("pais.chile");
                if (!player.IsAlive || player.Residence?.CountryId != "pais.chile" || economy == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                player.Job = new Economy.Job(Economy.JobKind.Employee, 1500000m, 1) { MonthsInJob = 24 };
                player.LastPayslip = new Economy.Payslip(world.Date, Economy.JobKind.Employee, 1500000m, new List<Economy.PayslipLine>(), 1500000m);
                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
                }

                player.Money = 5000000m;
                Economy.StockMarketRules.Ensure(world, content, "pais.chile");
                if (Economy.StockMarketRules.Buy(world, content, player, "fondo.chile.acciones_chile", 100) != Economy.StockMarketRules.Refusal.None)
                {
                    continue;
                }

                // Una semana de bolsa con la economía como está, y después entra en recesión (o en crisis,
                // si ya estaba en recesión): el primer día la bolsa se desploma.
                int before = world.EventHistory.Count;
                bool entered = false;
                int target = world.Date.TotalWeeks + 6;
                while (player.IsAlive && world.Date.TotalWeeks < target)
                {
                    if (session.Pending is PendingEvent pending)
                    {
                        session.Choose(pending.AvailableOptions[i % pending.AvailableOptions.Count]);
                        continue;
                    }

                    if (!entered && world.StockMarketOf("pais.chile")?.PhaseId != null)
                    {
                        economy.PhaseId = economy.PhaseId == "economia.ciclo.recesion" ? "economia.ciclo.crisis" : "economia.ciclo.recesion";
                        entered = true;
                    }

                    session.Advance(1);
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas en Chile a los 30 con una casa usada de Maipú elegida y el crédito aceptado, que
        /// siguen los papeles hasta el INSCRITO (D7b-2a). Una de cada tres parte desde la visita y le pregunta a un vecino; otra
        /// pide el certificado de dominio (D7b-2a-4). En la promesa piden que les devuelvan la garantía si el banco
        /// no presta (para ver cuando los dueños dicen que no) y después contestan lo primero. Así salen
        /// la promesa, la cláusula rechazada, la tasación baja, los títulos con problemas y la firma, que en vidas
        /// al azar son raros (pocas compran casa y los problemas salen 1 de cada 5 u 8 veces).
        /// </summary>
        public static HashSet<string> ChileHomePaperworkEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3100 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
                player.Chats ??= new Devices.ChatInbox(world.Journal.Count);
                if (player.Account == null)
                {
                    Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
                }

                player.Account!.CreditScore = 700;
                player.Money = 60000000m;
                player.Job = new Economy.Job(Economy.JobKind.Employee, 3000000m, 1) { MonthsInJob = 24 };
                player.LastPayslip = new Economy.Payslip(world.Date, Economy.JobKind.Employee, 3000000m, new List<Economy.PayslipLine>(), 3000000m);
                player.Routine = new Life.Routine("libre");
                Economy.SaleListing? listing = Economy.PurchaseRules.Listings(world, content, player, "comuna.maipu")
                    .FirstOrDefault(l => Economy.HousingRules.FormOf(content, player, l.TypeId) == "vivienda.casa");
                if (listing == null)
                {
                    continue;
                }

                var agent = new Character(world.NextCharacterId(), "Rodrigo", "Corredor", Sex.Male, player.BirthDate.AddWeeks(-10 * GameDate.WeeksPerYear),
                    new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
                world.AddCharacter(agent);
                agent.SetFlag(Economy.HomeVisitRules.AgentFlag(player, listing.CommuneId));
                // Una de cada tres vidas parte desde la visita y vuelve a preguntarle a un vecino (D7b-2a-4), con
                // cada cosa que la casa puede esconder; otra de cada tres pide el certificado de dominio, y la
                // mitad de esas se topa con un falso dueño.
                bool neighbor = i % 3 == 0;
                bool deed = i % 3 == 1;
                string?[] secrets = { null, Economy.HomeVisitRules.Damp, Economy.HomeVisitRules.Noise, Economy.HomeVisitRules.CommonFeesDebt };
                player.HomePurchase = new Economy.HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, agent.Id, world.Date)
                {
                    Stage = neighbor ? Economy.HomePurchaseStage.VisitScheduled : Economy.HomePurchaseStage.Chosen,
                    Secret = neighbor ? secrets[(i / 3) % secrets.Length] : null,
                    DownShare = 0.2,
                    Years = 25,
                };
                int before = world.EventHistory.Count;
                bool accepted = false;
                bool askedClause = false;
                for (int week = 0; week < 50 && player.HomePurchase != null && player.HomePurchase.Stage != Economy.HomePurchaseStage.Registered && player.IsAlive; week++)
                {
                    if (!accepted && player.HomePurchase.Stage == Economy.HomePurchaseStage.Chosen)
                    {
                        player.HomePurchase.DownShare = 0.2;
                        player.HomePurchase.Years = 25;
                        player.HomePurchase.Requests.Add(new Economy.MortgageRequest("banco.chile.nacional", world.Date) { Result = Economy.MortgageRules.Approved, Seen = true });
                        Economy.MortgageRules.Accept(world, content, player, "banco.chile.nacional");
                        accepted = true;
                        if (deed && player.HomePurchase.Paperwork != null)
                        {
                            player.HomePurchase.Paperwork.FakeSeller = i % 6 == 4;
                        }
                    }

                    session.Advance(1);
                    while (session.Pending is PendingEvent pending)
                    {
                        int choice = pending.AvailableOptions[0];
                        string? wanted = null;
                        if (pending.EventId.StartsWith("evento.chile.casa.visita", StringComparison.Ordinal))
                        {
                            wanted = pending.EventId.EndsWith("con_pareja", StringComparison.Ordinal)
                                ? "opcion.chile.casa.visita.con_pareja.preguntar_vecino" : "opcion.chile.casa.visita.preguntar_vecino";
                        }
                        else if (pending.EventId.StartsWith("evento.chile.casa.vecino.", StringComparison.Ordinal))
                        {
                            wanted = pending.EventId.EndsWith(".nada", StringComparison.Ordinal) ? "opcion.chile.casa.vecino.quedarsela" : "opcion.chile.casa.vecino.quedarsela_igual";
                        }
                        else if (pending.EventId == "evento.chile.casa.promesa" && deed)
                        {
                            wanted = "opcion.chile.casa.promesa.revisar_dominio";
                        }
                        else if (pending.EventId == "evento.chile.casa.promesa" && !askedClause)
                        {
                            wanted = "opcion.chile.casa.promesa.devolucion";
                            askedClause = true;
                        }

                        EventDefinition definition = content.GetEvent(pending.EventId);
                        foreach (int index in pending.AvailableOptions)
                        {
                            if (wanted != null && definition.Options[index].TextKey == wanted)
                            {
                                choice = index;
                            }
                        }

                        session.Choose(choice);
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Vidas en Argentina a los 30 con una propiedad elegida (la mitad en La Matanza y la mitad en Caballito)
        /// y el crédito UVA del Banco de la Patria aceptado, que siguen los papeles hasta la escritura y las
        /// llaves (D7b-2b): la reserva, la tasación baja, la inhibición del vendedor y la firma en la escribanía.
        /// </summary>
        public static HashSet<string> ArgentinaHomePaperworkEvents(ContentDatabase content, int lives)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3300 + (ulong)i, "pais.argentina");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                while (session.Pending is PendingEvent old)
                {
                    session.Choose(old.AvailableOptions[0]);
                }

                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    continue;
                }

                var scope = new EventScope(world, content, player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mi_techo')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mercado')").Apply(scope);
                Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
                player.Chats ??= new Devices.ChatInbox(world.Journal.Count);
                if (player.Account == null || player.Account.BankId != "banco.argentina.patria")
                {
                    player.Account = null;
                    Effect.Parse("jugador.abrir_cuenta('banco.argentina.patria')").Apply(scope);
                }

                player.Account!.CreditScore = 700;
                player.Routine = new Life.Routine("libre");
                string commune = i % 2 == 0 ? "comuna.la_matanza" : "comuna.caballito";
                Economy.SaleListing? listing = Economy.PurchaseRules.Listings(world, content, player, commune).FirstOrDefault();
                if (listing == null)
                {
                    continue;
                }

                var agent = new Character(world.NextCharacterId(), "Martín", "Inmobiliaria", Sex.Male, player.BirthDate.AddWeeks(-10 * GameDate.WeeksPerYear),
                    new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
                world.AddCharacter(agent);
                agent.SetFlag(Economy.HomeVisitRules.AgentFlag(player, listing.CommuneId));
                // Como en Chile: una de cada tres vuelve a preguntarle a un vecino (D7b-2b-2) y otra pide el informe de
                // dominio antes de la reserva; la mitad de esas se topa con un falso dueño.
                bool neighbor = i % 3 == 0;
                bool deed = i % 3 == 1;
                string?[] secrets = { null, Economy.HomeVisitRules.Damp, Economy.HomeVisitRules.Noise };
                player.HomePurchase = new Economy.HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor, agent.Id, world.Date)
                {
                    Stage = neighbor ? Economy.HomePurchaseStage.VisitScheduled : Economy.HomePurchaseStage.Chosen,
                    Secret = neighbor ? secrets[(i / 3) % secrets.Length] : null,
                    DownShare = 0.25,
                    Years = 20,
                };
                // Con la inflación de cada vida los precios cambian: la plata y el sueldo van según el precio.
                decimal price = Economy.MortgageRules.CashPrice(world, content, player);
                player.Money = price;
                decimal net = price / 10;
                player.Job = new Economy.Job(Economy.JobKind.Employee, net, 1) { MonthsInJob = 24 };
                player.LastPayslip = new Economy.Payslip(world.Date, Economy.JobKind.Employee, net, new List<Economy.PayslipLine>(), net);
                int before = world.EventHistory.Count;
                bool accepted = false;
                for (int week = 0; week < 50 && player.Home == null && player.HomePurchase != null && player.IsAlive; week++)
                {
                    if (!accepted && player.HomePurchase.Stage == Economy.HomePurchaseStage.Chosen)
                    {
                        player.HomePurchase.DownShare = 0.25;
                        player.HomePurchase.Years = 20;
                        player.HomePurchase.Requests.Add(new Economy.MortgageRequest("banco.argentina.patria", world.Date) { Result = Economy.MortgageRules.Approved, Seen = true });
                        Economy.MortgageRules.Accept(world, content, player, "banco.argentina.patria");
                        accepted = true;
                        if (deed && player.HomePurchase.Paperwork != null)
                        {
                            player.HomePurchase.Paperwork.FakeSeller = i % 6 == 4;
                        }
                    }

                    // Una de cada seis vidas se topa con el vendedor inhibido sin depender de la suerte (sale 1 de cada 10):
                    // cuando el escribano está por terminar los certificados, el resultado es la inhibición.
                    if (i % 6 == 5 && player.HomePurchase?.Paperwork is Economy.HomePaperwork papers && papers.PromiseSigned && !papers.TitlesDone
                        && papers.Pending == null && papers.TitleProblem == null && papers.TitlesDate is GameDate titles && titles.TotalWeeks <= world.Date.TotalWeeks + 1)
                    {
                        papers.TitleProblem = Economy.PaperworkRules.InhibitionProblem;
                        world.WriteJournal(player.Id, Economy.PaperworkRules.TitlesJournal(papers.TitleProblem));
                        papers.Pending = Economy.PaperworkRules.TitlesStep;
                        papers.PendingSince = world.Date.AddWeeks(1);
                    }

                    session.Advance(1);
                    while (session.Pending is PendingEvent pending)
                    {
                        int choice = pending.AvailableOptions[0];
                        string? wanted = null;
                        if (pending.EventId.StartsWith("evento.argentina.casa.visita", StringComparison.Ordinal))
                        {
                            wanted = pending.EventId.EndsWith("con_pareja", StringComparison.Ordinal)
                                ? "opcion.argentina.casa.visita.con_pareja.preguntar_vecino" : "opcion.argentina.casa.visita.preguntar_vecino";
                        }
                        else if (pending.EventId.StartsWith("evento.argentina.casa.vecino.", StringComparison.Ordinal))
                        {
                            wanted = pending.EventId.EndsWith(".nada", StringComparison.Ordinal) ? "opcion.argentina.casa.vecino.quedarsela" : "opcion.argentina.casa.vecino.quedarsela_igual";
                        }
                        else if (pending.EventId == "evento.argentina.casa.reserva" && deed)
                        {
                            wanted = "opcion.argentina.casa.reserva.revisar_dominio";
                        }

                        EventDefinition definition = content.GetEvent(pending.EventId);
                        foreach (int index in pending.AvailableOptions)
                        {
                            if (wanted != null && definition.Options[index].TextKey == wanted)
                            {
                                choice = index;
                            }
                        }

                        session.Choose(choice);
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>
        /// Decisiones que nacen de lo que hiciste en un módulo (tanda 3 de cartas): el simulador no
        /// usa acciones, Instante, Flechazo ni datos de la bolsa, así que estas vidas hacen a mano
        /// lo que haría el jugador (le piden una recomendación, sube su foto de vacaciones, hace match,
        /// gana con un dato de adentro) y siguen tres años para ver cada decisión y su consecuencia.
        /// </summary>
        public static HashSet<string> ModuleBornEvents(ContentDatabase content, int lives, int startAge = 32)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                seen.UnionWith(ModuleBornEventsFrom(content, i, startAge));
            }

            return seen;
        }

        /// <summary>Una de esas vidas: la número <paramref name="life"/>.</summary>
        public static HashSet<string> ModuleBornEventsFrom(ContentDatabase content, int life, int startAge = 32)
        {
            string[] seeds =
            {
                "semilla.nace.te_recomendo", "semilla.nace.cubriste", "semilla.nace.te_pide_plata", "semilla.nace.le_prestaste",
                "semilla.nace.pituto", "semilla.nace.pituto_oculto", "semilla.nace.karaoke", "semilla.nace.match_prestamo",
                "semilla.nace.negaste_dato", "semilla.nace.estafa_dicom",
            };
            var seen = new HashSet<string>();
            {
                var session = new LifeSession(content, 2300 + (ulong)life, "pais.chile");
                Play(session, startAge);
                World world = session.World;
                Character player = world.Player;
                if (!player.IsAlive || player.Residence == null)
                {
                    return seen;
                }

                player.Money = 5000000m;
                if (player.Phone == null)
                {
                    Apply(session, new[] { "jugador.dar_celular()" });
                }

                Apply(session, new[] { "jugador.instalar_app('app.mensajito')", "jugador.instalar_app('app.instante')", "jugador.instalar_app('" + Devices.FlechazoRules.AppId + "')" });

                // Quien te ve hacerlo: alguien que trabaja (para el pituto y la recomendación), de tu pega o amistad.
                Character? witness = Work.WorkRules.Colleagues(world, player).FirstOrDefault(c => c.IsAlive && c.Job != null)
                    ?? RelationshipRules.WithBond(world, player, RelationshipBond.Friend).FirstOrDefault(c => c.IsAlive && c.Job != null)
                    ?? RelationshipRules.WithBond(world, player, RelationshipBond.Friend).FirstOrDefault(c => c.IsAlive);

                // Sube sus fotos para todos y la pega le recomienda un ascenso.
                player.Instante ??= new Devices.InstantAccount(0);
                player.Instante.Add(new Devices.InstantPost("foto.vacaciones", world.Date, 0, isPublic: true));
                player.Instante.Add(new Devices.InstantPost("foto.fiesta_bienvenida", world.Date, 0, isPublic: true));
                world.WriteJournal(player.Id, "diario.ascenso_recomendado");
                if (player.Lease != null && Economy.NeighborRules.Neighbors(world, player).Count == 0)
                {
                    Economy.NeighborRules.MoveIn(world, content, player);
                }

                // Un dato de adentro con el que ganó plata.
                if (witness != null)
                {
                    Economy.StockMarketRules.Ensure(world, content, "pais.chile");
                    Content.StockMarketDefinition market = content.GetCountry("pais.chile").Economy!.StockMarket!;
                    string share = market.Instruments.Where(d => d.IsShare).OrderBy(d => d.Id).First().Id;
                    var tip = new Economy.StockTip(world.Date, player.Id, witness.Id, share, up: true, inside: true, real: true);
                    world.StockMarketOf("pais.chile")!.AddTip(tip);
                    tip.Gain = 400000m;
                    world.WriteJournal(player.Id, Economy.StockTipRules.InsideUpJournal);
                }

                // Una casa con grietas del terremoto que no arregló.
                Apply(session, new[] { "jugador.marcar('casa_con_grietas')", "plantar('semilla.nace.grietas')" });

                int before = world.EventHistory.Count;
                int start = player.AgeInWeeks(world.Date);
                bool quake = false;
                for (int week = 1; week <= 3 * GameDate.WeeksPerYear && player.IsAlive; week++)
                {
                    PlayUntilWeek(session, start + week);
                    // Lo que hace en los módulos, una cosa cada seis semanas (las semillas despiertan pocas por mes).
                    if (witness != null && witness.IsAlive && week % 6 == 1 && week / 6 < seeds.Length)
                    {
                        var withWitness = new EventScope(world, content, player, null, readOnly: false, witness);
                        Effect.Parse("plantar('" + seeds[week / 6] + "', persona)").Apply(withWitness);
                    }

                    if (week % 4 == 1 && player.Flechazo != null)
                    {
                        // Sigue usando Flechazo: le escribe a cada match nuevo.
                        TalkOnFlechazo(session, player);
                    }

                    if (week % 8 == 0)
                    {
                        // Otras vacaciones con foto para todos.
                        player.Instante.Add(new Devices.InstantPost("foto.vacaciones", world.Date, 0, isPublic: true));
                    }

                    if (!quake && week >= 40)
                    {
                        // Otro temblor fuerte: la casa con grietas se ve.
                        world.AddNews(new NewsRecord(world.Date, "noticia.chile.terremoto", "pais.chile", null, "noticia.chile.terremoto"));
                        quake = true;
                    }
                }

                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        /// <summary>Da me gusta a los perfiles nuevos y le escribe a cada match nuevo.</summary>
        private static void TalkOnFlechazo(LifeSession session, Character player)
        {
            Devices.FlechazoAccount account = player.Flechazo!;
            for (int i = 0; i < account.Profiles.Count; i++)
            {
                if (account.Profiles[i].State == Devices.FlechazoProfileState.New)
                {
                    session.LikeFlechazo(i);
                }
            }

            for (int m = 0; m < account.Matches.Count; m++)
            {
                if (account.Matches[m].Stage == Devices.FlechazoMatchStage.New)
                {
                    session.WriteFlechazo(m);
                }
            }

        }

        /// <summary>
        /// Vidas que estudian Ingeniería Civil en Computación desde el 9º semestre, cuando toca el
        /// Taller de Desarrollo, para los momentos del taller (las entregas y el compañero que no hace
        /// su parte). En vidas al azar casi nadie llega a ese ramo: en 1.000 vidas jóvenes salía en 1.
        /// </summary>
        public static HashSet<string> SoftwareWorkshopEvents(ContentDatabase content, int lives, int startAge = 22)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < lives; i++)
            {
                var session = new LifeSession(content, 3900 + (ulong)i, "pais.chile");
                session.TimeMachine.Enabled = false;
                World world = session.World;
                new Simulation.WeekCycle().AdvanceWeeks(world, (startAge * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                Character player = world.Player;
                if (!player.IsAlive)
                {
                    continue;
                }

                Apply(session, new[] { "estudiar('carrera.software.nivel.ingenieria_civil_computacion')" });
                if (player.Studies == null)
                {
                    continue;
                }

                player.Studies.CompletedSemesters = 8;
                player.Studies.GradedSemesters = 8;
                int before = world.EventHistory.Count;
                PlayUntilWeek(session, (startAge + 1) * GameDate.WeeksPerYear);
                seen.UnionWith(world.EventHistory.Skip(before).Select(r => r.EventId));
            }

            return seen;
        }

        private static void Play(LifeSession session, int age)
        {
            PlayUntilWeek(session, age * GameDate.WeeksPerYear);
        }

        /// <summary>Juega hasta que la persona cumpla esa cantidad de semanas de vida.</summary>
        private static void PlayUntilWeek(LifeSession session, int target)
        {
            var decider = new AutoDecider(session.Content);
            var chooser = new GameRandom(session.World.Seed).Fork("prueba.areas");
            // También se contesta lo que quedó pendiente al llegar a la edad: si no, un evento
            // de antes (por ejemplo, una oferta de ascenso) se contestaría después de que la
            // prueba cambie a mano la vida (por ejemplo, ascendiendo), y ya no calzaría.
            while (session.World.Player.IsAlive && (session.World.Player.AgeInWeeks(session.World.Date) < target || session.Pending != null))
            {
                PendingEvent? pending = session.Pending;
                if (pending != null)
                {
                    session.Choose(decider.Choose(session.World, pending, chooser));
                    continue;
                }

                session.Advance(target - session.World.Player.AgeInWeeks(session.World.Date));
            }
        }
    }
}
