using System.Collections.Generic;

namespace GKQuestHelper
{
    public enum EntryKind { Quest, NpcTask, Heard, Research, Achievement, Advice }

    public class Step
    {
        public string Text;
        public bool Done;
        public string Detail;     // second line: where / when, e.g. "Village · Day of Gluttony (in 3d)"
        public string NpcId;      // who this step is about (for the trail)
        public int DueDay = -1;   // next day this step can be done, if it names a day or a weekly NPC
        public string TaskId;     // NPC tasks: the game task id
        public Step(string text, bool done) { Text = text; Done = done; }
    }

    public class Need
    {
        public string Item;
        public int Have;
        public int Want;
        public bool Ok => Have >= Want;
    }

    /// <summary>One row in the overlay / journal. Rebuilt from the save every refresh.</summary>
    public class Entry
    {
        public string Id;            // stable id, used for notes, pins and the guide target
        public EntryKind Kind;
        public string Title = "";
        public string Sub = "";      // one line under the title
        public string Badge = "";    // "2/5", "today", "in 3d"
        public bool Urgent;          // red badge
        public float Progress = -1f; // 0..1, or -1 for none
        public string From = "";     // "From the Bishop"
        public string Where = "";
        public string Why = "";
        public string Reward = "";
        public string Tag = "";      // short chip label for Do Next: Research / Talk / Quest / Achv / Event
        public List<Step> Steps = new List<Step>();
        public List<Need> Needs = new List<Need>();

        // guide target: first one that resolves wins
        public string TargetCustomTag;
        public string TargetObjId;
        public bool NoWalk;          // e.g. research: open the tech tree, nothing to walk to
        public string TechId;        // research: the tech to open in the game's research screen
        public string StepText, StepDetail; // guide goals: the current step, resolved
        public List<Sub> Subs = new List<Sub>(); // guide goals: how to do the current step
        public List<string> Targets = new List<string>(); // guide goals: places to walk to, best first (obj id or "tag:x")
        public string Waiting;       // guide goals you cannot do yet: why (shown in the journal)

        public int DueDay = -1;      // absolute game day, for heard events
        public float Score;          // used by the advisor to sort Do Next
    }

    /// <summary>Something an NPC said that mentions a future day. Saved per save slot.</summary>
    public class HeardEvent
    {
        public string Id;
        public string NpcId;
        public string NpcName;
        public string Line;        // the dialogue line, cleaned
        public string Summary;     // short title
        public int HeardOnDay;
        public int DueDay;         // absolute day it happens
        public string When;        // "Day of Wrath", "tomorrow"
        public bool Dismissed;
        public bool Kept;
    }

    public class SaveExtras
    {
        public List<HeardEvent> Heard = new List<HeardEvent>();
        public Dictionary<string, string> Notes = new Dictionary<string, string>();
        public List<string> Pinned = new List<string>();
        public List<string> SkippedAdvice = new List<string>();
        public List<string> DoneAdvice = new List<string>();
        public string ActiveGoal;   // the achievement goal the guide is walking you through (null = first open one)
        public List<Sighting> Sightings = new List<Sighting>();
    }
}
