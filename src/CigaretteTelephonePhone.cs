using HarmonyLib;

namespace CigaretteTelephone
{
    internal static class TobaccoPhoneDisplay
    {
        private static readonly System.Reflection.FieldInfo CurrentNumber = AccessTools.Field(typeof(PhoneUIManager), "currentNumber");
        internal static void Apply(PhoneUIManager ui)
        {
            if (!Shop.Enabled || ui == null || ui.numberDisplay == null || ui.phonePanel == null ||
                !ui.phonePanel.activeSelf || (CurrentNumber == null || (long)CurrentNumber.GetValue(ui) != Shop.Number) || !PlayerStore.IsInstanceExist()) return;
            StorePhoneClient contact;
            if (PlayerStore.Instance.PhoneClientDict.TryGetValue(Shop.Number, out contact) && contact != null && contact.dialogFuncId == Shop.DialogId)
                ui.numberDisplay.text = Shop.PhoneNumber(false);
        }
    }
    // Native phone numbers are Int64 keys and Update renders ToString(), losing
    // leading zeros. Format only our contact; input and routing stay native.
    [HarmonyPatch(typeof(PhoneUIManager), "Update")]
    internal static class TobaccoPhoneLeadingZero
    {
        [HarmonyPostfix] private static void Postfix(PhoneUIManager __instance) { TobaccoPhoneDisplay.Apply(__instance); }
    }
}
