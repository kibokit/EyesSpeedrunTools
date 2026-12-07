using System;
using System.Collections.Generic;
using UnityEngine;
using EyesLoader;
using UObj=UnityEngine.Object;

namespace Kibokit.Speedrun
{
    // Native NGUI widgets only. Original game components are never cloned or modified on disk.
    public sealed class NativeUI
    {
        private delegate void UiAction();
        private readonly Host h;private UILabel source,timer,hudInfo,splitDelta,searchStatus,menuLabel;private UIFont nativeFont;private UILabel.Effect nativeEffect;private Vector2 nativeEffectDistance;private Color nativeEffectColor;private Texture2D fieldTexture;private Camera camera;private UIPanel panel;private GameObject root,pageRoot,buttonRoot;private int depth;private float z;private int width,height;private string scene="",page="home";private bool open,endInfo;private int offset,splitOffset;private UIInput seedInput,nameInput,commentInput;private UiAction pending;private float retry,refresh;private long displayedMatches=-1;private bool displayedRunning;private bool reported;private readonly List<UIWidget> hidden=new List<UIWidget>();private readonly List<Collider> blocked=new List<Collider>();private readonly List<UILabel> marks=new List<UILabel>();private readonly List<Vector3> markPositions=new List<Vector3>();private readonly List<int> markKinds=new List<int>();private Vector3[] markSacks,markKeys,markMonsters;private Color ink=Color.white;private static readonly Color Green=new Color(.65f,.85f,.55f,1),Red=new Color(.95f,.48f,.48f,1),Gold=new Color(.95f,.78f,.42f,1);
        public NativeUI(Host host){h=host;}
        public void Dispose(){RestoreMenu();Destroy(root);root=null;}
        public void Release(){Dispose();if(fieldTexture!=null)UObj.Destroy(fieldTexture);fieldTexture=null;}
        private static void Destroy(GameObject o){if(o!=null){o.SetActive(false);UObj.Destroy(o);}}
        private void RestoreMenu(){foreach(UIWidget w in hidden)if(w!=null)w.enabled=true;foreach(Collider c in blocked)if(c!=null)c.enabled=true;hidden.Clear();blocked.Clear();}
        public void SceneChanged(){Dispose();source=null;menuLabel=null;panel=null;camera=null;timer=null;hudInfo=null;splitDelta=null;buttonRoot=null;pageRoot=null;searchStatus=null;marks.Clear();markPositions.Clear();markKinds.Clear();markSacks=null;markKeys=null;markMonsters=null;open=false;endInfo=false;page="home";offset=0;pending=null;retry=0;reported=false;scene=Application.loadedLevelName;}
        private bool Acquire()
        {
            UILabel best=null;Camera cam=null;int priority=999;
            foreach(UILabel l in NGUITools.FindActive<UILabel>()){
                if(l==null||!l.enabled||l.font==null||l.panel==null||l.panel.clipping!=UIDrawCall.Clipping.None||l.gameObject.name.StartsWith("Speedrun"))continue;
                UICamera events=UICamera.FindCameraForLayer(l.gameObject.layer);if(events==null||events.cachedCamera==null)continue;string text=NGUITools.StripSymbols(l.text).Trim().ToLowerInvariant();int p=scene=="Menu"?(IsModsLabel(l)?-1:text=="play"?0:text=="quit"?1:text=="options"?2:10):(string.IsNullOrEmpty(text)?5:1);if(p<priority){best=l;cam=events.cachedCamera;priority=p;}}
            if(best==null||(scene=="Menu"&&!IsModsLabel(best)))return false;source=best;nativeFont=best.font;nativeEffect=best.effectStyle;nativeEffectDistance=best.effectDistance;nativeEffectColor=best.effectColor;camera=cam;panel=best.panel;ink=best.color;ink.a=1f;if(ink.r+ink.g+ink.b<.3f)ink=Color.white;z=camera.WorldToScreenPoint(source.transform.position).z;depth=NGUITools.CalculateNextDepth(panel.gameObject)+10;root=NGUITools.AddChild(scene=="Game"?camera.gameObject:panel.gameObject);root.name="SpeedrunNativeRoot";root.layer=best.gameObject.layer;root.transform.rotation=best.transform.rotation;if(scene=="Game")root.AddComponent(typeof(UIPanel));width=Screen.width;height=Screen.height;return true;
        }
        private static bool IsModsLabel(UILabel l){return l!=null&&l.gameObject.name=="ModsLabel"&&l.transform.parent!=null&&l.transform.parent.gameObject.name=="EyesModsButton";}
        private UILabel FindModsLabel(){foreach(UILabel l in NGUITools.FindActive<UILabel>())if(IsModsLabel(l)&&l.enabled&&l.font!=null&&l.panel==panel&&l.isVisible)return l;return null;}
        private void AlignMenuButton()
        {
            if(open||buttonRoot==null||menuLabel==null)return;
            UILabel m=FindModsLabel();if(m==null){buttonRoot.SetActive(false);return;}
            if(!buttonRoot.activeSelf)buttonRoot.SetActive(true);
            Vector3 a=m.transform.lossyScale,b=buttonRoot.transform.lossyScale;
            menuLabel.font=m.font;menuLabel.supportEncoding=m.supportEncoding;menuLabel.symbolStyle=m.symbolStyle;menuLabel.effectStyle=m.effectStyle;menuLabel.effectColor=m.effectColor;menuLabel.effectDistance=m.effectDistance;
            buttonRoot.transform.rotation=m.transform.rotation;
            menuLabel.transform.localScale=new Vector3(Mathf.Abs(a.x/b.x),Mathf.Abs(a.y/b.y),1f);
            Vector3 left=camera.WorldToScreenPoint(m.transform.position);Vector3 right=camera.WorldToScreenPoint(m.transform.TransformPoint(new Vector3(m.relativeSize.x,0f,0f)));
            float gap=Mathf.Max(18f,camera.pixelRect.height*.025f);
            buttonRoot.transform.position=camera.ScreenToWorldPoint(new Vector3(Mathf.Max(left.x,right.x)+gap,left.y,left.z));menuLabel.transform.localPosition=Vector3.zero;
            BoxCollider hit=(BoxCollider)buttonRoot.GetComponent(typeof(BoxCollider));Bounds bounds=NGUIMath.CalculateRelativeWidgetBounds(buttonRoot.transform);hit.center=bounds.center+Vector3.back*((depth+1)*.25f);hit.size=new Vector3(bounds.size.x+12f,bounds.size.y+8f,.1f);
        }
        private void BuildMenuButton()
        {
            buttonRoot=NGUITools.AddChild(root);buttonRoot.name="SpeedrunMenuButton";
            menuLabel=Label(buttonRoot,"Speedrun",.16f,.92f,28,ink,UIWidget.Pivot.BottomLeft);menuLabel.transform.localPosition=Vector3.zero;
            Hit(buttonRoot,1,1);UIEventListener ev=UIEventListener.Get(buttonRoot);ev.onClick=delegate(GameObject g){pending=Open;};ev.onHover=delegate(GameObject g,bool over){if(menuLabel!=null)menuLabel.color=over?Red:ink;};Sound(buttonRoot);AlignMenuButton();
            Log.Info("SpeedrunTools","Native Speedrun button created; matching Mods label.");
        }
        private Vector3 ScreenPoint(float x,float y){Rect r=camera.pixelRect;return camera.ScreenToWorldPoint(new Vector3(r.xMin+r.width*x,r.yMax-r.height*y,z));}
        private void Place(UILabel l,float x,float y,float size){l.transform.position=ScreenPoint(x,y);Vector3 a=ScreenPoint(x,y),b=ScreenPoint(x,y-size/720f);Vector3 scale=l.transform.parent.lossyScale;float world=(b-a).magnitude;l.transform.localScale=new Vector3(world/Mathf.Max(.000001f,Mathf.Abs(scale.x)),world/Mathf.Max(.000001f,Mathf.Abs(scale.y)),1);}
        private UILabel Label(GameObject parent,string text,float x,float y,float size,Color color,UIWidget.Pivot pivot)
        {
            UILabel l=NGUITools.AddChild<UILabel>(parent);l.gameObject.name="SpeedrunLabel";l.font=nativeFont;l.text=text;l.supportEncoding=false;l.pivot=pivot;l.maxLineCount=1;l.lineWidth=0;l.effectStyle=nativeEffect;l.effectDistance=nativeEffectDistance;l.effectColor=nativeEffectColor;l.color=color;l.depth=depth;Place(l,x,y,size);return l;
        }
        private UILabel Text(string s,float x,float y,float size){return Label(pageRoot,s,x,y,size,ink,UIWidget.Pivot.TopLeft);}
        private void Hit(GameObject go,float minWidth,float minHeight){Bounds b=NGUIMath.CalculateRelativeWidgetBounds(go.transform);BoxCollider c=(BoxCollider)go.AddComponent(typeof(BoxCollider));c.isTrigger=true;c.center=b.center+Vector3.back*((depth+1)*.25f);c.size=new Vector3(Mathf.Max(minWidth,b.size.x+8),Mathf.Max(minHeight,b.size.y+6),.1f);}
        private void Sound(GameObject go){foreach(UIButtonSound s in NGUITools.FindActive<UIButtonSound>())if(s!=null&&s.audioClip!=null&&s.trigger==UIButtonSound.Trigger.OnClick){UIButtonSound n=(UIButtonSound)go.AddComponent(typeof(UIButtonSound));n.audioClip=s.audioClip;n.volume=s.volume;n.pitch=s.pitch;n.trigger=s.trigger;break;}}
        private GameObject Button(GameObject parent,string text,float x,float y,float size,Color color,UiAction action)
        {
            GameObject go=NGUITools.AddChild(parent);go.name="SpeedrunButton";go.transform.position=ScreenPoint(x,y);UILabel l=Label(go,text,x,y,size,color,UIWidget.Pivot.TopLeft);Hit(go,1,1);UIEventListener ev=UIEventListener.Get(go);ev.onClick=delegate(GameObject g){pending=action;};ev.onHover=delegate(GameObject g,bool over){if(l!=null)l.color=over?Red:color;};Sound(go);return go;
        }
        private void B(string text,float x,float y,UiAction action){Button(pageRoot,text,x,y,23,ink,action);}
        private void RectWidget(GameObject parent,float x,float y,float w,float hgt,Color color,int drawDepth)
        {
            if(fieldTexture==null){fieldTexture=new Texture2D(1,1,TextureFormat.ARGB32,false);fieldTexture.SetPixel(0,0,Color.white);fieldTexture.Apply();}
            UITexture t=NGUITools.AddChild<UITexture>(parent);t.gameObject.name="SpeedrunFieldFrame";Shader shader=Shader.Find("Unlit/Transparent Colored");if(shader==null&&nativeFont.material!=null)shader=nativeFont.material.shader;if(shader!=null)t.shader=shader;t.mainTexture=fieldTexture;t.pivot=UIWidget.Pivot.TopLeft;t.color=color;t.depth=drawDepth;t.transform.position=ScreenPoint(x,y);Vector3 scale=parent.transform.lossyScale;t.transform.localScale=new Vector3((ScreenPoint(x+w,y)-ScreenPoint(x,y)).magnitude/Mathf.Max(.000001f,Mathf.Abs(scale.x)),(ScreenPoint(x,y+hgt)-ScreenPoint(x,y)).magnitude/Mathf.Max(.000001f,Mathf.Abs(scale.y)),1);
        }
        private UIInput Field(string value,string placeholder,float x,float y,int max)
        {
            const float w=.37f,hgt=.049f;float left=x-.008f,top=y-.007f;GameObject go=NGUITools.AddChild(pageRoot);go.name="SpeedrunInput";go.transform.position=ScreenPoint(x,y);
            // This NGUI version batches by material, not by a global widget depth.
            // Never place a filled quad under a label: it may be drawn over the text.
            // Four edge-only quads leave the entire input interior unobstructed.
            Color frame=new Color(.72f,.68f,.61f,1f);
            float tx=Mathf.Min(.004f,Mathf.Max(.001f,2f/Mathf.Max(1f,camera.pixelRect.width)));
            float ty=Mathf.Min(.006f,Mathf.Max(.0015f,2f/Mathf.Max(1f,camera.pixelRect.height)));
            RectWidget(go,left,top,w,ty,frame,depth-2);
            RectWidget(go,left,top+hgt-ty,w,ty,frame,depth-2);
            RectWidget(go,left,top+ty,tx,hgt-2f*ty,frame,depth-2);
            RectWidget(go,left+w-tx,top+ty,tx,hgt-2f*ty,frame,depth-2);
            UILabel l=Label(go,placeholder,x,y,23,ink,UIWidget.Pivot.TopLeft);l.lineWidth=Mathf.Max(1,Mathf.RoundToInt((w-.025f)*camera.pixelRect.width/(23f*camera.pixelRect.height/720f)*nativeFont.size));Hit(go,1,1);UIInput input=(UIInput)go.AddComponent(typeof(UIInput));input.label=l;input.maxChars=max;input.defaultText=placeholder;input.text=value;input.activeColor=Color.white;return input;
        }
        private void HideMenu(){RestoreMenu();foreach(UIWidget w in NGUITools.FindActive<UIWidget>())if(w!=null&&w.enabled&&!w.transform.IsChildOf(root.transform)){hidden.Add(w);w.enabled=false;}foreach(UObj obj in UObj.FindObjectsOfType(typeof(Collider))){Collider c=obj as Collider;if(c!=null&&c.enabled&&c.gameObject.layer==root.layer&&!c.transform.IsChildOf(root.transform)){blocked.Add(c);c.enabled=false;}}}
        private void Close(){open=false;endInfo=false;if(UIInput.current!=null&&root!=null&&UIInput.current.transform.IsChildOf(root.transform))UIInput.current.selected=false;Destroy(pageRoot);pageRoot=null;searchStatus=null;RestoreMenu();if(buttonRoot!=null)buttonRoot.SetActive(true);}
        private void Open(){if(scene!="Menu")return;open=true;page="home";offset=0;HideMenu();if(buttonRoot!=null)buttonRoot.SetActive(false);BuildPage();}
        private void Go(string p){page=p;offset=0;BuildPage();}
        private void ChangePage(int step,int max){offset=Math.Max(0,Math.Min(max,offset+step));BuildPage();}
        private void Do(UiAction a){try{a();}catch(Exception e){h.Status=e.Message;Log.Warn("SpeedrunTools",e.Message);if(open)BuildPage();}}
        private void BuildPage()
        {
            if(UIInput.current!=null&&pageRoot!=null&&UIInput.current.transform.IsChildOf(pageRoot.transform))UIInput.current.selected=false;Destroy(pageRoot);pageRoot=NGUITools.AddChild(root);pageRoot.name="SpeedrunPage";seedInput=null;nameInput=null;commentInput=null;searchStatus=null;
            Text("speedrun / "+page,.10f,.075f,39);Text("Kibokit",.80f,.08f,20);B("back",.10f,.90f,delegate{if(page=="home")Close();else Go("home");});
            if(h.Status!="")Label(pageRoot,Short(h.Status,92),.10f,.85f,18,Gold,UIWidget.Pivot.TopLeft);
            if(page=="home"){
                Text("Seed (empty = random)",.10f,.17f,23);seedInput=Field(h.SeedText,"click to enter seed",.10f,.225f,10);B("apply",.50f,.225f,delegate{string s=seedInput.text;h.SaveSeed(s);h.Status="Seed saved";BuildPage();});B("clear",.64f,.225f,delegate{h.SaveSeed("");BuildPage();});
                Text("Category: "+(h.SeedText.Trim()==""?"Random Seed":"Set Seed"),.10f,.30f,22);Text("Catalogue: "+(h.Catalogue==null?"start Game once to scan":h.Catalogue.Total+" sack points"),.10f,.35f,22);
                if(h.Config.GetBool("SeedPreview",true))B("seed preview",.10f,.44f,delegate{Go("preview");});if(h.Config.GetBool("SeedFinder",true))B("seed finder",.42f,.44f,delegate{Go("finder");});if(h.Config.GetBool("PersonalBest",true))B("personal bests",.10f,.51f,delegate{Go("records");});if(h.Config.GetBool("History",true))B("run history",.42f,.51f,delegate{Go("history");});if(h.Config.GetBool("SeedFavorites",true))B("favorites",.10f,.58f,delegate{Go("favorites");});if(h.Config.GetBool("SeedExportImport",true))B("export seed",.42f,.58f,delegate{uint s=SelectedSeed();h.Store.Export(s,h.Fingerprint);h.Status="Exported to Config/SpeedrunTools";BuildPage();});if(h.Config.GetBool("SeedExportImport",true))B("import seed",.10f,.65f,delegate{h.Status="";Go("import");});
                B("practice: "+(h.Config.GetBool("PracticeMode",false)?"ON":"OFF"),.42f,.65f,delegate{Toggle("PracticeMode",false);});B("developer: "+(h.Config.GetBool("DeveloperMode",false)?"ON":"OFF"),.10f,.72f,delegate{Toggle("DeveloperMode",false);});B("keep seed: "+(h.Config.GetBool("KeepSeed",true)?"ON":"OFF"),.42f,.72f,delegate{Toggle("KeepSeed",true);});
                Text("Attempts "+h.Attempts+"   Deaths "+h.Deaths+"   Restarts "+h.Restarts,.10f,.79f,20);
            }else if(page=="import"){
                Text("Enter a shared numeric seed or import a seed file.",.10f,.17f,23);seedInput=Field("","enter seed",.10f,.25f,10);B("apply",.52f,.25f,delegate{uint n;if(!Host.ParseSeed(seedInput.text,out n))throw new ArgumentException("Enter a seed from 0 to 4294967295.");h.SaveSeed(n.ToString());h.Status="Seed imported";Go("home");});
                Text("File: Config/SpeedrunTools/seed-import.txt",.10f,.36f,20);Text("Uses seed-export.txt if no import file is present.",.10f,.41f,20);B("import file",.10f,.49f,delegate{if(h.Fingerprint=="")throw new ArgumentException("Start Game once to scan the map.");h.SaveSeed(h.Store.Import(h.Fingerprint).ToString());h.Status="Seed imported";Go("home");});
            }else if(page=="preview"){
                if(h.Catalogue==null){Text("Start a game once to discover all sack IDs.",.10f,.22f,25);return;}uint s=SelectedSeed();Text("Seed: "+s,.10f,.17f,28);int[] a=h.Catalogue.Sacks(s);for(int f=0;f<3;f++){List<string> ids=new List<string>();foreach(int id in a)if(h.Catalogue.Floor(id)==f)ids.Add("#"+id);Text(FloorName(f),.10f,.26f+f*.14f,24);Text(string.Join("   ",ids.ToArray()),.10f,.31f+f*.14f,22);}if(h.Catalogue.KeyCount>0&&h.Catalogue.MonsterCount>0)Text("Key: K"+(Catalog.KeyIndex(s,h.Catalogue.KeyCount)+1)+"   Monster: M"+(Catalog.MonsterIndex(s,h.Catalogue.MonsterCount)+1),.10f,.68f,22);B("use seed",.10f,.76f,delegate{h.SaveSeed(s.ToString());Go("home");});if(h.Config.GetBool("SeedFavorites",true))B("save favorite",.35f,.76f,delegate{h.Store.FavoriteSeed(s,"");h.Status="Favorite saved";Go("favorites");});
            }else if(page=="finder"){
                if(h.Catalogue==null||h.Catalogue.KeyCount==0||h.Catalogue.MonsterCount==0){Text("Start Game once to refresh sack and spawn IDs.",.10f,.22f,25);return;}
                Text("Click: any / required / excluded / preferred",.10f,.16f,20);int sackPages=(h.Catalogue.Total+39)/40;bool spawnPage=offset>=sackPages;int first=spawnPage?h.Catalogue.Total+1+(offset-sackPages)*40:offset*40+1,last=Math.Min(spawnPage?h.Catalogue.CriteriaCount:h.Catalogue.Total,first+39);int maxPage=sackPages+(h.Catalogue.KeyCount+h.Catalogue.MonsterCount+39)/40-1;
                Text(spawnPage?"Key (K) / Monster (M) spawn points":"Sacks #"+first+"-"+last+" / "+h.Catalogue.Total,.10f,.205f,20);
                for(int id=first;id<=last;id++){int index=id;byte state=h.Criteria[id];int i=id-first;string tag=state==1?"R":state==2?"X":state==3?"P":"-";Button(pageRoot,tag+":"+h.Catalogue.PointName(id),.10f+(i%8)*.10f,.26f+(i/8)*.067f,23,state==1?Green:state==2?Red:state==3?Gold:ink,delegate{if(!h.Search.Running){h.Criteria[index]=(byte)((h.Criteria[index]+1)%4);BuildPage();}});}
                B("prev",.10f,.62f,delegate{ChangePage(-1,maxPage);});B("next",.25f,.62f,delegate{ChangePage(1,maxPage);});B("reset",.40f,.62f,delegate{if(!h.Search.Running){Array.Clear(h.Criteria,0,h.Criteria.Length);BuildPage();}});B("results",.60f,.62f,delegate{Go("results");});
                B("search",.10f,.70f,delegate{uint start=0;if(!Host.ParseSeed(h.Config.GetString("SearchStart","0"),out start))throw new ArgumentException("Invalid search start");h.StartSearch(start);h.Status="";BuildPage();});B("cancel",.30f,.70f,delegate{h.Search.Cancel();});B(spawnPage?"sacks":"key / monster",.53f,.70f,delegate{offset=spawnPage?0:sackPages;BuildPage();});searchStatus=Text("",.10f,.77f,19);
            }else if(page=="results"){
                SeedHit[] hits=h.Search.Results();displayedMatches=h.Search.Matched;displayedRunning=h.Search.Running;Text("Seed / preferred points",.10f,.16f,23);for(int i=offset*8;i<Math.Min(hits.Length,offset*8+8);i++){SeedHit hit=hits[i];float y=.22f+(i-offset*8)*.065f;Text(hit.Seed+" / "+hit.Score,.10f,y,23);B("use",.52f,y,delegate{h.SaveSeed(hit.Seed.ToString());Go("home");});if(h.Config.GetBool("SeedFavorites",true))B("favorite",.65f,y,delegate{h.Store.FavoriteSeed(hit.Seed,"");h.Status="Saved favorite";BuildPage();});}B("prev",.10f,.76f,delegate{ChangePage(-1,Math.Max(0,(hits.Length-1)/8));});B("next",.27f,.76f,delegate{ChangePage(1,Math.Max(0,(hits.Length-1)/8));});B("finder",.45f,.76f,delegate{Go("finder");});searchStatus=Text("",.10f,.81f,18);
            }else if(page=="records"){
                Text("Difficulty",.10f,.19f,23);Text("Random Seed",.34f,.19f,23);Text("Set Seed",.64f,.19f,23);for(int d=0;d<3;d++){float y=.28f+d*.14f;Text(d==0?"Casual":d==1?"Normal":"Hard",.10f,y,27);for(int c=0;c<2;c++){RunRecord r=h.Store.Best(d,c==1,h.RecordFingerprint);float x=c==0?.34f:.64f;Text(r==null?"--:--:---":RunRecord.Time(r.Ms),x,y,25);if(r!=null)Text("Seed "+r.Seed,x,y+.05f,17);}}Text("Practice, altered rules and other mods: unranked.",.10f,.74f,19);
            }else if(page=="history"){
                int total=h.Store.History.Count;for(int i=offset*7;i<Math.Min(total,offset*7+7);i++){RunRecord r=h.Store.History[total-i-1];float y=.17f+(i-offset*7)*.09f;Text(r.Date+"  "+r.DifficultyName+"  "+r.Category+"  "+r.Result,.10f,y,20);Text(RunRecord.Time(r.Ms)+" | Seed "+r.Seed+(r.Valid?"":" | Unranked"),.10f,y+.035f,19);B("use",.78f,y,delegate{h.SaveSeed(r.Seed.ToString());Go("home");});}B("prev",.10f,.80f,delegate{ChangePage(-1,Math.Max(0,(total-1)/7));});B("next",.26f,.80f,delegate{ChangePage(1,Math.Max(0,(total-1)/7));});
            }else if(page=="favorites"){
                int total=h.Store.Favorites.Count;for(int i=offset*6;i<Math.Min(total,offset*6+6);i++){Favorite f=h.Store.Favorites[i];float y=.17f+(i-offset*6)*.075f;Text(Short(f.Name,27)+" / "+f.Seed,.10f,y,22);if(!string.IsNullOrEmpty(f.Comment))Text(Short(f.Comment,50),.10f,y+.035f,16);B("use",.60f,y,delegate{h.SaveSeed(f.Seed.ToString());Go("home");});B("remove",.72f,y,delegate{h.Store.RemoveFavorite(f.Seed);BuildPage();});}B("prev",.10f,.64f,delegate{ChangePage(-1,Math.Max(0,(total-1)/6));});B("next",.25f,.64f,delegate{ChangePage(1,Math.Max(0,(total-1)/6));});nameInput=Field("","favorite name",.10f,.71f,40);commentInput=Field("","optional comment",.10f,.77f,80);B("add current seed",.52f,.71f,delegate{h.Store.FavoriteSeed(SelectedSeed(),nameInput.text,commentInput.text);BuildPage();});
            }
        }
        private void PasteInput(){if(!open||UICamera.selectedObject==null||root==null||!UICamera.selectedObject.transform.IsChildOf(root.transform))return;UIInput field=(UIInput)UICamera.selectedObject.GetComponent(typeof(UIInput));if(field==null||!field.selected)return;try{System.Reflection.PropertyInfo prop=typeof(GUIUtility).GetProperty("systemCopyBuffer",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);if(prop==null)return;string value=prop.GetValue(null,null) as string;if(value==null)return;value=value.Replace("\r","").Replace("\n","");if(field==seedInput){value=value.Trim();uint n;if(!Host.ParseSeed(value,out n)){h.Status="Clipboard does not contain a valid seed";return;}}if(field.maxChars>0&&value.Length>field.maxChars)value=value.Substring(0,field.maxChars);field.text=value;}catch(Exception e){Log.Warn("SpeedrunTools","Clipboard unavailable: "+e.Message);}}
        private void Toggle(string key,bool fallback){h.Config.Reload();h.Config.SetBool(key,!h.Config.GetBool(key,fallback));h.Config.Save();BuildPage();}
        private uint SelectedSeed(){uint s;if(Host.ParseSeed(h.SeedText,out s))return s;if(h.Last!=null)return h.Last.Seed;throw new ArgumentException("Enter a seed, or finish a run first.");}
        private static string FloorName(int f){return f==0?"Basement":f==1?"Ground floor":"Upper floor";}
        private static string Short(string s,int n){if(s==null)return "";return s.Length>n?s.Substring(0,n-3)+"...":s;}
        private void BuildEndInfo(){Destroy(pageRoot);pageRoot=NGUITools.AddChild(root);pageRoot.name="SpeedrunEndInfo";RunRecord r=h.Last;if(r==null)return;Text("run info",.04f,.36f,26);Text(r.DifficultyName+" / "+r.Category,.04f,.41f,17);Text("Seed: "+r.Seed,.04f,.445f,18);Text("Sacks: "+r.Sacks+"/"+r.Target+"  Eyes: "+r.Eyes+" / used "+r.Used,.04f,.48f,17);Text(r.Result+(r.Valid?"":" / Unranked"),.04f,.515f,18);if(!r.Valid)Text(Short(r.Reason,34),.04f,.545f,15);if(h.Config.GetBool("Splits",true)){for(int i=splitOffset*4;i<Math.Min(r.Splits.Count,splitOffset*4+4);i++)Text("Sack "+(i+1)+": "+RunRecord.Time(r.Splits[i]),.04f,.58f+(i-splitOffset*4)*.035f,16);B("prev",.04f,.735f,delegate{splitOffset=Math.Max(0,splitOffset-1);BuildEndInfo();});B("next",.12f,.735f,delegate{splitOffset=Math.Min(Math.Max(0,(r.Splits.Count-1)/4),splitOffset+1);BuildEndInfo();});}}
        private void BuildHud(){if(scene=="Game"){timer=Label(root,"",.965f,.04f,32,ink,UIWidget.Pivot.TopRight);hudInfo=Label(root,"",.035f,.94f,20,ink,UIWidget.Pivot.BottomLeft);splitDelta=Label(root,"",.965f,.105f,18,ink,UIWidget.Pivot.TopRight);}else if(scene=="End"||scene=="Over"){if(h.Last==null)return;timer=Label(root,"",.04f,.80f,32,ink,UIWidget.Pivot.TopLeft);if(h.Config.GetBool("RunInfo",true))buttonRoot=Button(root,"run info",.04f,.91f,24,ink,delegate{endInfo=!endInfo;if(endInfo){splitOffset=0;BuildEndInfo();}else{Destroy(pageRoot);pageRoot=null;}});}else if(scene=="Menu"){BuildMenuButton();}}
        private void RefreshHud(){if(timer==null)return;if(scene=="Game"){
            RunRecord r=h.Current;timer.enabled=r!=null&&h.Config.GetBool("TimerEnabled",true);hudInfo.enabled=r!=null&&(h.Config.GetBool("ShowSeed",true)||h.Config.GetBool("RestartCounter",true));splitDelta.enabled=false;if(r==null)return;
            timer.text=RunRecord.Time(h.ElapsedMs);Color c=ink;c.a=Mathf.Clamp01(h.Config.GetFloat("TimerOpacity",1f));timer.color=c;string pos=h.Config.GetString("TimerPosition","TopRight");timer.pivot=pos=="TopRight"?UIWidget.Pivot.TopRight:UIWidget.Pivot.TopLeft;Place(timer,pos=="TopRight"?.965f:.035f,pos=="BottomLeft"?.83f:.04f,Mathf.Clamp(h.Config.GetInt("TimerSize",32),14,60));
            hudInfo.text=(h.Config.GetBool("ShowSeed",true)?"Seed: "+r.Seed:"")+(h.Config.GetBool("RestartCounter",true)?(h.Config.GetBool("ShowSeed",true)?"   ":"")+"Try: "+h.Attempts:"");Place(hudInfo,.035f,.965f,Mathf.Clamp(h.Config.GetInt("HudInfoSize",20),12,40));
            if(timer.enabled&&h.Config.GetBool("ShowSplitDelta",true)&&r.Splits.Count>0&&h.PreviousBest!=null&&h.PreviousBest.Splits.Count>=r.Splits.Count){int i=r.Splits.Count-1;splitDelta.enabled=true;splitDelta.text=RunRecord.Delta(r.Splits[i]-h.PreviousBest.Splits[i]);Place(splitDelta,.965f,.05f+Mathf.Clamp(h.Config.GetInt("TimerSize",32),14,60)/720f,18);}
        }else{timer.enabled=h.Config.GetBool("ShowEndTimer",true)&&h.Last!=null;if(timer.enabled){timer.text=RunRecord.Time(h.Last.Ms)+(h.NewBest?"  New personal best!":"");if(!h.NewBest&&h.PreviousBest!=null&&h.Last.Result=="Victory"&&h.Last.Valid)timer.text+="  "+RunRecord.Delta(h.Last.Ms-h.PreviousBest.Ms);timer.color=h.NewBest?Green:ink;}}}
        private void AddMarks(Vector3[] positions,int kind,string prefix,Color color){for(int i=0;i<positions.Length;i++){marks.Add(Label(root,prefix+(i+1),0,0,20,color,UIWidget.Pivot.Center));markPositions.Add(positions[i]+Vector3.up*(kind==2?.7f:.45f));markKinds.Add(kind);}}
        private void RefreshLabels(){
            if(scene!="Game"||!h.DeveloperLabels){foreach(UILabel l in marks)if(l!=null)l.enabled=false;return;}
            if(markSacks!=h.SackPositions||markKeys!=h.KeyPositions||markMonsters!=h.MonsterPositions){foreach(UILabel l in marks)if(l!=null)Destroy(l.gameObject);marks.Clear();markPositions.Clear();markKinds.Clear();markSacks=h.SackPositions;markKeys=h.KeyPositions;markMonsters=h.MonsterPositions;AddMarks(markSacks,0,"#",Green);AddMarks(markKeys,1,"K",Gold);AddMarks(markMonsters,2,"M",Red);}
            Camera gameCam=null;if(h.SceneEnvironment!=null){GameObject camObj=h.SceneEnvironment.cameraGirl!=null&&h.SceneEnvironment.cameraGirl.activeInHierarchy?h.SceneEnvironment.cameraGirl:h.SceneEnvironment.cameraPlayer;if(camObj!=null)gameCam=camObj.camera;}if(gameCam==null)gameCam=Camera.main;if(gameCam==null)return;
            Rect r=camera.pixelRect;bool sacks=h.Config.GetBool("ShowSackIDs",true),keys=h.Config.GetBool("ShowKeyIDs",true),monsters=h.Config.GetBool("ShowMonsterIDs",true);float distance=h.Config.GetFloat("LabelDistance",20);bool occlusion=h.Config.GetBool("LabelOcclusion",true);int size=h.Config.GetInt("LabelSize",20);
            for(int i=0;i<marks.Count;i++){UILabel l=marks[i];if(l==null)continue;int kind=markKinds[i];Vector3 pos=markPositions[i],v=gameCam.WorldToScreenPoint(pos);bool show=(kind==0?sacks:kind==1?keys:monsters)&&v.z>0&&v.z<=distance&&r.Contains(new Vector2(v.x,v.y));
                if(show&&occlusion){Vector3 delta=pos-gameCam.transform.position;foreach(RaycastHit hit in Physics.RaycastAll(gameCam.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.35f))){Collider col=hit.collider;if(col==null||col.isTrigger||col.gameObject.layer==root.layer||col.tag=="Player"||col.tag=="key"||col.tag.StartsWith("sack")||col.tag.StartsWith("eye"))continue;if(gameCam.transform.IsChildOf(col.transform)||col.transform.IsChildOf(gameCam.transform))continue;if(h.SceneEnvironment!=null&&h.SceneEnvironment.girl!=null&&(col.transform==h.SceneEnvironment.girl.transform||col.transform.IsChildOf(h.SceneEnvironment.girl.transform)))continue;show=false;break;}}
                l.enabled=show;if(show)Place(l,(v.x-r.xMin)/r.width,(r.yMax-v.y)/r.height,size);
            }
        }
        public void Update(){try{string s=Application.loadedLevelName;if(s!=scene)SceneChanged();if(s!="Menu"&&s!="Game"&&s!="End"&&s!="Over")return;if(root!=null&&(width!=Screen.width||height!=Screen.height||camera==null||!root.activeInHierarchy)){SceneChanged();}if(root==null){if(Time.realtimeSinceStartup<retry)return;retry=Time.realtimeSinceStartup+.5f;if(!Acquire()){if(!reported){reported=true;Log.Warn("SpeedrunTools","Waiting for native NGUI font in "+s);}return;}try{BuildHud();}catch{Dispose();buttonRoot=null;menuLabel=null;throw;}}if(s=="Menu"&&!open)AlignMenuButton();if(pending!=null){UiAction a=pending;pending=null;Do(a);}if(open&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))&&Input.GetKeyDown(KeyCode.V))PasteInput();if(open&&(Input.GetKeyDown(KeyCode.F6)||(Input.GetKeyDown(KeyCode.Escape)&&UIInput.current==null)))Close();RefreshHud();RefreshLabels();if(searchStatus!=null){searchStatus.text=(h.Search.Running?"Searching":"Search")+": "+h.Search.Checked+" checked / "+h.Search.Matched+" matches  "+Short(h.Search.Error,35);if(page=="results"&&Time.realtimeSinceStartup>=refresh&&(displayedMatches!=h.Search.Matched||displayedRunning!=h.Search.Running)){refresh=Time.realtimeSinceStartup+1f;BuildPage();}}}catch(Exception e){if(!reported){reported=true;Log.Error("SpeedrunTools","Native UI: "+e);} }}
    }
}
