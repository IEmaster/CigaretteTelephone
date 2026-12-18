using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace CigaretteTelephone
{
    public sealed class Entry : IMod
    {
        public void Init(ModManifest manifest)
        {
            L.Configure(manifest, Shop.RefreshLocalizedItems);
            ModHook.OnModItemDirectoryInit += Shop.RegisterItems;
            ModHook.OnModAssetsLoaded += mod => {
                if (mod == null || mod.Manifest == null || mod.Manifest.ID != Shop.Id) return;
                Shop.AssetsReady = mod.Sprites != null && mod.Sprites.ContainsKey("tobacco_sign");
                Shop.CartonAssetsReady = mod.Sprites != null && mod.Sprites.ContainsKey("tobacco_carton") && mod.Sprites.ContainsKey("tobacco_carton_fake");
                if (Shop.AssetsReady && Shop.ItemsReady && PlayerStore.IsInstanceExist() && EmporiumEntry.Instance != null) Shop.Loaded();
            };
            ModHook.OnNewGameStarted += scenario => Shop.Loaded();
            ModHook.OnGameLoadedLate += Shop.Loaded;
            ModHook.OnGameLoadedInit += Shop.BeginLoading;
            ModHook.OnGameLoadedLate += Shop.EndLoading;
            ModHook.OnGameLoadedInit += NativeTobaccoCards.Dispose;
            ModHook.OnShutterOpenedLate += Shop.Loaded;
            ModHook.OnWakingUpLate += Shop.RecoverDelivery;
            ModHook.OnCreateTooltipLate += Shop.Tooltip;
            PhoneClientList.DialogFuncs[Shop.DialogId] = client => Shop.PhoneDialogue();
            PhoneClientList.DialogFuncs[Shop.FakeDialogId] = client => Shop.PhoneDialogue(true);
            StoreClientListDict.storeClientDict[Shop.CourierId] = () => Shop.Courier();
            StoreClientListDict.storeClientDict[Shop.FakeCourierId] = () => Shop.Courier(true);
            StoreClientListDict.storeClientDict[TobaccoNeon.BuyerId] = TobaccoNeon.CreateBuyer;
            Shop.RegisterUpgrade();
        }
        public void OnEnable()
        {
            Shop.Enabled = true;
            L.Enable();
            if (Shop.AssetsReady && Shop.ItemsReady && PlayerStore.IsInstanceExist() && EmporiumEntry.Instance != null) Shop.Loaded();
            else Shop.RegisterUpgrade();
        }
        public void OnDisable()
        {
            L.Disable();
            TobaccoDelivery.Suspend();
            Shop.Enabled = false;
            NativeTobaccoCards.Dispose();
        }
    }

    internal static class TobaccoTradeRules
    {
        internal static int FakePrice(int received) { return 320 - Math.Min(120, Math.Max(0, received) / 10 * 10); }
        internal static int Total(int quantity, int unitPrice) { return checked(quantity * unitPrice); }
    }

    internal static class Shop
    {
        internal const string Id = "cigarette_telephone";
        internal const string DialogId = "cigarette_telephone_order", FakeDialogId = "cigarette_telephone_fake_order";
        internal const string CourierId = "cigarette_telephone_courier", FakeCourierId = "cigarette_telephone_fake_courier";
        internal const string CardId = "cigarette_telephone_card", FakeCardId = "cigarette_telephone_fake_card";
        internal const string CartonId = "cigarette_telephone_carton", FakeCartonId = "cigarette_telephone_fake_carton";
        internal const string CigaretteId = "packet_red_cigarette";
        internal const string LegacyUpgradeId = "cigarette_telephone_supply_network";
        internal const string UpgradeId = "cigarette_telephone_official_supply", FakeUpgradeId = "cigarette_telephone_fake_supply";
        internal const string LicenseId = "cigarette_telephone_license";
        internal const int LicenseCost = 1000, UnlockCost = 1000;
        internal const long Number = 316, FakeNumber = 1124, LegacyNumber = 9999, LegacyFakeNumber = 3459995999;
        internal static string Name { get { return L.Text("supplier.official"); } }
        internal static string FakeName { get { return L.Text("supplier.fake"); } }
        internal static bool Enabled;
        internal static bool AssetsReady;
        internal static bool CartonAssetsReady;
        internal static bool ItemsReady;
        [ThreadStatic] private static bool packing;
        internal static bool IsUnlocked(bool fake) { return PlayerStore.IsInstanceExist() && NetworkUpgrade.IsUnlocked(LicenseId) && NetworkUpgrade.IsUnlocked(fake ? FakeUpgradeId : UpgradeId); }
        internal static int Pending { get { return PendingFor(false); } }
        internal static int UnitPrice { get { return 640; } }
        internal static int FakeReceived { get { return Math.Max(0, ModHelper.GetModDataInt(Id, "fake_received_cartons", 0)); } }
        internal static int FakeUnitPrice { get { return TobaccoTradeRules.FakePrice(FakeReceived); } }
        internal static string Key(bool fake, string key) { return fake ? "fake_" + key : key; }
        internal static string Supplier(bool fake) { return fake ? FakeName : Name; }
        internal static string CourierKey(bool fake) { return fake ? FakeCourierId : CourierId; }
        internal static int PendingFor(bool fake) { return ModHelper.GetModDataInt(Id, Key(fake, "pending_cartons"), 0); }
        private static int CurrentPrice(bool fake) { return fake ? FakeUnitPrice : UnitPrice; }
        internal static int PendingPrice(bool fake) { return ModHelper.GetModDataInt(Id, Key(fake, "pending_unit_price"), CurrentPrice(fake)); }
        internal static string PhoneNumber(bool fake) { return (fake ? FakeNumber : Number).ToString(fake ? "D" : "D4", CultureInfo.InvariantCulture); }
        internal static int Price(int count) { return TobaccoTradeRules.Total(count, UnitPrice); }
        internal static void RegisterUpgrade()
        {
            // RegisterModUpgrade itself reads PlayerStore.Instance. At mod Init that singleton
            // is not safe to create yet; register only after a real save/game has been loaded.
            if (!PlayerStore.IsInstanceExist()) return;
            NetworkUpgrade.RegisterTabLabel(Id, () => L.Text("mod.name"));
            NetworkUpgrade.RegisterModUpgrade(new NetworkUpgrade(LicenseId) {
                source = Id, tab = Id, cost = LicenseCost, state = 1, isRepeatable = false,
                titleProvider = () => L.Text("license.name"), subtitleProvider = () => L.Text("license.subtitle"),
                descriptionProvider = () => L.Text("license.description"),
                alreadyBoughtProvider = () => L.Text("license.bought")
            }, Loaded);
            foreach (bool isFake in new[] { false, true }) {
                bool fake = isFake; string upgradeId = fake ? FakeUpgradeId : UpgradeId;
                NetworkUpgrade.RegisterModUpgrade(new NetworkUpgrade(upgradeId) {
                    source = Id, tab = Id, cost = UnlockCost, state = 1, isRepeatable = false, prerequisite = new List<string> { LicenseId },
                    titleProvider = () => Supplier(fake),
                    subtitleProvider = () => L.Text("route.subtitle", L.Text(fake ? "kind.fake" : "kind.genuine"), PhoneNumber(fake)),
                    descriptionProvider = () => L.Text("route.description", Supplier(fake), PhoneNumber(fake), L.Text(fake ? "price.fake" : "price.official")),
                    alreadyBoughtProvider = () => L.Text("route.bought", Supplier(fake))
                }, Loaded);
                NetworkUpgrade runtime;
                if (PlayerStore.Instance.networkUpgrade.TryGetValue(upgradeId, out runtime) && runtime.state == 0)
                    runtime.state = 1; // Only repair our invalid initial state; native prerequisite checks still apply.
            }
            NetworkUpgrade license;
            if (PlayerStore.Instance.networkUpgrade.TryGetValue(LicenseId, out license) && license.state == 0) license.state = 1;
            NetworkUpgrade legacy;
            if (PlayerStore.Instance.networkUpgrade.TryGetValue(LegacyUpgradeId, out legacy) && legacy.IsUnlocked()) {
                // Honor the previously paid combined channel; no second charge or duplicate rewards.
                NetworkUpgrade.MarkUnlockedSilently(LicenseId);
                NetworkUpgrade.MarkUnlockedSilently(UpgradeId);
                NetworkUpgrade.MarkUnlockedSilently(FakeUpgradeId);
            }
            // Previously paid separate routes retain access when the license prerequisite is introduced.
            NetworkUpgrade official, counterfeit;
            if ((PlayerStore.Instance.networkUpgrade.TryGetValue(UpgradeId, out official) && official.IsUnlocked()) ||
                (PlayerStore.Instance.networkUpgrade.TryGetValue(FakeUpgradeId, out counterfeit) && counterfeit.IsUnlocked()))
                NetworkUpgrade.MarkUnlockedSilently(LicenseId);
        }
        internal static void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(CardId, () => Card()); directory.Add(FakeCardId, () => Card(true));
            directory.Add(CartonId, () => EmptyCarton()); directory.Add(FakeCartonId, () => EmptyCarton(true));
            directory.Add(TobaccoNeon.SignId, TobaccoNeon.CreateSign);
            ItemsReady = true;
        }
        internal static StorePhoneClient Contact(bool fake = false)
        {
            return new StorePhoneClient { displayName = Supplier(fake), locID = fake ? FakeDialogId : DialogId,
                dialogFuncId = fake ? FakeDialogId : DialogId, phoneState = StorePhoneClient.PhoneState.Regular, dialedBefore = true,
                phoneClientType = StorePhoneClient.PhoneClientType.None, alias = new List<string> { CourierKey(fake) } };
        }
        internal static void EnsureContact(bool fake = false)
        {
            if (!PlayerStore.IsInstanceExist() || !IsUnlocked(fake)) return;
            long number = fake ? FakeNumber : Number; string dialog = fake ? FakeDialogId : DialogId;
            var dict = PlayerStore.Instance.PhoneClientDict; StorePhoneClient existing;
            if (dict.TryGetValue(number, out existing)) {
                if (existing.dialogFuncId != dialog) throw new InvalidOperationException(L.Text("phone.collision", PhoneNumber(fake)));
                existing.displayName = Supplier(fake); existing.locID = dialog; existing.phoneState = StorePhoneClient.PhoneState.Regular; existing.dialedBefore = true;
            } else dict.Add(number, Contact(fake));
            StorePhoneClient old;
            long legacy = fake ? LegacyFakeNumber : LegacyNumber;
            if (dict.TryGetValue(legacy, out old) && old.dialogFuncId == dialog) dict.Remove(legacy);
        }
        internal static void Loaded()
        {
            if (!Enabled || !ItemsReady || !PlayerStore.IsInstanceExist() || EmporiumEntry.Instance == null) return;
            RegisterUpgrade();
            // Native DecodeSaveItem already invokes each item's onLoaded. Only scan
            // the old reward records once, instead of rescanning all stock on every event.
            if (!ModHelper.GetModDataBool(Id, "reward_migration_v2", false)) {
                var owned = PlayerStore.Instance.FindAllItem(true);
                foreach (bool fake in new[] { false, true })
                    if (owned.Exists(i => i.identifier == (fake ? FakeCardId : CardId)))
                        ModHelper.SetModDataBool(Id, Key(fake, "counter_card_delivered_v2"), true);
                if (owned.Exists(i => i.identifier == TobaccoNeon.SignId))
                    ModHelper.SetModDataBool(Id, "license_neon_delivered_v2", true);
                ModHelper.SetModDataBool(Id, "reward_migration_v2", true);
            }
            TobaccoNeon.GiveLicenseReward();
            foreach (bool fake in new[] { false, true }) {
                if (IsUnlocked(fake)) {
                    try { EnsureContact(fake); } catch (Exception error) { Debug.LogWarning("[电话订烟] " + error.Message); }
                    string key = Key(fake, "counter_card_delivered_v2");
                    if (ModHelper.GetModDataBool(Id, key, false)) continue;
                    var card = DirectoryMaster.Item(fake ? FakeCardId : CardId, true);
                    if (GraphUtils.TryAcceptAll(EmporiumEntry.Instance.backInvinvElement, card, -1) == 0)
                        ModHelper.SetModDataBool(Id, key, true);
                    else card.Destroy(); // A full counter retains this supplier's reward for a later retry.
                } else {
                    long number = fake ? FakeNumber : Number; StorePhoneClient contact;
                    if (PlayerStore.Instance.PhoneClientDict.TryGetValue(number, out contact) && contact.dialogFuncId == (fake ? FakeDialogId : DialogId))
                        PlayerStore.Instance.PhoneClientDict.Remove(number);
                }
            }
            RecoverDelivery();
            TobaccoDelivery.RestoreCurrentOffer();
        }
        internal static void RecoverDelivery()
        {
            if (!Enabled || !PlayerStore.IsInstanceExist()) return;
            TobaccoDelivery.RecoverSchedule();
        }
        private static bool loading, refreshPending;
        internal static void BeginLoading() { loading = true; }
        internal static void EndLoading()
        {
            loading = false;
            if (!refreshPending) return;
            refreshPending = false;
            RefreshLocalizedItems();
        }
        internal static void RefreshLocalizedItems()
        {
            if (!Enabled) return;
            if (loading) { refreshPending = true; return; }
            NativeTobaccoCards.RefreshLanguage();
            if (!PlayerStore.IsInstanceExist() || EmporiumEntry.Instance == null) return;
            var items = new HashSet<GameItem>(PlayerStore.Instance.FindAllItem(true));
            foreach (var item in EmporiumEntry.Instance.GetAllNonOwnedItem()) items.Add(item);
            foreach (var item in items) {
                if (item == null) continue;
                if (item.identifier == CardId || item.identifier == FakeCardId) RefreshCard(item, item.identifier == FakeCardId);
                else if (item.identifier == CartonId || item.identifier == FakeCartonId) RefreshCartonText(item);
                else if (item.identifier == TobaccoNeon.SignId) TobaccoNeon.RefreshSignText(item);
            }
            foreach (bool fake in new[] { false, true }) {
                StorePhoneClient contact;
                if (PlayerStore.Instance.PhoneClientDict.TryGetValue(fake ? FakeNumber : Number, out contact) &&
                    contact != null && contact.dialogFuncId == (fake ? FakeDialogId : DialogId))
                    contact.displayName = Supplier(fake);
            }
        }
        internal static GameItem Card(bool fake = false)
        {
            var card = new GameItemElement(fake ? FakeCardId : CardId, "Items/items_misc", "card_chem", null);
            RefreshCard(card, fake); card.onLoaded += i => RefreshCard(i, fake); card.unitValue = 0;
            card.SetGameItemType("DOCUMENT"); AudioHelper.InitCartonCard(card);
            card.EnableTag("IMPORTANT_TAG", false);
            card.canActivateSlotItemFunc = (i, g, s) => Enabled; card.mayActivateSlotItemFunc = (i, g, s) => Enabled;
            card.onActivateSlotItemFunc = (i, g, s) => OpenCard(fake); return card;
        }
        internal static void RefreshCard(GameItem card, bool fake)
        {
            string number = PhoneNumber(fake);
            card.name = L.Text("card.name", Supplier(fake), number);
            card.shortDescription = L.Text("card.description", number, L.Text(fake ? "card.price.fake" : "card.price.official"));
            card.flavorText = L.Text("card.flavor", Supplier(fake), number);
        }
        private static void OpenCard(bool fake)
        {
            NativeTobaccoCards.Open(fake);
        }
        internal static GameItem EmptyCarton(bool fake = false)
        {
            var pair = DirectoryUtils.CreateInventoryWindow(10, 4, true);
            var carton = new GameItemElement(fake ? FakeCartonId : CartonId, "Items/items_amenities", "cig_red", null);
            carton.SetContentWindow(pair.Item1); RefreshCartonArtwork(carton);
            carton.unitValue = 0; carton.EnableTag("CONTAINER_TAG", false); carton.EnableTag("PRE_CONTAINER_TAG", false);
            carton.ModifyTag("LOCK_STATUS", tag => tag.Enable().SetBool(true), false); AudioHelper.InitPackagedAudio(carton);
            var grid = pair.Item2; ContainerHelper.SetBasicContainerValueChangeRule(carton, grid);
            grid.mayInventoryAddItemFunc = (item, inv) => packing && item.identifier == CigaretteId;
            grid.mayInventoryRemoveItemFunc = (item, inv) => !carton.GetTagReadonly("LOCK_STATUS").GetBool();
            // Activation only breaks the seal once. Ordinary opening/closing afterwards
            // belongs to native ClickAction, including its per-item position restoration.
            carton.canActivateSlotItemFunc = (i, g, s) => Enabled && GeneralHelper.IsItemEffectivelyOwned(i) && i.GetTagReadonly("LOCK_STATUS").GetBool();
            carton.mayActivateSlotItemFunc = (i, g, s) => Enabled && GeneralHelper.IsItemEffectivelyOwned(i) && i.GetTagReadonly("LOCK_STATUS").GetBool();
            carton.onLoaded += item => { RefreshCartonArtwork(item); RefreshCarton(item); };
            carton.onActivateSlotItemFunc = (i, g, s) => {
                if (!Enabled || !GeneralHelper.IsItemEffectivelyOwned(i) || !i.GetTagReadonly("LOCK_STATUS").GetBool()) return;
                var interaction = ItemMouseDoubleClickHandler.current;
                if (interaction == null) return;
                i.ModifyTag("LOCK_STATUS", tag => tag.Enable().SetBool(false), false);
                RefreshCarton(i);
                interaction.OpenContentAction(i, UnityEngine.Input.mousePosition);
            }; RefreshCarton(carton); return carton;
        }
        internal static void RefreshCartonArtwork(GameItem carton)
        {
            if (CartonAssetsReady)
                carton.SetSpriteAndShapeFromMod(Id, carton.identifier == FakeCartonId ? "tobacco_carton_fake" : "tobacco_carton");
            carton.SetShape(new GridShapeBuilder(4, 2).SetDataFill(1).Build());
        }
        internal static void RefreshCartonText(GameItem carton)
        {
            bool fake = carton.identifier == FakeCartonId, opened = !carton.GetTagReadonly("LOCK_STATUS").GetBool();
            carton.name = L.Text("carton.name", L.Text(fake ? "kind.fake" : "kind.genuine"), L.Text(opened ? "carton.opened" : "carton.sealed"));
            carton.shortDescription = L.Text("carton.description", L.Text(fake ? "pack.fake" : "pack.genuine"));
        }
        internal static void RefreshCarton(GameItem carton)
        {
            RefreshCartonText(carton);
            bool opened = !carton.GetTagReadonly("LOCK_STATUS").GetBool();
            carton.contentWindow.isLocked = !opened; long total = 0;
            foreach (var item in GraphUtils.FindAllChildrenType<GameItem>(carton, null, null)) total += item.unitValue * item.unitCount;
            carton.unitValue = total;
        }
        internal static GameItem FakePack()
        {
            var pack = DirectoryMaster.Item(CigaretteId, true);
            try {
                // Native inspectable cigarette graphics use these persisted tags for seal/logo/lettering/box.
                // Retain the genuine red box, seal and lettering, changing ONLY the anti-counterfeit logo pattern.
                InsCigaretteHelper.SetGenuine(pack);
                pack.ModifyTag("CIGARETTE_LOGO", tag => tag.SetInt(1), false);
                pack.EnableTag("CIGARETTE_LOGO_ISSUE", false);
                pack.AddItemFeature(ItemFeatureList.CigaretteFakeAuthenticity());
                return pack; // Same native ID and native hidden counterfeit condition; survives unpacking/save/load.
            } catch { pack.Destroy(); throw; }
        }
        internal static GameItem FilledCarton(bool fake = false)
        {
            var carton = DirectoryMaster.Item(fake ? FakeCartonId : CartonId, true);
            var grid = (GameInventory)carton.contentWindow.child; bool previous = packing; packing = true; carton.contentWindow.isLocked = false;
            try {
                for (int n = 0; n < 10; n++) {
                    var pack = fake ? FakePack() : DirectoryMaster.Item(CigaretteId, true);
                    if (GraphUtils.TryAcceptAll(grid, pack, -1) != 0) { pack.Destroy(); throw new InvalidOperationException(L.Text("pack.failed")); }
                }
                RefreshCarton(carton); return carton;
            } catch { DestroyCarton(carton); throw; } finally { packing = previous; }
        }
        internal static void DestroyCarton(GameItem carton)
        {
            foreach (var item in GraphUtils.FindAllChildrenType<GameItem>(carton, null, null)) item.Destroy(); carton.Destroy();
        }
        internal static void Tooltip(RichTextBuilder builder, GameItem item)
        {
            if (!Enabled || (item.identifier != CartonId && item.identifier != FakeCartonId)) return;
            RefreshCarton(item); builder.AddLine(!item.GetTagReadonly("LOCK_STATUS").GetBool() ? L.Text("carton.tooltip.open") : L.Text("carton.tooltip.sealed", L.Text(item.identifier == FakeCartonId ? "kind.fake" : "kind.genuine")), color: RenderHandler.ColorPalette.LightBlue);
        }
        internal static Dialogue PhoneDialogue(bool fake = false)
        {
            if (!Enabled) return EndPhone(L.Text("phone.closed"), fake);
            if (!IsUnlocked(fake)) return EndPhone(L.Text("phone.unlock", Supplier(fake)), fake);
            int pending = PendingFor(fake);
            if (pending > 0) return EndPhone(L.Text("phone.pending", pending, pending * 10, PendingPrice(fake), TobaccoTradeRules.Total(pending, PendingPrice(fake))), fake);
            var root = new Dialogue().SetText(Supplier(fake), L.Text("phone.root", Supplier(fake), CurrentPrice(fake), fake ? L.Text("phone.fake.note") : ""));
            foreach (int count in new[] { 1, 5 }) {
                int quantity = count;
                var choice = new Dialogue().SetText("PLAYER", L.Text("phone.choice", quantity, TobaccoTradeRules.Total(quantity, CurrentPrice(fake))));
                root.AddChoice(DirectoryMaster.Item("$", true), "", "", choice, () => choice.SetNextDialogue(ConfirmPhone(quantity, fake)), null);
            }
            return root;
        }
        private static Dialogue EndPhone(string text, bool fake) { return new Dialogue().SetText(Supplier(fake), text).SetEndAction(() => PhoneUIManager.Instance.OnPhoneDialogEnd(true)); }
        private static Dialogue ConfirmPhone(int quantity, bool fake)
        {
            int price = CurrentPrice(fake);
            var confirm = new Dialogue().SetText(Supplier(fake), L.Text("phone.confirm", quantity, quantity * 10, TobaccoTradeRules.Total(quantity, price)));
            var yes = new Dialogue().SetText("PLAYER", L.Text("confirm"));
            confirm.AddChoice(DirectoryMaster.Item("$", true), "", "", yes, () => yes.SetNextDialogue(EndPhone(PlaceOrder(quantity, fake, price), fake)), null);
            var no = new Dialogue().SetText("PLAYER", L.Text("cancel")); no.SetNextDialogue(EndPhone(L.Text("cancelled"), fake));
            confirm.AddChoice(DirectoryMaster.Item("$", true), "", "", no, null, null); return confirm;
        }
        internal static string PlaceOrder(int quantity, bool fake = false, int offeredPrice = -1)
        {
            if (!Enabled || !PlayerStore.IsInstanceExist()) return L.Text("order.unavailable");
            if (!IsUnlocked(fake)) return L.Text("phone.unlock", Supplier(fake));
            if (quantity < 1 || quantity > 100) return L.Text("order.quantity");
            if (PendingFor(fake) != 0) return L.Text("order.duplicate");
            int price = CurrentPrice(fake);
            if (offeredPrice >= 0 && offeredPrice != price) return L.Text("order.price.changed");
            ModHelper.SetModDataInt(Id, Key(fake, "pending_unit_price"), price);
            ModHelper.SetModDataInt(Id, Key(fake, "pending_cartons"), quantity);
            try {
                TobaccoDelivery.QueueNextMorning(fake);
                if (!PlayerStore.Instance.futurStoreClientIdQueue.Contains(CourierKey(fake))) throw new InvalidOperationException(L.Text("order.schedule.failed"));
            } catch (Exception error) {
                ModHelper.SetModDataInt(Id, Key(fake, "pending_cartons"), 0); Debug.LogWarning("[电话订烟] 下单失败：" + error);
                return L.Text("order.failed", error.Message);
            }
            return L.Text("order.success", quantity, quantity * 10, price, TobaccoTradeRules.Total(quantity, price));
        }
        internal static StoreClient Courier(bool fake = false) { return TobaccoDelivery.Create(fake); }
    }
    [HarmonyPatch(typeof(StorePhoneClient), nameof(StorePhoneClient.GetLocalizedDisplayName))]
    internal static class ContactName
    {
        [HarmonyPrefix] private static bool Prefix(StorePhoneClient __instance, ref string __result)
        {
            if (__instance.dialogFuncId == Shop.DialogId) { __result = Shop.Name; return false; }
            if (__instance.dialogFuncId == Shop.FakeDialogId) { __result = Shop.FakeName; return false; }
            return true;
        }
    }
}
