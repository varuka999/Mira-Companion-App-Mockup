using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CompanionDemo
{
    public sealed class PrototypeUI : MonoBehaviour
    {
        private MemorySystem game = new MemorySystem();
        private string apiKey = "", model = GeminiClient.DefaultModel, input = "", notice = "Choose AI settings to connect Gemini, or use offline mode.", connection = "Offline";
        private bool gemini, busy, settings, showPrompt, confirmReset;
        private int tab, offlineAction, dayOffset = 0, duePhase = 2;
        private string topic = "", value = "", lastPrompt = "", lastRaw = "";
        private Vector2 chatScroll, listScroll, settingsScroll;
        private Action pending;
        private Texture2D bg, surface, card, accent, field, userBubble;
        private GUIStyle title, heading, body, muted, tiny, button, selected, panelStyle, cardStyle, userStyle, fieldStyle, warning;
        private readonly Color ink = new Color32(235, 239, 247, 255), dim = new Color32(163, 177, 197, 255);
        private readonly string[] actions = { "Plan task", "Schedule task", "Complete task", "Not done", "Tell / correct fact", "Recall fact", "Recall task", "Last completion", "First mention", "First deadline" };
        private readonly string[] operations = { "add_task", "schedule", "complete", "not_done", "set_fact", "recall_fact", "recall_task", "recall_completion", "recall_origin", "recall_original_due" };
        private static Texture2D Solid(Color c) { var t = new Texture2D(1,1); t.hideFlags = HideFlags.HideAndDontSave; t.SetPixel(0,0,c); t.Apply(); return t; }
        private GUIStyle Label(int size, Color c, bool bold = false) => new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = true, richText = false, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, normal = { textColor = c }, padding = new RectOffset(0,0,3,3) };
        private GUIStyle Box(Texture2D t, int pad) => new GUIStyle(GUI.skin.box) { normal = { background = t }, padding = new RectOffset(pad,pad,pad,pad), margin = new RectOffset(0,0,0,0) };
        private void Init()
        {
            if (title != null) return;
            bg = Solid(new Color32(16,20,29,255)); surface = Solid(new Color32(25,32,44,255)); card = Solid(new Color32(35,44,59,255)); accent = Solid(new Color32(70,91,132,255)); field = Solid(new Color32(15,21,31,255)); userBubble = Solid(new Color32(52,69,105,255));
            title = Label(29, ink, true); heading = Label(19, ink, true); body = Label(16, ink); muted = Label(13, dim); tiny = Label(12, dim); warning = Label(13, new Color32(245,186,143,255));
            panelStyle = Box(surface,14); cardStyle = Box(card,11); userStyle = Box(userBubble,11);
            button = new GUIStyle(GUI.skin.button) { fontSize=14, wordWrap=true, padding=new RectOffset(8,8,6,6), margin=new RectOffset(2,2,2,2), normal={background=card,textColor=ink}, hover={background=accent,textColor=ink}, active={background=accent,textColor=Color.white}, focused={background=accent,textColor=ink} };
            selected = new GUIStyle(button) { normal={background=accent,textColor=Color.white} };
            fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize=16, padding=new RectOffset(9,9,8,8), normal={background=field,textColor=ink}, focused={background=field,textColor=Color.white}, hover={background=field,textColor=ink} };
        }
        private void Defer(Action a) { pending = a; }
        private void Bottom() { chatScroll.y = 100000; }
        private void OnGUI()
        {
            if (Event.current.type == EventType.Layout && pending != null) { var a = pending; pending = null; a(); }
            Init(); GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),bg);
            float scale = Mathf.Min(Screen.width / 480f, Screen.height / 820f); if (scale <= 0) return;
            var old = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 480*scale)/2,(Screen.height - 820*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            GUILayout.BeginArea(new Rect(12,10,456,800),panelStyle);
            GUILayout.BeginHorizontal(); GUILayout.BeginVertical(); GUILayout.Label("mira.",title); GUILayout.Label("YOUR DAILY COMPANION  /  VGP338",tiny); GUILayout.EndVertical();
            if (GUILayout.Button(settings ? "Back" : "AI settings",button,GUILayout.Width(100),GUILayout.Height(36))) Defer(()=>settings=!settings);
            GUILayout.EndHorizontal(); GUILayout.Label(MemorySystem.Time(game.Now) + "  |  " + (game.Open ? "Session " + game.Session : "App closed") + "  |  " + connection,muted);
            GUILayout.Space(6);
            GUI.enabled = !busy;
            if (settings) DrawSettings();
            else
            {
                if (tab == 0) DrawChat(); else if (tab == 1) DrawTasks(); else DrawMemory();
                GUILayout.BeginHorizontal();
                foreach (var pair in new[]{"Chat","Tasks","Memory"}.Select((name,i)=>new {name,i}))
                    if (GUILayout.Button(pair.name,tab==pair.i?selected:button,GUILayout.Height(38))) { int i=pair.i; Defer(()=>{tab=i;listScroll=Vector2.zero;}); }
                GUILayout.EndHorizontal();
            }
            GUI.enabled = true;
            GUILayout.Label(busy ? "Mira is thinking..." : notice, busy ? muted : warning, GUILayout.Height(36));
            GUILayout.EndArea(); GUI.matrix=old;
        }
        private void DrawChat()
        {
            if (!game.Open)
            {
                GUILayout.FlexibleSpace(); GUILayout.Label("A little more time for what matters.",heading); GUILayout.Label("Simulate time passing, then open the app for a fresh check-in. No real notifications or background activity.",body);
                GUILayout.Space(12); if (GUILayout.Button("Open app",selected,GUILayout.Height(48))) Defer(OpenSession);
                GUILayout.BeginHorizontal(); if (GUILayout.Button("Next time slot",button,GUILayout.Height(40))) Defer(()=>game.Advance(1)); if (GUILayout.Button("+1 day",button,GUILayout.Height(40))) Defer(()=>game.Advance(3)); if (GUILayout.Button("+3 days",button,GUILayout.Height(40))) Defer(()=>game.Advance(9)); GUILayout.EndHorizontal(); GUILayout.FlexibleSpace(); return;
            }
            GUILayout.BeginHorizontal(); GUILayout.Label("Check-in",heading); GUILayout.FlexibleSpace(); if (GUILayout.Button("Close app",button,GUILayout.Width(105),GUILayout.Height(32))) Defer(()=>game.Close()); GUILayout.EndHorizontal();
            chatScroll=GUILayout.BeginScrollView(chatScroll,false,false,GUILayout.ExpandHeight(true));
            foreach(var m in game.Messages.Where(m=>m.Session==game.Session))
            {
                GUILayout.BeginHorizontal(); if(m.Speaker=="You") GUILayout.Space(36);
                GUILayout.BeginVertical(m.Speaker=="You"?userStyle:cardStyle,GUILayout.ExpandWidth(true)); GUILayout.Label(m.Speaker+"  /  "+m.Time,tiny); GUILayout.Label(m.Text,body); GUILayout.EndVertical();
                if(m.Speaker!="You") GUILayout.Space(36); GUILayout.EndHorizontal(); GUILayout.Space(6);
            }
            GUILayout.EndScrollView();
            if (gemini)
            {
                GUI.SetNextControlName("message"); input=GUILayout.TextField(input,1000,fieldStyle,GUILayout.Height(42));
                bool enter=Event.current.type==EventType.KeyDown && (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl()=="message" && !busy;
                if (GUILayout.Button("Send message",selected,GUILayout.Height(40)) || enter) { if(enter) Event.current.Use(); string text=input.Trim(); if(text.Length>0) Defer(()=>{input="";StartCoroutine(Send(text,false));}); }
            }
            else DrawOffline();
        }
        private void DrawOffline()
        {
            GUILayout.Label("Offline interactions",muted);
            int chosen=GUILayout.SelectionGrid(offlineAction,actions,2,button,GUILayout.Height(140)); if(chosen!=offlineAction) Defer(()=>offlineAction=chosen);
            GUILayout.Label(offlineAction==4 || offlineAction==5 ? "Fact topic (e.g. name)" : offlineAction==8 ? "Fact/task topic or memory ID" : "Task title or memory ID",tiny);
            topic=GUILayout.TextField(topic,120,fieldStyle,GUILayout.Height(32));
            if(offlineAction==4) value=GUILayout.TextField(value,300,fieldStyle,GUILayout.Height(32));
            if(offlineAction<=1)
            {
                GUILayout.BeginHorizontal(); GUILayout.Label(dayOffset<0?"Unscheduled":"Due in "+dayOffset+" day(s)",muted,GUILayout.Width(170));
                if(GUILayout.Button("-",button,GUILayout.Width(42))) dayOffset=Math.Max(-1,dayOffset-1); if(GUILayout.Button("+",button,GUILayout.Width(42))) dayOffset=Math.Min(365,dayOffset+1); GUILayout.EndHorizontal();
                duePhase=GUILayout.SelectionGrid(duePhase,new[]{"Morning","Afternoon","Evening"},3,button,GUILayout.Height(30));
            }
            if(GUILayout.Button("Confirm",selected,GUILayout.Height(36)) && !string.IsNullOrWhiteSpace(topic)) Defer(OfflineTurn);
        }
        private void OfflineTurn()
        {
            string action=operations[offlineAction]; string label=topic.Trim(); string msg=actions[offlineAction]+": "+label+(offlineAction==4?" = "+value:"")+(offlineAction<=1?" / "+(dayOffset<0?"unscheduled":MemorySystem.Time((game.Day+dayOffset-1)*3+duePhase)):"");
            var op=new Operation{action=action,topic=label,id=game.ById(label)!=null?label:"",value=value,day=dayOffset<0?-1:game.Day+dayOffset,phase=dayOffset<0?-1:duePhase};
            string source=game.User(msg); game.Process(new AgentTurn{reply=offlineAction==2?"Nice, that's one thing done!":offlineAction==3?"Still on the list, then. Let's try again later.":"I've recorded that.",operations=new[]{op}},msg,source,true); Bottom();
        }
        private void OpenSession()
        {
            game.Begin(); if(gemini) StartCoroutine(Send("",true)); else { var ids=game.CheckIn().Select(r=>r.Id).Concat(game.Fact("name")!=null?new[]{game.Fact("name").Id}:Array.Empty<string>()); game.Reply(game.Greeting(),"Offline check-in | retrieved: "+string.Join(", ",ids)); Bottom(); }
        }
        private IEnumerator Send(string text,bool opening)
        {
            busy=true; string source=opening?game.Event("Proactive check-in requested."):game.User(text); Bottom();
            lastPrompt=GeminiClient.Prompt(game,text,opening); lastRaw=""; string answer=null,error=null;
            yield return GeminiClient.Generate(apiKey,model,lastPrompt,true,(a,e)=>{answer=a;error=e;});
            lastRaw=answer??""; AgentTurn turn=null;
            if(error==null) { try { turn=JsonUtility.FromJson<AgentTurn>(answer); } catch(Exception) {} }
            if(turn==null || string.IsNullOrWhiteSpace(turn.reply) || turn.operations==null || turn.memoryIds==null)
            {
                connection="AI error"; notice=error??"Invalid structured response; retry or switch to offline.";
                game.Reply(opening?game.Greeting():"I couldn't process that message just now. Please try again, or switch to offline mode.","Gemini error | "+source+" | "+notice+" | No memory changes.");
            }
            else
            {
                connection="Gemini connected"; notice="";
                if(opening)
                {
                    var ids=game.CheckIn().Select(r=>r.Id).Concat(game.Fact("name")!=null?new[]{game.Fact("name").Id}:Array.Empty<string>());
                    game.Reply(turn.reply,"Gemini check-in | "+source+" | C# selected: "+string.Join(", ",ids)+" | Model-reported references: "+string.Join(", ",turn.memoryIds.Where(id=>game.ById(id)!=null))+" | No writes allowed.");
                }
                else game.Process(turn,text,source);
            }
            busy=false; Bottom();
        }
        private void DrawTasks()
        {
            GUILayout.Label("Your tasks",heading); GUILayout.Label("Pending, overdue and completed plans. Completion is based on what you report.",muted);
            listScroll=GUILayout.BeginScrollView(listScroll,GUILayout.ExpandHeight(true));
            var tasks=game.Records.Where(r=>r.Kind=="task").OrderBy(r=>r.Done>=0).ThenBy(r=>r.Due<0?int.MaxValue:r.Due).ToList();
            if(tasks.Count==0) GUILayout.Label("No tasks yet. Tell Mira what you plan to do.",body);
            foreach(var r in tasks) { GUILayout.BeginVertical(cardStyle); GUILayout.Label(r.Topic,heading); GUILayout.Label(r.Status(game.Now)+"  |  "+r.Id,muted); GUILayout.Label("Due: "+MemorySystem.Time(r.Due),body); if(r.Done>=0) GUILayout.Label("Reported complete: "+MemorySystem.Time(r.Done),muted); if(r.Missed) GUILayout.Label("A deadline was missed.",warning); GUILayout.EndVertical(); GUILayout.Space(6); }
            GUILayout.EndScrollView();
        }
        private void DrawMemory()
        {
            GUILayout.Label("Memory inspector",heading); GUILayout.Label(game.Records.Count+" records / "+game.Events.Count+" events",muted);
            listScroll=GUILayout.BeginScrollView(listScroll,GUILayout.ExpandHeight(true));
            GUILayout.BeginVertical(cardStyle); GUILayout.Label("Latest response trace",heading); GUILayout.Label(game.Trace,body); GUILayout.EndVertical(); GUILayout.Space(6);
            foreach(var r in game.Records) { GUILayout.BeginVertical(cardStyle); GUILayout.Label(r.Id+" / "+r.Kind+" / "+r.Source,muted); GUILayout.Label(r.Summary(game.Now),body); foreach(var h in r.History) GUILayout.Label(h,tiny); GUILayout.EndVertical(); GUILayout.Space(6); }
            GUILayout.Label("Event history",heading); foreach(var e in game.Events.AsEnumerable().Reverse()) GUILayout.Label(e,muted);
            if(GUILayout.Button(showPrompt?"Hide AI request/response":"Inspect last AI request/response",button,GUILayout.Height(34))) Defer(()=>showPrompt=!showPrompt);
            if(showPrompt) { GUILayout.Label(lastPrompt,muted); GUILayout.Label(lastRaw,muted); }
            GUILayout.EndScrollView();
            if(GUILayout.Button("Export transcript + evidence",selected,GUILayout.Height(38))) Defer(Export);
        }
        private void Export()
        {
            try { string path=Path.Combine(Application.persistentDataPath,"MiraEvidence_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt"); File.WriteAllText(path,game.Export()); notice="Exported: "+path; Debug.Log("Mira evidence: "+path); } catch(Exception e) { notice="Export failed: "+e.Message; }
        }
        private void DrawSettings()
        {
            settingsScroll=GUILayout.BeginScrollView(settingsScroll,GUILayout.ExpandHeight(true));
            GUILayout.Label("AI connection",heading); GUILayout.Label("Gemini is optional. Your key stays in memory for this Play session. Conversation text and remembered data are sent to Google when enabled; use fictional test data.",body);
            GUILayout.Label("API key",muted); apiKey=GUILayout.PasswordField(apiKey,'•',256,fieldStyle,GUILayout.Height(38)); GUILayout.Label("Model",muted); model=GUILayout.TextField(model,100,fieldStyle,GUILayout.Height(38));
            if(GUILayout.Button("Connect / test Gemini",selected,GUILayout.Height(42))) Defer(()=>StartCoroutine(TestConnection()));
            if(GUILayout.Button("Use offline mode",button,GUILayout.Height(38))) Defer(()=>{gemini=false;connection="Offline";notice="Offline mode selected.";});
            GUILayout.Label(connection,heading); GUILayout.Label(notice,muted); GUILayout.Space(15); GUILayout.Label("Simulation",heading);
            if(GUILayout.Button(confirmReset?"Confirm reset (erase session)":"Reset prototype",button,GUILayout.Height(38))) Defer(()=>{if(confirmReset){game=new MemorySystem();confirmReset=false;lastPrompt=lastRaw="";input=topic=value="";notice="Session reset.";tab=0;settings=false;}else confirmReset=true;});
            GUILayout.EndScrollView();
        }
        private IEnumerator TestConnection()
        {
            busy=true; string answer=null,error=null; connection="Testing...";
            yield return GeminiClient.Generate(apiKey,model,"Return a JSON object with reply equal to Ready, empty operations, empty memoryIds.",true,(a,e)=>{answer=a;error=e;});
            AgentTurn turn=null; if(error==null) {try {turn=JsonUtility.FromJson<AgentTurn>(answer);}catch(Exception){}}
            gemini=turn!=null && !string.IsNullOrWhiteSpace(turn.reply) && turn.operations!=null && turn.memoryIds!=null;
            connection=gemini?"Gemini connected":"Offline / test failed"; notice=gemini?"Connection verified. Return to Chat and open the app.":error??"Structured response test failed."; busy=false;
        }
    }
}
