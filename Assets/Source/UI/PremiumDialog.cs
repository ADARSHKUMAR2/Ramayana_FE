using System;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    public sealed class PremiumDialog : MonoBehaviour
    {
        CampaignPurchase purchase;
        Button buy, restore, later, origin;
        TMP_Text price, status;
        Action proceed;

        public static void Show(Button source, TMP_Text font, Action onUnlocked)
        {
            if (!source || !CampaignPurchase.Instance || FindAnyObjectByType<PremiumDialog>()) return;
            var canvas = source.GetComponentInParent<Canvas>().rootCanvas;
            var overlay = new GameObject("Full game", typeof(RectTransform), typeof(Image), typeof(PremiumDialog));
            overlay.transform.SetParent(canvas.transform, false);
            RoyalFrame.Fit((RectTransform)overlay.transform, 0, 0, 1, 1);
            overlay.GetComponent<Image>().color = new Color(.035f,.01f,.02f,.86f);
            overlay.GetComponent<PremiumDialog>().Build(source, font, onUnlocked);
        }

        void Build(Button source, TMP_Text font, Action onUnlocked)
        {
            origin = source;
            proceed = onUnlocked;
            purchase = CampaignPurchase.Instance;
            var card = new GameObject("Complete adventure", typeof(RectTransform));
            card.transform.SetParent(transform, false);
            RoyalFrame.Fit((RectTransform)card.transform, .14f,.10f,.86f,.90f);
            RoyalFrame.Mount(card);

            TMP_Text Line(string value, float bottom, float top, int size, Color tint)
            {
                var text = ChapterSelectController.CreatePopupText("Caption", card.transform, font, value, tint, size, FontStyles.Normal);
                RoyalFrame.Fit(text.rectTransform,.055f,bottom,.945f,top);
                return text;
            }
            Line("PROJECT AYODHYA    /    CHAPTERS V - XV", .82f,.94f,25,RoyalFrame.Gold);
            Line("The Complete Adventure",.65f,.83f,52,RoyalFrame.Ivory);
            Line("Fly as Hanuman, build Ram Setu and face Ravana in Lanka.\nPlay all 11 remaining chapters in story order.",.46f,.66f,27,RoyalFrame.Ivory);
            status = Line("",.36f,.46f,23,RoyalFrame.Gold);
            Button Control(string title,float l,float b,float r,float t,bool primary = false) =>
                ChapterSelectController.CreatePopupButton(title,card.transform,font,title,
                    new Vector2(l,b),new Vector2(r,t),Color.white,primary);
            buy = Control("Unlock",.15f,.205f,.85f,.35f,true);
            price = buy.GetComponentInChildren<TMP_Text>();
            restore = Control("Restore purchase",.10f,.05f,.49f,.18f);
            later = Control("Maybe later",.51f,.05f,.90f,.18f);
            buy.onClick.AddListener(() =>
            {
                if (!purchase.Owned) { purchase.Buy(); return; }
                Close();
                proceed?.Invoke();
            });
            restore.onClick.AddListener(purchase.Restore);
            later.onClick.AddListener(Close);
            purchase.Changed += Refresh;
            Refresh();
            later.Select();
        }

        void Refresh()
        {
            price.text = purchase.Owned ? "CONTINUE" : purchase.CanBuy
                ? "UNLOCK FULL GAME  ·  " + purchase.Price : "UNLOCK FULL GAME";
            buy.interactable = purchase.CanBuy || purchase.Owned;
            restore.interactable = !purchase.Busy;
            status.text = purchase.Owned && !purchase.Busy ? "Full game unlocked. Chapters open in story order." : purchase.Message;
            foreach (var button in new[] { buy, restore, later })
            {
                Button next = button == buy && restore.interactable ? restore : button == later && buy.interactable ? buy : later;
                Button prev = button == later && restore.interactable ? restore : button == restore && buy.interactable ? buy : later;
                button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnDown = next, selectOnRight = next, selectOnUp = prev, selectOnLeft = prev };
            }
            var focus = EventSystem.current?.currentSelectedGameObject;
            if (focus && focus.TryGetComponent<Button>(out var selected) && !selected.interactable) later.Select();
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true) Close();
        }

        void Close()
        {
            gameObject.SetActive(false);
            if (origin && origin.interactable) origin.Select();
            Destroy(gameObject);
        }

        void OnDisable()
        {
            if (purchase) purchase.Changed -= Refresh;
        }
    }
}
