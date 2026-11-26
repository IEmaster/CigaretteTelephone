using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace CigaretteTelephone
{
    internal static class TobaccoDelivery
    {
        internal static bool IsCourier(string id) { return id == Shop.CourierId || id == Shop.FakeCourierId; }
        internal static bool Current(out bool fake)
        {
            fake = false;
            if (!Shop.Enabled || !PlayerStore.IsInstanceExist()) return false;
            var instance = PlayerStore.Instance.currentClientInstance;
            if (instance == null) return false;
            var client = instance.GetClientBlueprint();
            if (client == null || !IsCourier(client.identifier)) return false;
            fake = client.identifier == Shop.FakeCourierId; return true;
        }
        internal static int Today { get { return StoreStation.Instance.dayCounter; } }
        private static int DueDay(bool fake)
        {
            string key = Shop.Key(fake, "pending_due_day");
            int due = ModHelper.GetModDataInt(Shop.Id, key, -1);
            if (due >= 0) return due;
            var store = PlayerStore.Instance;
            int index = store.futurStoreClientIdQueue.IndexOf(Shop.CourierKey(fake));
            // Migrate old orders from the native queue when available. A missing
            // courier after loading may have been active/queued: native does not save either.
            int days = index >= 0 && index < store.futurStoreClientDayQueue.Count
                ? Math.Max(0, Math.Min(1, store.futurStoreClientDayQueue[index])) : 0;
            due = Today + days;
            ModHelper.SetModDataInt(Shop.Id, key, due); return due;
        }
        internal static void NormalizeDueDay(bool fake)
        {
            var store = PlayerStore.Instance;
            int index = store.futurStoreClientIdQueue.IndexOf(Shop.CourierKey(fake));
            // QueueFuturClient adds a second day when called after closing. A tobacco
            // order is explicitly for the next morning regardless of when it was placed.
            if (index >= 0 && index < store.futurStoreClientDayQueue.Count)
                store.futurStoreClientDayQueue[index] = Math.Max(0, DueDay(fake) - Today);
        }
        internal static void QueueNextMorning(bool fake)
        {
            var store = PlayerStore.Instance;
            ModHelper.SetModDataInt(Shop.Id, Shop.Key(fake, "pending_due_day"), Today + 1);
            if (!store.futurStoreClientIdQueue.Contains(Shop.CourierKey(fake)))
                store.QueueFuturClient(Shop.CourierKey(fake), 1);
            NormalizeDueDay(fake);
        }
        internal static void RecoverSchedule()
        {
            if (!Shop.Enabled || !PlayerStore.IsInstanceExist()) return;
            var store = PlayerStore.Instance;
            if (store.storeClientManager == null) return;
            foreach (bool fake in new[] { false, true }) {
                if (Shop.PendingFor(fake) <= 0) continue;
                string id = Shop.CourierKey(fake);
                int due = DueDay(fake);
                var active = store.currentClientInstance;
                if ((active != null && active.GetClientBlueprint() != null && active.GetClientBlueprint().identifier == id) ||
                    store.storeClientManager.clientStack.Any(c => c != null && c.identifier == id)) continue;
                if (due <= Today) {
                    // Remove matching id/day pairs together; never disturb another supplier.
                    for (int n = store.futurStoreClientIdQueue.Count - 1; n >= 0; n--)
                        if (store.futurStoreClientIdQueue[n] == id && n < store.futurStoreClientDayQueue.Count) {
                            store.futurStoreClientIdQueue.RemoveAt(n); store.futurStoreClientDayQueue.RemoveAt(n);
                        }
                    // Scheduled deliveries use the same AddClient route as the native future
                    // queue. TryAddClient rejects the saved one-day cooldown after a reload.
                    // Active/queued deduplication was already checked above.
                    store.storeClientManager.AddClient(Shop.Courier(fake));
                } else {
                    if (!store.futurStoreClientIdQueue.Contains(id)) store.QueueFuturClient(id, due - Today);
                    NormalizeDueDay(fake);
                }
            }
            Prioritize(store.storeClientManager);
        }
        internal static void Suspend()
        {
            bool fake;
            if (!Current(out fake) || EmporiumEntry.Instance == null) return;
            string id = fake ? Shop.FakeCartonId : Shop.CartonId;
            foreach (var item in EmporiumEntry.Instance.GetAllNonOwnedItem().Where(i => i.identifier == id).ToList())
                Shop.DestroyCarton(item);
            if (Shop.PendingFor(fake) > 0) QueueNextMorning(fake);
        }
        internal static void Prioritize(StoreClientManager manager)
        {
            if (!Shop.Enabled || manager == null) return;
            var due = manager.clientStack.Where(c => c != null && IsCourier(c.identifier)).ToList();
            if (due.Count == 0) return;
            manager.clientStack.RemoveAll(c => c != null && IsCourier(c.identifier));
            manager.clientStack.InsertRange(0, due); // Preserve both courier order and all other customer order.
        }
        internal static bool Quote(GameItem item, out long price)
        {
            price = 0; bool fake;
            if (item == null || !Current(out fake) || GeneralHelper.IsItemOwned(item) ||
                item.identifier != (fake ? Shop.FakeCartonId : Shop.CartonId) ||
                Shop.PendingFor(fake) <= 0 || DueDay(fake) > Today) return false;
            int unit = Shop.PendingPrice(fake);
            if (unit < (fake ? 200 : 640) || unit > (fake ? 320 : 640)) return false;
            price = unit; return true;
        }
        internal static void RestoreCurrentOffer()
        {
            bool fake; if (Current(out fake)) StageOffers(fake);
        }
        internal static void StageOffers(bool fake)
        {
            bool actual;
            if (!Current(out actual) || actual != fake || Shop.PendingFor(fake) <= 0 || DueDay(fake) > Today) return;
            int pending = Shop.PendingFor(fake);
            int price = Shop.PendingPrice(fake);
            if (pending > 100 || price < (fake ? 200 : 640) || price > (fake ? 320 : 640)) {
                Debug.LogWarning("[电话订烟] 订单数据异常，未摆货、未扣款。"); return;
            }
            string id = fake ? Shop.FakeCartonId : Shop.CartonId;
            int offered = EmporiumEntry.Instance.GetAllNonOwnedItem().Count(i => i.identifier == id);
            try {
                for (int n = offered; n < pending; n++) {
                    var carton = Shop.FilledCarton(fake);
                    if (!GraphUtils.CanAccept(EmporiumEntry.Instance.frontInvinvElement, carton)) {
                        Shop.DestroyCarton(carton); break;
                    }
                    // Native placement sets ownership and puts the goods on the customer's
                    // front counter. Native UI handles selection, payment and transfer.
                    if (!PlayerStore.Instance.TryAddDirectSellingItemToTable(carton, false, false, true, 0)) break;
                }
            } catch (Exception error) { Debug.LogWarning("[电话订烟] 摆货失败，订单保留、未主动扣款：" + error); }
        }
        internal static StoreClient Create(bool fake)
        {
            var client = new StoreClient {
                identifier = Shop.CourierKey(fake), displayName = L.Text(fake ? "courier.fake" : "courier.official"),
                spriteName = SpriteDict.GetCourrierSpriteName(), clientFaction = StoreClient.FACTION_MIDDLE,
                clientIntent = StoreClient.ClientIntent.SELL, isBargainAvailable = false,
                isRegularSellDisable = false, isOfferWholesale = false, sellPriceModifier = 0
            };
            if (Shop.PendingFor(fake) <= 0) {
                client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
                client.mainDialogue.SetText(client.displayName, L.Text("courier.complete"))
                    .SetEndAction(() => DialogUIManager.Instance.CurrentClientLeave(1));
                client.CompleteClientCreation(false); return client;
            }
            client.mainDialogue.SetText(client.displayName, L.Text("courier.arrival", Shop.PendingFor(fake), Shop.PendingPrice(fake))).SetEndAction(() => StageOffers(fake));
            // OnItemSold runs BEFORE native debit and transfer. Accounting is committed
            // by the BuyItem postfix below, after the native operation has completed.
            client.onDealAccepted = () => StageOffers(fake);
            client.OnDismiss += () => { if (Shop.Enabled && Shop.PendingFor(fake) > 0) QueueNextMorning(fake); };
            client.allDoneDialogue = new Dialogue().SetText(client.displayName, L.Text("courier.done"))
                .SetEndAction(() => DialogUIManager.Instance.CurrentClientLeave(1));
            client.CompleteClientCreation(false); return client;
        }
        internal sealed class Purchase
        {
            internal PlayerStore Store;
            internal GameItem Item;
            internal bool Fake, Committed;
            internal int Cash, Price;
        }
        internal static Purchase BeginPurchase(GameItem item)
        {
            long price; bool fake;
            if (!Quote(item, out price) || !Current(out fake) || Shop.PendingFor(fake) <= 0) return null;
            return new Purchase { Store = PlayerStore.Instance, Item = item, Fake = fake,
                Cash = PlayerStore.Instance.playerCash, Price = (int)price };
        }
        internal static void FinishPurchase(Purchase purchase, bool nativeSucceeded)
        {
            if (purchase == null || purchase.Committed || purchase.Store != PlayerStore.Instance ||
                !GeneralHelper.IsItemOwned(purchase.Item)) return;
            if (!nativeSucceeded && (long)purchase.Cash - purchase.Store.playerCash < purchase.Price) {
                // An earlier native callback failed before debit: do not leave unpaid
                // ownership behind or consume the order.
                GeneralHelper.SetItemOwned(purchase.Item, false); return;
            }
            int pending = Shop.PendingFor(purchase.Fake);
            if (pending <= 0) return;
            purchase.Committed = true;
            ModHelper.SetModDataInt(Shop.Id, Shop.Key(purchase.Fake, "pending_cartons"), pending - 1);
            if (purchase.Fake) ModHelper.SetModDataInt(Shop.Id, "fake_received_cartons", (int)Math.Min(int.MaxValue, (long)Shop.FakeReceived + 1));
        }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.GetNextClient))]
    internal static class TobaccoFirstArrival
    {
        [HarmonyPrefix] private static void Prefix(PlayerStore __instance) { TobaccoDelivery.Prioritize(__instance.storeClientManager); }
    }
    [HarmonyPatch(typeof(StoreClientManager), nameof(StoreClientManager.GenerateClient))]
    internal static class TobaccoQueueOrder
    {
        [HarmonyPostfix] private static void Postfix(StoreClientManager __instance)
        {
            if (Shop.Enabled && PlayerStore.IsInstanceExist() && PlayerStore.Instance.storeClientManager == __instance)
                TobaccoDelivery.RecoverSchedule();
            TobaccoDelivery.Prioritize(__instance);
        }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.HandleFutureClientQueue))]
    internal static class TobaccoDueQueueOrder
    {
        [HarmonyPostfix] private static void Postfix(PlayerStore __instance) { TobaccoDelivery.Prioritize(__instance.storeClientManager); }
    }
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetNegociatedValue))]
    internal static class TobaccoPurchasePrice
    {
        [HarmonyPrefix] private static bool Prefix(GameItem __instance, ref long __result)
        {
            long price; if (!TobaccoDelivery.Quote(__instance, out price)) return true;
            __result = price; return false;
        }
    }
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetCurrentValue))]
    internal static class TobaccoDisplayedPurchasePrice
    {
        [HarmonyPrefix] private static bool Prefix(GameItem __instance, ref long __result)
        {
            long price; if (!TobaccoDelivery.Quote(__instance, out price)) return true;
            __result = price; return false;
        }
    }
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.BuyItem))]
    internal static class TobaccoNativePurchaseAccounting
    {
        [HarmonyPrefix] private static void Prefix(GameItem __0, out TobaccoDelivery.Purchase __state)
        { __state = TobaccoDelivery.BeginPurchase(__0); }
        [HarmonyPostfix] private static void Postfix(TobaccoDelivery.Purchase __state)
        { TobaccoDelivery.FinishPurchase(__state, true); }
        [HarmonyFinalizer] private static Exception Finalizer(Exception __exception, TobaccoDelivery.Purchase __state)
        {
            if (__exception != null) TobaccoDelivery.FinishPurchase(__state, false);
            return __exception; // Preserve native errors; do not mask other mods' failures.
        }
    }
}
