using Source.Combat;
using Source.Quests;
using TMPro;
using UnityEngine;

namespace Source.UI
{
    // World markers never take focus, block movement or register with the quest manager.
    public sealed class RelicTrail : MonoBehaviour
    {
        readonly Vector3[] points = new Vector3[6];
        readonly Transform[] icons = new Transform[6];
        int chapter, flags, touched, seconds;
        float remaining, messageTime;
        bool retry;
        TMP_Text note;
        RelicJournal.Entry data;
        static readonly Color Gold = new(1,.68f,.17f), Rose = new(1,.44f,.65f), Aqua = new(.28f,1,.94f);

        internal static RelicTrail Install(PlayerCombat player, TMP_Text font)
        {
            if (!player || !font || !font.canvas) return null;
            int i = System.Array.FindIndex(RelicJournal.All, e => e.Scene == player.gameObject.scene.name);
            if (i < 0) return null;
            var trail = new GameObject("Sacred discoveries").AddComponent<RelicTrail>();
            trail.chapter = i + 1;
            trail.data = RelicJournal.All[i];
            trail.flags = RelicJournal.Flags(i+1);
            var text = new GameObject("Discovery",typeof(RectTransform),typeof(TextMeshProUGUI));
            text.transform.SetParent(font.canvas.rootCanvas.transform,false);
            trail.note = text.GetComponent<TMP_Text>();
            trail.note.font = font.font;
            trail.note.alignment = TextAlignmentOptions.Center;
            trail.note.raycastTarget = false;
            RoyalFrame.Fit(trail.note.rectTransform,.24f,.745f,.76f,.823f);
            RoyalFrame.Type(trail.note, RoyalFrame.Gold, 27);
            var shadow = text.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(1,-2);
            text.SetActive(false);
            for (int j=0;j<6;j++)
            {
                if ((trail.flags & (j<2 ? 1<<j : 8)) != 0) continue;
                if (!Ground(trail.data.Points[j],out trail.points[j]))
                {
                    Debug.LogWarning($"No clear ground at {trail.data.Scene} discovery {j}");
                    if (j>=2) { if (trail.icons[2]) Destroy(trail.icons[2].gameObject); break; }
                    continue;
                }
                trail.icons[j] = trail.MakeIcon(j);
            }
            return trail;
        }

        internal static bool Ground(Vector2 p,out Vector3 point)
        {
            for (int k=0;k<=16;k++)
            {
                Vector3 sample = new Vector3(p.x,6,p.y);
                if (k>0) sample += Quaternion.Euler(0,45*k,0)*Vector3.forward*(k<=8?1:2);
                if (!Physics.Raycast(sample,Vector3.down,out var hit,12,~0,QueryTriggerInteraction.Ignore) ||
                    hit.normal.y<.87f || hit.point.y>2.5f || hit.collider.GetComponentInParent<Health>()) continue;
                point = hit.point;
                if (!Physics.CheckCapsule(point+Vector3.up*.58f,point+Vector3.up*1.8f,.46f,~0,QueryTriggerInteraction.Ignore)) return true;
            }
            point = default;
            return false;
        }

        Transform MakeIcon(int index)
        {
            var root = new GameObject(index switch {0=>data.Sun,1=>data.Lotus,2=>data.Sanctuary,_=>"Trial flame"}).transform;
            root.SetParent(transform,false);
            root.position = points[index];
            var spin = new GameObject("Filigree").transform;
            spin.SetParent(root,false);
            Color tint = index==0 ? Gold : index==1 ? Rose : Aqua;
            Ring(spin, index==0?12:index==1?7:5, index>=3?.25f:.41f,tint);
            Ring(spin, 0, index>=3?.08f:.16f, Gold);
            if(index==2)
            {
                Ring(root,12,1.45f,Aqua).localRotation = Quaternion.Euler(90,0,0);
                Ring(root,0,1.06f,Gold).localRotation = Quaternion.Euler(90,0,0);
            }
            root.gameObject.SetActive(false);
            return root;
        }

        static Transform Ring(Transform parent,int petals,float radius,Color tint)
        {
            var go = new GameObject("Halo");
            go.transform.SetParent(parent,false);
            if (radius>1) go.transform.localPosition=Vector3.up*.09f;
            var line = DivineCombatVfxRuntime.Instance.CreateGlowingBeamLine(go,.034f,tint,tint);
            line.useWorldSpace=false;
            line.loop=true;
            line.positionCount=96;
            for(int i=0;i<96;i++)
            {
                float a=i*Mathf.PI/48;
                float r=radius*(petals==0?1:.76f+.24f*Mathf.Cos(a*petals));
                line.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*r);
            }
            return go.transform;
        }

        void OnDestroy() { if(note) Destroy(note.gameObject); }

        void Say(string message)
        {
            note.text=message;
            messageTime=3;
        }

        void Pulse(int index)
        {
            if (!CombatHitVfxController.ReducedImpacts)
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(points[index], index==1 ? Rose : Gold,2.5f,.5f);
        }

        internal void Tick(Transform player,bool playing,float dt)
        {
            if (!note) return;
            bool live=playing && player && Time.timeScale>0 && !JourneyRewards.Visible;
            if(live)
            {
                messageTime-=dt;
                if(remaining>0)
                {
                    remaining-=dt;
                    if(remaining<=0)
                    {
                        retry=true;
                        Say("Trial ended   •   Return to the turquoise seal to retry");
                    }
                    else if(seconds!=Mathf.CeilToInt(remaining))
                    {
                        seconds=Mathf.CeilToInt(remaining);
                        Say($"{data.Sanctuary}   •   Reach 3 lights   •   {touchedCount}/3   •   {seconds}s");
                    }
                }
            }
            for(int i=0;i<6;i++)
            {
                var icon=icons[i];
                if (!icon) continue;
                float d=live?(player.position-points[i]).sqrMagnitude:float.PositiveInfinity;
                bool show=live && (i<2 ? (flags & (1<<i))==0 && d<144 :
                    i==2 ? (flags&8)==0 && remaining<=0 && d<196 :
                    remaining>0 && (touched & (1<<i))==0);
                if(icon.gameObject.activeSelf!=show) icon.gameObject.SetActive(show);
                if(!show) continue;
                var spin=icon.GetChild(0);
                spin.localPosition=Vector3.up*(1.08f+.11f*Mathf.Sin(Time.time*2+i));
                var look=player.position-icon.position;
                look.y=0;
                if(look.sqrMagnitude>.01f) spin.rotation=Quaternion.LookRotation(look)*Quaternion.Euler(0,0,Time.time*30);
                if(i==2 && d>6.25f) retry=false;
                if(d>2.56f || (i==2 && retry)) continue;
                icon.gameObject.SetActive(false);
                Pulse(i);
                if(i<2)
                {
                    if(RelicJournal.Mark(chapter,i)) Say($"{icon.name}   •   +{RelicJournal.Reward} Punya");
                    flags|=1<<i;
                }
                else if(i==2)
                {
                    RelicJournal.Mark(chapter,2);
                    flags|=4;
                    touched=0;
                    remaining=16;
                    seconds=16;
                    Say($"{data.Sanctuary}   •   Reach all 3 lights in 16s");
                }
                else
                {
                    touched|=1<<i;
                    seconds=0;
                    if(touchedCount==3)
                    {
                        remaining=0;
                        flags|=8;
                        if(RelicJournal.Mark(chapter,3)) Say($"Trial complete   •   +{RelicJournal.Reward} Punya");
                    }
                }
            }
            bool visible=live && messageTime>0;
            if(note.gameObject.activeSelf!=visible) note.gameObject.SetActive(visible);
        }

        int touchedCount => ((touched>>3)&1)+((touched>>4)&1)+((touched>>5)&1);
    }
}
