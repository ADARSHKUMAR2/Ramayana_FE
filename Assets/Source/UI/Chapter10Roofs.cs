using Astra = Source.UI.LankaAstraDisplay.Astra;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Source.Combat;

namespace Source.UI
{
    public sealed partial class Chapter10Ashoka
    {
        [Header("Military district • south to north")]
        public Transform[] roofs, roofMarks;
        public TMP_Text[] chart;
        public GameObject[] streams;
        [Min(12)] public float protectionSeconds=26;
        readonly bool[] activated=new bool[9];
        static readonly string[] names={"Oil stores","Garden sluice","Signal tower",
            "Sea gate","Barracks yard","West watch","Chariot stores","House sluice","Arrow stores"};
        static readonly string[] symbols={"OIL","WATER","TOWER","SEA","YARD","WATCH","CARTS","WATER","ARROWS"};
        int roof, destination, fires, channels, guardRoof, guardGoal;
        float leap, chaseWait, guardLeap, danger, wind, graceOnRoof;
        Vector3 launchPoint, guardFrom;
        bool cityBurning;
        Transform Pursuer=>guards[0];
        static bool Military(int i)=>i==0 || i==2 || i==5 || i==6 || i==8;
        bool ReadyToLeave=>fires==5 && channels==2;

        void ResetDistrict()
        {
            roof=destination=4;
            guardRoof=guardGoal=3;
            fires=channels=0;
            danger=leap=guardLeap=0;
            chaseWait=4;
            wind=protectionSeconds;
            graceOnRoof=.35f;
            Quench();
            IgniteTail();
            cityBurning=true;
            for(int i=0;i<9;i++)
            {
                activated[i]=false;
                roofMarks[i].gameObject.SetActive(i!=4 && i!=3);
                chart[i].transform.parent.gameObject.SetActive(true);
            }
            foreach(var stream in streams)stream.SetActive(false);
            homeShield.gameObject.SetActive(false);
            groveShield.gameObject.SetActive(false);
            Body.position=roofs[roof].position;
            animator.SetBool("IsGrounded",true);
            animator.SetFloat("MoveSpeed",0);
            Pursuer.gameObject.SetActive(true);
            Pursuer.position=roofs[guardRoof].position;
            Face(Pursuer,Body.position);
            cameraPoint=Body.position;
            notice=0;
            DrawChart();
        }

        void DrawChart()
        {
            for(int i=0;i<9;i++)
            {
                var text=chart[i];
                text.color=activated[i]?new Color(.53f,.9f,.6f):Military(i)?new Color(1,.52f,.2f):
                    i==3||i==4?Color.white:Color.cyan;
                text.text=activated[i]?(Military(i)?"LIT":"SAFE"):symbols[i];
                text.transform.parent.GetComponent<UnityEngine.UI.Image>().color=
                    i==roof?new Color(.5f,.28f,.08f,.98f):i==guardRoof?new Color(.56f,.05f,.04f,.93f):
                    new Color(.04f,.035f,.08f,.91f);
            }
        }

        void UseRoof()
        {
            if(activated[roof] || roof==3 || roof==4)return;
            activated[roof]=true;
            roofMarks[roof].gameObject.SetActive(false);
            hero.TriggerAttack();
            if(Military(roof))
            {
                ++fires;
                BattleSpectacle.Strike(lens,roofs[roof].position+Vector3.forward*3,Astra.Agneya);
                DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(roofs[roof].position+Vector3.forward*3,3);
                sound.PlayOneShot(alarm,.32f);
                Say(fires==2&&channels<2?"The wind has turned! Open the blue sluices before the embers cross the walls.":
                    names[roof]+" disabled. Keep moving!",2);
            }
            else
            {
                ++channels;
                BattleSpectacle.Strike(lens,roofs[roof].position,Astra.Varuna);
                bool garden=roof==1;
                streams[garden?0:1].SetActive(true);
                (garden?groveShield:homeShield).gameObject.SetActive(true);
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(roofs[roof].position+Up*.15f,Color.cyan,4);
                sound.PlayOneShot(bell);
                Say(garden?"Water shields Ashoka Vatika.":"Vibhishana's home is protected.",2);
            }
            if(ReadyToLeave)roofMarks[3].gameObject.SetActive(true);
            DrawChart();
        }

        static int Step(int from,int dx,int dz)
        {
            int x=Mathf.Clamp(from%3+dx,0,2),z=Mathf.Clamp(from/3+dz,0,2);
            return x+z*3;
        }

        int ChooseLanding(Vector2 direction)
        {
            if(dahanTap && origin.x>=.015f && origin.x<.255f && origin.y>=.56f && origin.y<.89f)
            {
                int x=(int)((origin.x-.015f)/.08f),z=(int)((origin.y-.56f)/.11f);
                return Step(roof,System.Math.Sign(x-roof%3),System.Math.Sign(z-roof/3));
            }
            return Step(roof,Mathf.RoundToInt(direction.x),Mathf.RoundToInt(direction.y));
        }

        void Traverse(float dt, Vector2 move, bool jump, bool interact)
        {
            graceOnRoof-=dt;
            if(leap>0)
            {
                leap=Mathf.Max(0,leap-dt);
                float u=1-leap/.86f;
                Body.position=Vector3.Lerp(launchPoint,roofs[destination].position,u)+Up*(30*u*(1-u));
                if(leap<=0)
                {
                    roof=destination;
                    animator.SetBool("IsGrounded",true);
                    graceOnRoof=.18f;
                    DrawChart();
                }
                return;
            }
            if(interact)UseRoof();
            var dir=new Vector3(move.x,0,move.y);
            var center=roofs[roof].position;
            var delta=Vector3.ClampMagnitude(Body.position-center+dir*(dt*9),4.1f);
            Body.position=center+delta;
            Face(Body,Body.position+dir);
            animator.SetFloat("MoveSpeed",move.magnitude);
            var target=ChooseLanding(move);
            bool chartTap=dahanTap && origin.x>=.015f && origin.x<.255f && origin.y>=.56f && origin.y<.89f;
            if(target==roof || graceOnRoof>0 || !(chartTap || jump ||
                (delta.magnitude>3.9f && Vector3.Dot(delta.normalized,dir)>.7f)))return;
            destination=target;
            launchPoint=Body.position;
            leap=.86f;
            animator.SetBool("IsGrounded",false);
            animator.SetTrigger("Jump");
            Face(Body,roofs[target].position);
        }

        void Chase(float dt)
        {
            chaseWait-=dt;
            if(guardLeap>0)
            {
                guardLeap=Mathf.Max(0,guardLeap-dt);
                float u=1-guardLeap/1.16f;
                Pursuer.position=Vector3.Lerp(guardFrom,roofs[guardGoal].position,u)+Up*(22*u*(1-u));
                if(guardLeap<=0)
                {
                    guardRoof=guardGoal;
                    chaseWait=.85f;
                    DrawChart();
                }
            }
            else if(guardRoof!=roof && chaseWait<=0)
            {
                guardGoal=Step(guardRoof,System.Math.Sign(roof%3-guardRoof%3),System.Math.Sign(roof/3-guardRoof/3));
                guardFrom=Pursuer.position;
                Face(Pursuer,roofs[guardGoal].position);
                guardLeap=1.16f;
            }
            bool close=guardLeap<=0 && leap<=0 && roof==guardRoof;
            if(close)
            {
                Face(Pursuer,Body.position);
                if(Range(Pursuer.position,Body.position)>1)
                    Pursuer.position=Vector3.MoveTowards(Pursuer.position,Body.position,dt*5);
            }
            danger=Mathf.MoveTowards(danger,close?1:0,dt*(close?.38f:.8f));
        }

        IEnumerator RooftopRun()
        {
            controls.text = Touchscreen.current != null
                ? "DRAG   Run       TAP MAP   Leap       TAP RIGHT   Use roof"
                : "WASD / DRAG   Run and leap at edges       TAP MAP   Leap       E / TAP RIGHT   Use roof";
            ResetDistrict();
            while(true)
            {
                yield return null;
                float dt=Time.deltaTime;
                if(dt<=0)continue;
                bool jump=Keyboard.current?.spaceKey.wasPressedThisFrame==true;
                Traverse(dt,dahanMove,jump,dahanUse);
                Chase(dt);
                if(fires>=2 && channels<2)wind-=dt;
                cameraPoint=Vector3.Lerp(cameraPoint,Body.position,1-Mathf.Exp(-7*dt));
                Shot(cameraPoint+new Vector3(0,16,-15),cameraPoint+Up*1.3f,59);
                if(ReadyToLeave && roof==3 && leap<=0)break;
                if(danger>=1 || wind<=0)
                {
                    caption.text=wind<=0?"The sparks are crossing the walls. Open the blue sluices earlier.":
                        "The watch caught up. Leap to another roof before they surround you.";
                    Source.Quests.ChapterMastery.Observe(10, Source.Quests.ChapterMastery.Second);
                    controls.text="E   /   TAP   Retry the rooftop run";
                    do {yield return null;}while(!dahanUse && !dahanTap);
                    ResetDistrict();
                    controls.text = Touchscreen.current != null
                ? "DRAG   Run       TAP MAP   Leap       TAP RIGHT   Use roof"
                : "WASD / DRAG   Run and leap at edges       TAP MAP   Leap       E / TAP RIGHT   Use roof";
                    continue;
                }
                if(fires>=2 && channels<2)
                    header.SetText("LANKA DAHAN     •     {0}/5 LIT     •     PROTECT BOTH SITES     {1:1}s",(float)fires,wind);
                else header.SetText("LANKA DAHAN     •     {0}/5 LIT     •     {1}/2 PROTECTED",(float)fires,channels);
                if(danger>.05f)caption.SetText("<color=#FF906F>WATCH CLOSING IN   {0}%</color>     Leap away!",danger*100);
                else if(ReadyToLeave)caption.text="Both sanctuaries are safe. Escape through the SEA gate on the west roof.";
                else if(notice<=0 && leap<=0)
                    caption.text=activated[roof] || roof==4 || roof==3 ?
                        "Orange roofs are military targets. Open both blue sluices to stop the sparks." :
                        Military(roof) ? "E   /   TAP RIGHT     Ignite the marked military roof" :
                        roof==1?"E   /   TAP RIGHT     Shield Ashoka Vatika":"E   /   TAP RIGHT     Shield Vibhishana's home";
            }
            animator.SetFloat("MoveSpeed",0);
            Pursuer.gameObject.SetActive(false);
            foreach(var text in chart)text.transform.parent.gameObject.SetActive(false);
            roofMarks[3].gameObject.SetActive(false);
        }
    }
}
