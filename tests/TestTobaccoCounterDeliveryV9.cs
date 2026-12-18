using System;
using System.Linq;
using CigaretteTelephone;
class DeliveryTests
{
    static int passed;
    static void Check(bool value,string name){if(!value)throw new Exception(name);passed++;Console.WriteLine("PASS "+name);}
    static void Reset(){StoreStation.Instance=new StoreStation();PlayerStore.Instance=new PlayerStore();EmporiumEntry.Instance=new EmporiumEntry();Shop.Enabled=true;Shop.AssetsReady=true;Shop.CartonAssetsReady=true;NetworkUpgrade.TestUnlocked=true;DirectoryMaster.FailPackAt=-1;DirectoryMaster.PackCreates=0;Shop.RegisterItems(new ModItemDirectory());}
    static StoreClient Start(bool fake,int count,int price){ModHelper.SetModDataInt(Shop.Id,Shop.Key(fake,"pending_cartons"),count);ModHelper.SetModDataInt(Shop.Id,Shop.Key(fake,"pending_unit_price"),price);var c=Shop.Courier(fake);PlayerStore.Instance.currentClientInstance=new StoreClientInstance{client=c};return c;}
    // Match native BuyItem order: quote -> OnItemSold -> ownership -> debit -> move.
    static bool Buy(StoreClient c,GameItem item){long price;if(!TobaccoDelivery.Quote(item,out price)||PlayerStore.Instance.playerCash<price)return false;var purchase=TobaccoDelivery.BeginPurchase(item);c.onItemSold?.Invoke(item,(int)price);item.owned=true;PlayerStore.Instance.playerCash-=(int)price;item.parentInventory.Expel(item);GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement,item,-1);TobaccoDelivery.FinishPurchase(purchase,true);return true;}
    static void Main(){
      foreach(bool fake in new[]{false,true}){Reset();Check(Shop.PhoneDialogue(fake).choices.Count==2,"only fixed 1 and 5 carton phone choices fake="+fake);}

      Reset();Check(Shop.PhoneNumber(false)=="0316"&&Shop.PhoneNumber(true)=="1124"&&Shop.Number==long.Parse("0316"),"canonical display and native numeric lookup agree");
      PlayerStore.Instance.PhoneClientDict[9999]=Shop.Contact();Shop.EnsureContact();Check(PlayerStore.Instance.PhoneClientDict.ContainsKey(316)&&!PlayerStore.Instance.PhoneClientDict.ContainsKey(9999),"owned legacy official contact migrates to 0316");
      Reset();var foreign=new StorePhoneClient{dialogFuncId="foreign"};PlayerStore.Instance.PhoneClientDict[316]=foreign;PlayerStore.Instance.PhoneClientDict[9999]=Shop.Contact();bool refused=false;try{Shop.EnsureContact();}catch(InvalidOperationException){refused=true;}Check(refused&&PlayerStore.Instance.PhoneClientDict[316]==foreign&&PlayerStore.Instance.PhoneClientDict.ContainsKey(9999),"foreign collision preserves both existing and legacy contacts");

      Reset();Check(Shop.PlaceOrder(5).Contains("已订")&&Shop.Pending==5&&PlayerStore.Instance.futurStoreClientDayQueue.Single()==1,"phone order queues next morning without paying");Check(PlayerStore.Instance.playerCash==100000,"phone order never charges a deposit");Check(!Shop.PlaceOrder(2).Contains("已订")&&Shop.Pending==5,"duplicate phone order does not overwrite pending quantity");
      Check(Shop.PlaceOrder(3,true).Contains("已订")&&Shop.PendingFor(true)==3&&Shop.Pending==5,"both supplier orders stay independent");
      Reset();PlayerStore.Instance.RejectQueue=true;Check(!Shop.PlaceOrder(2).Contains("已订")&&Shop.Pending==0&&PlayerStore.Instance.playerCash==100000,"rejected scheduling rolls back order without payment");
      foreach(bool fake in new[]{false,true}){
        Reset();var c=Start(fake,5,fake?320:640);int cash=PlayerStore.Instance.playerCash;
        Check(c.clientIntent==StoreClient.ClientIntent.SELL&&!c.isRegularSellDisable&&!c.isOfferWholesale,"native seller mode without custom payment dialogue fake="+fake);
        Check(c.mainDialogue.choices.Count==0,"no dialogue payment choice fake="+fake);
        c.mainDialogue.endAction();Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==5,"five cartons on customer's front counter fake="+fake);
        Check(EmporiumEntry.Instance.invElement.children.Count==0&&PlayerStore.Instance.playerCash==cash&&Shop.PendingFor(fake)==5,"staging never charges or marks delivered fake="+fake);
        var offer=EmporiumEntry.Instance.frontInvinvElement.children[0];long quote;
        Check(TobaccoDelivery.Quote(offer,out quote)&&quote==(fake?320:640),"locked native transaction price fake="+fake);
        Check(!offer.canActivateSlotItemFunc(offer,null,null),"unpaid cartons cannot be opened fake="+fake);
        PlayerStore.Instance.playerCash=0;Check(!Buy(c,offer)&&Shop.PendingFor(fake)==5,"insufficient cash does not deliver fake="+fake);
        PlayerStore.Instance.playerCash=cash;
        Check(Buy(c,offer)&&Shop.PendingFor(fake)==4&&offer.owned,"native purchase reduces remaining by one fake="+fake);
        Check(offer.canActivateSlotItemFunc(offer,null,null),"paid cartons open normally fake="+fake);
        Check(!TobaccoDelivery.Quote(offer,out quote),"owned carton returns to normal valuation fake="+fake);
        c.onItemSold?.Invoke(offer,123);Check(Shop.PendingFor(fake)==4,"duplicate callback cannot deliver twice fake="+fake);
        if(fake)Check(Shop.FakeReceived==1,"discount progress records actual purchased cartons");
        c.onDealAccepted();Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==4,"accepted trade does not duplicate still offered stock fake="+fake);
        c.OnDismiss();Check(Shop.PendingFor(fake)==4&&PlayerStore.Instance.futurStoreClientIdQueue.Count==1,"unpaid remainder rescheduled fake="+fake);
        c.OnDismiss();Check(PlayerStore.Instance.futurStoreClientIdQueue.Count==1,"repeat dismiss does not queue twice fake="+fake);
      }
      Reset();EmporiumEntry.Instance.frontInvinvElement.Capacity=2;var many=Start(false,7,640);many.mainDialogue.endAction();
      Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==2&&Shop.Pending==7,"large order stages only what fits");
      int loops=0;while(Shop.Pending>0&&loops++<10){foreach(var item in EmporiumEntry.Instance.frontInvinvElement.children.ToList())Check(Buy(many,item),"native batch purchase "+loops);many.onDealAccepted();}
      Check(Shop.Pending==0&&EmporiumEntry.Instance.invElement.children.Count==7&&PlayerStore.Instance.playerCash==100000-7*640,"all batches settle exactly once at agreed price");
      Reset();EmporiumEntry.Instance.frontInvinvElement.Capacity=0;var full=Start(true,2,320);full.mainDialogue.endAction();Check(Shop.PendingFor(true)==2&&Shop.FakeReceived==0&&EmporiumEntry.Instance.frontInvinvElement.children.Count==0,"full counter preserves entire order and discount progress");
      Reset();DirectoryMaster.FailPackAt=3;var broken=Start(false,2,640);broken.mainDialogue.endAction();Check(Shop.Pending==2&&PlayerStore.Instance.playerCash==100000&&EmporiumEntry.Instance.frontInvinvElement.children.Count==0,"factory failure does not charge or leave partial carton");
      Reset();var invalid=Start(false,101,640);invalid.mainDialogue.endAction();Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==0,"corrupt order does not stage");
      Reset();var a=new StoreClient{identifier="normal-a"};var b=new StoreClient{identifier="normal-b"};var f=Shop.Courier(true);var o=Shop.Courier(false);var manager=PlayerStore.Instance.storeClientManager;manager.clientStack.AddRange(new[]{a,f,b,o});TobaccoDelivery.Prioritize(manager);Check(manager.clientStack.SequenceEqual(new[]{f,o,a,b}),"couriers first; all relative customer order preserved");TobaccoDelivery.Prioritize(manager);Check(manager.clientStack.SequenceEqual(new[]{f,o,a,b}),"priority is idempotent");
      PlayerStore.Instance.futurStoreClientIdQueue.Add(Shop.FakeCourierId);PlayerStore.Instance.futurStoreClientDayQueue.Add(2);TobaccoDelivery.NormalizeDueDay(true);Check(PlayerStore.Instance.futurStoreClientDayQueue[0]==1,"closed-shop orders arrive next morning instead of two days later");PlayerStore.Instance.futurStoreClientDayQueue[0]=0;StoreStation.Instance.dayCounter++;TobaccoDelivery.NormalizeDueDay(true);Check(PlayerStore.Instance.futurStoreClientDayQueue[0]==0,"due orders never postponed");
      Reset();var restore=Start(false,3,640);restore.mainDialogue.endAction();TobaccoDelivery.RestoreCurrentOffer();TobaccoDelivery.RestoreCurrentOffer();Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==3,"restoring current courier does not duplicate offers");
      Reset();var stale=Start(false,0,640);Check(stale.clientIntent==StoreClient.ClientIntent.DIALOGUE&&stale.mainDialogue.choices.Count==0,"stale courier cannot charge for fulfilled order");
      Reset();Shop.Loaded();Check(EmporiumEntry.Instance.backInvinvElement.children.Count==3&&PlayerStore.Instance.PhoneClientDict[1124].dialedBefore,"license rewards and both quickdials remain intact");var sign=EmporiumEntry.Instance.backInvinvElement.children.Single(i=>i.identifier==TobaccoNeon.SignId);Check(sign.shape.width==2&&sign.shape.height==2&&sign.spritePath=="tobacco_sign","neon restored at two by two with registered texture");
      Reset();Shop.PlaceOrder(3,true);var savedData=new System.Collections.Generic.Dictionary<string,string>(PlayerStore.Instance.data);PlayerStore.Instance=new PlayerStore();foreach(var kv in savedData)PlayerStore.Instance.data[kv.Key]=kv.Value;TobaccoDelivery.RecoverSchedule();TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.futurStoreClientDayQueue.SequenceEqual(new[]{1}),"save before due date restores tomorrow without duplicates");StoreStation.Instance.dayCounter++;TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.futurStoreClientIdQueue.Count==0&&PlayerStore.Instance.storeClientManager.clientStack.Count==1,"due order recovered into today's queue, not postponed");TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.storeClientManager.clientStack.Count==1,"repeated recovery does not duplicate due courier");
      PlayerStore.Instance.storeClientManager.clientStack.Clear();TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.storeClientManager.clientStack.Count==1,"lost native nonserializable queue rebuilt from persistent due day");
      var dueClient=PlayerStore.Instance.storeClientManager.clientStack[0];PlayerStore.Instance.storeClientManager.clientStack.Clear();PlayerStore.Instance.currentClientInstance=new StoreClientInstance{client=dueClient};dueClient.mainDialogue.endAction();var first=EmporiumEntry.Instance.frontInvinvElement.children[0];Check(Buy(dueClient,first),"purchase before partial-order save");savedData=new System.Collections.Generic.Dictionary<string,string>(PlayerStore.Instance.data);int paidCash=PlayerStore.Instance.playerCash;var paid=first;EmporiumEntry.Instance.frontInvinvElement.children.Clear();PlayerStore.Instance=new PlayerStore{playerCash=paidCash};foreach(var kv in savedData)PlayerStore.Instance.data[kv.Key]=kv.Value;TobaccoDelivery.RecoverSchedule();var resumed=PlayerStore.Instance.storeClientManager.clientStack.Single();PlayerStore.Instance.storeClientManager.clientStack.Clear();PlayerStore.Instance.currentClientInstance=new StoreClientInstance{client=resumed};resumed.mainDialogue.endAction();Check(Shop.PendingFor(true)==2&&Shop.FakeReceived==1&&EmporiumEntry.Instance.frontInvinvElement.children.Count==2&&paid.owned,"partial save restores only unpaid remainder and preserves progress");long savedQuote;Check(TobaccoDelivery.Quote(EmporiumEntry.Instance.frontInvinvElement.children[0],out savedQuote)&&savedQuote==320,"restored remainder preserves locked order price");
      Reset();var errors=Start(true,2,320);errors.mainDialogue.endAction();var testOffer=EmporiumEntry.Instance.frontInvinvElement.children[0];var capture=TobaccoDelivery.BeginPurchase(testOffer);Check(Shop.PendingFor(true)==2&&Shop.FakeReceived==0,"early native callback no longer commits receipt");TobaccoDelivery.FinishPurchase(capture,false);Check(Shop.PendingFor(true)==2&&!testOffer.owned,"failure before native ownership leaves order untouched");testOffer.owned=true;TobaccoDelivery.FinishPurchase(capture,false);Check(Shop.PendingFor(true)==2&&!testOffer.owned,"failure after ownership but before debit restores unpaid state");testOffer.owned=true;PlayerStore.Instance.playerCash-=320;TobaccoDelivery.FinishPurchase(capture,false);Check(Shop.PendingFor(true)==1&&Shop.FakeReceived==1&&testOffer.owned,"failure after successful debit retains paid goods and counts receipt");TobaccoDelivery.FinishPurchase(capture,true);Check(Shop.PendingFor(true)==1&&Shop.FakeReceived==1,"postfix and finalizer cannot double-count a purchase");
      var staleCapture=TobaccoDelivery.BeginPurchase(EmporiumEntry.Instance.frontInvinvElement.children[1]);PlayerStore.Instance=new PlayerStore();TobaccoDelivery.FinishPurchase(staleCapture,true);Check(PlayerStore.Instance.data.Count==0,"purchase callback cannot mutate a different loaded save");
      Reset();var off=Start(false,3,640);off.mainDialogue.endAction();var paidItem=EmporiumEntry.Instance.frontInvinvElement.children[0];Check(Buy(off,paidItem),"purchase before disable");TobaccoDelivery.Suspend();Check(EmporiumEntry.Instance.GetAllNonOwnedItem().Count==0&&paidItem.owned&&EmporiumEntry.Instance.invElement.children.Contains(paidItem)&&Shop.Pending==2,"disable withdraws only unpaid offers and preserves paid goods");
      Reset();Shop.AssetsReady=false;Shop.Loaded();Check(!ModHelper.GetModDataBool(Shop.Id,"license_neon_delivered_v2",false)&&EmporiumEntry.Instance.backInvinvElement.children.All(i=>i.identifier!=TobaccoNeon.SignId),"missing sprite delays neon reward instead of giving placeholder");Shop.AssetsReady=true;Shop.CartonAssetsReady=true;Shop.Loaded();Check(EmporiumEntry.Instance.backInvinvElement.children.Count(i=>i.identifier==TobaccoNeon.SignId)==1,"neon reward retries once after assets ready");
      foreach(bool counterfeit in new[]{false,true}){
        Reset();var artCarton=Shop.FilledCarton(counterfeit);var savedPacks=GraphUtils.FindAllChildrenType<GameItem>(artCarton,null,null).ToArray();string artKey=counterfeit?"tobacco_carton_fake":"tobacco_carton";
        Check(artCarton.spritePath==artKey&&artCarton.shape.width==4&&artCarton.shape.height==2,"new carton uses independent artwork and original footprint fake="+counterfeit);
        artCarton.spritePath="chemical1";artCarton.ModifyTag("LOCK_STATUS",t=>t.Enable().SetBool(false),false);artCarton.onLoaded(artCarton);
        Check(artCarton.spritePath==artKey&&!artCarton.contentWindow.isLocked&&GraphUtils.FindAllChildrenType<GameItem>(artCarton,null,null).SequenceEqual(savedPacks),"old carton artwork migration preserves same packs and opened state fake="+counterfeit);
        Check(savedPacks.All(i=>i.GetTagReadonly("CIGARETTE_LOGO").GetInt()==(counterfeit?1:0)),"artwork migration never changes native counterfeit patterns fake="+counterfeit);
      }
      Reset();var oldCourier=Start(false,1,640);oldCourier.mainDialogue.endAction();Check(Buy(oldCourier,EmporiumEntry.Instance.frontInvinvElement.children.Single()),"complete old order before placing new one");
      Check(Shop.PlaceOrder(5).Contains("已订"),"new order accepted while finished courier still present");oldCourier.onDealAccepted();oldCourier.mainDialogue.endAction();long futureQuote;
      Check(EmporiumEntry.Instance.frontInvinvElement.children.Count==0&&Shop.Pending==5,"old courier cannot stage next morning order early");
      Check(!TobaccoDelivery.Quote(new GameItem{identifier=Shop.CartonId,owned=false},out futureQuote),"tomorrow order cannot supply purchase prices today");
      foreach(bool fake in new[]{false,true}){Reset();Shop.PlaceOrder(5,fake);StoreStation.Instance.dayCounter++;PlayerStore.Instance.storeClientManager.clientTracker[Shop.CourierKey(fake)]=1;TobaccoDelivery.RecoverSchedule();TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.storeClientManager.clientStack.Count==1,"due courier restored once despite native saved cooldown fake="+fake);}
      foreach(bool fake in new[]{false,true})foreach(int option in new[]{0,1}){
        Reset();int quantity=option==0?1:5;var phone=Shop.PhoneDialogue(fake);var choice=phone.choices[option];choice.Item3();var confirmation=choice.Item2.nextDialogue;
        Check(Shop.PendingFor(fake)==0,"phone selection alone cannot place order fake="+fake+" count="+quantity);
        confirmation.choices[1].Item2.nextDialogue.endAction();Check(Shop.PendingFor(fake)==0,"phone cancel creates no order fake="+fake+" count="+quantity);
        confirmation.choices[0].Item3();Check(Shop.PendingFor(fake)==quantity&&PlayerStore.Instance.playerCash==100000,"phone confirm places exact fixed order with no debit fake="+fake+" count="+quantity);
        confirmation.choices[0].Item3();Check(Shop.PendingFor(fake)==quantity&&PlayerStore.Instance.futurStoreClientIdQueue.Count==1,"repeat confirm cannot duplicate order fake="+fake+" count="+quantity);
        StoreStation.Instance.dayCounter++;TobaccoDelivery.RecoverSchedule();var delivered=PlayerStore.Instance.storeClientManager.clientStack.Single();PlayerStore.Instance.storeClientManager.clientStack.Clear();PlayerStore.Instance.currentClientInstance=new StoreClientInstance{client=delivered};delivered.mainDialogue.endAction();
        foreach(var item in EmporiumEntry.Instance.frontInvinvElement.children.ToList())Check(Buy(delivered,item),"fixed phone order native purchase fake="+fake+" count="+quantity);
        delivered.onDealAccepted();delivered.OnDismiss();Check(Shop.PendingFor(fake)==0&&PlayerStore.Instance.playerCash==100000-quantity*(fake?320:640)&&PlayerStore.Instance.futurStoreClientIdQueue.Count==0,"fixed phone-to-next-day-to-counter completes exactly once fake="+fake+" count="+quantity);
        var afterSave=new System.Collections.Generic.Dictionary<string,string>(PlayerStore.Instance.data);PlayerStore.Instance=new PlayerStore();foreach(var kv in afterSave)PlayerStore.Instance.data[kv.Key]=kv.Value;TobaccoDelivery.RecoverSchedule();Check(PlayerStore.Instance.storeClientManager.clientStack.Count==0,"completed order does not resurrect after reload fake="+fake+" count="+quantity);
      }
      Reset();var locked=Shop.PhoneDialogue(true);locked.choices[1].Item3();var oldConfirm=locked.choices[1].Item2.nextDialogue;ModHelper.SetModDataInt(Shop.Id,"fake_received_cartons",10);oldConfirm.choices[0].Item3();Check(Shop.PendingFor(true)==0,"stale phone quote cannot silently change price");
      Reset();Shop.Enabled=false;Check(Shop.PhoneDialogue().choices.Count==0&&!Shop.PlaceOrder(1).Contains("已订"),"disabled mod cannot order");
      Reset();NetworkUpgrade.TestUnlocked=false;Check(Shop.PhoneDialogue().choices.Count==0&&!Shop.PlaceOrder(1).Contains("已订"),"locked supplier cannot order");
      Reset();PlayerStore.Instance.ThrowQueue=true;Check(!Shop.PlaceOrder(1).Contains("已订")&&Shop.Pending==0&&PlayerStore.Instance.playerCash==100000,"queue exception rolls back order without debit");
      Reset();var leaveOnTable=Start(false,1,640);leaveOnTable.mainDialogue.endAction();var kept=EmporiumEntry.Instance.frontInvinvElement.children.Single();var receipt=TobaccoDelivery.BeginPurchase(kept);kept.owned=true;PlayerStore.Instance.playerCash-=640;TobaccoDelivery.FinishPurchase(receipt,true);leaveOnTable.onDealAccepted();TobaccoDelivery.RestoreCurrentOffer();Check(Shop.Pending==0&&EmporiumEntry.Instance.frontInvinvElement.children.Single()==kept,"native keep-purchases-on-counter option cannot duplicate receipt");
      foreach(bool fake in new[]{false,true}){
        Reset();var box=Shop.FilledCarton(fake);box.owned=true;ItemMouseDoubleClickHandler.current=new ItemMouseDoubleClickHandler();UnityEngine.Input.mousePosition=new UnityEngine.Vector2(240,360);
        box.onActivateSlotItemFunc(box,null,null);Check(!box.GetTagReadonly("LOCK_STATUS").GetBool()&&!box.contentWindow.isLocked&&ItemMouseDoubleClickHandler.current.opens==1&&ItemMouseDoubleClickHandler.current.lastPosition.x==240,"first unseal delegates opening at cursor to native content action fake="+fake);
        Check(!box.mayActivateSlotItemFunc(box,null,null)&&!box.canActivateSlotItemFunc(box,null,null),"unsealed carton leaves all subsequent window interaction to native handler fake="+fake);
        box.onActivateSlotItemFunc(box,null,null);Check(ItemMouseDoubleClickHandler.current.opens==1,"repeated activation cannot reset restored native window position fake="+fake);
        box.onLoaded(box);Check(!box.mayActivateSlotItemFunc(box,null,null)&&!box.contentWindow.isLocked,"loaded unsealed carton preserves native open/close behavior fake="+fake);
        var unpaidBox=Shop.FilledCarton(fake);unpaidBox.owned=false;unpaidBox.onActivateSlotItemFunc(unpaidBox,null,null);Check(unpaidBox.contentWindow.isLocked&&ItemMouseDoubleClickHandler.current.opens==1,"unpaid carton cannot unseal or open native window fake="+fake);
      }
      foreach(string language in new[]{"en","zh-Hant","zh"}) {
        Reset();GameLanguage.Code=language;L.LanguageOverride="Auto";
        var card=Shop.Card();var box=Shop.FilledCarton(true);var signLocal=TobaccoNeon.CreateSign();EmporiumEntry.Instance.invElement.children.AddRange(new[]{card,box,signLocal});
        var contents=GraphUtils.FindAllChildrenType<GameItem>(box,null,null).ToArray();
        var rootLocal=Shop.PhoneDialogue();Check(rootLocal.choices.Count==2&&rootLocal.plainText.Contains("640"),"localized phone retains two quantities and price "+language);
        Check(card.name.Contains("0316")&&card.shortDescription.Contains("640"),"localized card retains leading zero and price "+language);
        if(language=="en")Check(!System.Text.RegularExpressions.Regex.IsMatch(card.name+card.shortDescription+box.name+box.shortDescription+signLocal.name+signLocal.shortDescription+rootLocal.plainText,"[\u4e00-\u9fff]"),"English user-facing item and phone text has no Chinese fragments");
        if(language=="zh-Hant")Check(card.name.Contains("國家")&&box.name.Contains("假菸")&&signLocal.name.Contains("菸草"),"Traditional Chinese uses dedicated translated names");
        Check(Shop.PlaceOrder(5,true).Contains("5"),"localized order succeeds "+language);var orderData=new System.Collections.Generic.Dictionary<string,string>(PlayerStore.Instance.data);
        var oldShape=signLocal.shape; var oldName=signLocal.name; int scans=PlayerStore.Instance.InventoryScans;
        var oldValue=box.unitValue=12345; int contacts=PlayerStore.Instance.PhoneClientDict.Count;
        Shop.BeginLoading();
        L.LanguageOverride=language=="en"?"繁體中文":"English";Shop.RefreshLocalizedItems();
        Shop.RefreshLocalizedItems();
        Check(PlayerStore.Instance.InventoryScans==scans&&signLocal.name==oldName,"never walk inventory while decoding "+language);
        Shop.EndLoading();
        Check(PlayerStore.Instance.InventoryScans==scans+1&&signLocal.name==L.Text("sign.name"),"one refresh after load "+language);
        Check(ReferenceEquals(signLocal.shape,oldShape)&&box.unitValue==oldValue,"language refresh preserves native shape and price "+language);
        Check(PlayerStore.Instance.PhoneClientDict.Count==contacts,"refresh does not add missing contacts "+language);
        Check(GraphUtils.FindAllChildrenType<GameItem>(box,null,null).SequenceEqual(contents)&&box.GetTagReadonly("LOCK_STATUS").GetBool()&&Shop.PendingFor(true)==5&&orderData.All(kv=>PlayerStore.Instance.data[kv.Key]==kv.Value),"language switch preserves exact packs seal and order state "+language);
        Check(card.name.StartsWith(L.Text("supplier.official"))&&box.name.Contains(L.Text("kind.fake")),"existing saved-item text refreshes after language change "+language);
      }
      Check(L.Resolve("zh-TW","Auto")=="zh-Hant"&&L.Resolve("zh-Hant-HK","Auto")=="zh-Hant"&&L.Resolve("zh-CN","Auto")=="zh"&&L.Resolve("en-US","Auto")=="en"&&L.Resolve("de","Auto")=="en","locale aliases and unsupported-language fallback");
      Check(L.Resolve("en","简体中文")=="zh"&&L.Resolve("zh","繁體中文")=="zh-Hant"&&L.Resolve("zh","English")=="en","explicit language choice overrides game locale");
      GameLanguage.Code="zh";L.LanguageOverride="Auto";
      Console.WriteLine("TOTAL "+passed+" counter delivery and regression checks passed");
    }
}
