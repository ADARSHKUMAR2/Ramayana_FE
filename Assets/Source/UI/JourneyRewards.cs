using Source.Audio;
using System;
using Source.Combat;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Source.UI
{
    // One overlay for the adventure HUD and the standalone cinematic chapters.
    public sealed partial class JourneyRewards : MonoBehaviour
    {
        static readonly string[] Hooks = {
            "", "", "Defend Vishvamitra’s sacred fire from a forest ambush.",
            "Enter Mithila and take up the bow of Shiva.",
            "Leave the palace and protect your companions on the road to exile.",
            "Face the giant of Janasthana in the forests of Panchavati.",
            "See through Maricha’s illusions. Take flight as Jatayu.",
            "Play as Ravana and wield Chandrahasa on Mount Kailash.",
            "Meet Hanuman and fly over Kishkindha in search of Sugriva.",
            "Leap across the ocean and fight your way onto Lanka’s shores.",
            "Shrink to slip past the guards. Carry Rama’s ring to Sita.",
            "Place the stones of Ram Setu and defend the bridge builders.",
            "Switch warriors as Kumbhakarna strides onto the battlefield.",
            "Fly through the mountain passes to save Lakshmana.",
            "Take the reins of Indra’s chariot and face Ravana.",
            "Bring Sita home and light the lamps of Ayodhya."
        };
        static readonly string[] Paths = { "Archery", "Divine Arts", "Protection" };
        static readonly string[] Benefits = {
            "Rama’s arrow damage\nFinal duel firing speed",
            "Faster recovery for astras,\nflight and hero powers",
            "Less damage to Rama, Jatayu,\nHanuman and the Lanka front"
        };
        static readonly int[] Rates = { 8, 5, 4 };
        static readonly Color Gold = RoyalFrame.Gold, Ivory = RoyalFrame.Ivory;
        static readonly Color Ink = new(.055f, .032f, .064f, .97f);
        public static bool Visible => current;
        static JourneyRewards current;
        void OnDestroy() { if (billing) billing.Changed -= UpdateOffer; if (current == this) current = null; }
        CampaignDefinition campaign;
        CampaignProgressionManager manager;
        ChapterDefinition next;
        TMP_Text font, balance, hint, previewLabel, forwardLabel, hookText;
        string invitation;
        ChapterCompletionMotion completionMotion;
        bool revealed;
        RectTransform safe, summary, skills, art, progress;
        UnityEngine.UI.Button forward, upgrade, origin;
        readonly UnityEngine.UI.Button[] buy = new UnityEngine.UI.Button[3];
        readonly TMP_Text[] ranks = new TMP_Text[3];
        readonly Image[,] gems = new Image[3, PunyaSkills.MaxRank];
        Rect lastArea;
        Vector2 lastSize;
        float previewTime, nextSpend;
        const float Duration = 6f;
        bool leaving;
        Action closed;

        public static bool ShowEnding(TMP_Text source)
        {
            var m = FindAnyObjectByType<CampaignProgressionManager>();
            if (!m || !m.IsWaitingForChapterContinue || !m.CurrentChapter) return false;
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            if (FindAnyObjectByType<JourneyRewards>()) return true;
            var view = Create(m.Campaign, source);
            view.manager = m;
            view.next = m.NextChapter;
            view.BuildSummary(m.CurrentChapter);
            view.PrepareTeaser();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }

        public static void FromMenu(CampaignDefinition campaign, TMP_Text source, UnityEngine.UI.Button button, Action refresh)
        {
            if (FindAnyObjectByType<JourneyRewards>()) return;
            var view = Create(campaign, source);
            view.origin = button;
            view.closed = refresh;
            view.OpenSkills();
        }

        static JourneyRewards Create(CampaignDefinition campaign, TMP_Text source)
        {
            if (!EventSystem.current)
            {
                var events = new GameObject("Journey input", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>();
            }
            var host = new GameObject("Journey rewards", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .65f;
            var view = host.AddComponent<JourneyRewards>();
            current = view;
            view.campaign = campaign;
            view.font = source;
            var shade = Panel(host.transform, "Dusk", 0, 0, 1, 1);
            shade.gameObject.AddComponent<Image>().color = Ink;
            view.safe = Panel(host.transform, "Safe area", 0, 0, 1, 1);
            view.FitScreen();
            return view;
        }

        static RectTransform Panel(Transform parent, string name, float x, float y, float right, float top, bool frame = false)
        {
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            RoyalFrame.Fit(box, x, y, right, top);
            if (frame) RoyalFrame.Mount(box.gameObject);
            return box;
        }

        TMP_Text Text(Transform parent, string name, string value, float x, float y, float right, float top, float size, Color tint)
        {
            var label = ChapterSelectController.CreatePopupText(name, parent, font, value, tint, size, FontStyles.Normal);
            RoyalFrame.Fit(label.rectTransform, x, y, right, top);
            label.fontSizeMin = 12;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        UnityEngine.UI.Button Button(Transform parent, string title, float x, float y, float r, float t, Action action, bool primary = false)
        {
            var box = Panel(parent, title, x, y, r, t);
            var image = box.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            RoyalFrame.Mount(box.gameObject, RoyalFrame.Kind.Key);
            var label = Text(box, "Label", title, .04f, .08f, .96f, .92f, 27, primary ? Gold : Ivory);
            label.fontStyle = FontStyles.Bold;
            var button = box.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = label;
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .82f, .48f);
            colors.pressedColor = new Color(.9f, .48f, .21f);
            colors.disabledColor = new Color(.67f, .65f, .62f);
            button.colors = colors;
            button.onClick.AddListener(() => action());
            return button;
        }

        void BuildSummary(ChapterDefinition chapter)
        {
            resultNumber = chapter.ChapterNumber;
            summary = Panel(safe, "Chapter complete", .035f, .045f, .965f, .955f);
            var kicker = Text(summary, "Kicker", next ? $"CHAPTER  {chapter.ChapterNumber:00}   /   COMPLETE" : "CAMPAIGN COMPLETE", 0, .91f, 1, 1, 30, Gold);
            if (manager.LastPunyaAward > 0)
                foreach (DivineAstra art in Enum.GetValues(typeof(DivineAstra)))
                    if (AstraProgress.RequiredChapter(art) == chapter.ChapterNumber)
                    {
                        kicker.text += $"     •     {DivineAstras.Title(art).ToUpperInvariant()} UNLOCKED";
                        kicker.color = DivineAstras.Tint(art);
                    }
            var titleText = Text(summary, "Chapter", chapter.Title, .01f, .79f, .99f, .91f, 62, Ivory);
            var reward = Panel(summary, "Reward", 0, .195f, .445f, .75f, true);
            completionMotion = Panel(summary, "Victory flourish", .27f, .75f, .73f, .79f)
                .gameObject.AddComponent<ChapterCompletionMotion>();
            completionMotion.Stage(kicker.rectTransform, 0, -10, sound: ChapterCompletionMotion.Cue.Sweep);
            completionMotion.Stage(titleText.rectTransform, .06f, 12);

            // 1. Title header + thin gold divider
            var award = Text(reward, "Award", manager.LastPunyaAward > 0 ? $"+{manager.LastPunyaAward}   PUNYA" : "REPLAY COMPLETE", .06f, .815f, .94f, .945f, 44, Gold);
            award.fontStyle = FontStyles.Bold;
            completionMotion.Stage(award.rectTransform, .16f, 0, .055f, ChapterCompletionMotion.Cue.Reward);
            AddDivider(reward, .07f, .93f, .795f, new Color(0.95f, 0.74f, 0.32f, 0.45f));

            // 2. Collectibles row — 3 clean side-by-side mini cards (no bullet soup!)
            if (chapter.ChapterNumber is >= 1 and <= RelicJournal.Chapters)
            {
                int flags = RelicJournal.Flags(chapter.ChapterNumber);
                int rel = (flags & 1) + ((flags >> 1) & 1);
                bool trialDone = (flags & 8) != 0;
                int earned = RelicJournal.Bonus(chapter.ChapterNumber);
                completionMotion.Stage(
                    MakeMiniCard(reward, "RelicsCard", "RELICS", $"{rel} / 2", .06f, .66f, .335f, .77f, rel == 2 ? Gold : Ivory), .32f);
                completionMotion.Stage(
                    MakeMiniCard(reward, "TrialCard", "TRIAL", trialDone ? "DONE" : "OPEN", .36f, .66f, .64f, .77f, trialDone ? Gold : Ivory), .37f);
                completionMotion.Stage(
                    MakeMiniCard(reward, "PunyaCard", "PUNYA", $"{earned}", .665f, .66f, .94f, .77f, Gold), .42f);
            }
            else
            {
                string src = manager.LastPunyaAward > 0 ? "First completion reward" : "First completion reward already collected";
                var note = Text(reward, "Source", src, .06f, .67f, .94f, .765f, 20, new Color(1f, 0.94f, 0.80f, 0.85f));
                note.fontStyle = FontStyles.Normal;
                completionMotion.Stage(note.rectTransform, .36f);
            }

            // 3. Aligned 2-column run stat rows (only shows populated rows, evenly spaced!)
            var rows = new System.Collections.Generic.List<(string k1, string v1, string k2, string v2)>();
            var quest = FindAnyObjectByType<QuestManager>();
            int seconds = Mathf.Max(0, Mathf.FloorToInt(Time.time - manager.ChapterStartedAt));
            rows.Add((
                quest ? "OBJECTIVES" : "PROGRESS",
                quest ? $"{quest.CompletedObjectiveCount} / {quest.TotalObjectiveCount}" : "CLEARED",
                "TIME",
                $"{seconds / 60:00}:{seconds % 60:00}"));
            var combat = FindAnyObjectByType<PlayerCombat>(FindObjectsInactive.Include);
            if (combat && chapter.ChapterNumber <= 6)
                rows.Add(("DEFEATED", $"{manager.HostilesDefeated}", "PERFECT GUARDS", $"{combat.PerfectGuardCount}"));
            var hits = CombatHitVfxController.Instance;
            if (hits != null && hits.BestChain > 0)
                rows.Add(("BEST CHAIN", $"x{hits.BestChain}", "FINISHERS", $"{hits.Finishers}"));

            float gridTop = .63f, gridBot = .39f;
            float rowStep = (gridTop - gridBot) / Mathf.Max(1, rows.Count);
            float rowPad = 0.008f;
            for (int r = 0; r < rows.Count; r++)
            {
                float y1 = gridTop - r * rowStep - rowPad;
                float y0 = gridTop - (r + 1) * rowStep + rowPad;
                var row = rows[r];
                completionMotion.Stage(
                    MakeStatRow(reward, $"StatL_{r}", row.k1, row.v1, .06f, y0, .488f, y1), .47f + r * .055f);
                completionMotion.Stage(
                    MakeStatRow(reward, $"StatR_{r}", row.k2, row.v2, .512f, y0, .94f, y1), .47f + r * .055f);
            }

            // 4. Story aftermath caption with subtle divider
            AddDivider(reward, .12f, .88f, .365f, new Color(0.95f, 0.74f, 0.32f, 0.28f));
            var after = Text(reward, "Aftermath", chapter.CompletionSummary, .08f, .225f, .92f, .352f, 19, new Color(1f, 0.95f, 0.85f, 0.92f));
            after.fontStyle = FontStyles.Italic;
            completionMotion.Stage(after.rectTransform, .64f);

            // 5. Structured Mastery Seal Footer Box (populated by ShowResultRank)
            var sealBox = MakeBorderedBox(reward, "MasteryBox", .06f, .048f, .94f, .205f,
                new Color(0.06f, 0.032f, 0.042f, 0.92f), new Color(0.95f, 0.74f, 0.30f, 0.55f));
            sealBoxRef = sealBox;
            for (int i = 0; i < 3; i++)
            {
                var gem = Panel(sealBox, $"SealGem_{i}", .04f + i * .048f, .59f, .072f + i * .048f, .84f);
                var gi = gem.gameObject.AddComponent<Image>();
                gi.color = new Color(0.30f, 0.22f, 0.18f, 0.85f);
                gi.raycastTarget = false;
                gem.localRotation = Quaternion.Euler(0f, 0f, 45f);
                sealGems[i] = gi;
            }
            sealBestLabel = Text(sealBox, "BestRank", "", .19f, .52f, .62f, .90f, 19, Gold);
            sealBestLabel.alignment = TextAlignmentOptions.MidlineLeft;
            sealBestLabel.fontStyle = FontStyles.Bold;
            sealRunLabel = Text(sealBox, "ThisRun", "", .60f, .52f, .955f, .90f, 18, new Color(1f, 0.94f, 0.78f, 0.92f));
            sealRunLabel.alignment = TextAlignmentOptions.MidlineRight;
            AddDivider(sealBox, .04f, .96f, .475f, new Color(0.95f, 0.74f, 0.32f, 0.25f));
            nextSeal = Text(sealBox, "Mastery", "", .04f, .07f, .96f, .44f, 18, Gold);
            nextSeal.fontStyle = FontStyles.Normal;
            completionMotion.Stage(sealBox, .72f);
            ShowResultRank();
            var preview = Panel(summary, "Preview", .465f, .195f, 1, .75f, true);
            var window = Panel(preview, "Window", .018f, .343f, .982f, .97f);
            window.gameObject.AddComponent<RectMask2D>();
            completionMotion.Stage(window, .10f, 0);
            var imageChapter = next ? next : chapter;
            art = Panel(window, "Illustration", 0, 0, 1, 1);
            var picture = art.gameObject.AddComponent<Image>();
            picture.sprite = imageChapter.ChapterImage;
            picture.raycastTarget = false;
            if (picture.sprite)
            {
                var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = picture.sprite.rect.width / picture.sprite.rect.height;
            }
            else picture.color = Ink;
            string title = next ? $"NEXT   /   {next.ChapterNumber:00}     {next.Title}" : "AYODHYA   /   THE JOURNEY HOME";
            var destination = Text(preview, "Destination", title, .035f, .17f, .965f, .32f, 29, Gold);
            string hook = next && next.ChapterNumber < Hooks.Length ? Hooks[next.ChapterNumber] : "The kingdom celebrates. Return to any chapter with your upgrades.";
            invitation = hook;
            hookText = Text(preview, "Hook", hook, .04f, .03f, .96f, .17f, 24, Ivory);
            completionMotion.Stage(destination.rectTransform, .36f);
            completionMotion.Stage(hookText.rectTransform, .48f);
            if (next)
            {
                var toggle = Button(preview, "Preview", .69f, .765f, .97f, .945f, TogglePreview);
                previewLabel = toggle.GetComponentInChildren<TMP_Text>();
                previewLabel.text = "SKIP PREVIEW";
                hookText.text = "A new chapter awaits…";
                progress = Panel(preview, "Progress", .018f, .34f, .018f, .35f);
                progress.gameObject.AddComponent<Image>().color = Gold;
            }
            Button(summary, "CHAPTERS", 0, 0, .2f, .145f, () => Leave(false));
            Button(summary, "REPLAY", .215f, 0, .375f, .145f, () => Leave(true));
            upgrade = Button(summary, "UPGRADE", .39f, 0, .68f, .145f, OpenSkills);
            forward = Button(summary, next ? "CONTINUE" : "FINISH", .695f, 0, 1, .145f, Continue, true);
            forwardLabel = forward.GetComponentInChildren<TMP_Text>();
            RefreshSummary();
            completionMotion.Play();
            forward.Select();
        }

        int Balance => Mathf.Max(0, ChapterProgressSave.EarnedPunya(campaign) - PunyaSkills.Spent);
        void RefreshSummary()
        {
            upgrade.GetComponentInChildren<TMP_Text>().text = $"UPGRADES   •   {Balance} PUNYA";
            if (next) forwardLabel.text = CampaignPurchase.RequiresPurchase(next.ChapterNumber - 1) ? "UNLOCK FULL GAME" : $"PLAY CHAPTER {next.ChapterNumber:00}";
        }

        void Leave(bool replay)
        {
            if (leaving) return;
            leaving = true;
            if (replay) manager.PrepareReplayCurrentChapter();
            SceneManager.LoadScene(replay ? gameObject.scene.name : "Menu");
        }

        void Continue()
        {
            if (leaving) return;
            if (!next) { Leave(false); return; }
            if (CampaignPurchase.RequiresPurchase(next.ChapterNumber - 1))
            {
                PremiumDialog.Show(forward, forwardLabel, Continue);
                return;
            }
            manager.ContinueAfterChapterComplete();
        }

        void TogglePreview()
        {
            if (billing && !billing.Owned) { OpenTrailer(); return; }
            previewTime = previewTime >= Duration ? 0 : Duration;
            DrawPreview();
        }

        void DrawPreview()
        {
            float t = Mathf.Clamp01(previewTime / Duration);
            art.localScale = Vector3.one * Mathf.SmoothStep(1, 1.15f, t);
            RoyalFrame.Fit(progress, .018f, .34f, .018f + .964f * t, .35f);
            if (revealed != (t >= .22f))
            {
                revealed = !revealed;
                hookText.text = revealed ? invitation : "A new chapter awaits…";
            }
            previewLabel.text = t >= 1 ? "REPLAY PREVIEW" : "SKIP PREVIEW";
        }

        void OpenSkills()
        {
            if (summary) summary.gameObject.SetActive(false);
            if (!skills)
            {
                skills = Panel(safe, "Disciplines", .04f, .055f, .96f, .945f);
                selectedTitle = Text(skills, "Heading", "Paths of Dharma", .02f, .85f, .98f, 1, 56, Ivory);
                balance = Text(skills, "Wallet", "", .025f, .754f, .975f, .855f, 30, Gold);
                for (int i = 0; i < 3; i++)
                {
                    int index = i;
                    var card = Panel(skills, Paths[i], i * .34f, .228f, i * .34f + .32f, .714f, true);
                    Text(card, "Path", Paths[i], .03f, .755f, .97f, .95f, 38, Gold);
                    for (int j = 0; j < PunyaSkills.MaxRank; j++)
                    {
                        float x = .26f + j * .12f;
                        var gem = Panel(card, "Rank", x - .018f, .66f, x + .018f, .706f);
                        gem.localRotation = Quaternion.Euler(0, 0, 45);
                        gems[i, j] = gem.gameObject.AddComponent<Image>();
                    }
                    ranks[i] = Text(card, "Effect", "", .04f, .48f, .96f, .63f, 27, Gold);
                    Text(card, "Benefit", Benefits[i], .025f, .292f, .975f, .485f, 24, Ivory);
                    buy[i] = Button(card, "Advance", .06f, .045f, .94f, .26f, () => Advance(index), true);
                }
                hint = Text(skills, "Hint", "", 0, .13f, 1, .225f, 24, Ivory);
                Button(skills, "BACK", .01f, 0, .175f, .126f, CloseSkills);
                masteryButton = Button(skills,"MASTERY",.765f,0,.99f,.126f,OpenMastery,true);
                journalButton = Button(skills, "RELIC JOURNAL", .48f, 0, .75f, .126f, OpenJournal, true);
                astrasButton = Button(skills, "DIVINE ASTRAS", .19f, 0, .465f, .126f, OpenAstras, true);
            }
            skills.gameObject.SetActive(true);
            RefreshRanks();
            astrasButton.Select();
        }

        RectTransform journal;
        TMP_Text place, clue, sun, lotus, trial;
        UnityEngine.UI.Button journalButton;
        int page;

        void OpenJournal()
        {
            skills.gameObject.SetActive(false);
            if (!journal)
            {
                page = manager && manager.CurrentChapter ? Mathf.Clamp(manager.CurrentChapter.ChapterNumber-1,0,5) : 0;
                journal = Panel(safe,"Relic journal",.07f,.055f,.93f,.945f);
                Text(journal,"Title","Sacred Relics",0,.86f,1,1,54,Ivory);
                place = Text(journal,"Region","",0,.748f,1,.86f,31,Gold);
                var frame = Panel(journal,"Discoveries",.04f,.21f,.96f,.725f,true);
                sun = Text(frame,"Sun","",.03f,.76f,.97f,.94f,29,Gold);
                lotus = Text(frame,"Lotus","",.03f,.57f,.97f,.75f,29,Gold);
                trial = Text(frame,"Trial","",.03f,.38f,.97f,.56f,29,new Color(.5f,1,.94f));
                clue = Text(frame,"Clue","",.065f,.055f,.935f,.35f,26,Ivory);
                Text(journal,"Help","Walk close to collect. Find the turquoise seal and reach three lights. Each success earns 25 Punya once.",0,.125f,1,.21f,22,Ivory);
                Button(journal,"PREVIOUS",.04f,0,.32f,.12f,()=>TurnPage(-1));
                Button(journal,"NEXT",.68f,0,.96f,.12f,()=>TurnPage(1));
                Button(journal,"BACK",.36f,0,.64f,.12f,CloseJournal).Select();
            }
            journal.gameObject.SetActive(true);
            TurnPage(0);
            journal.Find("BACK").GetComponent<UnityEngine.UI.Button>().Select();
        }

        void TurnPage(int delta)
        {
            page = (page + delta + RelicJournal.Chapters) % RelicJournal.Chapters;
            var entry = RelicJournal.All[page];
            int flags = RelicJournal.Flags(page+1);
            place.text = $"CHAPTER {page+1:00}    /    {RelicJournal.Bonus(page+1)} OF 75 PUNYA FOUND";
            sun.text = (flags&1)!=0 ? entry.Sun+"   •   Collected" : "Solar relic   •   Undiscovered";
            lotus.text = (flags&2)!=0 ? entry.Lotus+"   •   Collected" : "Lotus relic   •   Undiscovered";
            trial.text = (flags&4)==0 ? "Hidden sanctuary   •   Undiscovered" :
                entry.Sanctuary + ((flags&8)!=0 ? "   •   Trial complete" : "   •   Trial available");
            clue.text = entry.Clue;
        }

        void CloseJournal()
        {
            journal.gameObject.SetActive(false);
            OpenSkills();
            journalButton.Select();
        }

        RectTransform astras;
        UnityEngine.UI.Button astrasButton;
        readonly UnityEngine.UI.Button[] equip = new UnityEngine.UI.Button[4];
        static readonly string[] PowerText = {
            "Leap and fire a beam that strikes nearby enemies.",
            "Engulf a wider area in flame and deal extra damage.",
            "Stagger nearby foes. A hit restores 15% of Rama’s health.",
            "Call down lightning for 2.5x damage to the main target."
        };

        void OpenAstras()
        {
            skills.gameObject.SetActive(false);
            if (!astras)
            {
                astras = Panel(safe, "Astras", .035f, .05f, .965f, .95f);
                Text(astras, "Heading", "Divine Astras", 0, .855f, 1, 1, 55, Ivory);
                Text(astras, "Controls", "Choose Rama’s Astra for Chapters 1–6. Tap the Astra icon or press F / Q to cast.", 0, .755f, 1, .855f, 25, Gold);
                for (int i = 0; i < equip.Length; i++)
                {
                    var art = (DivineAstra)i;
                    float left = .253f * i;
                    var card = Panel(astras, DivineAstras.Title(art), left, .18f, left + .241f, .715f, true);
                    var color = DivineAstras.Tint(art);
                    Text(card, "Element", DivineAstras.Title(art), .03f, .74f, .97f, .95f, 36, color);
                    Text(card, "Power", PowerText[i], .065f, .385f, .935f, .74f, 25, Ivory);
                    float cooldown = art == DivineAstra.Strike ? 0 : PlayerCombat.BaseElementCooldown(art);
                    Text(card, "Recharge", cooldown > 0 ? $"{cooldown * PunyaSkills.Recharge:0.##}s cooldown" : "Original ability", .03f, .265f, .97f, .395f, 22, color);
                    equip[i] = Button(card, "Equip " + art, .05f, .04f, .95f, .255f, () =>
                    {
                        if (AstraProgress.Equip(campaign, art)) RefreshAstras();
                    }, true);
                }
                Button(astras, "BACK", .34f, 0, .66f, .13f, CloseAstras);
            }
            astras.gameObject.SetActive(true);
            RefreshAstras();
        }

        void RefreshAstras()
        {
            var selected = AstraProgress.Selected(campaign);
            for (int i = 0; i < equip.Length; i++)
            {
                var art = (DivineAstra)i;
                bool available = AstraProgress.Unlocked(campaign, art);
                equip[i].interactable = available;
                equip[i].GetComponentInChildren<TMP_Text>().text = !available
                    ? $"CLEAR CH. {AstraProgress.RequiredChapter(art)}" : selected == art ? "EQUIPPED" : "EQUIP";
            }
            equip[(int)selected].Select();
        }

        void CloseAstras()
        {
            astras.gameObject.SetActive(false);
            OpenSkills();
        }

        void Advance(int index)
        {
            if (Time.unscaledTime < nextSpend) return;
            var path = (Discipline)index;
            if (!PunyaSkills.TryAdvance(path, ChapterProgressSave.EarnedPunya(campaign), PunyaSkills.Rank(path))) return;
            nextSpend = Time.unscaledTime + .45f;
            RefreshRanks();
            hint.text = $"{Paths[index]} advanced to rank {PunyaSkills.Rank(path)}. Saved for your next adventure.";
        }

        void RefreshRanks()
        {
            selectedTitle.text = WithTitle("Paths of Dharma");
            int available = Balance;
            balance.text = $"{available}  PUNYA    /    100 PER FIRST CLEAR";
            hint.text = "Upgrades persist across chapters and replays on this device.";
            for (int i = 0; i < 3; i++)
            {
                int rank = PunyaSkills.Rank((Discipline)i);
                for (int j = 0; j < PunyaSkills.MaxRank; j++) gems[i, j].color = j < rank ? Gold : new Color(.4f, .25f, .18f);
                ranks[i].text = $"Rank {rank}   /   {rank * Rates[i]}%";
                bool max = rank == PunyaSkills.MaxRank;
                buy[i].interactable = !max && available >= PunyaSkills.Cost;
                buy[i].GetComponentInChildren<TMP_Text>().text = max ? "MASTERED" : $"UPGRADE TO {(rank + 1) * Rates[i]}%   •   100";
            }
        }

        void CloseSkills()
        {
            if (summary)
            {
                skills.gameObject.SetActive(false);
                summary.gameObject.SetActive(true);
                RefreshSummary();
                upgrade.Select();
            }
            else
            {
                closed?.Invoke();
                if (origin) origin.Select();
                Destroy(gameObject);
            }
        }

        void FitScreen()
        {
            Rect area = Screen.safeArea;
            Vector2 size = new(Screen.width, Screen.height);
            if (lastArea == area && lastSize == size) return;
            lastArea = area; lastSize = size;
            if (area.width <= 0 || area.height <= 0) RoyalFrame.Fit(safe, 0, 0, 1, 1);
            else RoyalFrame.Fit(safe, area.xMin / size.x, area.yMin / size.y, area.xMax / size.x, area.yMax / size.y);
        }

        void Update()
        {
            FitScreen();
            if (ShowingTeaser) { TickTrailer(); return; }
            if (gallery && gallery.gameObject.activeSelf)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseMastery();
                return;
            }
            if (journal && journal.gameObject.activeSelf)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseJournal();
                return;
            }
            if (astras && astras.gameObject.activeSelf)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseAstras();
                return;
            }
            if (skills && skills.gameObject.activeSelf)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseSkills();
                return;
            }
            if ((!billing || billing.Owned) && previewLabel && previewTime < Duration)
            {
                previewTime = Mathf.Min(Duration, previewTime + Time.unscaledDeltaTime);
                DrawPreview();
            }
        }
    }
}
