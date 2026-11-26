using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace CigaretteTelephone
{
    internal static class TobaccoNeon
    {
        internal const string SignId = "cigarette_telephone_neon_sign", BuyerId = "cigarette_telephone_smoker_buyer";
        internal const string TypeId = "cigarette_telephone_tobacco";
        // Current native ordinary food/water/material/medical/household signs use 75 here.
        // The native normal-client path performs the roll and enforces the daily visitor quota.
        internal const int OrdinarySignChance = 75;
        internal static GameItem CreateSign()
        {
            var native = DirectoryMaster.Item("sign_food", true);
            GameItem sign = null;
            try {
                sign = new GameItemElement(SignId, native.spriteAtlasPath, native.spritePath, null);
                RefreshSign(sign);
                sign.onLoaded += RefreshSign;
                sign.unitValue = native.unitValue;
                sign.name = L.Text("sign.name");
                sign.shortDescription = L.Text("sign.description");
                sign.EnableTag("IMPORTANT_TAG", false);
                ShowcaseHelper.InitShowcaseSpecialItem(sign, TypeId);
                return sign;
            } catch { if (sign != null) sign.Destroy(); throw; }
            finally { native.Destroy(); }
        }
        internal static void RefreshSign(GameItem sign)
        {
            sign.name = L.Text("sign.name"); sign.shortDescription = L.Text("sign.description");
            sign.SetSpriteAndShapeFromMod(Shop.Id, "tobacco_sign");
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(1).Build());
        }
        internal static void GiveLicenseReward()
        {
            if (!Shop.Enabled || !Shop.AssetsReady || !PlayerStore.IsInstanceExist() || !NetworkUpgrade.IsUnlocked(Shop.LicenseId) ||
                ModHelper.GetModDataBool(Shop.Id, "license_neon_delivered_v2", false)) return;
            var sign = DirectoryMaster.Item(SignId, true);
            if (GraphUtils.TryAcceptAll(EmporiumEntry.Instance.backInvinvElement, sign, -1) == 0)
                ModHelper.SetModDataBool(Shop.Id, "license_neon_delivered_v2", true);
            else sign.Destroy(); // Retain entitlement when the counter is full.
        }
        internal static void AddPrediction(List<(string, int, string)> predictions)
        {
            if (!Shop.Enabled || predictions == null || !PlayerStore.IsInstanceExist() || !NetworkUpgrade.IsUnlocked(Shop.LicenseId) ||
                EmporiumEntry.Instance == null || !ShowcaseHelper.IsShowcaseContainItemById(SignId)) return;
            if (predictions.Any(p => p.Item1 == BuyerId || p.Item3 == SignId)) return;
            predictions.Add((BuyerId, OrdinarySignChance, SignId));
        }
        internal static bool IsTobacco(GameItem item)
        {
            if (item == null) return false;
            if (item.IsTag("CIGARETTE_TAG")) return true;
            if (item.identifier != Shop.CartonId && item.identifier != Shop.FakeCartonId) return false;
            var packs = GraphUtils.FindAllChildrenType<GameItem>(item, null, null);
            return packs.Count > 0 && packs.All(p => p.IsTag("CIGARETTE_TAG"));
        }
        internal static StoreClient CreateBuyer()
        {
            if (!Shop.Enabled || !PlayerStore.IsInstanceExist()) return null;
            // Reuse the native substance shopper selection and its actual budget/inspection behavior.
            // Change the demand to tobacco only, without changing other normal customers.
            string sourceId = ShowcaseHelper.CreateClientByStockType("SUBSTANCE");
            if (string.IsNullOrEmpty(sourceId) || sourceId == BuyerId) return null;
            var client = StoreClientListDict.CreateStoreClient(sourceId);
            if (client == null) return null;
            client.identifier = BuyerId; client.displayName = L.Text("buyer.name"); client.clientIntent = StoreClient.ClientIntent.BUY;
            client.clientBuyingTagList.Clear(); client.clientBuyingTagList.Add("CIGARETTE_TAG");
            client.clientBuyingIdList.Clear(); client.clientBuyingIdList.Add(Shop.CartonId); client.clientBuyingIdList.Add(Shop.FakeCartonId);
            client.clientItemFeatureBuying.Clear(); client.willAcceptItem = IsTobacco;
            client.onItemAddedToWeighted = null; // Do not retain substance-specific request chatter.
            client.mainDialogue.SetText(client.displayName, L.Text("buyer.dialogue")).SetNextDialogue(null);
            return client;
        }
    }
    [HarmonyPatch(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetDisplayCasePrediction))]
    internal static class TobaccoSignAttraction
    {
        [HarmonyPostfix] private static void Postfix(List<(string, int, string)> __result) { TobaccoNeon.AddPrediction(__result); }
    }
    [HarmonyPatch(typeof(TypeHelper), nameof(TypeHelper.GetTypeDisplayName))]
    internal static class TobaccoTypeName
    {
        [HarmonyPrefix] private static bool Prefix(string __0, ref string __result)
        {
            if (__0 != TobaccoNeon.TypeId) return true;
            __result = L.Text("type.tobacco"); return false;
        }
    }
}

