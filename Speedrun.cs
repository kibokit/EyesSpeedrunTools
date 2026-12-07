using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Diagnostics;
using UnityEngine;
using EyesModAPI;
using EyesLoader;
using UObj=UnityEngine.Object;
using Env=global::Environment;
using IOPath=System.IO.Path;
[assembly: AssemblyVersion("1.0.3.0")]
[assembly: AssemblyTitle("Eyes Speedrun Tools")]
[assembly: AssemblyCompany("Kibokit")]
namespace EyesMod { public static class EntryPoint { public static void Initialize(){ GameObject g=new GameObject("EyesSpeedrunTools"); UObj.DontDestroyOnLoad(g); g.AddComponent(typeof(Kibokit.Speedrun.Host)); } } }
namespace Kibokit.Speedrun
{
    public sealed class Host:MonoBehaviour
    {
        public ModConfig Config;public RunStore Store;public Catalog Catalogue;public Finder Search=new Finder();public byte[] Criteria;public string Status="";public RunRecord Current,Last,PreviousBest;public bool NewBest;public int Attempts,Deaths,Restarts;public bool Running;public GameObject[] SackObjects=new GameObject[0];public Env SceneEnvironment;public Vector3[] SackPositions=new Vector3[0],KeyPositions=new Vector3[0],MonsterPositions=new Vector3[0];
        private GameObject[][] sacks,eyes;private GameObject[] keys;private readonly Dictionary<GameObject,int> ids=new Dictionary<GameObject,int>();private bool seedReady,forced,restarting,prepared,practice,dev,invincible,noMonster,unlimited,gen,full,labels,splitEnabled,historyEnabled,pbEnabled,validation;private bool countPause,countEye,countLoading,firstMovement,clockStarted;private uint forcedSeed;private long pendingLoad=-1,lastTick,elapsedTicks;private bool countPrevious;private int usedBefore;private string dataPath,lastScene="";private NativeUI ui;private bool invalidSeed;
        public string Fingerprint{get{return Catalogue==null?"":Catalogue.Fingerprint;}}
        private static long Now(){return Stopwatch.GetTimestamp();}
        public long ElapsedMs{get{return Current==null?0:Running?(long)(elapsedTicks*1000.0/Stopwatch.Frequency):Current.Ms;}}
        public bool DeveloperLabels{get{return dev&&prepared&&Application.loadedLevelName=="Game";}}
        public string RecordFingerprint{get{return Fingerprint==""?"":Fingerprint+"-end2";}}
        public string SeedText{get{return Config.GetString("CustomSeed","");}}
        public static bool ParseSeed(string s,out uint seed){return uint.TryParse(s.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out seed);}
        public void SaveSeed(string s){uint n;if(s.Trim()!=""&&!ParseSeed(s,out n))throw new ArgumentException("Use a seed from 0 to 4294967295, or leave empty.");Config.Reload();Config.SetString("CustomSeed",s.Trim());Config.Save();}
        private void Awake()
        {
            Config=new ModConfig("SpeedrunTools");if(!Config.GetBool("Hud101Migrated",false)){Config.SetString("TimerPosition","TopRight");Config.SetBool("Hud101Migrated",true);Config.Save();}dataPath=IOPath.Combine(IOPath.Combine(IOPath.GetDirectoryName(Application.dataPath),"Config"),"SpeedrunTools");Store=new RunStore(dataPath);
            try{Catalogue=Catalog.Load(IOPath.Combine(dataPath,"catalog.txt"));Criteria=new byte[Catalogue.CriteriaCount+1];}catch(Exception){}
            Hooks.AddPrefix("Speedrun.SceneEnd",EndTransition);Hooks.AddPrefix("Environment.Awake",BeforeAwake);Hooks.AddPostfix("Environment.Awake",AfterAwake);Hooks.AddPrefix("Environment.Start",BeforeStart);Hooks.AddPostfix("Environment.Start",AfterStart);Hooks.AddPrefix("Girl.Update",GirlPrefix);Hooks.AddPrefix("LoadScene.OnClick",LoadPrefix);Hooks.AddPrefix("playAgainButton.OnClick",AgainPrefix);Hooks.AddPostfix("TakeIt.clicked",SackPost);Hooks.AddPostfix("Environment.changeCameraToGirl",EyePost);Hooks.AddPostfix("FootSteps.SetSpeed",StaminaPost);
            API.OnConfigChanged+=Changed;ui=new NativeUI(this);Log.Info("SpeedrunTools","1.0.3 preview by Kibokit; generation v1");
        }
        private void OnDestroy(){Search.Cancel();API.OnConfigChanged-=Changed;Hooks.RemovePrefix("Speedrun.SceneEnd",EndTransition);Hooks.RemovePrefix("Environment.Awake",BeforeAwake);Hooks.RemovePostfix("Environment.Awake",AfterAwake);Hooks.RemovePrefix("Environment.Start",BeforeStart);Hooks.RemovePostfix("Environment.Start",AfterStart);Hooks.RemovePrefix("Girl.Update",GirlPrefix);Hooks.RemovePrefix("LoadScene.OnClick",LoadPrefix);Hooks.RemovePrefix("playAgainButton.OnClick",AgainPrefix);Hooks.RemovePostfix("TakeIt.clicked",SackPost);Hooks.RemovePostfix("Environment.changeCameraToGirl",EyePost);Hooks.RemovePostfix("FootSteps.SetSpeed",StaminaPost);if(ui!=null)ui.Release();}
        private void Changed(string id){if(id=="SpeedrunTools")Config.Reload();}
        private void LoadPrefix(HookCall c){LoadScene l=c.Instance as LoadScene;if(l!=null&&l.sceneToLoad=="Game")RequestLoad();}
        private void AgainPrefix(HookCall c){if(c.Cancel)return;if(Running)Finish("Restart");if(Config.GetBool("KeepSeed",true)&&Current!=null){forced=true;forcedSeed=Current.Seed;}Restarts++;RequestLoad();Time.timeScale=1f;PauseMenu.isPaused=false;PauseMenu.isMap=false;}
        private void RequestLoad(){pendingLoad=Now();}
        private void ReadRules(){Config.Reload();gen=Config.GetBool("SeedGeneration",true);full=Config.GetBool("FullSeedControl",true);dev=Config.GetBool("DeveloperMode",false);labels=Config.GetBool("ShowSackIDs",true);practice=Config.GetBool("PracticeMode",false);invincible=practice&&Config.GetBool("Invincible",true);noMonster=(practice&&Config.GetBool("DisableMonster",false))||(dev&&Config.GetBool("DevDisableMonster",true));unlimited=practice&&Config.GetBool("InfiniteStamina",true);countPause=Config.GetBool("CountPause",true);countEye=Config.GetBool("CountEyeView",true);countLoading=Config.GetBool("CountLoading",false);firstMovement=Config.GetBool("StartOnMovement",false);splitEnabled=Config.GetBool("Splits",true);historyEnabled=Config.GetBool("History",true);pbEnabled=Config.GetBool("PersonalBest",true);validation=Config.GetBool("RunValidation",true);}
        private static string Key(GameObject g){List<string> parts=new List<string>();Transform t=g.transform;while(t!=null){Vector3 p=t.localPosition;parts.Add(t.name+"@"+p.x.ToString("R",CultureInfo.InvariantCulture)+","+p.y.ToString("R",CultureInfo.InvariantCulture)+","+p.z.ToString("R",CultureInfo.InvariantCulture));t=t.parent;}parts.Reverse();return string.Join("/",parts.ToArray());}
        private static GameObject[] Sorted(string tag){GameObject[] a=GameObject.FindGameObjectsWithTag(tag);Array.Sort(a,delegate(GameObject x,GameObject y){return StringComparer.Ordinal.Compare(Key(x),Key(y));});for(int i=1;i<a.Length;i++)if(Key(a[i-1])==Key(a[i]))throw new InvalidOperationException("Duplicate location key for "+tag);return a;}
        private static uint RandomSeed(){return BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0);}
        private void BeforeAwake(HookCall c)
        {
            if(Running)Finish("Restart");Search.Cancel();SceneEnvironment=(Env)c.Instance;prepared=false;seedReady=false;invalidSeed=false;keys=null;SackPositions=new Vector3[0];KeyPositions=new Vector3[0];MonsterPositions=new Vector3[0];ReadRules();
            Current=new RunRecord();Current.Date=DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);Current.Difficulty=Game.Difficulty;Current.Valid=true;Current.Reason="";Current.Fingerprint="";uint s;string input=SeedText.Trim();
            if(forced){s=forcedSeed;Current.SetSeed=true;}else if(input==""){s=RandomSeed();Current.SetSeed=false;}else if(ParseSeed(input,out s)){Current.SetSeed=true;}else{s=RandomSeed();invalidSeed=true;Current.SetSeed=false;Invalidate("Invalid seed input");Log.Warn("SpeedrunTools","Invalid seed; random fallback, unranked");}
            forced=false;restarting=false;Current.Seed=s;elapsedTicks=0;clockStarted=false;lastTick=Now();countPrevious=true;usedBefore=0;PreviousBest=null;NewBest=false;ids.Clear();SackObjects=new GameObject[0];
            if(dev||practice)Invalidate("Practice/developer mode");if(!gen||!full)Invalidate("Nonstandard generation");if(!countPause||!countEye||countLoading||firstMovement)Invalidate("Nonstandard timer rules");if(!validation)Invalidate("Validation disabled");
            if(Config.GetBool("RejectOtherMods",true)){string folder=IOPath.Combine(IOPath.GetDirectoryName(Application.dataPath),"Mods");foreach(string file in Directory.GetFiles(folder,"*.dll")){string n=IOPath.GetFileName(file).ToLowerInvariant();if(n=="eyesmodmanager.dll"||n=="eyesmodapibootstrap.dll"||n=="eyestestmod.dll"||n=="speedruntools.dll")continue; if(object.Equals(AppDomain.CurrentDomain.GetData("EyesModLoader.Status:"+n),"Loaded"))Invalidate("Other mods active");}}else Invalidate("Other mods not checked");
            try{keys=Sorted("key");KeyPositions=Positions(keys);seedReady=true;}catch(Exception e){Invalidate("Key catalogue error");Log.Error("SpeedrunTools",e.ToString());}
        }
        private static Vector3[] Positions(GameObject[] objects){Vector3[] result=new Vector3[objects.Length];for(int i=0;i<objects.Length;i++)result[i]=objects[i].transform.position;return result;}
        private void EndTransition(HookCall c){if(Running){Finish("Victory");Log.Info("SpeedrunTools","Timer stopped before Application.LoadLevel(End)");}}
        private void AfterAwake(HookCall c)
        {
            if(c.Cancel)return;
            try{Env e=(Env)c.Instance;FieldInfo positions=typeof(Env).GetField("girlPositions",BindingFlags.NonPublic|BindingFlags.Instance);FieldInfo active=typeof(Env).GetField("activeKey",BindingFlags.NonPublic|BindingFlags.Instance);Vector3[] pos=(Vector3[])positions.GetValue(e);MonsterPositions=(Vector3[])pos.Clone();if(!gen||!full||!seedReady)return;e.girl.transform.position=pos[Catalog.MonsterIndex(Current.Seed,pos.Length)];GameObject choice=keys[Catalog.KeyIndex(Current.Seed,keys.Length)];foreach(GameObject go in keys)go.SetActive(go==choice);active.SetValue(e,choice);}catch(Exception ex){Invalidate("Full seed failed");Log.Error("SpeedrunTools",ex.ToString());}
        }
        private void BeforeStart(HookCall c)
        {
            try{if(Current==null||SceneEnvironment!=(Env)c.Instance)return;sacks=new GameObject[3][];eyes=new GameObject[3][];List<string> signature=new List<string>();List<GameObject> list=new List<GameObject>();int[] counts=new int[3];for(int f=0;f<3;f++){sacks[f]=Sorted("sack"+f);eyes[f]=Sorted("eye"+f);counts[f]=sacks[f].Length;foreach(GameObject o in sacks[f]){list.Add(o);ids.Add(o,list.Count);signature.Add("sack"+f+":"+Key(o));}foreach(GameObject o in eyes[f])signature.Add("eye"+f+":"+Key(o));}if(keys!=null)foreach(GameObject o in keys)signature.Add("key:"+Key(o));Catalog next=new Catalog(counts,Catalog.Hash(signature),KeyPositions.Length,MonsterPositions.Length);if(Catalogue==null||Catalogue.Fingerprint!=next.Fingerprint||Catalogue.CriteriaCount!=next.CriteriaCount){Search.Cancel();Criteria=new byte[next.CriteriaCount+1];}Catalogue=next;Current.Fingerprint=RecordFingerprint;SackObjects=list.ToArray();SackPositions=Positions(SackObjects);Catalogue.Save(IOPath.Combine(dataPath,"catalog.txt"));File.WriteAllLines(IOPath.Combine(dataPath,"sack-ids.txt"),list.ConvertAll<string>(delegate(GameObject o){return ids[o]+"\t"+o.tag+"\t"+Key(o);}).ToArray());List<string> spawnLines=new List<string>();for(int i=0;i<KeyPositions.Length;i++)spawnLines.Add("K"+(i+1)+"\t"+Key(keys[i])+"\t"+KeyPositions[i]);for(int i=0;i<MonsterPositions.Length;i++)spawnLines.Add("M"+(i+1)+"\t"+MonsterPositions[i]);File.WriteAllLines(IOPath.Combine(dataPath,"spawn-ids.txt"),spawnLines.ToArray());prepared=true;Log.Info("SpeedrunTools","Catalogue "+Fingerprint+" sacks="+Catalogue.Total+" ("+counts[0]+"/"+counts[1]+"/"+counts[2]+")");}catch(Exception e){Invalidate("Catalogue failed");Log.Error("SpeedrunTools",e.ToString());}
        }
        private void AfterStart(HookCall c)
        {
            if(Current==null||SceneEnvironment!=(Env)c.Instance)return;
            try{if(prepared&&!c.Cancel){if(gen||dev){bool[] selected=new bool[Catalogue.Total+1];foreach(int id in Catalogue.Sacks(Current.Seed))selected[id]=true;List<GameObject> active=new List<GameObject>();for(int i=0;i<SackObjects.Length;i++){bool on=(dev&&Config.GetBool("SpawnAllSacks",true))||(gen?selected[i+1]:SackObjects[i].activeSelf);SackObjects[i].SetActive(on);if(on)active.Add(SackObjects[i]);}Env.sacks=active.ToArray();}if(gen&&full){for(int f=0;f<3;f++){bool[] selected=new bool[eyes[f].Length];foreach(int i in Catalog.Pick(Current.Seed,0x45594553u+(uint)f,eyes[f].Length,Env.totalEyes))selected[i]=true;for(int i=0;i<selected.Length;i++)eyes[f][i].SetActive(selected[i]);}}}else Invalidate("Generation unavailable");}catch(Exception ex){Invalidate("Generation failed");Log.Error("SpeedrunTools",ex.ToString());}
            Current.Target=Env.totalPoints;Current.Sacks=Env.playerPoints;Current.Eyes=Env.playerEyes;Running=true;Attempts++;lastTick=Now();clockStarted=!firstMovement;countPrevious=true;if(countLoading&&!firstMovement&&pendingLoad>=0)elapsedTicks=Math.Max(0,lastTick-pendingLoad);pendingLoad=-1;PreviousBest=Store.Best(Current.Difficulty,Current.SetSeed,Current.Fingerprint);if(noMonster)DisableMonster();Log.Info("SpeedrunTools","Attempt "+Attempts+" seed="+Current.Seed+" "+Current.Category+" "+Current.Reason);
        }
        private void Invalidate(string reason){if(Current!=null){Current.Valid=false;if(Current.Reason=="")Current.Reason=reason;else if(Current.Reason.IndexOf(reason,StringComparison.Ordinal)<0)Current.Reason+=", "+reason;}}
        private void GirlPrefix(HookCall c){if(Running&&(invincible||noMonster))c.Cancel=true;}
        private void StaminaPost(HookCall c){if(Running&&unlimited)FootSteps.energy=100;}
        private void DisableMonster(){if(SceneEnvironment!=null&&SceneEnvironment.girl!=null){AIPath a=(AIPath)SceneEnvironment.girl.GetComponent(typeof(AIPath));if(a!=null)a.enabled=false;}}
        private void Tick(){long now=Now();if(clockStarted&&countPrevious)elapsedTicks+=Math.Max(0,now-lastTick);lastTick=now;}
        private void SackPost(HookCall c){if(!Running||c.Cancel||Current==null)return;Tick();int n=Env.playerPoints; if(n>Current.Sacks&&splitEnabled){while(Current.Splits.Count<n)Current.Splits.Add(ElapsedMs);}Current.Sacks=n;if(noMonster)DisableMonster();}
        private void EyePost(HookCall c){if(Running&&!c.Cancel){Tick();Current.Used++;if(noMonster)DisableMonster();}}
        private void Finish(string reason){if(!Running||Current==null)return;Tick();Current.Ms=ElapsedMs;Running=false;Current.Result=reason;Current.Sacks=Env.playerPoints;Current.Eyes=Env.playerEyes;if(reason=="Death")Deaths++;if(reason=="Victory"&&Current.Sacks<Current.Target)Invalidate("Incomplete objective");NewBest=reason=="Victory"&&Current.Valid&&pbEnabled&&(PreviousBest==null||Current.Ms<PreviousBest.Ms);Last=Current;try{if(historyEnabled||NewBest){if(!pbEnabled&&Current.Valid){Current.Valid=false;Current.Reason="Personal best disabled";}Store.Add(Current);}}catch(Exception e){Log.Error("SpeedrunTools",e.ToString());}Log.Info("SpeedrunTools",reason+" "+RunRecord.Time(Current.Ms)+" "+Current.Reason);}
        public void Restart(){if(restarting)return;restarting=true;if(Running)Finish("Restart");if(Config.GetBool("KeepSeed",true)&&Current!=null){forced=true;forcedSeed=Current.Seed;}Restarts++;RequestLoad();Time.timeScale=1f;PauseMenu.isPaused=false;PauseMenu.isMap=false;Application.LoadLevel("Game");}
        private void Update()
        {
            if(ui==null)return;
            string scene=Application.loadedLevelName;
            if(scene!=lastScene){if(Running&&scene!="Game")Finish(scene=="End"?"Victory":Env.isDead?"Death":"Left scene");lastScene=scene;ui.SceneChanged();}
            if(Running){Tick();if(!clockStarted&&(Mathf.Abs(Input.GetAxisRaw("Horizontal"))>.01f||Mathf.Abs(Input.GetAxisRaw("Vertical"))>.01f))clockStarted=true;bool eye=SceneEnvironment!=null&&SceneEnvironment.cameraGirl!=null&&SceneEnvironment.cameraGirl.activeSelf;countPrevious=(countPause||(!PauseMenu.isPaused&&Time.timeScale!=0f))&&(countEye||!eye);if(noMonster)DisableMonster();Current.Sacks=Env.playerPoints;Current.Eyes=Env.playerEyes;if(Env.isDead)Finish("Death");}
            if(Config.GetBool("RestartEnabled",true)&&(scene=="Game"||(Config.GetBool("DirectRestart",true)&&(scene=="End"||scene=="Over")))){KeyCode key=KeyCode.R;try{key=(KeyCode)Enum.Parse(typeof(KeyCode),Config.GetString("RestartKey","R"),true);}catch(Exception){}if(UIInput.current==null&&Input.GetKeyDown(key))Restart();}
            ui.Update();
        }
        private void OnLevelWasLoaded(int level){if(Running&&Application.loadedLevelName=="End")Finish("Victory");if(ui!=null)ui.SceneChanged();}
        public void OnApplicationQuit(){if(Running)Finish("Quit");Search.Cancel();}
        public void StartSearch(uint start){if(Catalogue==null)throw new InvalidOperationException("Load Game once to build the catalogue.");if(Catalogue.KeyCount==0||Catalogue.MonsterCount==0)throw new InvalidOperationException("Start Game once to refresh spawn catalogue.");if(!Config.GetBool("SeedGeneration",true)||!Config.GetBool("FullSeedControl",true))throw new InvalidOperationException("Enable seeded generation and full seed control.");int limit;if(!int.TryParse(Config.GetString("SearchLimit","1000000"),NumberStyles.Integer,CultureInfo.InvariantCulture,out limit)||limit<1||limit>100000000)throw new ArgumentException("Seeds to check must be 1-100000000.");Search.Start(Catalogue,Criteria,start,limit,Math.Max(1,Math.Min(100,Config.GetInt("MaxResults",10))),Config.GetBool("RankResults",true));}
    }
}
