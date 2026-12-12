using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>A Compendium entry (person, place, item or term).</summary>
    public sealed class NoteEntry
    {
        public string Id;
        public string Name;
        public string Group;
        public string Text;

        public NoteEntry(string id, string name, string group, string text)
        {
            Id = id; Name = name; Group = group; Text = text;
        }
    }

    public sealed class TermWord
    {
        public string Word;
        public string TermId;
        public TermWord(string word, string termId) { Word = word; TermId = termId; }
    }

    /// <summary>
    /// Compendium entries (English). Ids are kept from the Chinese version so saves and data stay compatible.
    /// </summary>
    public static class NotesData
    {
        public static readonly List<NoteEntry> Persons = new List<NoteEntry>
        {
            new NoteEntry("P1", "P1", "People", "(Profile to be written.)"),
            new NoteEntry("P2", "P2", "People", "(Profile to be written.)"),
            new NoteEntry("P3", "P3", "People", "(Profile to be written.)"),
            new NoteEntry("P4", "P4", "People", "(Profile to be written.)"),
            new NoteEntry("P5", "P5", "People", "(Profile to be written.)"),
        };

        public static readonly List<NoteEntry> Places = new List<NoteEntry>
        {
            new NoteEntry("L1", "Gallery Courtyard", "Places", "The small courtyard just inside the entrance."),
            new NoteEntry("L2", "Five-Peak Forecourt", "Places", "A great hall and the courtyard before it, at the north end of the corridor. (Description to be written.)"),
            new NoteEntry("L3", "Rock Garden Yards", "Places", "A few small yards divided by lattice-window walls, east of the corridor. (Description to be written.)"),
            new NoteEntry("L4", "Twin-Yard Hall", "Places", "A hall split into front and back halves east of the great rockery, with a yard to the north and south. (Description to be written.)"),
            new NoteEntry("L5", "Crown Cloud Pool", "Places", "A rock peak stands before the tower on the north shore of the pond. (Description to be written.)"),
        };

        public static readonly List<NoteEntry> Items = new List<NoteEntry>
        {
            new NoteEntry("s1", "A batch of stone and plants", "Items", "Supply: Stone 7, Bamboo 3, Tree 2, Plantain 2."),
            new NoteEntry("s2", "Some plants and a few stone spires", "Items", "Supply: Flower 4, Stone Spire 3, Tree 1."),
            new NoteEntry("s3", "A few reef rocks", "Items", "Supply: Reef Rock 3, Flower 4, Bamboo 2, Tree 1. Reef rocks can only be set over water at the shore."),
        };

        public static readonly List<NoteEntry> Terms = new List<NoteEntry>
        {
            new NoteEntry("kong", "N open cells", "Reading", "Exactly N cells along the line of sight are empty. Paths, corridors, terraces, gates and bridges count as empty."),
            new NoteEntry("dist", "Right beside", "Reading", "The testimony names the cell touching a given spot, on the side it says. That cell must hold exactly what is described, or be empty if it says so."),
            new NoteEntry("end", "Nothing beyond", "Reading", "Nothing more can be seen along the line of sight past this point. Cells that are blocked do not count."),
            new NoteEntry("run", "A run of N", "Reading", "The same kind of thing runs N cells in a row along the line of sight, no more and no fewer."),
            new NoteEntry("height", "Tall and short", "Reading", "Height of each thing:\nFlat: water, reef rock, grass.\nLow: flower.\nMid: stone (garden stone), bamboo, plantain.\nTall: tree (old tree), stone spire, rock peak.\nTall things block everything behind them (except stone spires). Mid things block mid, low and flat things behind them, but a tall thing behind them can still be seen (half-seen)."),
            new NoteEntry("banlu", "Half-seen", "Reading", "Behind a stone or a plantain, a tall thing (tree, stone spire or rock peak) can still be seen."),
            new NoteEntry("shu", "Sparse", "Reading", "Bamboo, stone spires and lattice windows are \"sparse\": the line of sight passes through them, but what lies behind shows only as a silhouette (tall shape, figure, short shape), never as what it is.\nFlat things (water, reef rock, grass) cannot be seen through a sparse thing, and you cannot count the steps behind it.\nStone and plantain are not sparse; they block mid, low and flat things behind them."),
            new NoteEntry("ying", "Tall shape · Figure · Short shape", "Reading", "Silhouettes tell only height:\nTall shape: tree (old tree), stone spire or rock peak.\nFigure: stone (garden stone), bamboo or plantain.\nShort shape: flower.\nFlat things (water, reef rock, grass) cannot be seen at all through a bamboo grove or lattice window.\nWhich one it really is must be settled by other testimonies, by how many materials you have, or by the garden rules."),
            new NoteEntry("fushi", "Looking down", "Reading", "Seen from an upper floor: only tall things block the line of sight; mid things do not."),
            new NoteEntry("only", "Nothing else", "Reading", "When a testimony about an area says \"only ... and nothing else\", the area holds exactly those things, no more and no fewer. A combo counts as one thing. A combo that is half outside the area does not count."),
            new NoteEntry("kanjian", "Someone mentioned it", "Rules", "Every cell you fill must fall within the range of at least one testimony: seen along a line of sight, inside an area a testimony names, or the cell a testimony says is right beside a spot. Anywhere nobody mentions must stay empty."),
            new NoteEntry("gongyong", "Shared pieces", "Rules", "Combos of different kinds may share the same materials, for example two stones can be part of a Cliff Rockery and also the back half of a Hallfront Rockery. Combos of the same kind cannot share. A small combo wholly inside a larger one does not count separately."),
            new NoteEntry("wu", "Fog", "Rules", "Places you have not been to are covered in fog, and lines of sight stop at the edge of the fog. Everywhere you have been is visible, and scenes you already lit can be revisited and edited."),
            new NoteEntry("yuanji", "Garden Rules", "Rules", "Two rules that hold on every level:\nNo tree beside a building: a Tree cannot sit right beside a hall, tower, studio or pavilion. Stone Spires do not count as trees.\nNo two trees in line: within one scene, no two Trees (including the Old Tree) share a row or a column. Stone Spires do not count as trees."),
        };

        /// <summary>When these phrases appear in a testimony, a chip opens the matching term. Matching ignores case.</summary>
        public static readonly List<TermWord> TermWords = new List<TermWord>
        {
            new TermWord("figure", "ying"),
            new TermWord("right beside", "dist"),
            new TermWord("behind the bamboo", "shu"),
            new TermWord("behind that Vine Trellis", "shu"),
            new TermWord("Lattice Window", "shu"),
            new TermWord("only a", "only"),
            new TermWord("nothing more than a", "only"),
            new TermWord("All that stood", "only"),
            new TermWord("open stretch of ground", "kong"),
            new TermWord("nothing placed between", "kong"),
            new TermWord("a short distance out", "kong"),
            new TermWord("a bit of open space", "kong"),
            new TermWord("pitch black", "end"),
            new TermWord("disappeared into the dark", "end"),
        };

        /// <summary>Character notes for the v5.2 pack (narrative N1, N2). The others follow when the narrative is delivered.</summary>
        public static readonly List<NoteEntry> PersonsV52 = new List<NoteEntry>
        {
            new NoteEntry("赵华", "Zhao Hua", "People", "Thirty-three, director of the new Infernal Judgment. Raised beside Yan under the same cane in a damp practice room, he watched Yan step into the painted glare as the star while he remained the eternal understudy waiting in the wings. Years ago, desperate to catch that shadow ahead of him, he ruined both legs through relentless overtraining, leaving him no choice but to retreat offstage and set lights and blocking for other people's glory. There has always been something split in the way he looks at Yan: the feverish devotion of a connoisseur witnessing peerless craft, pressed down over twenty years of cold, unswallowed bile. Now that the singer has left himself hanging from an old branch hours after wrap, Zhao sits here red-eyed over the floor plan, and it is hard to tell whether he mourns an art no one else can carry, or quietly resents the man for making even his final exit so absolute."),
            new NoteEntry("张子笑", "Zhang Zixiao", "People", "Thirty, a visiting novelist renting quarters in the garden to write. Hair pinned low, a tiny yet arresting mole at the corner of her lip, she greets everyone with a curved-eye smile. Her voice is warm and yielding, her gaze as cold as a thin blade left in well water. She moved into these half-faded grounds precisely to gather the mildewed secrets of old families and feed them to her prose. Where outsiders watch the sweep of silk sleeves, she leans close to study the frayed thread beneath the brocade. Last night's hanging passes her lips as lightly as a draft page ready to be turned; yet when the talk shifted to that figure behind the trellis, her fingers tightened unmistakably around her cigarette case."),
            new NoteEntry("燕时午", "Yan Shiwu", "People", "(Profile to be written.)"),
            new NoteEntry("刘静", "Liu Jing", "People", "(Profile to be written.)"),
            new NoteEntry("侯封", "Hou Feng", "People", "(Profile to be written.)"),
        };

        /// <summary>Place notes for the v5.2 pack (narrative N3, N4; the last three are to follow).</summary>
        public static readonly List<NoteEntry> PlacesV52 = new List<NoteEntry>
        {
            new NoteEntry("L1", "Gallery Courtyard", "Places", "The first narrow courtyard inside the southern Moon Gate. A high western wing presses down from above, while a row of cracked-ice lattice windows flickers dimly along the north wall like half-shut eyes looking coldly on. By day, open to visitors, it seems all winding grace. Once the gate is locked at dusk and the main lamps are killed for a lighting test, the weak corridor lanterns stretch the shadows of lean rock and clustered bamboo crookedly across damp white walls, until every corner seems to harbor someone draped in opera sleeves."),
            new NoteEntry("L2", "Five-Peak Forecourt", "Places", "North along the East Corridor lies the main hall of Five-Peak Pavilion and its forecourt. Five jagged limestone peaks rise across the center of the yard like cold gray screens, slicing an open courtyard into shadowed, winding passages. Around six-forty during rehearsal prep, Yan's elder sister Yan Shiwu, who keeps the garden's accounts, and veteran horticulturist Liu Jing were both stationed behind those five peaks."),
            new NoteEntry("L3", "Rock Garden Yards", "Places", "A few small yards divided by lattice-window walls, east of the corridor. (Description to be written.)"),
            new NoteEntry("L4", "Twin-Yard Hall", "Places", "A hall split into front and back halves east of the great rockery, with a yard to the north and south. (Description to be written.)"),
            new NoteEntry("L5", "Crown Cloud Pool", "Places", "A rock peak stands before the tower on the north shore of the pond. (Description to be written.)"),
        };

        public static NoteEntry FindTerm(string id)
        {
            foreach (NoteEntry t in Terms) if (t.Id == id) return t;
            return null;
        }

        public static NoteEntry FindPlace(string id)
        {
            foreach (NoteEntry t in Places) if (t.Id == id) return t;
            return null;
        }

        /// <summary>Person notes for a pack: the pack's own, or the default entries.</summary>
        public static List<NoteEntry> PersonsOf(LevelPack pack) { return pack.PersonNotes ?? Persons; }

        public static List<NoteEntry> PlacesOf(LevelPack pack) { return pack.PlaceNotes ?? Places; }
    }
}
