using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Components;

namespace CigaretteTelephone
{
    internal static class NativeTobaccoCards
    {
        private static GameObject panel;
        private static TextMeshProUGUI title, number;
        private static float titleFontSize;
        private static PaperUIManager owner;
        private static bool currentFake;

        internal static void Open(bool fake)
        {
            var manager = PaperUIManager.Instance;
            if (manager == null || manager.cardChem == null) return;
            // Retire the previous mod paper panels; they are not native business cards.
            ModHelper.ClosePaper(Shop.Id, "contact");
            ModHelper.ClosePaper(Shop.Id, "fake_contact");
            if (panel == null || title == null || number == null || owner != manager) {
                Dispose();
                if (!Build(manager)) return;
            }
            currentFake = fake;
            title.text = fake ? Shop.FakeName : Shop.Name;
            number.text = Shop.PhoneNumber(fake);
            title.enableAutoSizing = true;
            title.fontSizeMin = Math.Min(14, titleFontSize);
            title.fontSizeMax = titleFontSize;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            if (manager.audioSourcePickup != null) manager.audioSourcePickup.Play();
        }
        private static bool Build(PaperUIManager manager)
        {
            GameObject candidate = null, staging = null;
            try {
                // A native card may currently be visible. Clone below an inactive parent
                // so its inherited localization/events never run before being detached.
                staging = new GameObject("TobaccoCardBuild");
                staging.SetActive(false);
                candidate = UnityEngine.Object.Instantiate(manager.cardChem, staging.transform, false);
                candidate.SetActive(false);
                candidate.name = "CigaretteTelephoneBusinessCard";
                var titleNode = candidate.transform.Find("Text (TMP) (2)");
                var numberNode = candidate.transform.Find("Text (TMP) (3)");
                var closeNode = candidate.transform.Find("CloseButton");
                var newTitle = titleNode == null ? null : titleNode.GetComponent<TextMeshProUGUI>();
                var newNumber = numberNode == null ? null : numberNode.GetComponent<TextMeshProUGUI>();
                var closeButton = closeNode == null ? null : closeNode.GetComponent<Button>();
                if (newTitle == null || newNumber == null || closeButton == null)
                    throw new InvalidOperationException("原版名片布局已变化，未创建不完整面板。");
                foreach (var localizer in candidate.GetComponentsInChildren<LocalizeStringEvent>(true)) localizer.enabled = false;
                foreach (var localizer in candidate.GetComponentsInChildren<TMPLocalizer>(true)) localizer.enabled = false;
                // Replacing the event also removes persistent inspector listeners. Merely
                // calling RemoveAllListeners would still close the original chemistry card.
                closeButton.onClick = new Button.ButtonClickedEvent();
                closeButton.onClick.AddListener(Close);
                candidate.AddComponent<TobaccoCardEscape>();
                candidate.transform.SetParent(manager.cardChem.transform.parent, false);
                title = newTitle; number = newNumber; titleFontSize = newTitle.fontSize;
                owner = manager; panel = candidate; candidate = null;
                return true;
            } catch (Exception error) {
                Debug.LogWarning("[电话订烟] 名片创建失败，已清理临时面板：" + error);
                return false;
            } finally {
                if (candidate != null) UnityEngine.Object.Destroy(candidate);
                if (staging != null) UnityEngine.Object.Destroy(staging);
            }
        }
        internal static void RefreshLanguage()
        {
            if (panel == null || title == null || number == null) return;
            title.text = currentFake ? Shop.FakeName : Shop.Name;
            number.text = Shop.PhoneNumber(currentFake);
        }
        internal static void Dispose()
        {
            Close();
            if (panel != null) UnityEngine.Object.Destroy(panel);
            panel = null; title = null; number = null; owner = null;
        }
        internal static void Close()
        {
            if (panel == null || !panel.activeSelf) return;
            panel.SetActive(false);
            var manager = PaperUIManager.Instance;
            if (manager != null && manager.audioSourceDrop != null) manager.audioSourceDrop.Play();
        }
    }
    public sealed class TobaccoCardEscape : MonoBehaviour
    {
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) NativeTobaccoCards.Close();
        }
    }
    [HarmonyPatch(typeof(PaperUIManager), nameof(PaperUIManager.CloseAllPaperUI))]
    internal static class TobaccoCardCloseAll
    {
        [HarmonyPostfix] private static void Postfix() { NativeTobaccoCards.Close(); }
    }
    [HarmonyPatch(typeof(PaperUIManager), nameof(PaperUIManager.CloseAllPaperUIForSleep))]
    internal static class TobaccoCardCloseForSleep
    {
        [HarmonyPostfix] private static void Postfix() { NativeTobaccoCards.Close(); }
    }
}
