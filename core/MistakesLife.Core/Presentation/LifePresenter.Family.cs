using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las pantallas de tu familia (familias F4, bocetos aprobados por Isaias el 21-12-2026): el árbol
    /// (ideas 1, 29 y 32), el álbum con la foto de cada año (ideas 3 y 31), tu ficha del Registro
    /// Civil (idea 2) y la carpeta del caso cuando tus papás se separan (idea 6).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Las líneas del diario que cuentan algo de tu familia (salen entre las fotos del álbum).</summary>
        public const string FamilyJournalPrefix = "diario.familia.";

        /// <summary>Lo que anota el diario cuando fijan la pensión de alimentos (familias F2d).</summary>
        public const string PensionSetJournal = "diario.familia.pension_fijada";

        /// <summary>Lo que anota el diario cuando la pensión no llega (familias F2d).</summary>
        public const string PensionMissedJournal = "diario.familia.pension_no_llego";

        /// <summary>Lo más viejo que puede ser el recuerdo "Hace N años" (idea 31), en años.</summary>
        public const int FlashbackMinYears = 3;

        /// <summary>El árbol de tu familia hoy (idea 1).</summary>
        public FamilyTreeView FamilyTree()
        {
            World world = Session.World;
            Character player = world.Player;
            var home = new HashSet<int>(HouseholdRules.LivingWith(world, player).Select(c => c.Id));
            var seen = new HashSet<int> { player.Id };

            FamilyNodeView Node(Character person, string relation, bool blood)
            {
                seen.Add(person.Id);
                return new FamilyNodeView(person.Id, person.FirstName, relation, FamilyNote(person, home), blood,
                    home.Contains(person.Id), person.IsAlive, false);
            }

            Character? mother = Find(player.MotherId);
            Character? father = Find(player.FatherId);
            Character? second = Find(player.SecondParentId);
            bool bornHere = !player.Adopted;

            var grandparents = new List<FamilyNodeView>();
            foreach (Character? parent in new[] { father, mother, second })
            {
                foreach (int? id in new[] { parent?.FatherId, parent?.MotherId })
                {
                    if (Find(id) is Character grandparent && !seen.Contains(grandparent.Id))
                    {
                        grandparents.Add(Node(grandparent, T(grandparent.Sex == Sex.Female ? "ui.familia.tu_abuela" : "ui.familia.tu_abuelo"),
                            bornHere && parent != second));
                    }
                }
            }

            var parents = new List<FamilyNodeView>();
            foreach ((Character? parent, Character? other, bool isMother) in new[] { (father, mother, false), (mother, father, true) })
            {
                if (parent == null)
                {
                    continue;
                }

                parents.Add(Node(parent, T(isMother ? "ui.familia.tu_mama" : "ui.familia.tu_papa"), bornHere));
                Character? stepParent = parent.IsAlive ? Find(parent.PartnerId) : null;
                if (stepParent != null && stepParent.Id != other?.Id && stepParent.Id != second?.Id && !seen.Contains(stepParent.Id))
                {
                    parents.Add(Node(stepParent, T(isMother ? "ui.familia.pareja_de_tu_mama" : "ui.familia.pareja_de_tu_papa"), false));
                }
            }

            if (second != null && !seen.Contains(second.Id))
            {
                parents.Add(Node(second, T(second.Sex == Sex.Female ? "ui.familia.tu_mama" : "ui.familia.tu_papa"), false));
            }

            var yours = new List<FamilyNodeView>
            {
                new FamilyNodeView(player.Id, T("ui.familia.tu"), Text("ui.familia.tu_edad", player.FirstName, player.AgeInYears(world.Date)),
                    string.Empty, true, true, player.IsAlive, true),
            };
            if (Find(player.PartnerId) is Character partner && !seen.Contains(partner.Id))
            {
                yours.Add(Node(partner, T("ui.familia.tu_pareja"), false));
            }

            foreach (Character sibling in Siblings(player).Where(s => !seen.Contains(s.Id)))
            {
                string key = SameParents(player, sibling) ? (sibling.Sex == Sex.Female ? "ui.familia.tu_hermana" : "ui.familia.tu_hermano")
                    : (sibling.Sex == Sex.Female ? "ui.familia.tu_media_hermana" : "ui.familia.tu_medio_hermano");
                yours.Add(WithStage(Node(sibling, T(key), bornHere && !sibling.Adopted), sibling));
            }

            foreach (Character step in BirthFamilyRules.StepSiblings(world, player).Where(s => !seen.Contains(s.Id)))
            {
                yours.Add(WithStage(Node(step, T(step.Sex == Sex.Female ? "ui.familia.tu_hermanastra" : "ui.familia.tu_hermanastro"), false), step));
            }

            var children = world.ChildrenOf(player.Id).Where(c => !seen.Contains(c.Id)).OrderBy(c => c.BirthDate.TotalWeeks)
                .Select(c => Node(c, T(c.Sex == Sex.Female ? "ui.familia.tu_hija" : "ui.familia.tu_hijo"), !c.Adopted)).ToList();

            return new FamilyTreeView(grandparents, parents, yours, children, LivingWithLine(player, home));

            // Idea 33: con un hermano vivo, en qué punto están.
            FamilyNodeView WithStage(FamilyNodeView node, Character sibling)
            {
                if (!sibling.IsAlive)
                {
                    return node;
                }

                string stage = SiblingRules.Key(SiblingRules.Stage(world, player, sibling));
                return new FamilyNodeView(node.PersonId, node.Name, node.Relation, node.Note, node.Blood, node.LivesWithYou, node.IsAlive, node.IsYou,
                    T("ui.familia.hito." + stage), stage);
            }
        }

        /// <summary>El álbum de tu familia: la foto de cada año en que tu casa cambió, la de hoy y el recuerdo (ideas 3 y 31).</summary>
        public FamilyAlbumView FamilyAlbum()
        {
            World world = Session.World;
            Character player = world.Player;
            List<FamilyPhoto> photos = player.FamilyPhotos.OrderBy(p => p.Age).ToList();
            var views = new List<FamilyPhotoView>();
            // Lo que cambió y lo que pasó se cuenta desde la última foto que muestra el álbum (las de en medio son iguales).
            FamilyPhoto? shown = null;
            foreach (FamilyPhoto photo in photos)
            {
                bool changed = shown == null || !photo.PeopleIds.OrderBy(i => i).SequenceEqual(shown.PeopleIds.OrderBy(i => i));
                bool last = photo == photos[photos.Count - 1];
                if (changed || last)
                {
                    views.Add(Photo(player, photo, shown, changed));
                    shown = photo;
                }
            }

            FamilyPhoto? today = photos.Count == 0 ? null : photos[photos.Count - 1];
            FamilyPhoto? flashback = today == null ? null : photos
                .Where(p => today.Age - p.Age >= FlashbackMinYears && !p.PeopleIds.OrderBy(i => i).SequenceEqual(today.PeopleIds.OrderBy(i => i)))
                .OrderByDescending(p => p.Age).FirstOrDefault();
            return new FamilyAlbumView(views,
                flashback == null ? null : Photo(player, flashback, null, false),
                flashback == null || today == null ? 0 : today.Age - flashback.Age);
        }

        /// <summary>Cuántas cosas para hacer con tu familia se muestran en "Este mes con tu familia" (idea 28).</summary>
        public const int FamilyMonthShown = 3;

        /// <summary>
        /// "Este mes con tu familia" (idea 28): lo primero que puedes hacer este mes con cada persona de tu familia,
        /// primero con quienes viven contigo y después con el resto (tu papá en la otra casa, tus abuelos). Una cosa por
        /// persona, hasta <see cref="FamilyMonthShown"/>; son las mismas acciones de su ficha en Tu gente.
        /// </summary>
        public IReadOnlyList<DoableActionView> FamilyThisMonth()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!player.IsAlive)
            {
                return new List<DoableActionView>();
            }

            FamilyTreeView tree = FamilyTree();
            List<FamilyNodeView> family = tree.Parents.Concat(tree.Yours).Concat(tree.Children).Concat(tree.Grandparents)
                .Where(n => !n.IsYou && n.IsAlive).OrderByDescending(n => n.LivesWithYou).ToList();
            return FamilyActions(family.Select(n => n.PersonId).ToList(), FamilyMonthShown);
        }

        /// <summary>
        /// Lo que puedes hacer este mes con esas personas, en ese orden: una cosa por persona, sin repetir la misma
        /// salida con dos personas, hasta <paramref name="max"/>.
        /// </summary>
        private IReadOnlyList<DoableActionView> FamilyActions(IReadOnlyList<int> people, int max)
        {
            World world = Session.World;
            Character player = world.Player;
            if (!player.IsAlive || Session.Pending != null)
            {
                return new List<DoableActionView>();
            }

            var order = people.Select((id, i) => (id, i)).GroupBy(p => p.id).ToDictionary(g => g.Key, g => g.First().i);
            var options = ActionRules.Available(world, Session.Content, player, null)
                .Where(o => o.Person != null && order.ContainsKey(o.Person.Id))
                .OrderBy(o => order[o.Person!.Id])
                .ThenByDescending(o => ActionRules.CanAfford(world, Session.Content, player, o.Definition))
                .ToList();

            // Una cosa por persona, sin repetir la misma salida con dos personas.
            var chosen = new List<ActionOption>();
            foreach (IGrouping<int, ActionOption> person in options.GroupBy(o => o.Person!.Id))
            {
                ActionOption? pick = person.FirstOrDefault(o => chosen.All(c => c.Definition.Id != o.Definition.Id)) ?? person.First();
                chosen.Add(pick);
                if (chosen.Count == max)
                {
                    break;
                }
            }

            return chosen.Select(o =>
            {
                string cost = o.Definition.Afternoons == 1 ? T("ui.tardes.costo_una") : Text("ui.tardes.costo", o.Definition.Afternoons);
                if (ActionRules.ListPrice(world, player, o.Definition) > 0)
                {
                    cost += " · " + PriceLabel(world, player, o.Definition);
                }

                // "Ver una película con Emma": en la lista de tu familia siempre se dice con quién.
                string title = WithPerson(T(o.Definition.Id), o.Person);
                if (!title.Contains(o.Person!.FirstName))
                {
                    title = Text("ui.familia.mes.con", title, o.Person.FirstName);
                }

                return new DoableActionView(o.Definition.Id, o.Person!.Id, title, WithPerson(T(o.Definition.WhyKey), o.Person),
                    o.Definition.Effects.Select(p => Change(p.Key, p.Value, o.Person)).ToList(), cost,
                    ActionRules.CanAfford(world, Session.Content, player, o.Definition))
                {
                    FreeTimeCost = o.Definition.Afternoons,
                };
            }).ToList();
        }

        /// <summary>
        /// "Tu pieza" (boceto 5), o null si no compartes pieza con un hermano en la casa de tu familia
        /// (Life.RoomRules: la casa de las familias de tu comuna con sus dormitorios reales).
        /// </summary>
        public SharedRoomView? FamilyRoom()
        {
            World world = Session.World;
            Character player = world.Player;
            IReadOnlyList<Character> roommates = RoomRules.SharesRoomWith(world, Session.Content, player);
            Content.HousingTypeDefinition? home = RoomRules.FamilyHome(Session.Content, player);
            if (!player.IsAlive || roommates.Count == 0 || home == null)
            {
                return null;
            }

            FamilyTreeView tree = FamilyTree();
            List<FamilyNodeView> nodes = roommates.Select(r => tree.Yours.FirstOrDefault(n => n.PersonId == r.Id)
                ?? new FamilyNodeView(r.Id, r.FirstName, FamilyRelation(player, r), string.Empty, IsBlood(player, r), true, r.IsAlive, false)).ToList();
            int living = HouseholdRules.LivingWith(world, player).Count + 1;
            string homeLine = string.Join(" · ", T(home.Id + ".titulo"), Text("ui.vivienda.dormitorios", home.Bedrooms), Text("ui.familia.pieza.viven", living));
            string names = nodes.Count == 1 ? nodes[0].Name
                : string.Join(", ", nodes.Take(nodes.Count - 1).Select(n => n.Name)) + T("ui.lista.y") + nodes[nodes.Count - 1].Name;
            return new SharedRoomView(nodes, homeLine, Text("ui.familia.pieza.con", names),
                FamilyActions(roommates.Select(r => r.Id).ToList(), roommates.Count + 1), T("ui.familia.pieza.propia"));
        }

        /// <summary>Tu ficha del Registro Civil (idea 2).</summary>
        public BirthCertificateView BirthCertificate()
        {
            World world = Session.World;
            Character player = world.Player;
            FamilyPhoto? first = player.FamilyPhotos.FirstOrDefault(p => p.Age == 0);
            string commune = first != null && first.CommuneId.Length > 0 ? first.CommuneId : player.Residence?.CommuneId ?? string.Empty;
            string country = player.Residence?.CountryId ?? string.Empty;
            // El número de la inscripción sale de la vida (siempre el mismo para esta persona), no del azar de la partida.
            int number = 100 + (int)((uint)(player.Id * 7919 + player.BirthDate.TotalWeeks * 31) % 4900);
            Character? mother = Find(player.MotherId);
            Character? father = Find(player.FatherId);
            return new BirthCertificateView(
                T(ByCountry("ui.familia.ficha.registro", country)),
                T(ByCountry("ui.familia.ficha.titulo", country)),
                commune.Length == 0 ? string.Empty : T(commune),
                Text("ui.familia.ficha.inscripcion", number.ToString("N0", new NumberFormatInfo { NumberGroupSeparator = T("ui.separador_miles") })),
                FullName(player),
                T("ui.mes." + player.BirthDate.Month),
                mother == null ? null : Person(mother, T("ui.relacion.madre")),
                father == null ? null : Person(father, T("ui.relacion.padre")),
                BirthFamily(player),
                first?.PeopleIds ?? Array.Empty<int>(),
                T(ByCountry("ui.familia.ficha.copia", country)));
        }

        /// <summary>La carpeta del caso de familia (idea 6), o null si tus papás nunca se separaron estando tú.</summary>
        public FamilyCaseView? FamilyCase()
        {
            World world = Session.World;
            Character player = world.Player;
            List<JournalEntry> mine = world.Journal.Where(e => e.CharacterId == player.Id).ToList();
            JournalEntry? split = mine.FirstOrDefault(e => e.TextKey == ParentsSplitJournal);
            JournalEntry? pension = mine.FirstOrDefault(e => e.TextKey == PensionSetJournal);
            // La causa se abre con la separación o, si tus papás nunca vivieron juntos, con la pensión de alimentos.
            JournalEntry? opened = split ?? pension;
            if (opened == null)
            {
                return null;
            }

            Character? mother = Find(player.MotherId);
            Character? father = Find(player.FatherId);
            var papers = new List<FamilyCasePaperView>();
            if (split != null)
            {
                string approved = Text("ui.familia.caso.timbre.aprobado", player.AgeInYears(split.Date));
                string livesWith = player.SharedCustody ? "ui.familia.caso.cuidado.compartido"
                    : player.LivesWithId.HasValue && player.LivesWithId == player.FatherId ? "ui.familia.caso.cuidado.papa"
                    : "ui.familia.caso.cuidado.mama";
                papers.Add(new FamilyCasePaperView(T("ui.familia.caso.cuidado"), T(livesWith), approved, false));
                if (!player.SharedCustody)
                {
                    bool withFather = livesWith == "ui.familia.caso.cuidado.papa";
                    papers.Add(new FamilyCasePaperView(T(withFather ? "ui.familia.caso.relacion.mama" : "ui.familia.caso.relacion.papa"),
                        T("ui.familia.caso.relacion.texto"), approved, false));
                }
            }

            if (pension != null)
            {
                JournalEntry? missed = mine.LastOrDefault(e => e.TextKey == PensionMissedJournal);
                string stamp = missed != null
                    ? Text("ui.familia.caso.timbre.no_llego", player.AgeInYears(missed.Date))
                    : Text("ui.familia.caso.timbre.fijada", player.AgeInYears(pension.Date));
                papers.Add(new FamilyCasePaperView(T("ui.familia.caso.pension"), T("ui.familia.caso.pension.texto"), stamp, missed != null));
            }

            string country = player.Residence?.CountryId ?? string.Empty;
            FamilyPhoto? atStart = player.FamilyPhotos.LastOrDefault(p => p.Date <= opened.Date);
            string commune = atStart != null && atStart.CommuneId.Length > 0 ? atStart.CommuneId : player.Residence?.CommuneId ?? string.Empty;
            int number = 1000 + (int)((uint)(player.Id * 104729 + opened.Date.TotalWeeks * 13) % 8000);
            return new FamilyCaseView(
                Text(ByCountry("ui.familia.caso.tribunal", country), commune.Length == 0 ? string.Empty : T(commune)),
                Text("ui.familia.caso.numero", number),
                mother?.Id,
                father?.Id,
                papers);
        }

        private FamilyPhotoView Photo(Character player, FamilyPhoto photo, FamilyPhoto? previous, bool changed)
        {
            World world = Session.World;
            var home = new HashSet<int>(photo.PeopleIds);
            var people = new List<FamilyNodeView>();
            foreach (int id in photo.PeopleIds)
            {
                if (Find(id) is Character person)
                {
                    people.Add(new FamilyNodeView(person.Id, person.FirstName, FamilyRelation(player, person), string.Empty,
                        IsBlood(player, person), true, person.IsAlive, false));
                }
            }

            people.Add(new FamilyNodeView(player.Id, T("ui.familia.tu"), string.Empty, string.Empty, true, true, player.IsAlive, true));
            people = people.OrderBy(n => n.IsYou ? player.BirthDate.TotalWeeks : Find(n.PersonId)!.BirthDate.TotalWeeks).ToList();

            var changes = new List<FamilyChangeView>();
            var moments = new List<FamilyMomentView>();
            if (previous != null)
            {
                foreach (int id in photo.PeopleIds.Where(i => !previous.PeopleIds.Contains(i)))
                {
                    if (Find(id) is Character arrived)
                    {
                        changes.Add(new FamilyChangeView(id, arrived.FirstName, string.Empty, true));
                    }
                }

                foreach (int id in previous.PeopleIds.Where(i => !home.Contains(i)))
                {
                    if (Find(id) is Character left)
                    {
                        string why = left.DeathDate.HasValue && left.DeathDate.Value <= photo.Date
                            ? Text("ui.familia.album.murio", player.AgeInYears(left.DeathDate.Value))
                            : T(player.IsChildOf(left.Id) ? "ui.familia.album.otra_casa" : "ui.familia.album.se_fue");
                        changes.Add(new FamilyChangeView(id, left.FirstName, why, false));
                    }
                }

                moments.AddRange(world.Journal
                    .Where(e => e.CharacterId == player.Id && e.TextKey.StartsWith(FamilyJournalPrefix, StringComparison.Ordinal)
                        && e.Date > previous.Date && e.Date <= photo.Date)
                    .Select(e => new FamilyMomentView(player.AgeInYears(e.Date), T(e.TextKey))));
            }

            string caption = Text("ui.familia.album.pie", photo.Age, T("ui.mes." + photo.Date.Month));
            if (photo.CommuneId.Length > 0)
            {
                caption += " · " + T(photo.CommuneId);
            }

            var figures = new List<HomeMemberView>();
            foreach (FamilyNodeView node in people)
            {
                if (Find(node.PersonId) is Character person)
                {
                    int age = Math.Max(0, person.AgeInYears(photo.Date));
                    figures.Add(new HomeMemberView(person.Id, person.FirstName, node.Relation, age, StageOf(age), person.Sex == Sex.Female, node.IsYou,
                        person.Stats.Happiness)
                    {
                        Face = FaceRules.Peek(world, Session.Content, person),
                    });
                }
            }

            return new FamilyPhotoView(photo.Age, caption, people, changes, moments, changed) { Figures = figures };
        }

        /// <summary>La línea corta bajo la cara en el árbol: a qué edad tuya murió, o dónde vive si no vive contigo.</summary>
        private string FamilyNote(Character person, HashSet<int> home)
        {
            Character player = Session.World.Player;
            if (!person.IsAlive && person.DeathDate.HasValue)
            {
                return person.DeathDate.Value < player.BirthDate
                    ? T("ui.familia.nota.antes_de_ti")
                    : Text("ui.familia.nota.murio", player.AgeInYears(person.DeathDate.Value));
            }

            if (home.Contains(person.Id) || person.Residence == null)
            {
                return string.Empty;
            }

            return player.Residence != null && person.Residence.CommuneId == player.Residence.CommuneId
                ? T("ui.familia.nota.otra_casa")
                : Text("ui.familia.nota.vive_en", T(person.Residence.CommuneId));
        }

        /// <summary>"Vives con tu mamá, Rodrigo y Sofía", "Vives solo" o "Vives en una residencia".</summary>
        private string LivingWithLine(Character player, HashSet<int> home)
        {
            if (player.Upbringing == Upbringing.Residence && !HouseholdRules.LivesOnOwn(player))
            {
                return T("ui.familia.vives.residencia");
            }

            List<string> names = HouseholdRules.LivingWith(Session.World, player).Select(c => ShortRelation(player, c)).ToList();
            if (names.Count == 0)
            {
                return T("ui.familia.vives.solo");
            }

            string list = names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + T("ui.lista.y") + names[names.Count - 1];
            return Text("ui.familia.vives.con", list);
        }

        /// <summary>Cómo se nombra a alguien en "Vives con...": tus papás por su relación, el resto con relación y nombre.</summary>
        private string ShortRelation(Character player, Character person)
        {
            if (person.Id == player.MotherId || person.Id == player.FatherId || person.Id == player.PartnerId)
            {
                return FamilyRelation(player, person);
            }

            // "tu abuela Martina", "tu hermano Mateo"; la pareja de tu mamá y el resto, solo por su nombre (el árbol dice quién es).
            string relation = FamilyRelation(player, person);
            bool partnerOfParent = new[] { Find(player.MotherId), Find(player.FatherId) }.Any(p => p != null && p.PartnerId == person.Id);
            return relation.Length == 0 || partnerOfParent ? person.FirstName : Text("ui.familia.vives.persona", relation, person.FirstName);
        }

        /// <summary>Qué es tuyo esa persona, para el árbol y las fotos ("tu mamá", "tu hermanastra").</summary>
        private string FamilyRelation(Character player, Character person)
        {
            World world = Session.World;
            bool female = person.Sex == Sex.Female;
            if (person.Id == player.MotherId || person.Id == player.FatherId || person.Id == player.SecondParentId)
            {
                return T(female ? "ui.familia.tu_mama" : "ui.familia.tu_papa");
            }

            if (person.Id == player.PartnerId)
            {
                return T("ui.familia.tu_pareja");
            }

            if (player.IsChildOf(person.Id) || person.IsChildOf(player.Id))
            {
                return T(female ? "ui.familia.tu_hija" : "ui.familia.tu_hijo");
            }

            foreach (Character? parent in new[] { Find(player.MotherId), Find(player.FatherId) })
            {
                if (parent != null && (person.Id == parent.MotherId || person.Id == parent.FatherId))
                {
                    return T(female ? "ui.familia.tu_abuela" : "ui.familia.tu_abuelo");
                }

                if (parent != null && person.Id == parent.PartnerId)
                {
                    return T(parent.Id == player.MotherId ? "ui.familia.pareja_de_tu_mama" : "ui.familia.pareja_de_tu_papa");
                }
            }

            if (Siblings(player).Any(s => s.Id == person.Id))
            {
                return T(female ? "ui.familia.tu_hermana" : "ui.familia.tu_hermano");
            }

            if (BirthFamilyRules.StepSiblings(world, player).Any(s => s.Id == person.Id))
            {
                return T(female ? "ui.familia.tu_hermanastra" : "ui.familia.tu_hermanastro");
            }

            return string.Empty;
        }

        /// <summary>Si es de tu sangre (idea 32): tus papás, abuelos, hermanos e hijos que no llegaron por adopción.</summary>
        private bool IsBlood(Character player, Character person)
        {
            if (player.Adopted)
            {
                return person.IsChildOf(player.Id) && !person.Adopted;
            }

            if (person.Id == player.MotherId || person.Id == player.FatherId)
            {
                return true;
            }

            if (person.IsChildOf(player.Id))
            {
                return !person.Adopted;
            }

            bool grandparent = new[] { Find(player.MotherId), Find(player.FatherId) }
                .Any(p => p != null && (person.Id == p.MotherId || person.Id == p.FatherId));
            return grandparent || (Siblings(player).Any(s => s.Id == person.Id) && !person.Adopted);
        }

        /// <summary>La clave propia del país ("clave.pais.chile") si existe; si no, la general.</summary>
        private string ByCountry(string key, string countryId) =>
            countryId.Length > 0 && Session.Content.HasText(key + "." + countryId) ? key + "." + countryId : key;

        /// <summary>Si tiene la misma mamá y el mismo papá que tú (si no, es medio hermano).</summary>
        private static bool SameParents(Character player, Character sibling) =>
            sibling.MotherId == player.MotherId && sibling.FatherId == player.FatherId;
    }
}
