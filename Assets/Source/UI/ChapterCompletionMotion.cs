using System.Collections.Generic;
using Source.Audio;
using Source.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    // A one-shot presentation layer. Only non-interactive content is registered here.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ChapterCompletionMotion : MaskableGraphic
    {
        public enum Cue { Silent, Sweep, Reward, Seal1, Seal2, Seal3 }

        struct Reveal
        {
            public RectTransform Target;
            public CanvasGroup Group;
            public Vector2 Rest;
            public float At, Rise, Pop;
            public Cue Sound;
            public AudioClip Clip;
        }

        readonly List<Reveal> cues = new(24);
        AudioSource speaker;
        bool checkAudio;
        float elapsed;
        const float Duration = 1.42f;

        public void Stage(RectTransform target, float at, float rise = 7f, float pop = 0, Cue sound = Cue.Silent)
        {
            var group = target.gameObject.AddComponent<CanvasGroup>();
            cues.Add(new Reveal { Target = target, Group = group, Rest = target.anchoredPosition,
                At = at, Rise = rise, Pop = pop, Sound = sound,
                Clip = sound == Cue.Silent ? null : Resources.Load<AudioClip>("Audio/SFX/SFX_Result" + sound) });
        }

        public void Play()
        {
            raycastTarget = false;
            if (!speaker)
            {
                speaker = gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.spatialBlend = 0;
                speaker.ignoreListenerPause = true;
            }
            // Wait for the first visible frame. Chapter 4 may open its teaser before then.
            checkAudio = true;
            elapsed = CombatHitVfxController.ReducedImpacts ? Duration : 0;
            Draw();
        }

        // Local time keeps the reveal paused behind the premium teaser or upgrades.
        void Update()
        {
            if (elapsed >= Duration && !checkAudio) return;
            bool reduced = CombatHitVfxController.ReducedImpacts;
            elapsed = reduced ? Duration : Mathf.Min(Duration, elapsed + Mathf.Min(Time.unscaledDeltaTime, .08f));
            if (checkAudio) PlayDueSounds(reduced);
            Draw();
        }

        void PlayDueSounds(bool reduced)
        {
            checkAudio = false;
            for (int i = 0; i < cues.Count; i++)
            {
                var cue = cues[i];
                if (!cue.Clip) continue;
                // Align the transient with the visible part of the fade.
                float delay = cue.Sound == Cue.Sweep ? .03f : .09f;
                if (elapsed < cue.At + delay)
                {
                    checkAudio = true;
                    continue;
                }
                var audioManager = GameAudioManager.Instance;
                if (audioManager && audioManager.SoundEnabled && (!reduced || cue.Sound == Cue.Reward))
                    speaker.PlayOneShot(cue.Clip, reduced ? .38f : .65f);

                // Consume muted cues too. Returning from the teaser must not replay rewards.
                cue.Clip = null;
                cues[i] = cue;
            }
        }

        void Draw()
        {
            foreach (var cue in cues)
            {
                float t = Mathf.Clamp01((elapsed - cue.At) / .31f);
                float remaining = (1-t)*(1-t)*(1-t);
                cue.Group.alpha = Mathf.SmoothStep(0,1,Mathf.Min(1,t*1.6f));
                cue.Target.anchoredPosition = cue.Rest - Vector2.up * (cue.Rise * remaining);
                if (cue.Pop > 0)
                {
                    float pulse = t >= 1 ? 0 : Mathf.Sin(t*Mathf.PI) - remaining;
                    cue.Target.localScale = Vector3.one * (1 + cue.Pop*pulse);
                }
            }
            SetVerticesDirty();
        }

        // Draw a gilt divider and travelling highlights in one UI mesh, in the gap below the title.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            Vector2 mid = rect.center;
            float length = rect.width * .48f;
            float h = rect.height * .34f;
            float open = Mathf.SmoothStep(0,1,(elapsed-.12f)/.53f);
            if (open <= 0) return;
            Color gold = RoyalFrame.Gold;
            gold.a = open;
            Diamond(vh,mid, h*open,h*open,gold);
            Diamond(vh,mid,h*.5f*open,h*.5f*open,RoyalFrame.Ivory);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 dir = Vector2.right*side;
                float reach = (length-h*2)*open;
                Vector2 start = mid+dir*h*2;
                Diamond(vh,start+dir*reach*.5f,reach*.5f,1.2f,gold);
                Diamond(vh,start+dir*reach,3*open,3*open,gold);
                if (elapsed >= Duration) continue;
                for (int i=0;i<9;i++)
                {
                    float t = Mathf.Clamp01((elapsed-.18f-i*.056f)/.77f);
                    if (t <= 0 || t >= 1) continue;
                    float shine = Mathf.Sin(t*Mathf.PI);
                    float offset = Mathf.Sin(4.3f*i+side)*h*1.2f*shine;
                    var p = start + dir*(length*(.24f+.08f*i)*t) + Vector2.up*offset;
                    float r = (1.3f+i%3)*shine;
                    Diamond(vh,p,r,r*1.65f,new Color(1,.86f,.5f,shine));
                }
            }
        }

        static void Diamond(VertexHelper vh,Vector2 p,float x,float y,Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(p+Vector2.left*x,tint,Vector2.zero);
            vh.AddVert(p+Vector2.up*y,tint,Vector2.zero);
            vh.AddVert(p+Vector2.right*x,tint,Vector2.zero);
            vh.AddVert(p+Vector2.down*y,tint,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n,n+2,n+3);
        }
    }
}
