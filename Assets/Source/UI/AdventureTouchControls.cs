using Source.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    // The first six chapters use PlayerController. Later chapters own their touch gestures.
    [DefaultExecutionOrder(-50)]
    public sealed class AdventureTouchControls : MonoBehaviour
    {
        PlayerController player;
        GameObject prompt;
        TMP_Text sample;
        RectTransform root, pad, thumb, jump, aim, fire, interact;
        int moveId, lookId, aimId;
        Vector2 origin;
        Rect safe;
        int width, height;

        public static bool Tapped => Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

        public void Initialize(PlayerController owner, GameObject panel, TMP_Text fontSource)
        {
            player = owner;
            prompt = panel;
            sample = fontSource;
        }

        RectTransform Tile(string title, float x, float y, float w, float h)
        {
            var r = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(root,false);
            RoyalFrame.Fit(r,x,y,x+w,y+h);
            RoyalFrame.Mount(r.gameObject);
            var label = new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(r,false);
            RoyalFrame.Fit(label.rectTransform,.04f,.05f,.96f,.95f);
            if (sample) label.font = sample.font;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            RoyalFrame.Type(label,RoyalFrame.Gold,24);
            label.text = title;
            return r;
        }

        void Create()
        {
            // Forest still contains an older canvas with unbound pointer handlers.
            var old = FindAnyObjectByType<MobileInputController>();
            if (old && old.name == "MobileControlsCanvas") old.gameObject.SetActive(false);
            root = new GameObject("Touch controls",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform,false);
            jump = Tile("JUMP",.86f,.045f,.12f,.1f);
            interact = Tile("USE",.72f,.045f,.12f,.1f);
            aim = Tile("AIM",.72f,.17f,.12f,.1f);
            fire = Tile("FIRE",.86f,.17f,.12f,.1f);
            pad = Tile("MOVE",0,0,1,1);
            pad.anchorMin = pad.anchorMax = Vector2.zero;
            thumb = new GameObject("Thumb",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            thumb.SetParent(pad,false);
            var dot = thumb.GetComponent<Image>();
            dot.color = RoyalFrame.Gold;
            dot.raycastTarget = false;
            thumb.gameObject.SetActive(false);
        }

        void ResetStick()
        {
            moveId = 0;
            MobileInputController.RaiseMoveInputChanged(Vector2.zero);
            if (!pad) return;
            pad.anchoredPosition = pad.sizeDelta * .83f;
            thumb.gameObject.SetActive(false);
        }

        void ResetInputs()
        {
            if (moveId!=0) ResetStick();
            if (aimId!=0) MobileInputController.RaiseAimStateChanged(false);
            aimId = lookId = 0;
        }

        void OnDisable() => ResetInputs();
        void OnApplicationFocus(bool focused) { if (!focused) ResetInputs(); }

        static bool Hit(RectTransform rect,Vector2 p) =>
            RectTransformUtility.RectangleContainsScreenPoint(rect,p,null);

        void Update()
        {
            var screen = Touchscreen.current;
            if (screen == null || !player || !player.isActiveAndEnabled || Time.timeScale==0)
            {
                ResetInputs();
                if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            if (!root) Create();
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (width!=Screen.width || height!=Screen.height || safe!=Screen.safeArea)
            {
                width=Screen.width;
                height=Screen.height;
                safe=Screen.safeArea;
                RoyalFrame.Fit(root,safe.xMin/width,safe.yMin/height,safe.xMax/width,safe.yMax/height);
                pad.sizeDelta = Vector2.one * (root.rect.height*.17f);
                thumb.sizeDelta = pad.sizeDelta*.22f;
                ResetStick();
            }
            bool moving=false, looking=false, aiming=false;
            foreach (var touch in screen.touches)
            {
                int id=touch.touchId.ReadValue();
                if (id==0 || (!touch.press.isPressed && !touch.press.wasPressedThisFrame)) continue;
                Vector2 p=touch.position.ReadValue();
                if (touch.press.wasPressedThisFrame)
                {
                    if (Hit(interact,p) || (prompt && prompt.activeInHierarchy && Hit((RectTransform)prompt.transform,p)))
                        MobileInputController.RaiseInteractRequested();
                    else if (Hit(jump,p)) MobileInputController.RaiseJumpRequested();
                    else if (Hit(fire,p)) MobileInputController.RaiseFireRequested();
                    else if (Hit(aim,p))
                    {
                        aimId=id;
                        MobileInputController.RaiseAimStateChanged(true);
                    }
                    else if (p.y < safe.yMin+safe.height*.72f && p.x < width*.5f && moveId==0)
                    {
                        moveId=id;
                        origin=p;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,p,null,out var local);
                        var center=local-root.rect.min;
                        float radius=pad.sizeDelta.x*.5f;
                        pad.anchoredPosition=new Vector2(Mathf.Clamp(center.x,radius,root.rect.width-radius),
                            Mathf.Clamp(center.y,radius,root.rect.height-radius));
                        thumb.gameObject.SetActive(true);
                    }
                    else if (p.y < safe.yMin+safe.height*.72f && p.x>=width*.5f && lookId==0) lookId=id;
                }
                if (!touch.press.isPressed) continue;
                if (id==moveId)
                {
                    moving=true;
                    var stick=Vector2.ClampMagnitude((p-origin)/(safe.height*.085f),1);
                    thumb.anchoredPosition=stick*pad.sizeDelta.x*.39f;
                    MobileInputController.RaiseMoveInputChanged(stick);
                }
                if (id==lookId || id==aimId)
                {
                    looking |= id==lookId;
                    aiming |= id==aimId;
                    MobileInputController.RaiseLookInputChanged(touch.delta.ReadValue()*(160f/safe.height));
                }
            }
            if (!moving && moveId!=0) ResetStick();
            if (!looking) lookId=0;
            if (!aiming && aimId!=0)
            {
                aimId=0;
                MobileInputController.RaiseAimStateChanged(false);
            }
        }
    }
}
