using System;
using System.Collections.Generic;
using System.Linq;
using CigaretteTelephone;

// Native-boundary simulation. Production source is compiled unchanged with this harness.
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.Class)] public class HarmonyPatch:Attribute { public HarmonyPatch(Type t,string n){} }
 public class HarmonyFinalizer:Attribute {} public class HarmonyPrefix:Attribute {}public class HarmonyPostfix:Attribute {}
}
namespace UnityEngine { public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}} public static class Input{public static Vector2 mousePosition=new Vector2(400,300);} public static class Debug { public static void LogWarning(object o){} } }
public static class LocHelper{public static string Locale="zh";public static string GetCurrentLocaleCode(){return Locale;}}
public interface IMod { void Init(ModManifest m); void OnEnable(); void OnDisable(); }
public class ModManifest { public string ID; } public class LoadedMod { public ModManifest Manifest; public Dictionary<string,object> Sprites=new Dictionary<string,object>(); }
public static class ModHook {
 public static event Action<ModItemDirectory> OnModItemDirectoryInit; public static event Action<LoadedMod> OnModAssetsLoaded; public static event Action<string> OnNewGameStarted;
 public static event Action OnGameLoadedInit; public static event Action OnGameLoadedLate,OnShutterOpenedLate,OnWakingUpLate;
 public static event Action<RichTextBuilder,GameItem> OnCreateTooltipLate;
 public static void Load(){OnGameLoadedLate?.Invoke();}
}
public class ModItemDirectory { public void Add(string id,Func<GameItem> f){DirectoryMaster.Factories[id]=f;} }
public class TagState {
 public bool valueBool;public int valueInt;public bool enabled;public TagState SetInt(int n){valueInt=n;return this;}public int GetInt(){return valueInt;} public TagState Enable(){enabled=true;return this;} public TagState SetBool(bool b){valueBool=b;return this;}
 public bool GetBool(){return valueBool;}
}
public class SlotMarker {}
public class GraphNodeStorage {}
public class GameItem:GraphNodeStorage {
 public string identifier,name,shortDescription,flavorText,customText;
 public List<ItemFeature> itemFeatures=new List<ItemFeature>();public void AddItemFeature(ItemFeature f){itemFeatures.Add(f);}public bool IsTag(string s){return tags.ContainsKey(s)&&tags[s].enabled;}
 public GridShape shape;public string spriteAtlasPath="native",spritePath="native";public GameItem SetSpriteAndShapeFromMod(string mod,string key){spriteAtlasPath=mod;spritePath=key;return this;}
 public bool owned=true; public long unitValue; public int unitCount=1; public bool destroyed;
 public PixelWindow contentWindow; public GameInventory parentInventory;
 public Dictionary<string,TagState> tags=new Dictionary<string,TagState>();
 public Func<GameItem,GameInventory,SlotMarker,bool> canActivateSlotItemFunc,mayActivateSlotItemFunc;
 public Action<GameItem,GameInventory,SlotMarker> onActivateSlotItemFunc;
 public Action<GameItem> onLoaded;
 public long GetNegociatedValue(){return unitValue;} public long GetCurrentValue(bool a=false,bool b=false,bool c=false,bool d=false,long e=0){return unitValue;} public void SetGameItemType(string s){}
 public void SetContentWindow(PixelWindow p){contentWindow=p;}
 public void SetShape(GridShape s){shape=s;}
 public void EnableTag(string s,bool b){if(!tags.ContainsKey(s))tags[s]=new TagState();tags[s].Enable();}
 public GameItem ModifyTag(string id,Action<TagState> f,bool b){if(!tags.ContainsKey(id))tags[id]=new TagState();f(tags[id]);return this;}
 public TagState GetTagReadonly(string id){return tags.ContainsKey(id)?new TagState{valueBool=tags[id].valueBool,valueInt=tags[id].valueInt,enabled=tags[id].enabled}:new TagState();}
 public void Destroy(){destroyed=true;if(parentInventory!=null)parentInventory.Expel(this);}
}
public class GameItemElement:GameItem { public GameItemElement(string id,string a,string b,PixelWindow w){identifier=id;contentWindow=w;} }
public class GridShape { public int width,height; }
public class GridShapeBuilder { private int width,height; public GridShapeBuilder(int a,int b){width=a;height=b;} public GridShapeBuilder SetDataFill(byte b){return this;} public GridShape Build(){return new GridShape{width=width,height=height};} }
public class ItemMouseDoubleClickHandler {public static ItemMouseDoubleClickHandler current=new ItemMouseDoubleClickHandler();public int opens;public UnityEngine.Vector2 lastPosition;public void OpenContentAction(GameItem i,UnityEngine.Vector2 pos){opens++;lastPosition=pos;i.contentWindow.Show();}}
public class PixelWindow:GraphNodeStorage { public GraphNodeStorage child; public bool isLocked; public PixelWindow Show(){return this;} }
public class GameInventory:GraphNodeStorage {
 public List<GameItem> children=new List<GameItem>(); public int Capacity=10000;
 public Func<GameItem,GameInventory,bool> mayInventoryAddItemFunc,mayInventoryRemoveItemFunc;
 public Action<GameItem> added,removed;
 public bool Expel(GameItem i){if(!children.Remove(i))return false;i.parentInventory=null;removed?.Invoke(i);return true;}
}
public class GameGridInventory:GameInventory {}
public static class DirectoryUtils {
 public static (PixelWindow,GameInventory) CreateInventoryWindow(int x,int y,bool b){var g=new GameGridInventory{Capacity=10};return(new PixelWindow{child=g},g);}
}
public static class DirectoryMaster {
 public static Dictionary<string,Func<GameItem>> Factories=new Dictionary<string,Func<GameItem>>();
 public static int PackCreates; public static int FailPackAt=-1;
 public static GameItem Item(string id,bool own){
  if(id=="sign_food")return new GameItem{identifier=id,unitValue=100,shape=new GridShape(),spriteAtlasPath="Items/items_sign",spritePath="food_sign"};
  if(id==Shop.CigaretteId){PackCreates++;if(PackCreates==FailPackAt)throw new Exception("injected factory failure");var pack=new GameItem{identifier=id,name="海明威香烟",unitValue=80};pack.EnableTag("CIGARETTE_TAG",false);return pack;}
  if(Factories.ContainsKey(id))return Factories[id]();
  return new GameItem{identifier=id};
 }
}
public static class GraphUtils { public static bool CanAccept(GraphNodeStorage n,GameItem i){var g=(GameInventory)n;return g.children.Count<g.Capacity;}
 public static int TryAcceptAll(GraphNodeStorage n,GameItem i,int amount){var g=(GameInventory)n;if(g.children.Count>=g.Capacity || (g.mayInventoryAddItemFunc!=null&&!g.mayInventoryAddItemFunc(i,g)))return i.unitCount;g.children.Add(i);i.parentInventory=g;g.added?.Invoke(i);return 0;}
 public static List<T> FindAllChildrenType<T>(GraphNodeStorage n,Func<T,bool> a,Func<T,bool> b) where T:GraphNodeStorage {
  var result=new List<T>();var item=n as GameItem;
  if(item!=null&&item.contentWindow!=null){foreach(var c in ((GameInventory)item.contentWindow.child).children){if(c is T)result.Add((T)(object)c);result.AddRange(FindAllChildrenType<T>(c,a,b));}}
  return result;
 }
}
public static class ContainerHelper { public static void SetBasicContainerValueChangeRule(GameItem i,GameInventory g){g.added=x=>i.unitValue+=x.unitValue;g.removed=x=>i.unitValue-=x.unitValue;} }
public static class AudioHelper { public static void InitCartonCard(GameItem i){} public static void InitPackagedAudio(GameItem i){} }
public class EmporiumEntry {
 public static EmporiumEntry Instance=new EmporiumEntry();
 public List<GameItem> GetAllNonOwnedItem(){return frontInvinvElement.children.Concat(backInvinvElement.children).Where(i=>!i.owned).ToList();} public GameGridInventory frontInvinvElement=new GameGridInventory(); public GameGridInventory invElement=new GameGridInventory(),docInvElement=new GameGridInventory(),backInvinvElement=new GameGridInventory(),showcaseElement=new GameGridInventory();
}
public class StoreClientManager { public List<StoreClient> clientStack=new List<StoreClient>(); public Dictionary<string,int> clientTracker=new Dictionary<string,int>(); public void AddClient(StoreClient c){clientStack.Add(c);clientTracker[c.identifier]=1;} public void TryAddClient(StoreClient c,bool noDuplicate){int days;if(clientTracker.TryGetValue(c.identifier,out days)&&days!=0)return;if(!noDuplicate||!clientStack.Any(x=>x.identifier==c.identifier))AddClient(c);} public void GenerateClient(){} }
public class StoreClientInstance { public StoreClient client; public StoreClient GetClientBlueprint(){return client;} }
public class PlayerStore {
 public static PlayerStore Instance=new PlayerStore(); public static bool IsInstanceExist(){return Instance!=null;}
 public int wildFavor;public Dictionary<string,NetworkUpgrade> networkUpgrade=new Dictionary<string,NetworkUpgrade>();
 public Dictionary<long,StorePhoneClient> PhoneClientDict=new Dictionary<long,StorePhoneClient>();
 public StoreClientManager storeClientManager=new StoreClientManager(); public StoreClientInstance currentClientInstance;
 public List<string> futurStoreClientIdQueue=new List<string>(); public List<int> futurStoreClientDayQueue=new List<int>(); public void GetNextClient(){} public void BuyItem(GameItem i){} public void HandleFutureClientQueue(){}
 public int playerCash=100000; public int Charges; public bool RejectQueue,ThrowQueue;
 public Dictionary<string,string> data=new Dictionary<string,string>();
 public void QueueFuturClient(string id,int d){if(ThrowQueue)throw new Exception("injected queue failure");if(!RejectQueue){futurStoreClientIdQueue.Add(id);futurStoreClientDayQueue.Add(d);}}
 public bool TryAddDirectSellingItemToTable(GameItem i,bool own,bool stolen,bool ignore,int heat){i.owned=own;return GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement,i,-1)==0;} public bool HasCredit(int x){return playerCash>=x;}
 public void ModCash(int x,bool b){playerCash+=x;Charges++;}
 public int InventoryScans; public List<GameItem> FindAllItem(bool b){InventoryScans++;return EmporiumEntry.Instance.invElement.children.Concat(EmporiumEntry.Instance.docInvElement.children).Concat(EmporiumEntry.Instance.backInvinvElement.children).ToList();}
}
public class StorePhoneClient {
 public enum PhoneState{Regular} public enum PhoneClientType{None}
 public bool dialedBefore; public string displayName,locID,dialogFuncId; public PhoneState phoneState; public PhoneClientType phoneClientType; public List<string> alias;
 public string GetLocalizedDisplayName(){return displayName;}
}
public static class PhoneClientList {public static Dictionary<string,Func<StorePhoneClient,Dialogue>> DialogFuncs=new Dictionary<string,Func<StorePhoneClient,Dialogue>>();}
public static class StoreClientListDict {public static Dictionary<string,Func<StoreClient>> storeClientDict=new Dictionary<string,Func<StoreClient>>();public static StoreClient CreateStoreClient(string id){Func<StoreClient> f;return storeClientDict.TryGetValue(id,out f)?f():new StoreClient{identifier=id,spriteName="native-buyer-sprite",clientBudget=123};}}
public class Dialogue {
 public string title,plainText; public Dialogue nextDialogue; public Action endAction;
 public List<(GameItem,Dialogue,Action)> choices=new List<(GameItem,Dialogue,Action)>();
 public Dialogue SetText(string t,string s){title=t;plainText=s;return this;}
 public Dialogue SetEndAction(Action a){endAction=a;return this;}
 public Dialogue NextDialogue(){return nextDialogue??(nextDialogue=new Dialogue());}
 public Dialogue SetNextDialogue(Dialogue d){nextDialogue=d;return this;}
 public Dialogue AddChoice(GameItem i,string n,string d,Dialogue next,Action a,Func<bool> can){choices.Add((i,next,a));return this;}
}
public class PhoneUIManager {public static PhoneUIManager Instance=new PhoneUIManager();public void OnPhoneDialogEnd(bool b){}public void OpenUI(){}public void AutoCall(long n){} }
public class DialogUIManager {public static DialogUIManager Instance=new DialogUIManager();public void CurrentClientLeave(int n){} }
public static class SpriteDict {public static string GetCourrierSpriteName(){return "native_courier";}public static string GetAshishSpriteName(){return "native_courier";} }
public class StoreClient {public Action<GameItem> onItemAddedToWeighted;public int clientBudget=123;public List<string> clientBuyingTagList=new List<string>{"SUBSTANCE"},clientBuyingIdList=new List<string>{"not-tobacco"},clientItemFeatureBuying=new List<string>{"native-filter"};public Func<GameItem,bool> willAcceptItem;
 public const string FACTION_MIDDLE="FACTION_MIDDLE"; public Action<GameItem,int> onItemSold; public Action onDealAccepted; public bool isOfferWholesale; public int sellPriceModifier; public enum ClientIntent{DIALOGUE,BUY,SELL} public string identifier,displayName,spriteName,clientFaction;public ClientIntent clientIntent;
 public bool isBargainAvailable,isRegularSellDisable;public Dialogue mainDialogue=new Dialogue(),allDoneDialogue;public Action OnDismiss;
 public void CompleteClientCreation(bool b){}
}
public class RichTextBuilder {public List<string> lines=new List<string>();public void AddLine(string s,object color){lines.Add(s);} }
public static class RenderHandler {public static class ColorPalette {public static object LightBlue=new object();} }
public static class ModHelper {
 public static int GetModDataInt(string id,string k,int def){string v;return PlayerStore.Instance.data.TryGetValue(k,out v)?int.Parse(v):def;}
 public static void SetModDataInt(string id,string k,int v){PlayerStore.Instance.data[k]=v.ToString();}
 public static bool GetModDataBool(string id,string k,bool def){string v;return PlayerStore.Instance.data.TryGetValue(k,out v)?bool.Parse(v):def;}
 public static void SetModDataBool(string id,string k,bool v){PlayerStore.Instance.data[k]=v.ToString();}
 public static PaperUI CreatePaper(string a,string b,string c,int w,int h){return new PaperUI();}
}
public class PaperUI {public void AddText(int a,int b,int c,int d,string e,string f,string g,string h,int i){}public void AddButton(int a,int b,int c,int d,string e,Action f,string g,string h){}public void Close(){}public void Show(){} }
public class CustomUIElement {public string value;public CustomUIElement SetText(string s){value=s;return this;}public string GetString(){return value;}public void SetInteractable(bool b){} }
public class CustomUIWindow {public CustomUIElement Get(string s){return new CustomUIElement();} }
public class CustomUIBuilder {
 public CustomUIWindow Handle=new CustomUIWindow();public CustomUIBuilder SetSize(int w,int h){return this;}public CustomUIBuilder Center(){return this;}
 public void AddLabel(string s,string id){}public void AddInput(string a,string b,Action<string> c,string d,Action<string> e){}
 public void AddButton(string a,Action b,string c){}public void AddCloseButton(Action a,string b){}public void Show(){}
}
public class CustomUIManager {public static CustomUIManager Instance=new CustomUIManager();public enum Style{Game}public CustomUIBuilder CreateWindow(string a,string b,string c,object d,Style e){return new CustomUIBuilder();} }

public class NetworkUpgrade{
 public List<string> prerequisite=new List<string>();public string id,source,tab;public int cost,state;public bool isRepeatable;public Func<string> titleProvider,subtitleProvider,descriptionProvider,alreadyBoughtProvider;
 public static bool TestUnlocked=true;public static NetworkUpgrade Definition;public static Action UnlockAction;public static Dictionary<string,Action> Actions=new Dictionary<string,Action>();public static int Registrations;
 public NetworkUpgrade(string s){id=s;}public bool IsUnlocked(){return state==2;}
 public static bool IsUnlocked(string id){NetworkUpgrade n;return TestUnlocked||(PlayerStore.IsInstanceExist()&&PlayerStore.Instance.networkUpgrade.TryGetValue(id,out n)&&n.IsUnlocked());}
 public static void MarkUnlockedSilently(string id){PlayerStore.Instance.networkUpgrade[id].state=2;}
 public static void RegisterTabLabel(string id,Func<string> f){}
 public static void RegisterModUpgrade(NetworkUpgrade d,Action a){if(!PlayerStore.IsInstanceExist())throw new Exception("native PlayerStore construction before save load");Registrations++;Definition=d;UnlockAction=a;Actions[d.id]=a;if(!PlayerStore.Instance.networkUpgrade.ContainsKey(d.id))PlayerStore.Instance.networkUpgrade[d.id]=d;}
 public static bool SimulateNativeBuy(string id){var n=PlayerStore.Instance.networkUpgrade[id];var p=PlayerStore.Instance;if(n.state!=1||n.prerequisite.Any(k=>!IsUnlocked(k))||n.cost>(long)p.playerCash+p.wildFavor)return false;int favor=Math.Min(p.wildFavor,n.cost);p.wildFavor-=favor;p.playerCash-=n.cost-favor;n.state=2;Actions[id]();return true;}
}

public static class ShowcaseHelper{
 public static void InitShowcaseSpecialItem(GameItem i,string type){i.EnableTag("SHOWCASE_SPECIAL_ITEM_TAG",false);}
 public static bool IsShowcaseContainItemById(string id){return EmporiumEntry.Instance.showcaseElement.children.Any(i=>i.identifier==id);}
 public static List<(string,int,string)> GetDisplayCasePrediction(){return new List<(string,int,string)>();}
 public static string CreateClientByStockType(string type){return "stub_native_buyer";}
}
public static class TypeHelper{public static string GetTypeDisplayName(string s){return s;}}

namespace CigaretteTelephone { internal static class NativeTobaccoCards { internal static void Open(bool fake){} internal static void Close(){} internal static void RefreshLanguage(){} internal static void Dispose(){} } }

public static class GeneralHelper { public static void SetItemOwned(GameItem i,bool own){i.owned=own;} public static bool IsItemOwned(GameItem i){return i.owned;} public static bool IsItemEffectivelyOwned(GameItem i){return i.owned;} }
public class ItemFeature{public string Id;}
public static class ItemFeatureList{public static ItemFeature CigaretteFakeAuthenticity(){return new ItemFeature{Id="fakeGenuine"};}}
public static class InsCigaretteHelper{public static void SetGenuine(GameItem i){foreach(var k in new[]{"CIGARETTE_LOGO","CIGARETTE_BOX","CIGARETTE_SEAL","CIGARETTE_LETTERING"})i.ModifyTag(k,t=>t.Enable().SetInt(0),false);}}


public class StoreStation { public static StoreStation Instance=new StoreStation(); public int dayCounter=50; }
