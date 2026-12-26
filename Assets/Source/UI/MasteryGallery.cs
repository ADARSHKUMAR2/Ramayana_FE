using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ButtonControl = UnityEngine.UI.Button;

namespace Source.UI
{
    public sealed partial class JourneyRewards
    {
        RectTransform gallery;
        ButtonControl masteryButton, wear, backFromGallery;
        TMP_Text chapterRank, trophy, totals, selectedTitle, nextSeal;
        readonly TMP_Text[] tasks = new TMP_Text[3];
        readonly TMP_Text[] milestones = new TMP_Text[5];
        int focusChapter;
        int resultNumber;

        void OpenMastery()
        {
            skills.gameObject.SetActive(false);
            if (!gallery)
            {
                gallery = Panel(safe,"Mastery gallery",.045f,.055f,.955f,.945f);
                Text(gallery,"Title","Chapter Mastery",0,.866f,1,1,52,Ivory);
                totals = Text(gallery,"Progress","",0,.77f,1,.87f,25,Gold);
                var chapter = Panel(gallery,"Seals",0,.16f,.568f,.755f,true);
                chapterRank = Text(chapter,"Rank","",.035f,.815f,.965f,.96f,29,Gold);
                trophy = Text(chapter,"Achievement","",.035f,.675f,.965f,.815f,33,Ivory);
                for (int i=0;i<3;i++)
                {
                    float y = .53f-i*.13f;
                    tasks[i] = Text(chapter,"Goal","",.06f,y,.94f,y+.122f,23,Ivory);
                    tasks[i].alignment = TextAlignmentOptions.MidlineLeft;
                }
                wear = Button(chapter,"EQUIP TITLE",.17f,.047f,.83f,.225f,ToggleTitle,true);
                var wall = Panel(gallery,"Milestones",.588f,.16f,1,.755f,true);
                Text(wall,"Title","Achievements",.04f,.795f,.96f,.96f,32,Gold);
                for (int i=0;i<5;i++)
                {
                    float y=.648f-i*.146f;
                    milestones[i] = Text(wall,"Milestone","",.045f,y,.955f,y+.137f,22,Ivory);
                }
                Button(gallery,"PREVIOUS",.035f,0,.315f,.125f,()=>ShowMastery(-1));
                backFromGallery = Button(gallery,"BACK",.36f,0,.64f,.125f,CloseMastery);
                Button(gallery,"NEXT",.685f,0,.965f,.125f,()=>ShowMastery(1));
                focusChapter = resultNumber;
                if (focusChapter==0)
                {
                    focusChapter=1;
                    while (focusChapter<ChapterMastery.ChapterCount && ChapterMastery.Best(campaign,focusChapter)==7) focusChapter++;
                }
            }
            gallery.gameObject.SetActive(true);
            ShowMastery(0);
            backFromGallery.Select();
        }

        void ShowMastery(int step)
        {
            const int chapters=ChapterMastery.ChapterCount;
            focusChapter=(focusChapter-1+step+chapters)%chapters+1;
            int mask=ChapterMastery.Best(campaign,focusChapter);
            int clears=0, gold=0, seals=0, relics=0, trials=0;
            for (int n=1;n<=chapters;n++)
            {
                int best=ChapterMastery.Best(campaign,n);
                if (best!=0) clears++;
                if (best==7) gold++;
                seals+=ChapterMastery.Count(best);
                int flags=RelicJournal.Flags(n);
                relics+=(flags&1)+((flags>>1)&1);
                trials+=(flags>>3)&1;
            }
            int equipped=ChapterMastery.Equipped(campaign);
            totals.text=$"{seals} / 45 SEALS     •     {gold} / 15 GOLD     •     Keep earned seals on replay. Gold unlocks a title.";
            chapterRank.text=$"CHAPTER {focusChapter:00}    •    {ChapterMastery.Rank(mask)}    •    {ChapterMastery.Count(mask)} / 3";
            trophy.text=ChapterMastery.Titles[focusChapter-1];
            for (int i=0;i<3;i++)
            {
                bool done=(mask&(1<<i))!=0;
                tasks[i].color=done?Gold:Ivory;
                tasks[i].text=(done?"EARNED   •   ":"OPEN   •   ")+(i==0?"Finish the chapter":ChapterMastery.Goal(focusChapter,i-1));
            }
            wear.interactable=mask==7;
            wear.GetComponentInChildren<TMP_Text>().text=mask!=7?"TITLE LOCKED":equipped==focusChapter?"REMOVE TITLE":"EQUIP TITLE";
            Badge(0,"First Steps","chapter cleared",clears,1);
            Badge(1,"Pilgrim","relics collected",relics,12);
            Badge(2,"Keeper of Shrines","trials won",trials,6);
            Badge(3,"Homecoming","chapters cleared",clears,15);
            Badge(4,"Path of Dharma","Gold chapters",gold,15);
        }

        void Badge(int i,string name,string goal,int value,int target)
        {
            milestones[i].text=$"{name}    •    {(value>=target?"EARNED":$"{value}/{target}")}\n{target} {goal}";
            milestones[i].color=value>=target?Gold:Ivory;
        }

        void ToggleTitle()
        {
            int nextTitle=ChapterMastery.Equipped(campaign)==focusChapter ? 0 : focusChapter;
            if (ChapterMastery.SetTitle(campaign,nextTitle)) ShowMastery(0);
        }

        void CloseMastery()
        {
            gallery.gameObject.SetActive(false);
            OpenSkills();
            masteryButton.Select();
        }

        string WithTitle(string heading)
        {
            int title=ChapterMastery.Equipped(campaign);
            return title==0 ? heading : heading+"    •    "+ChapterMastery.Titles[title-1];
        }

        void ShowResultRank()
        {
            int mask=ChapterMastery.Best(campaign,resultNumber);
            string info=manager.NewGold ? "Title earned    •    "+ChapterMastery.Titles[resultNumber-1] :
                mask==7 ? "Mastered    •    "+ChapterMastery.Titles[resultNumber-1] :
                "Next seal    •    "+ChapterMastery.Goal(resultNumber,(mask&2)==0?0:1);
            nextSeal.text=$"BEST   {ChapterMastery.Rank(mask)}   {ChapterMastery.Count(mask)}/3      •      THIS RUN   {ChapterMastery.Count(manager.RunSeals)}/3\n{info}";
        }
    }
}
