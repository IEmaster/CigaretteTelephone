using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CigaretteTelephone;
namespace HarmonyLib { public static class AccessTools{public static FieldInfo Field(Type t,string n){return t.GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);}} public class HarmonyPatch:Attribute{public HarmonyPatch(Type t,string s){}} public class HarmonyPostfix:Attribute{} }
namespace UnityEngine {
 public class Object {
  public bool destroyed;
  public static bool operator ==(Object a,Object b){bool x=ReferenceEquals(a,null)||(!ReferenceEquals(a,null)&&a.destroyed),y=ReferenceEquals(b,null)||(!ReferenceEquals(b,null)&&b.destroyed);return x||y?x==y:ReferenceEquals(a,b);}
  public static bool operator !=(Object a,Object b){return !(a==b);}public override bool Equals(object o){return ReferenceEquals(this,o);}public override int GetHashCode(){return base.GetHashCode();}
  public static GameObject Instantiate(GameObject original,Transform parent,bool world){var g=original.Clone();g.transform.SetParent(parent,false);return g;}
  public static void Destroy(Object o){if(o==null)return;o.destroyed=true;var g=o as GameObject;if(g!=null){foreach(var ch in g.transform.children.ToList())Destroy(ch.gameObject);g.transform.SetParent(null,false);}}
 }
 public class Component:Object {public GameObject gameObject;public Transform transform{get{return gameObject.transform;}}}
 public class MonoBehaviour:Component {public bool enabled=true;}
 public class Transform:Component {
  public List<Transform> children=new List<Transform>(); public Transform parent;
  public Transform Find(string name){return children.FirstOrDefault(x=>x.gameObject.name==name);}
  public T GetComponent<T>() where T:Component{return gameObject.GetComponent<T>();}
  public void SetParent(Transform p,bool world){if(parent!=null)parent.children.Remove(this);parent=p;if(p!=null)p.children.Add(this);}
  public void SetAsLastSibling(){if(parent!=null){parent.children.Remove(this);parent.children.Add(this);}}
 }
 public class GameObject:Object {
  public static List<GameObject> All=new List<GameObject>();public string name;public bool activeSelf=true;public Transform transform;public List<Component> components=new List<Component>();
  public GameObject(string n){name=n;transform=new Transform{gameObject=this};All.Add(this);}
  public void SetActive(bool b){activeSelf=b;}
  public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
  public T GetComponent<T>() where T:Component{return components.OfType<T>().FirstOrDefault();}
  public T[] GetComponentsInChildren<T>(bool inactive) where T:Component{return components.OfType<T>().Concat(transform.children.SelectMany(c=>c.gameObject.GetComponentsInChildren<T>(inactive))).ToArray();}
  public GameObject Clone(){var g=new GameObject(name){activeSelf=activeSelf};foreach(var c in components){Component v;if(c is TMPro.TextMeshProUGUI){var t=(TMPro.TextMeshProUGUI)c;v=new TMPro.TextMeshProUGUI{text=t.text,fontSize=t.fontSize};}else if(c is UnityEngine.UI.Button){v=new UnityEngine.UI.Button{onClick=((UnityEngine.UI.Button)c).onClick};}else if(c is TMPLocalizer)v=new TMPLocalizer();else v=new UnityEngine.Localization.Components.LocalizeStringEvent();v.gameObject=g;g.components.Add(v);}foreach(var ch in transform.children){ch.gameObject.Clone().transform.SetParent(g.transform,false);}return g;}
 }
 public class AudioSource:Object{public int played;public void Play(){played++;}}
 public enum KeyCode{Escape}public static class Input{public static bool pressed;public static bool GetKeyDown(KeyCode k){return pressed;}}
 public static class Debug{public static List<string> warnings=new List<string>();public static void LogWarning(object o){warnings.Add(o.ToString());}}
}
namespace TMPro {public class TextMeshProUGUI:UnityEngine.MonoBehaviour{public string text;public bool enableAutoSizing;public float fontSize=38,fontSizeMin,fontSizeMax;}}
namespace UnityEngine.Localization.Components{public class LocalizeStringEvent:UnityEngine.MonoBehaviour{}}
namespace UnityEngine.UI {public class Button:UnityEngine.MonoBehaviour{public class ButtonClickedEvent{public Action action;public void AddListener(Action a){action+=a;}public void Invoke(){action?.Invoke();}}public ButtonClickedEvent onClick=new ButtonClickedEvent();}}
public class ModManifest{}
public static class LocHelper{public static string Locale="zh";public static string GetCurrentLocaleCode(){return Locale;}}
public class TMPLocalizer:UnityEngine.MonoBehaviour{}
public class PaperUIManager:UnityEngine.Object{
 public static PaperUIManager Instance;public UnityEngine.GameObject cardChem;public UnityEngine.AudioSource audioSourcePickup=new UnityEngine.AudioSource(),audioSourceDrop=new UnityEngine.AudioSource();
 public void CloseAllPaperUI(){}public void CloseAllPaperUIForSleep(){}
}
public static class ModHelper{public static int Closed;public static void ClosePaper(string id,string key){Closed++;}}
namespace CigaretteTelephone{internal static class Shop{internal const string Id="cigarette_telephone";internal static string Name{get{return L.Text("supplier.official");}}internal static string FakeName{get{return L.Text("supplier.fake");}}internal const long Number=316,FakeNumber=1124;internal const string DialogId="official";internal static bool Enabled=true;internal static string PhoneNumber(bool fake){return fake?"1124":"0316";}}}
public class StorePhoneClient{public string dialogFuncId;}
public class PlayerStore{public static PlayerStore Instance=new PlayerStore();public static bool IsInstanceExist(){return Instance!=null;}public Dictionary<long,StorePhoneClient> PhoneClientDict=new Dictionary<long,StorePhoneClient>();}
public class PhoneUIManager:UnityEngine.Object{public long currentNumber;public UnityEngine.GameObject phonePanel;public TMPro.TextMeshProUGUI numberDisplay;}
class CardLifecycleTests {
 static int count,nativeClosed;
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);count++;Console.WriteLine("PASS "+s);}
 static UnityEngine.GameObject Panel(){return UnityEngine.GameObject.All.LastOrDefault(g=>!g.destroyed&&g.name=="CigaretteTelephoneBusinessCard");}
 static PaperUIManager Manager(bool close=true){var root=new UnityEngine.GameObject("NativePaperGroup");var card=new UnityEngine.GameObject("_ChemCard");card.transform.SetParent(root.transform,false);foreach(var name in new[]{"Text (TMP) (2)","Text (TMP) (3)"}){var text=new UnityEngine.GameObject(name);text.transform.SetParent(card.transform,false);text.AddComponent<TMPro.TextMeshProUGUI>().text="native";text.AddComponent<TMPLocalizer>();text.AddComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();}if(close){var b=new UnityEngine.GameObject("CloseButton");b.transform.SetParent(card.transform,false);b.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(()=>nativeClosed++);}return new PaperUIManager{cardChem=card};}
 static void Invoke(Type type,string method){type.GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);}
 static void Main(){
  var phone=new PhoneUIManager{currentNumber=316,phonePanel=new UnityEngine.GameObject("phone"),numberDisplay=new TMPro.TextMeshProUGUI{text="316"}};
  PlayerStore.Instance.PhoneClientDict[316]=new StorePhoneClient{dialogFuncId=Shop.DialogId};
  TobaccoPhoneDisplay.Apply(phone);Check(phone.numberDisplay.text=="0316","official dial display preserves leading zero");
  phone.currentNumber=1124;phone.numberDisplay.text="1124";TobaccoPhoneDisplay.Apply(phone);Check(phone.numberDisplay.text=="1124","fake phone unaffected");
  phone.currentNumber=316;phone.numberDisplay.text="foreign";PlayerStore.Instance.PhoneClientDict[316].dialogFuncId="other";TobaccoPhoneDisplay.Apply(phone);Check(phone.numberDisplay.text=="foreign","foreign contact display preserved");

  PaperUIManager.Instance=Manager();var original=PaperUIManager.Instance.cardChem;
  NativeTobaccoCards.Open(false);var panel=Panel();Check(panel!=null&&panel.activeSelf,"official card opens completely");
  Check(panel.transform.Find("Text (TMP) (2)").GetComponent<TMPro.TextMeshProUGUI>().text==Shop.Name&&panel.transform.Find("Text (TMP) (3)").GetComponent<TMPro.TextMeshProUGUI>().text=="0316","native text slots show exact official name and number");
  Check(panel.GetComponentsInChildren<TMPLocalizer>(true).All(x=>!x.enabled)&&panel.GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true).All(x=>!x.enabled),"clone localization cannot rewrite supplier name");
  Check(original.GetComponentsInChildren<TMPLocalizer>(true).All(x=>x.enabled)&&original.transform.Find("Text (TMP) (2)").GetComponent<TMPro.TextMeshProUGUI>().text=="native","original card text and localization untouched");
  NativeTobaccoCards.Open(true);Check(Panel()==panel&&panel.transform.Find("Text (TMP) (3)").GetComponent<TMPro.TextMeshProUGUI>().text=="1124","switching suppliers reuses one panel and updates number");
  panel.transform.Find("CloseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(!panel.activeSelf&&nativeClosed==0,"clone close button closes clone instead of original");
  original.transform.Find("CloseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(nativeClosed==1,"original persistent close listener preserved");
  int drops=PaperUIManager.Instance.audioSourceDrop.played;NativeTobaccoCards.Close();NativeTobaccoCards.Close();Check(PaperUIManager.Instance.audioSourceDrop.played==drops,"repeated close is idempotent without repeated audio");
  NativeTobaccoCards.Open(false);Invoke(typeof(TobaccoCardCloseAll),"Postfix");Check(!panel.activeSelf,"native close-all closes tobacco card");
  NativeTobaccoCards.Open(false);Invoke(typeof(TobaccoCardCloseForSleep),"Postfix");Check(!panel.activeSelf,"sleep closes tobacco card");
  NativeTobaccoCards.Open(false);UnityEngine.Input.pressed=true;typeof(TobaccoCardEscape).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(panel.GetComponent<TobaccoCardEscape>(),null);UnityEngine.Input.pressed=false;Check(!panel.activeSelf,"Escape closes tobacco card");
  for(int i=0;i<50;i++){NativeTobaccoCards.Open(i%2==0);NativeTobaccoCards.Close();}Check(UnityEngine.GameObject.All.Count(g=>!g.destroyed&&g.name=="CigaretteTelephoneBusinessCard")==1,"fifty open/close cycles never accumulate panels");
  NativeTobaccoCards.Dispose();Check(panel.destroyed&&Panel()==null,"disable disposal destroys panel and clears references");
  PaperUIManager.Instance=Manager(false);NativeTobaccoCards.Open(false);Check(Panel()==null&&UnityEngine.Debug.warnings.Count>0,"changed native layout fails cleanly without unclosable panel");
  Check(!UnityEngine.GameObject.All.Any(g=>!g.destroyed&&g.name=="TobaccoCardBuild"),"failed construction cleans hidden staging parent");
  PaperUIManager.Instance=Manager();NativeTobaccoCards.Open(true);var recovered=Panel();Check(recovered!=null&&recovered.activeSelf,"opening retries successfully after failed construction");
  PaperUIManager.Instance=Manager();NativeTobaccoCards.Open(false);Check(recovered.destroyed&&Panel()!=recovered,"new scene manager disposes old panel instead of reusing stale parent");
  NativeTobaccoCards.Dispose();PaperUIManager.Instance=null;NativeTobaccoCards.Open(false);NativeTobaccoCards.Close();Check(Panel()==null,"missing scene manager safely leaves no panel");
  PaperUIManager.Instance=Manager();LocHelper.Locale="en";NativeTobaccoCards.Open(false);Check(Panel().transform.Find("Text (TMP) (2)").GetComponent<TMPro.TextMeshProUGUI>().text=="Tobacco Bureau","English card heading uses localized supplier name");
  LocHelper.Locale="zh-Hant";NativeTobaccoCards.RefreshLanguage();Check(Panel().transform.Find("Text (TMP) (2)").GetComponent<TMPro.TextMeshProUGUI>().text=="國家菸草局"&&Panel().transform.Find("Text (TMP) (3)").GetComponent<TMPro.TextMeshProUGUI>().text=="0316","visible card refreshes traditional name without changing phone");
  NativeTobaccoCards.Dispose();LocHelper.Locale="zh";
  Console.WriteLine("TOTAL "+count+" native-card lifecycle model checks passed");
 }
}
