
using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
namespace CigaretteTelephone {
 internal static class L {
  internal const string ModId = "cigarette_telephone";
  internal static string LanguageOverride = "Auto";
  internal static string Resolve(string code, string choice) {
   if (choice == "简体中文") return "zh";
   if (choice == "繁體中文") return "zh-Hant";
   if (choice == "English") return "en";
   code = (code ?? "").Replace('_','-').ToLowerInvariant();
   if (code == "tchinese" || code.StartsWith("zh-hant") || code == "zh-tw" || code == "zh-hk" || code == "zh-mo") return "zh-Hant";
   if (code == "schinese" || code == "zh" || code.StartsWith("zh-hans") || code == "zh-cn" || code == "zh-sg") return "zh";
   return "en";
  }
  internal static string Code { get { return Resolve(GameLanguage.Code, LanguageOverride); } }
  internal static string Text(string key, params object[] args) {
   string[] row;
   if (!Rows.TryGetValue(key, out row)) throw new ArgumentException("Missing localization key: " + key);
   string code = Code, value = row[code == "zh" ? 0 : code == "zh-Hant" ? 1 : 2];
   return args == null || args.Length == 0 ? value : string.Format(CultureInfo.CurrentCulture, value, args);
  }
  internal static void Configure(ModManifest manifest, Action refresh = null) {
#if !NATIVE_BOUNDARY
   currentManifest = manifest; changed = refresh;
   if (!configured) {
    configured = true;
    var language = ModConfig.For(ModId).Define("language", "Auto", "Language / 语言 / 語言",
      () => "Language / 语言 / 語言", new[]{"Auto","简体中文","繁體中文","English"},
      () => "Auto: follow game language / 跟随游戏 / 跟隨遊戲", false);
    LanguageOverride = language.Value;
    language.OnChanged += value => {
     LanguageOverride = value;
     if (enabled) { FollowLanguage(); Refresh(); }
    };
   }
   // Init runs before the game has finished loading its localization tables.
   ApplyManifest(currentManifest);
#endif
  }
#if !NATIVE_BOUNDARY
  private static bool configured, enabled;
  private static void FollowLanguage() { GameLanguage.Follow(LanguageOverride == "Auto", Refresh); }
  private static ModManifest currentManifest;
  private static Action changed;
  internal static void ApplyManifest(ModManifest manifest) {
   if (manifest == null || manifest.ID != ModId) return;
   manifest.Name = Text("mod.name"); manifest.Description = Text("mod.description");
  }
  private static void Refresh() { ApplyManifest(currentManifest); if (changed != null) changed(); }
#endif
  internal static void Enable() {
#if !NATIVE_BOUNDARY
   enabled = true;
   ApplyManifest(currentManifest);
   FollowLanguage();
#endif
  }
  internal static void Disable() {
#if !NATIVE_BOUNDARY
   enabled = false;
   GameLanguage.Stop();
#endif
  }
  private static readonly Dictionary<string,string[]> Rows = new Dictionary<string,string[]> {
   { "mod.name", new[]{"烟草一键订货", "菸草一鍵訂貨", "Tobacco, One Call"} },
   { "mod.description", new[]{"王尔德处购买许可证后，分别开通国家烟草局0316与假烟贩子1124。每条10包，次日优先送货，原版柜台付款。 (1.0.1.5)", "於王爾德處購買許可證後，分別開通國家菸草局0316與假菸販子1124。每條10包，次日優先送貨，於原版櫃檯付款。 (1.0.1.5)", "Buy a license from Wilde, then unlock the Tobacco Bureau (0316) and Counterfeit Dealer (1124) separately. Ten packs per carton; priority next-day delivery and native counter payment. (1.0.1.5)"} },
   { "supplier.official", new[]{"国家烟草局", "國家菸草局", "Tobacco Bureau"} },
   { "supplier.fake", new[]{"假烟贩子", "假菸販子", "Counterfeit Dealer"} },
   { "license.name", new[]{"烟草许可证", "菸草許可證", "Tobacco License"} },
   { "license.subtitle", new[]{"烟草进货线路的前置许可", "菸草進貨管道的前置許可", "Required before unlocking either supplier"} },
   { "license.description", new[]{"获得烟草经营许可及一块烟草霓虹灯牌，发放到自家柜台。放入展示柜后按原版普通灯牌75%候选概率吸引买烟顾客，受每日客流名额限制，同类不叠加。两条订货线路需另行解锁。", "取得菸草經營許可及一塊菸草霓虹燈牌，發放至自家櫃檯。放入展示櫃後，依原版普通燈牌75%候選機率吸引買菸顧客，受每日客流名額限制，同類不疊加。兩條訂貨管道須另行解鎖。", "Grants a tobacco license and a neon sign on your counter. In a display case, the sign uses the native 75% candidate chance to attract tobacco shoppers, subject to the daily visitor quota. Duplicate signs do not stack. Unlock each supplier separately."} },
   { "license.bought", new[]{"烟草许可证已取得，可分别开通两条订货线路。", "已取得菸草許可證，可分別開通兩條訂貨管道。", "License acquired. Each supplier can now be unlocked separately."} },
   { "route.subtitle", new[]{"海明威{0}进货渠道 · {1}", "海明威{0}進貨管道 · {1}", "Hemingway {0} supply · {1}"} },
   { "kind.genuine", new[]{"香烟", "香菸", "cigarettes"} },
   { "kind.fake", new[]{"假烟", "假菸", "counterfeit cigarettes"} },
   { "route.description", new[]{"独立开通{0}订货线路。解锁后名片放到自家柜台，电话加入{1}。{2}每条10包，次日送货、收货付款。不包含另一条线路。", "獨立開通{0}訂貨管道。解鎖後名片放至自家櫃檯，電話加入{1}。{2}每條10包，次日送貨、收貨付款。不包含另一條管道。", "Unlock {0} independently. A business card appears on your counter and {1} is added to quick dial. {2} Ten packs per carton. Next-day delivery, payment on receipt. The other supplier is not included."} },
   { "price.official", new[]{"原版海明威香烟640/条。", "原版海明威香菸每條640。", "Native Hemingway cigarettes: 640 credits per carton."} },
   { "price.fake", new[]{"海明威假烟320/条起，成功收货每10条后续降10，最低200/条；主要靠防伪花纹辨别。", "海明威假菸每條320起，每成功收貨10條，後續單價降10，最低每條200；主要以防偽花紋辨別。", "Counterfeit Hemingway cartons start at 320 credits. Each 10 cartons actually purchased lowers future prices by 10, down to 200. Look for the different security pattern."} },
   { "route.bought", new[]{"{0}订货渠道已开通。", "{0}訂貨管道已開通。", "{0} is unlocked."} },
   { "phone.collision", new[]{"{0}已被其他联系人占用，本模组未覆盖该联系人。", "{0}已被其他聯絡人使用，本模組未覆蓋該聯絡人。", "Number {0} belongs to another contact. This mod has not overwritten it."} },
   { "card.name", new[]{"{0}订货名片 · {1}", "{0}訂貨名片 · {1}", "{0} business card · {1}"} },
   { "card.description", new[]{"订货电话：{0}。每条10包海明威{1}。次日送货，收货付款。需先在王尔德处解锁对应渠道。", "訂貨電話：{0}。每條10包海明威{1}。次日送貨，收貨付款。須先在王爾德處解鎖對應管道。", "Order at {0}. Ten Hemingway packs per carton. {1} Next-day delivery; pay on receipt. Unlock this supplier at Wilde first."} },
   { "card.price.official", new[]{"香烟，640/条", "香菸，每條640", "Genuine cigarettes: 640 credits per carton."} },
   { "card.price.fake", new[]{"假烟，320/条起，累计进货优惠至200/条", "假菸，每條320起，累計進貨優惠至每條200", "Counterfeit cigarettes: from 320 credits per carton, falling to 200 with purchases."} },
   { "card.flavor", new[]{"{0}\n电话：{1}", "{0}\n電話：{1}", "{0}\nPhone: {1}"} },
   { "carton.name", new[]{"海明威{0}{1}", "海明威{0}{1}", "Hemingway {0} {1}"} },
   { "carton.opened", new[]{"（已拆封）", "（已拆封）", "(opened)"} },
   { "carton.sealed", new[]{"（整条·10包）", "（整條·10包）", "(sealed carton · 10 packs)"} },
   { "carton.description", new[]{"双击拆封，取出10包{0}。拆封后不可重新封装。", "按兩下拆封，取出10包{0}。拆封後不可重新封裝。", "Double-click to unseal and take out 10 packs of {0}. Cannot be resealed."} },
   { "pack.genuine", new[]{"原版海明威香烟", "原版海明威香菸", "native Hemingway cigarettes"} },
   { "pack.fake", new[]{"海明威假烟；防伪花纹与正品不同", "海明威假菸；防偽花紋與正品不同", "counterfeit Hemingway cigarettes with a different security pattern"} },
   { "carton.tooltip.open", new[]{"已拆封 · 可取出香烟", "已拆封 · 可取出香菸", "Opened · packs can be removed"} },
   { "carton.tooltip.sealed", new[]{"未拆封 · 每条10包海明威{0}", "未拆封 · 每條10包海明威{0}", "Sealed · 10 Hemingway {0} packs per carton"} },
   { "phone.closed", new[]{"订货处暂未营业。", "訂貨處暫未營業。", "The ordering service is currently unavailable."} },
   { "phone.unlock", new[]{"请先在王尔德处解锁“{0}”订货渠道。", "請先在王爾德處解鎖「{0}」訂貨管道。", "Unlock {0} at Wilde first."} },
   { "phone.pending", new[]{"您已有{0}条待送订单，共{1}包，锁定单价{2}，合计{3}。请先收货，送货时付款。", "您已有{0}條待送訂單，共{1}包，鎖定單價{2}，合計{3}。請先收貨，送貨時付款。", "You already have {0} cartons ({1} packs) pending at {2} credits each, total {3}. Receive that order first; payment is on delivery."} },
   { "phone.root", new[]{"这里是{0}。一条10包，每条{1}。{2}请选择条数；次日送货，收货付款。", "這裡是{0}。每條10包，單價{1}。{2}請選擇條數；次日送貨，收貨付款。", "This is {0}. Ten packs per carton, {1} credits each. {2} Choose a quantity. Delivery tomorrow; pay on receipt."} },
   { "phone.fake.note", new[]{"防伪花纹与正品不同。累计成功进货每10条，后续单价降10，最低200。", "防偽花紋與正品不同。每成功進貨10條，後續單價降10，最低200。", "The security pattern differs from genuine packs. Every 10 cartons purchased lowers future prices by 10, down to 200."} },
   { "phone.choice", new[]{"订{0}条（{1}）", "訂{0}條（{1}）", "Order {0} carton(s) ({1} credits)"} },
   { "phone.confirm", new[]{"{0}条，共{1}包，总价{2}。确认订货吗？", "{0}條，共{1}包，總價{2}。確認訂貨嗎？", "{0} carton(s), {1} packs, total {2} credits. Confirm order?"} },
   { "confirm", new[]{"确认订货", "確認訂貨", "Confirm order"} },
   { "cancel", new[]{"取消", "取消", "Cancel"} },
   { "cancelled", new[]{"好的，本次未下单。", "好的，本次未下單。", "Cancelled. No order was placed."} },
   { "order.unavailable", new[]{"店铺暂不可用，未下单。", "店鋪暫時無法使用，未下單。", "The shop is unavailable. No order was placed."} },
   { "order.quantity", new[]{"订货数量须为1至100条。", "訂貨數量須為1至100條。", "Order quantity must be between 1 and 100 cartons."} },
   { "order.duplicate", new[]{"已有待送订单，本次未重复下单。", "已有待送訂單，本次未重複下單。", "An order is already pending. No duplicate was placed."} },
   { "order.price.changed", new[]{"单价已有变化，请重新确认订货单，未下单。", "單價已有變動，請重新確認訂單，未下單。", "The price has changed. Confirm a new quote; no order was placed."} },
   { "order.schedule.failed", new[]{"当前无法安排送货，请回到店内营业时重试。", "目前無法安排送貨，請回店內營業時再試。", "Delivery cannot be scheduled now. Retry while your shop is open."} },
   { "order.failed", new[]{"下单未成功，未扣款。{0}", "下單未成功，未扣款。{0}", "Order failed. You were not charged. {0}"} },
   { "order.success", new[]{"已订{0}条，共{1}包，锁定单价{2}，合计{3}。次日送货，收货付款。", "已訂{0}條，共{1}包，鎖定單價{2}，合計{3}。次日送貨，收貨付款。", "Ordered {0} cartons ({1} packs) at {2} credits each, total {3}. Delivery tomorrow; pay on receipt."} },
   { "pack.failed", new[]{"整条装箱失败，未扣款。", "整條裝箱失敗，未扣款。", "Carton packing failed. You were not charged."} },
   { "courier.official", new[]{"烟草送货员", "菸草送貨員", "Tobacco Courier"} },
   { "courier.fake", new[]{"假烟贩子的送货员", "假菸販子的送貨員", "Counterfeit Dealer's Courier"} },
   { "courier.complete", new[]{"订单已经收齐，无需再次付款。", "訂單已全數收齊，無需再次付款。", "This order has already been received in full. No further payment is needed."} },
   { "courier.arrival", new[]{"您订的香烟到了，待收{0}条，每条{1}。货放柜台，请选货后按原版交易付款；柜台放不下会分批补货。", "您訂的香菸到了，待收{0}條，每條{1}。貨放在櫃檯，請選貨後依原版交易付款；櫃檯放不下會分批補貨。", "Your cigarettes are here: {0} cartons outstanding at {1} credits each. Select the cartons on the counter and pay using the native purchase controls. Large orders are restocked in batches."} },
   { "courier.done", new[]{"本批交接结束，谢谢；未收货的部分仍按订单保留。", "本批交接結束，謝謝；未收貨的部分仍依訂單保留。", "This batch is settled, thank you. Any unreceived cartons remain on your order."} },
   { "sign.name", new[]{"烟草霓虹灯牌", "菸草霓虹燈牌", "Tobacco Neon Sign"} },
   { "sign.description", new[]{"放入展示柜，按原版普通霓虹灯牌75%候选概率吸引买烟顾客，受每日客流名额限制。同类不叠加，放在仓库或销售柜台不生效。", "放入展示櫃，依原版普通霓虹燈牌75%候選機率吸引買菸顧客，受每日客流名額限制。同類不疊加，放在倉庫或銷售櫃檯不生效。", "Place in a display case to attract tobacco shoppers using the native 75% candidate chance and daily visitor quota. Duplicate signs do not stack. Inactive in storage or on the sales counter."} },
   { "buyer.name", new[]{"买烟的顾客", "買菸的顧客", "Tobacco Shopper"} },
   { "buyer.dialogue", new[]{"看见烟草灯牌进来的，想买些海明威。散包、整条都可以，拿来看看吧。", "看到菸草燈牌進來的，想買些海明威。單包、整條都可以，拿來看看吧。", "I saw your tobacco sign. I'd like some Hemingway cigarettes. Packs or cartons are both fine; show me what you've got."} },
   { "type.tobacco", new[]{"烟草", "菸草", "Tobacco"} },
  };
 }
#if !NATIVE_BOUNDARY
 [HarmonyPatch(typeof(ModUIManager), "ShowMod")]
 internal static class LocalizedModDescription {
  [HarmonyPrefix] private static void Prefix(LoadedMod __0) { if (__0 != null) L.ApplyManifest(__0.Manifest); }
 }
#endif
}
