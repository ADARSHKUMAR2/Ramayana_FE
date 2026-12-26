using Source.Audio;
using Source.Combat;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UiButton = UnityEngine.UI.Button;

namespace Source.UI
{
    public sealed partial class JourneyRewards
    {
        static readonly (int chapter,string title,string hook)[] Scenes = {
            (6,"Which deer is real?","See through Maricha’s illusions with Divine Vision. Draw your bow and take the shot."),
            (9,"Take flight as Hanuman","Leap from Mount Mahendra. Ride the ocean winds and dodge the storm on your way to Lanka."),
            (10,"Set Lanka ablaze","Shrink to slip past the guards. Then break free and race across the rooftops with a blazing tail."),
            (12,"Three heroes. One battle.","Switch between Rama, Lakshmana and Hanuman. Break the enemy line before Kumbhakarna reaches your allies."),
            (14,"Face Ravana","Counter his volleys. Take the reins of Indra’s chariot and draw the Brahmastra for the final shot.")
        };

        const float ShotLength = 4.8f;
        RectTransform trailer;
        UiButton results, offer, playPause;
        TMP_Text sceneNumber, headline, description, offerText, playText;
        readonly Image[] posters = new Image[2];
        readonly Image[] strips = new Image[Scenes.Length];
        readonly Image[] thumbnails = new Image[Scenes.Length];
        int shot, front;
        float elapsed, blend;
        bool paused, atEnd;
        CampaignPurchase billing;

        internal static bool ShowingTeaser => current && current.trailer && current.trailer.gameObject.activeSelf;

        void PrepareTeaser()
        {
            if (resultNumber != 4 || !next || next.ChapterNumber != 5 || !CampaignPurchase.RequiresPurchase(4) ||
                !CampaignPurchase.Instance || campaign.Chapters.Length < 14) return;
            foreach(var scene in Scenes)
                if (!campaign.Chapters[scene.chapter-1] || !campaign.Chapters[scene.chapter-1].ChapterImage) return;
            billing = CampaignPurchase.Instance;
            billing.Changed += UpdateOffer;
            previewLabel.text = "WATCH TEASER";
            hookText.text = invitation;
            progress.gameObject.SetActive(false);
            if (manager.LastPunyaAward > 0) OpenTrailer();
        }

        void OpenTrailer()
        {
            if (!billing || billing.Owned) return;
            if (!trailer) BuildTrailer();
            summary.gameObject.SetActive(false);
            trailer.gameObject.SetActive(true);
            UpdateOffer();
            ShowShot(0,true);
            results.Select();
        }

        void BuildTrailer()
        {
            trailer = Panel(safe,"Beyond exile",.025f,.039f,.975f,.961f,true);
            var window = Panel(trailer,"Story art",.012f,.02f,.459f,.98f);
            window.gameObject.AddComponent<RectMask2D>();
            for(int i=0;i<2;i++)
            {
                posters[i] = Picture(window);
                posters[i].enabled=false;
            }
            Panel(trailer,"Gold edge",.459f,.02f,.461f,.98f).gameObject.AddComponent<Image>().color = Gold;
            var card = Panel(trailer,"The journey ahead",.484f,.035f,.975f,.965f);
            var tag=Text(card,"Chapter complete","CHAPTER IV   •   COMPLETE",0,.908f,.69f,.99f,23,Gold);
            tag.alignment=TextAlignmentOptions.MidlineLeft;
            tag.characterSpacing=4;
            results=Button(card,"RESULTS",.715f,.898f,1,.996f,CloseTrailer);
            results.GetComponentInChildren<TMP_Text>().text="SKIP";
            sceneNumber=Text(card,"Preview number","",0,.768f,1,.853f,23,Gold);
            sceneNumber.characterSpacing=5;
            headline=Text(card,"Headline","",0,.64f,1,.775f,53,Ivory);
            description=Text(card,"Story","",.016f,.477f,.984f,.641f,28,Ivory);
            for(int i=0;i<Scenes.Length;i++)
            {
                int pick=i;
                float x=i*.203f;
                var box=Panel(card,"Moment "+(i+1),x,.302f,x+.188f,.449f);
                var bg=box.gameObject.AddComponent<Image>();
                bg.color=Ink;
                var button=box.gameObject.AddComponent<UiButton>();
                button.targetGraphic=bg;
                button.onClick.AddListener(()=>ShowShot(pick,true));
                var crop=Panel(box,"Crop",.013f,.045f,.987f,.99f);
                crop.gameObject.AddComponent<RectMask2D>();
                thumbnails[i]=Picture(crop);
                SetPicture(thumbnails[i],i);
                var line=Panel(box,"Playhead",0,0,1,.049f);
                strips[i]=line.gameObject.AddComponent<Image>();
                strips[i].color=Gold;
                strips[i].raycastTarget=false;
                line.pivot=new Vector2(0,.5f);
            }
            playPause=Button(window,"PAUSE",.045f,.042f,.32f,.134f,TogglePlayback);
            playText=playPause.GetComponentInChildren<TMP_Text>();
            Text(card,"Offer","11 MORE CHAPTERS   •   AD-FREE",0,.212f,1,.292f,24,Gold);
            offer=Button(card,"UNLOCK",.04f,.078f,.96f,.209f,ReviewOffer,true);
            offerText=offer.GetComponentInChildren<TMP_Text>();
            offerText.fontSizeMax=33;
            Text(card,"Terms","One payment. No subscription. Your progress carries over.",0,.003f,1,.077f,20,Ivory);
        }

        Image Picture(Transform window)
        {
            var picture=Panel(window,"Illustration",0,0,1,1).gameObject.AddComponent<Image>();
            picture.raycastTarget=false;
            picture.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            return picture;
        }

        void SetPicture(Image picture,int i)
        {
            picture.sprite=campaign.Chapters[Scenes[i].chapter-1].ChapterImage;
            picture.GetComponent<AspectRatioFitter>().aspectRatio=picture.sprite.rect.width/picture.sprite.rect.height;
        }

        void ShowShot(int i,bool instant=false)
        {
            paused=atEnd=false;
            shot=i;
            elapsed=0;
            bool first=!posters[front].enabled;
            front=1-front;
            var image=posters[front];
            SetPicture(image,i);
            image.enabled=true;
            image.transform.SetSiblingIndex(1);
            blend=instant || first || CombatHitVfxController.ReducedImpacts ? 1 : 0;
            if (blend>=1) posters[1-front].enabled=false;
            image.color=new Color(1,1,1,blend);
            image.transform.localScale=Vector3.one;
            var beat=Scenes[i];
            sceneNumber.text=$"CHAPTER {beat.chapter:00}    /    COMING UP";
            headline.text=beat.title;
            description.text=beat.hook;
            playText.text="PAUSE";
            results.GetComponentInChildren<TMP_Text>().text="SKIP";
            for(int j=0;j<strips.Length;j++)
            {
                thumbnails[j].color=j==i ? Color.white : new Color(.53f,.48f,.45f);
                strips[j].transform.localScale=new Vector3(j<i?1:0,1,1);
            }
            var audio=GameAudioManager.Instance;
            if (!audio) return;
            switch(i)
            {
                case 0: audio.PlayTempleBell(.36f); break;
                case 1: audio.PlayWindDash(.43f); break;
                case 2: audio.PlayQuakeSlam(.25f); break;
                case 3: audio.PlayGadaHit(.34f); break;
                case 4: audio.PlayBowShot(.44f); break;
            }
        }

        void UpdateOffer()
        {
            RefreshSummary();
            if (!billing) return;
            if (billing.Owned)
            {
                if (previewLabel)
                {
                    progress.gameObject.SetActive(true);
                    previewTime=Duration;
                    DrawPreview();
                }
                if (ShowingTeaser) CloseTrailer();
                return;
            }
            if (!offer) return;
            offerText.text=billing.CanBuy && !string.IsNullOrEmpty(billing.Price)
                ? "UNLOCK FULL GAME   •   "+billing.Price : "VIEW FULL GAME";
        }

        void ReviewOffer()
        {
            // Only the existing store dialog can request a purchase.
            paused=true;
            if(!atEnd) playText.text="RESUME";
            PremiumDialog.Show(offer,offerText,Continue);
        }

        void CloseTrailer()
        {
            trailer.gameObject.SetActive(false);
            summary.gameObject.SetActive(true);
            shownAt=Time.unscaledTime;
            RefreshSummary();
            forward.Select();
        }

        void TogglePlayback()
        {
            if(atEnd) { ShowShot(0,true); return; }
            paused=!paused;
            playText.text=paused?"RESUME":"PAUSE";
        }

        void TickTrailer()
        {
            if (transform.Find("Full game")) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true)
            { CloseTrailer(); return; }
            if ((!Application.isEditor && !Application.isFocused) || paused || atEnd) return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            blend=Mathf.Min(1,blend+dt*2.5f);
            posters[front].color=new Color(1,1,1,blend);
            if (blend>=1) posters[1-front].enabled=false;
            elapsed+=dt;
            float t=Mathf.Clamp01(elapsed/ShotLength);
            if (!CombatHitVfxController.ReducedImpacts)
                posters[front].transform.localScale=Vector3.one*Mathf.SmoothStep(1,1.09f,t);
            strips[shot].transform.localScale=new Vector3(t,1,1);
            if (t<1) return;
            if (shot+1<Scenes.Length) { ShowShot(shot+1); return; }
            atEnd=true;
            if (next.ChapterImage)
            {
                var cover=posters[front];
                cover.sprite=next.ChapterImage;
                cover.GetComponent<AspectRatioFitter>().aspectRatio=cover.sprite.rect.width/cover.sprite.rect.height;
                cover.transform.localScale=Vector3.one;
            }
            foreach (var thumb in thumbnails) thumb.color=Color.white;
            playText.text="REPLAY";
            results.GetComponentInChildren<TMP_Text>().text="RESULTS";
            sceneNumber.text="NEXT    /    CHAPTER 05";
            headline.text="The forest awaits";
            description.text="Return to Rama and Lakshmana in Panchavati. Defend the hermitage and face the giant of Janasthana.";
        }
    }
}
