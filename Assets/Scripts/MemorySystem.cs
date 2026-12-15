using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CompanionDemo
{
    [Serializable] public class Operation
    {
        public string action, id, topic, value, quote;
        public int day = -1, phase = -1;
    }
    [Serializable] public class AgentTurn
    {
        public string reply;
        public Operation[] operations;
        public string[] memoryIds;
    }
    public class Record
    {
        public string Id, Kind, Topic, Value, Source, Changed;
        public int Due = -1, Done = -1, LastMissedDue = -1;
        public int CreatedAt, OriginalDue = -1;
        public string OriginalDueSource;
        public bool Missed;
        public readonly List<string> History = new List<string>();
        public string Status(int now) => Kind == "fact" ? "Current" : Done >= 0 ? (Missed ? "Completed late" : "Completed") : (Due >= 0 && now > Due) ? "Overdue" : "Pending";
        public string Summary(int now) => Kind == "fact" ? Topic + ": " + Value : Topic + " | " + Status(now) + " | due " + MemorySystem.Time(Due) + (Done >= 0 ? " | reported complete " + MemorySystem.Time(Done) : "");
    }
    public class Message
    {
        public string Speaker, Text, Time;
        public int Session;
    }
    public sealed class MemorySystem
    {
        public int Now { get; private set; }
        public int Session { get; private set; }
        public bool Open { get; private set; }
        public readonly List<Record> Records = new List<Record>();
        public readonly List<string> Events = new List<string>();
        public readonly List<Message> Messages = new List<Message>();
        public string Trace = "No response yet.";
        private readonly List<string> traces = new List<string>();
        public int Day => Now / 3 + 1;
        public int Phase => Now % 3;
        public static string Time(int slot) => slot < 0 ? "unscheduled" : "Day " + (slot / 3 + 1) + ", " + new[] { "Morning", "Afternoon", "Evening" }[slot % 3];
        public static bool Same(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
        public string Event(string text)
        {
            string id = "E" + (Events.Count + 1).ToString("D3");
            Events.Add(id + " | " + Time(Now) + " | Session " + Session + " | " + text);
            return id;
        }
        public void Say(string who, string text) => Messages.Add(new Message { Speaker = who, Text = text, Time = Time(Now), Session = Session });
        public string User(string text) { Say("You", text); return Event("User: " + text); }
        public void Reply(string text, string trace)
        {
            Trace = trace + "\nDisplayed reply: " + text;
            traces.Add(Time(Now) + " | Session " + Session + " | " + Trace);
            Say("Mira", text); Event("Mira: " + text);
        }
        public void Begin() { if (Open) return; Open = true; Session++; Event("App opened."); }
        public void Close() { if (!Open) return; Event("App closed."); Open = false; }
        public void Advance(int slots)
        {
            if (Open || slots <= 0) return;
            Now += slots;
            string source = Event("Simulated time advanced to " + Time(Now));
            foreach (var r in Records.Where(r => r.Kind == "task" && r.Done < 0 && r.Due >= 0 && Now > r.Due && r.LastMissedDue != r.Due))
            { r.Missed = true; r.LastMissedDue = r.Due; Revise(r, source, "Deadline " + Time(r.Due) + " passed; task remains outstanding."); }
        }
        public Record Fact(string topic) => Records.LastOrDefault(r => r.Kind == "fact" && Same(r.Topic, topic));
        public Record ById(string id) => Records.FirstOrDefault(r => Same(r.Id, id));
        public List<Record> CheckIn() => Records.Where(r => r.Kind == "task" && r.Done < 0 && r.Due >= 0 && r.Due <= (Day * 3 - 1)).OrderBy(r => r.Due).Take(5).ToList();
        public string Greeting()
        {
            string name = Fact("name")?.Value;
            string greet = "Hi" + (string.IsNullOrEmpty(name) ? "" : ", " + name) + "! ";
            var tasks = CheckIn();
            return tasks.Count == 0 ? greet + "What are you planning to do today?" : greet + "Let's check in: " + string.Join("; ", tasks.Select(t => t.Summary(Now))) + ". How are these coming along?";
        }
        private Record New(string kind, string topic, string value, string source)
        {
            var r = new Record { Id = "M" + (Records.Count + 1).ToString("D3"), Kind = kind, Topic = topic.Trim(), Value = value, Source = source, Changed = source, CreatedAt = Now };
            Records.Add(r); return r;
        }
        private void Revise(Record r, string source, string description) { r.Changed = source; r.History.Add(source + " | " + Time(Now) + " | " + description); }
        private static bool Valid(string s, int max) => !string.IsNullOrWhiteSpace(s) && s.Length <= max;
        private bool DueSlot(Operation op, out int due)
        {
            due = -1;
            if (op.day == -1 && op.phase == -1) return true;
            if (op.day < Day || op.day > Day + 365 || op.phase < -1 || op.phase > 2) return false;
            due = (op.day - 1) * 3 + (op.phase < 0 ? 2 : op.phase);
            return due >= Now;
        }
        private Record ResolveTask(Operation op, bool completed)
        {
            if (!string.IsNullOrWhiteSpace(op.id)) { var r = ById(op.id); return r != null && r.Kind == "task" && (completed ? r.Done >= 0 : r.Done < 0) ? r : null; }
            var matches = Records.Where(r => r.Kind == "task" && Same(r.Topic, op.topic) && (completed ? r.Done >= 0 : r.Done < 0)).ToList();
            return completed ? matches.OrderByDescending(r => r.Done).FirstOrDefault() : matches.Count == 1 ? matches[0] : null;
        }
        // Look at the clause containing the model's quote, not just the quote itself.
        // This catches clear future/negative statements even if Gemini omits the verb
        // prefix from its quoted evidence. It is a limited guard, not an NLP parser.
        private static bool SupportingClauseMatches(string input, string quote, string pattern)
        {
            string normalized = input.Replace('’', '\'');
            string evidence = quote.Replace('’', '\'').Trim().TrimEnd('.', '!', '?', ';', ',');
            if (evidence.Length == 0) return false;
            var clauses = Regex.Split(normalized, @"[.!?;\r\n,]+|\b(?:but|however|and)\b", RegexOptions.IgnoreCase);
            var matches = clauses.Where(c => c.IndexOf(evidence, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (matches.Count == 0) matches.Add(evidence);
            return matches.Any(c => Regex.IsMatch(c, pattern, RegexOptions.IgnoreCase));
        }
        private const string NotCompleted = @"\b(?:i(?:'ll|\s+will|\s+shall|\s+need\s+to|\s+want\s+to|\s+plan\s+to|\s+intend\s+to|(?:'m|\s+am)\s+(?:going|planning|about)\s+to)|(?:haven't|hasn't|hadn't|didn't|don't|cannot|can't|won't|not|never)\b|(?:have|has|had|did|do)\s+not\b|yet\s+to\b|(?:maybe|hopefully)\b)";
        private const string NameRequest = @"(?:^|\bplease\s+)\s*call\s+(?:me|my)\s+\w";
        private static void SetFirstDue(Record r, int due, string source)
        {
            if (due >= 0 && r.OriginalDue < 0) { r.OriginalDue = due; r.OriginalDueSource = source; }
        }
        public string Apply(Operation op, string input, string source, List<string> used, List<string> notes, bool manual = false)
        {
            if (op == null) return null;
            string a = op.action ?? "";
            bool query = a == "recall_fact" || a == "recall_task" || a == "recall_completion" || a == "recall_origin" || a == "recall_original_due";
            if (!manual && (!Valid(op.quote, 500) || input.IndexOf(op.quote, StringComparison.OrdinalIgnoreCase) < 0)) { notes.Add("Rejected " + a + ": no matching user quote."); return null; }
            if (!manual && a == "complete" && SupportingClauseMatches(input, op.quote, NotCompleted))
            { notes.Add("Rejected complete: source indicates intention, uncertainty or non-completion; ask for confirmation."); return null; }
            if (!manual && a == "add_task" && SupportingClauseMatches(input, op.quote, NameRequest))
            { notes.Add("Rejected add_task: possible request to change preferred name; ask for clarification."); return null; }
            Record r = null;
            if (a == "set_fact")
            {
                if (!Valid(op.topic, 80) || !Valid(op.value, 300)) { notes.Add("Rejected invalid fact."); return null; }
                r = Fact(op.topic);
                if (r == null) { r = New("fact", op.topic, op.value.Trim(), source); Revise(r, source, "Created: " + r.Value); }
                else if (!Same(r.Value, op.value)) { string old = r.Value; r.Value = op.value.Trim(); Revise(r, source, "Corrected '" + old + "' to '" + r.Value + "'."); }
                else notes.Add("Fact already current.");
            }
            else if (a == "add_task")
            {
                if (!Valid(op.topic, 120) || !DueSlot(op, out int due)) { notes.Add("Rejected invalid task or deadline."); return null; }
                r = Records.LastOrDefault(x => x.Kind == "task" && x.Done < 0 && Same(x.Topic, op.topic));
                if (r != null) { notes.Add("Existing pending task; use schedule to change deadline."); }
                else { r = New("task", op.topic, "", source); r.Due = due; SetFirstDue(r, due, source); Revise(r, source, "Planned for " + Time(due)); }
            }
            else if (a == "schedule" || a == "complete" || a == "not_done")
            {
                r = ResolveTask(op, false);
                if (r == null) { notes.Add("Rejected " + a + ": no unique outstanding task."); return null; }
                if (a == "schedule")
                {
                    if (!DueSlot(op, out int due) || due < 0) { notes.Add("Rejected invalid schedule."); return null; }
                    if (r.Due == due) notes.Add("Deadline already current.");
                    else { Revise(r, source, "Rescheduled from " + Time(r.Due) + " to " + Time(due)); r.Due = due; SetFirstDue(r, due, source); }
                }
                else if (a == "complete") { r.Done = Now; Revise(r, source, "User reported completion at " + Time(Now) + (r.Missed ? " after missed deadline." : ".")); }
                else Revise(r, source, "User reported not completed; remains outstanding.");
            }
            else if (query)
            {
                if (a == "recall_fact") r = string.IsNullOrWhiteSpace(op.id) ? Fact(op.topic) : ById(op.id);
                else if (a == "recall_completion")
                {
                    var match = ById(op.id);
                    string topic = match != null && match.Kind == "task" ? match.Topic : op.topic;
                    r = Records.Where(x => x.Kind == "task" && x.Done >= 0 && Same(x.Topic, topic)).OrderByDescending(x => x.Done).FirstOrDefault();
                }
                else if (a == "recall_origin")
                    r = string.IsNullOrWhiteSpace(op.id) ? Records.LastOrDefault(x => Same(x.Topic, op.topic)) : ById(op.id);
                else r = string.IsNullOrWhiteSpace(op.id) ? Records.LastOrDefault(x => x.Kind == "task" && Same(x.Topic, op.topic)) : ById(op.id);
                if (r != null && a != "recall_origin" && (a == "recall_fact" ? r.Kind != "fact" : r.Kind != "task")) r = null;
                if (r == null) { notes.Add("Lookup " + a + " / " + op.topic + ": no matching record."); return "I don't have that information yet" + (string.IsNullOrWhiteSpace(op.topic) ? "." : " (" + op.topic + ")."); }
                used.Add(r.Id);
                if (a == "recall_origin")
                {
                    notes.Add("Retrieved " + r.Id + " original source " + r.Source);
                    return "You first told me about " + r.Topic + " on " + Time(r.CreatedAt) + ".";
                }
                if (a == "recall_original_due")
                {
                    notes.Add("Retrieved " + r.Id + " first deadline from " + (r.OriginalDueSource ?? r.Source));
                    return r.OriginalDue < 0 ? "You haven't set a deadline for " + r.Topic + " yet." : "Your first deadline for " + r.Topic + " was " + Time(r.OriginalDue) + ".";
                }
                notes.Add("Retrieved " + r.Id + " from " + r.Changed);
                if (a == "recall_completion") return "You last told me you completed " + r.Topic + " on " + Time(r.Done) + ".";
                if (a == "recall_fact") return "You told me your " + r.Topic + " is " + r.Value + ".";
                return r.Summary(Now) + ".";
            }
            else { notes.Add("Ignored unsupported operation: " + a); return null; }
            if (r != null) { used.Add(r.Id); notes.Add(a + " -> " + r.Id + " | " + r.Summary(Now) + " | source " + r.Changed); }
            return null;
        }
        public void Process(AgentTurn turn, string input, string source, bool manual = false)
        {
            var used = new List<string>(); var notes = new List<string>(); var answers = new List<string>();
            foreach (var op in (turn.operations ?? Array.Empty<Operation>()).Take(12))
            { string answer = Apply(op, input, source, used, notes, manual); if (answer != null) answers.Add(answer); }
            var cited = (turn.memoryIds ?? Array.Empty<string>()).Where(id => ById(id) != null).Distinct().ToList();
            string clarification = notes.Any(n => n.StartsWith("Rejected complete: source")) ? "Have you already completed that task, or are you planning to do it?" : notes.Any(n => n.StartsWith("Rejected add_task: possible")) ? "Do you want me to call you by a different name, or are you planning to call someone?" : notes.Any(n => n.StartsWith("Rejected")) ? "I couldn't safely record part of that. Could you clarify?" : "";
            string reply = answers.Count > 0 ? string.Join("\n", answers) + (clarification.Length > 0 ? "\n" + clarification : "") : clarification.Length > 0 ? clarification : string.IsNullOrWhiteSpace(turn.reply) ? "Thanks for telling me." : turn.reply.Trim();
            Reply(reply, (manual ? "Offline / structured" : "Gemini / proposed operations") + " | " + source + "\nUser: " + input + "\n" + (notes.Count == 0 ? "No memory changes or explicit lookup." : string.Join("\n", notes)) + "\nC# processed IDs: " + (used.Count == 0 ? "none" : string.Join(", ", used.Distinct())) + "\nModel-reported references: " + (cited.Count == 0 ? "none" : string.Join(", ", cited)) + (answers.Count > 0 ? "\nExplicit recall answered from C# records." : ""));
        }
        public string Export()
        {
            var b = new StringBuilder("Mira / VGP338 / simulated data\n\nTRANSCRIPT\n");
            foreach (var m in Messages) b.AppendLine(m.Time + " | Session " + m.Session + " | " + m.Speaker + ": " + m.Text);
            b.AppendLine("\nEVENTS"); foreach (var e in Events) b.AppendLine(e);
            b.AppendLine("\nMEMORIES"); foreach (var r in Records) { b.AppendLine(r.Id + " | " + r.Summary(Now) + " | source " + r.Source); foreach (var h in r.History) b.AppendLine(h); }
            b.AppendLine("\nTRACES"); foreach (var t in traces) b.AppendLine(t + "\n"); return b.ToString();
        }
    }
}
