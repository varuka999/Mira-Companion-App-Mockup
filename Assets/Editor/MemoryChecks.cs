using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CompanionDemo;

public static class MemoryChecks
{
    private static void Require(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
    private static Operation Op(string action,string topic,string value="",int day=-1,int phase=-1,string id="",string quote="test") => new Operation{action=action,topic=topic,value=value,day=day,phase=phase,id=id,quote=quote};
    private static void Turn(MemorySystem m,params Operation[] ops) { string input="test"; string source=m.User(input); m.Process(new AgentTurn{reply="Acknowledged.",operations=ops,memoryIds=Array.Empty<string>()},input,source); }
    private static void TurnText(MemorySystem m,string input,params Operation[] ops) { string source=m.User(input); m.Process(new AgentTurn{reply="Acknowledged.",operations=ops,memoryIds=Array.Empty<string>()},input,source); }
    private static MemorySystem Start() { var m=new MemorySystem(); m.Begin(); return m; }
    private static void Correction() { var m=Start(); Turn(m,Op("set_fact","name","Sam")); string id=m.Fact("name").Id; Turn(m,Op("set_fact","name","Alex")); m.Close();m.Advance(1);m.Begin();Turn(m,Op("recall_fact","name")); Require(m.Fact("name").Id==id && m.Fact("name").Value=="Alex" && m.Fact("name").History.Any(h=>h.Contains("Sam")) && m.Messages.Last().Text.Contains("Alex"),"Correction or history failed"); }
    private static void Multiple() { var m=Start();Turn(m,Op("set_fact","name","Alex"),Op("add_task","laundry",day:1,phase:1),Op("add_task","fix shelf"));Require(m.Records.Count==3,"Multiple operations lost");Turn(m,Op("schedule","fix shelf",day:1,phase:2));Require(m.Records.Last().Due==2,"Follow-up scheduling failed"); }
    private static MemorySystem Commitment() { var m=Start();Turn(m,Op("add_task","return borrowed book",day:1,phase:2));return m; }
    private static void Outcomes() { var a=Commitment();var b=Commitment(); a.Close();a.Advance(2);a.Begin();Turn(a,Op("complete","return borrowed book"));b.Close();b.Advance(3);b.Begin();Require(a.Records[0].Status(a.Now)=="Completed" && !a.Records[0].Missed,"On-time completion failed");Require(b.Records[0].Status(b.Now)=="Overdue" && b.Records[0].Missed,"Missed commitment failed");Turn(b,Op("complete","return borrowed book"));Require(b.Records[0].Status(b.Now)=="Completed late" && b.Records[0].Missed,"Late completion lost missed history"); }
    private static void Unknown() { var m=Start();Turn(m,Op("recall_fact","hometown"));Require(m.Records.Count==0 && m.Trace.Contains("no matching record") && m.Messages.Last().Text.Contains("don't have"),"Unknown information invented"); }
    private static void CheckIn() { var m=Start();Turn(m,Op("add_task","laundry",day:1,phase:1),Op("add_task","fix shelf",day:1,phase:2),Op("add_task","throw out boxes",day:4,phase:2)); m.Close();m.Advance(2);m.Begin();Turn(m,Op("complete","laundry"),Op("not_done","fix shelf"));m.Close();m.Advance(7);m.Begin();var due=m.CheckIn();Require(due.Count==2 && due.Any(r=>r.Topic=="throw out boxes") && due.Any(r=>r.Topic=="fix shelf"),"Wrong check-in tasks");Turn(m,Op("recall_completion","laundry"));Require(m.Messages.Last().Text.Contains("Day 1, Evening"),"Incorrect completion recall"); }
    private static void Validation() { var m=Start();Turn(m,Op("set_fact","name","fake",quote:"not in message"),Op("add_task","invalid",day:0,phase:2),Op("complete","unknown"));Require(m.Records.Count==0 && m.Trace.Contains("Rejected"),"Invalid operations mutated state"); }
    private static void RepeatTask() { var m=Start();Turn(m,Op("add_task","laundry"),Op("complete","laundry"));m.Close();m.Advance(3);m.Begin();Turn(m,Op("add_task","laundry"),Op("complete","laundry"));Turn(m,Op("recall_completion","laundry"));Require(m.Records.Count==2 && m.Messages.Last().Text.Contains("Day 2, Morning"),"Repeated task recall failed"); }
    private static void CompletionIntent()
    {
        var m=Start(); Turn(m,Op("add_task","trash"),Op("add_task","laundry"));
        TurnText(m,"I'll throw out the trash now. I finished the laundry.",Op("complete","trash",quote:"throw out the trash now."),Op("complete","laundry",quote:"I finished the laundry"));
        Require(m.Records[0].Done<0 && m.Records[1].Done==m.Now && m.Trace.Contains("Rejected complete"),"Future intention was recorded as completion, or valid completion lost");
        TurnText(m,"I didn't do it.",Op("complete","trash",quote:"do it"));
        Require(m.Records[0].Done<0,"Negated completion accepted");
        TurnText(m,"I threw out the trash.",Op("complete","trash",quote:"I threw out the trash"));
        Require(m.Records[0].Done==m.Now,"Valid completion rejected");
    }
    private static void AmbiguousName()
    {
        var m=Start(); Turn(m,Op("set_fact","name","Sam"));
        TurnText(m,"Also, please call my Alex now.",Op("add_task","call Alex",quote:"call my Alex now"));
        Require(m.Records.Count==1 && m.Fact("name").Value=="Sam" && m.Trace.Contains("possible request"),"Ambiguous name request created a task");
        TurnText(m,"My name is Alex now.",Op("set_fact","name","Alex",quote:"My name is Alex now"));
        Require(m.Fact("name").Value=="Alex","Clear name correction failed");
        TurnText(m,"I need to call Alex.",Op("add_task","call Alex",quote:"I need to call Alex"));
        Require(m.Records.Count==2,"Genuine call task was rejected");
    }
    private static void OriginalHistory()
    {
        var m=Start();Turn(m,Op("add_task","shelf"));var r=m.Records[0];string first=r.Source;
        m.Close();m.Advance(1);m.Begin();Turn(m,Op("schedule","shelf",day:1,phase:2));string firstDue=r.Changed;
        Turn(m,Op("schedule","shelf",day:2,phase:0));string latest=r.Changed;
        int revisions=r.History.Count;Turn(m,Op("schedule","shelf",day:2,phase:0));Require(r.History.Count==revisions && r.Changed==latest,"Unchanged deadline rewrote history");
        Turn(m,Op("recall_origin","shelf"));Require(m.Messages.Last().Text.Contains("Day 1, Morning") && m.Trace.Contains("original source "+first),"Origin recall failed");
        Turn(m,Op("recall_original_due","shelf"));Require(m.Messages.Last().Text.Contains("Day 1, Evening") && m.Trace.Contains("first deadline from "+firstDue),"Original deadline recall failed");
        Turn(m,Op("recall_task","shelf"));Require(m.Messages.Last().Text.Contains("Day 2, Morning") && m.Trace.Contains("from "+latest),"Current deadline recall failed");
    }
    [MenuItem("Mira/Run Memory Checks")]
    public static void Run() { var tests=new Dictionary<string,Action>{{"Correction and persistence",Correction},{"Multi-operation extraction result",Multiple},{"Same-start deadline outcomes",Outcomes},{"Unknown information",Unknown},{"Multi-day proactive recall",CheckIn},{"Rejected operations",Validation},{"Repeated completion history",RepeatTask},{"Future versus completed",CompletionIntent},{"Ambiguous name request",AmbiguousName},{"Original history and deadline",OriginalHistory}};int passed=0;foreach(var t in tests){try{t.Value();passed++;Debug.Log("PASS: "+t.Key);}catch(Exception e){Debug.LogError("FAIL: "+t.Key+" | "+e.Message);}}Debug.Log("Mira memory checks: "+passed+" / "+tests.Count+" passed."); }
}
