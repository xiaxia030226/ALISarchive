using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static SkyDeck.SkillLabels;

namespace SkyDeck
{
    // 管理编辑窗口、资源选择、预览、撤销、保存及运行轨迹。
    [CustomEditor(typeof(SkillGraph))]
    internal sealed class SkillGraphInspector : Editor
    {
        public override void OnInspectorGUI(){
            var g=(SkillGraph)target;
            EditorGUILayout.LabelField("技能图",g.name);
            EditorGUILayout.LabelField("触发方式",Events[(int)g.trigger]);
            if(!g.Compile(out _,out var error))EditorGUILayout.HelpBox(error,MessageType.Warning);
            if(GUILayout.Button("打开技能编辑器",GUILayout.Height(32)))SkillStudio.Open(g);
        }
    }

    // Use a temporary play-mode entry point, leaving the user's editing scene open.
    [InitializeOnLoad]
    internal static class SkillPlayMode
    {
        const string Previous="SkyDeck.Skills.Previous";
        internal const string Pending="SkyDeck.Skills.Pending";
        static SkillPlayMode(){
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode||state==PlayModeStateChange.EnteredEditMode)Restore();
                if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseString(Pending);
            };
            EditorApplication.delayCall+=()=>{
                if(!EditorApplication.isPlayingOrWillChangePlaymode)Restore();
            };
        }
        static void Restore(){
            var previous=SessionState.GetString(Previous,"-");
            if(previous=="-")return;
            EditorSceneManager.playModeStartScene=previous==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(Previous);
        }
        internal static void Launch(SkillGraph graph){
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Demos/ALISGame/Scenes/SkyDeck.unity");
            if(!scene){Debug.LogError("找不到 SkyDeck 训练场");return;}
            var before=EditorSceneManager.playModeStartScene;
            SessionState.SetString(Previous,before?AssetDatabase.GetAssetPath(before):"");
            SessionState.SetString(Pending,AssetDatabase.GetAssetPath(graph));
            EditorSceneManager.playModeStartScene=scene;
            EditorApplication.EnterPlaymode();
        }
    }

    public sealed class SkillStudio : EditorWindow
    {
        const string SampleFolder="Assets/Demos/ALISGame/SkyDeck/Skills/";
        static readonly Color Surface=new Color32(28,37,52,255),Ink=new Color32(16,24,36,255),
            TextColor=new Color32(220,233,249,255),Muted=new Color32(151,174,200,255);
        [SerializeField] SkillGraph graph;
        [SerializeField] int selected;
        SkillCanvas canvas;
        VisualElement inspector,center;
        Label status,trace,live;
        Button play,detach;
        DeckBattle battle;
        int lastRun=-1,pinned;
        Button prev,next,follow;
        bool stale;
        [MenuItem("Sky Deck/技能编辑器")]
        public static void ShowStudio()=>Open(Selection.activeObject as SkillGraph);
        [OnOpenAsset]
        static bool HandleOpen(int instance,int line){
            if(!(EditorUtility.InstanceIDToObject(instance) is SkillGraph asset))return false;
            Open(asset);return true;
        }
        public static void Open(SkillGraph asset){
            var w=GetWindow<SkillStudio>();
            if(asset)w.Switch(asset);
            w.Show();w.Focus();
        }
        void OnEnable(){
            titleContent=new GUIContent("技能编辑器");
            minSize=new Vector2(900,500);
            Undo.undoRedoPerformed+=AfterUndo;
        }
        void OnDisable(){
            Undo.undoRedoPerformed-=AfterUndo;
            if(battle&&battle.PreviewSkill!=null)battle.SetPreview(null);
        }
        void AfterUndo(){
            if(!graph||center==null)return;
            stale=true;Rebuild(false);
        }
        void Switch(SkillGraph asset){
            if(!asset)return;
            graph=asset;selected=0;
            if(rootVisualElement.childCount>0)CreateGUI();
        }
        static Label Caption(VisualElement parent,string value,Color color,int size=12){
            var t=new Label(value);
            t.style.color=color;t.style.fontSize=size;t.style.unityTextAlign=TextAnchor.MiddleLeft;
            t.style.marginLeft=8;t.style.marginRight=6;t.style.minHeight=24;
            parent.Add(t);return t;
        }
        static Button ActionButton(VisualElement parent,string text,Action run,bool primary=false){
            var b=new Button(run){text=text};
            b.style.height=27;b.style.paddingLeft=b.style.paddingRight=9;
            b.style.color=primary?Ink:TextColor;
            b.style.backgroundColor=primary?Cyan:(Color)new Color32(48,63,83,255);
            if(primary)b.style.unityFontStyleAndWeight=FontStyle.Bold;
            parent.Add(b);return b;
        }
        static VisualElement Strip(VisualElement parent,int height){
            var row=new VisualElement();parent.Add(row);
            row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;
            row.style.height=height;row.style.flexShrink=0;row.style.backgroundColor=Surface;
            return row;
        }
        static ScrollView Side(VisualElement parent,int width){
            var side=new ScrollView();parent.Add(side);
            side.style.width=width;side.style.flexShrink=0;side.style.backgroundColor=Surface;
            side.style.paddingLeft=5;side.style.paddingRight=5;side.style.paddingTop=8;
            return side;
        }
        public void CreateGUI(){
            var root=rootVisualElement;root.Clear();
            if(!graph)graph=AssetDatabase.LoadAssetAtPath<SkillGraph>(SampleFolder+"ArcRelay.asset");
            root.style.backgroundColor=Ink;
            var top=Strip(root,44);
            Caption(top,"SKILL   /   技能图",Cyan,14).style.unityFontStyleAndWeight=FontStyle.Bold;
            var picker=new ObjectField{objectType=typeof(SkillGraph),allowSceneObjects=false,value=graph};
            picker.style.width=158;top.Add(picker);
            picker.RegisterValueChangedCallback(e=>{
                if(e.newValue)Switch((SkillGraph)e.newValue);else picker.SetValueWithoutNotify(graph);
            });
            ActionButton(top,"新建",()=>CreateGraph(false));
            ActionButton(top,"另存为",()=>CreateGraph(true));
            ActionButton(top,"保存",Save);
            ActionButton(top,"居中",()=>canvas?.FrameAll());
            var spacer=new VisualElement();spacer.style.flexGrow=1;top.Add(spacer);
            detach=ActionButton(top,"卸下预览",()=>{if(battle)battle.SetPreview(null);RefreshTrace(true);});
            play=ActionButton(top,"运行训练场",Run,true);
            if(!graph){play.SetEnabled(false);return;}
            var main=Strip(root,0);main.style.flexGrow=1;main.style.alignItems=Align.Stretch;
            var library=Side(main,152);
            Caption(library,"示例技能",Cyan);
            Sample(library,"连锁电弧","ArcRelay");
            Sample(library,"闪避爆发","DodgeBurst");
            Sample(library,"脉冲力场  ·  G","PulseField");
            Caption(library,"冒险行为核心",Cyan).style.marginTop=10;
            var catalog=GameplayCatalog.Load();
            if(catalog)foreach(var core in catalog.cores)
                if(core.graph) ActionButton(library,core.title,()=>Switch(core.graph));
            Caption(library,"冒险按槽位触发\n入口仅用于预览",Muted);
            Caption(library,"条件",Gold).style.marginTop=10;
            foreach(SkillOp op in Enum.GetValues(typeof(SkillOp))){
                if(op==SkillOp.Trigger)continue;
                if(op==SkillOp.Arc)Caption(library,"效果",Mint).style.marginTop=10;
                var b=ActionButton(library,"＋   "+Ops[(int)op],()=>canvas.InsertStep(op,canvas.Center));
                b.style.unityTextAlign=TextAnchor.MiddleLeft;b.tooltip=SkillLabels.Help[(int)op];
            }
            center=new VisualElement();center.style.flexGrow=1;center.style.minWidth=0;main.Add(center);
            var right=Side(main,242);
            Caption(right,"节点参数",Cyan,13);
            inspector=new VisualElement();right.Add(inspector);
            inspector.style.paddingLeft=8;inspector.style.paddingRight=8;
            Caption(right,"运行追踪",Mint,13).style.marginTop=20;
            live=Caption(right,"等待训练场",Muted);
            var timeline=Strip(right,34);
            prev=ActionButton(timeline,"上一次",()=>Browse(-1));
            next=ActionButton(timeline,"下一次",()=>Browse(1));
            follow=ActionButton(timeline,"实时",()=>Browse(0));
            trace=Caption(right,"",TextColor);trace.style.whiteSpace=WhiteSpace.Normal;
            var foot=Strip(root,30);
            status=Caption(foot,"",Mint);
            var hint=Caption(foot,"右键添加   ·   拖端口连线   ·   Delete 删除   ·   Ctrl+S 保存",Muted,11);
            hint.style.flexGrow=1;hint.style.unityTextAlign=TextAnchor.MiddleRight;
            root.UnregisterCallback<KeyDownEvent>(Shortcut);
            root.RegisterCallback<KeyDownEvent>(Shortcut);
            Rebuild(true);
        }
        void Shortcut(KeyDownEvent evt){
            if(evt.actionKey&&evt.keyCode==KeyCode.S){Save();evt.StopPropagation();}
        }
        void Sample(VisualElement parent,string title,string file){
            ActionButton(parent,title,()=>Switch(AssetDatabase.LoadAssetAtPath<SkillGraph>(SampleFolder+file+".asset")));
        }
        void CreateGraph(bool copy){
            var path=EditorUtility.SaveFilePanelInProject("保存技能图",copy&&graph?graph.name+"Copy":"NewSkill","asset","选择技能图保存位置");
            if(string.IsNullOrEmpty(path))return;
            if(AssetDatabase.LoadMainAssetAtPath(path)){ShowNotification(new GUIContent("请选择未使用的资产名"));return;}
            var asset=copy&&graph?Instantiate(graph):CreateInstance<SkillGraph>();
            AssetDatabase.CreateAsset(asset,path);Switch(asset);
        }
        void Save(){
            if(!graph)return;
            AssetDatabase.SaveAssetIfDirty(graph);
            ValidateGraph();ShowNotification(new GUIContent("已保存  "+graph.name),1);
        }
        void Rebuild(bool frame){
            var offset=canvas?.viewTransform.position??Vector3.zero;
            var zoom=canvas?.viewTransform.scale??Vector3.one;
            center.Clear();
            canvas=new SkillCanvas(graph,SelectStep,Changed);
            center.Add(canvas);
            if(frame)canvas.schedule.Execute(()=>canvas?.FrameAll()).ExecuteLater(70);
            else canvas.UpdateViewTransform(offset,zoom);
            var step=graph.steps.FirstOrDefault(s=>s.id==selected)??graph.steps[0];
            canvas.AddToSelection(canvas.cards[step.id]);
            ValidateGraph();RefreshTrace(true);
        }
        void Changed(){
            EditorUtility.SetDirty(graph);stale=true;
            ValidateGraph();RefreshTrace(true);
        }
        void ValidateGraph(){
            bool ok=graph.Compile(out _,out var error);
            status.style.color=ok?Mint:Gold;
            status.text=(ok?"校验通过   ·   "+graph.steps.Count+" 个节点":error)+(EditorUtility.IsDirty(graph)?"   /   未保存":"");
            play.SetEnabled(ok);
        }
        void SelectStep(SkillStep s){
            selected=s?.id??0;inspector.Clear();
            if(s==null)return;
            Caption(inspector,Ops[(int)s.op]+"    #"+s.id,Accent(s.op),16).style.marginTop=8;
            var tip=Caption(inspector,SkillLabels.Help[(int)s.op],Muted);
            tip.style.whiteSpace=WhiteSpace.Normal;tip.style.marginBottom=12;
            void Edit(Action change){
                Undo.RecordObject(graph,"调整技能参数");change();canvas.cards[s.id].RefreshText(graph);Changed();
            }
            void Field<T>(BaseField<T> field,T current,Action<T> write){
                field.SetValueWithoutNotify(current);
                field.labelElement.style.minWidth=78;
                field.style.marginBottom=6;
                field.RegisterValueChangedCallback(e=>Edit(()=>write(e.newValue)));
                inspector.Add(field);
            }
            if(s.op==SkillOp.Trigger){
                var choices=Events.ToList();
                Field(new PopupField<string>("触发时机",choices,(int)graph.trigger),Events[(int)graph.trigger],
                    v=>graph.trigger=(SkillEvent)choices.IndexOf(v));
            }
            if(s.HasAmount)Field(new IntegerField(s.Branch?"百分比":s.op==SkillOp.RepairZone||s.op==SkillOp.Heal||s.op==SkillOp.Energy?"回复量":"伤害"){isDelayed=true},s.amount,v=>s.amount=v);
            if(s.op==SkillOp.Arc)Field(new IntegerField("跳数"){isDelayed=true},s.jumps,v=>s.jumps=v);
            if(s.HasRadius)Field(new FloatField(s.op==SkillOp.Arc?"每跳距离":"半径"){isDelayed=true},s.radius,v=>s.radius=v);
            if(s.HasSeconds)Field(new FloatField("秒数"){isDelayed=true},s.seconds,v=>s.seconds=v);
            if(s.HasColor)Field(new ColorField("特效颜色"){showAlpha=false},s.color,v=>s.color=v);
        }
        void Run(){
            if(!graph.Compile(out var plan,out _))return;
            if(!EditorApplication.isPlaying){Save();SkillPlayMode.Launch(graph);return;}
            if(!battle||!battle.InTraining){ShowNotification(new GUIContent("先停止当前场景，再运行训练场"));return;}
            battle.SetPreview(plan);stale=false;RefreshTrace(true);
        }
        void Update(){
            if(!graph||trace==null)return;
            if(EditorApplication.isPlaying&&!battle)battle=FindObjectOfType<DeckBattle>();
            if(EditorApplication.isPlaying&&battle&&battle.InTraining&&
                SessionState.GetString(SkillPlayMode.Pending,"")==AssetDatabase.GetAssetPath(graph)){
                SessionState.EraseString(SkillPlayMode.Pending);Run();
            }
            RefreshTrace(false);
        }
        void Browse(int direction){
            var plan=battle?battle.PreviewSkill:null;
            if(plan==null)return;
            pinned=direction==0?0:Mathf.Clamp((pinned==0?plan.activations:pinned)+direction,plan.FirstRun,plan.activations);
            RefreshTrace(true);
        }
        // 预览历史来自运行计划，查看某次触发不会改写技能资产。
        void RefreshTrace(bool force){
            var plan=EditorApplication.isPlaying&&battle?battle.PreviewSkill:null;
            play.text=EditorApplication.isPlaying?"应用到训练场":"运行训练场";
            detach.SetEnabled(plan!=null);
            bool current=plan!=null&&plan.asset==graph&&!stale;
            int count=current?plan.activations:-1;
            if(!force&&lastRun==count&&live.userData==plan)return;
            if(!current||live.userData!=plan||count<lastRun)pinned=0;
            live.userData=plan;lastRun=count;
            if(pinned>0&&pinned<plan.FirstRun)pinned=plan.FirstRun;
            int run=pinned==0?count:pinned;
            prev.SetEnabled(current&&run>plan.FirstRun);
            next.SetEnabled(current&&run<count);
            follow.SetEnabled(current&&pinned>0);
            foreach(var card in canvas.cards.Values)card.Mark(false,true);
            live.text=plan==null?"未挂载预览":current?(pinned==0?"实时":"回看")+"    "+run+" / "+count:"预览中   "+(plan.asset?plan.asset.name:"已移除");
            trace.text=plan==null?"点击运行训练场，然后在 Game 窗口操作。":!current?"点击应用，切换到当前编辑版本。":"等待  "+Events[(int)plan.trigger];
            if(!current||count==0)return;
            var lines=new System.Text.StringBuilder();
            foreach(var visit in plan.History(run)){
                if(!canvas.cards.TryGetValue(visit.id,out var card))continue;
                card.Mark(true,visit.passed);
                var op=card.step.op;
                lines.Append("#").Append(visit.id).Append("   ").Append(Ops[(int)op]);
                if(card.step.Branch)lines.Append(visit.passed?"   通过":"   未通过");
                if(op==SkillOp.Intercept||op==SkillOp.Split||op==SkillOp.Arc||op==SkillOp.Blast||op==SkillOp.ClearBullets)lines.Append("   × ").Append(visit.result);
                if(op==SkillOp.Heal||op==SkillOp.Energy)lines.Append("   +").Append(visit.result);
                lines.AppendLine();
            }
            trace.text=lines.ToString();
        }
    }
}
