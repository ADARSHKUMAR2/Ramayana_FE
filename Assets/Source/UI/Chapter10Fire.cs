using Source.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Source.UI
{
    public sealed partial class Chapter10Ashoka
    {
        public Transform tailTip;
        public AudioSource crackle;
        readonly ParticleSystem[] plumes = new ParticleSystem[3];
        readonly Material[] fireMaterials = new Material[3];
        bool tailLit;
        float nextTail, nextRoof;
        uint fireSeed = 46117;

        // Keep the fire independent of the random stream used by gameplay.
        float Noise()
        {
            fireSeed = unchecked(fireSeed * 1664525u + 1013904223u);
            return (fireSeed >> 8) / 16777216f;
        }

        void PrepareFire()
        {
            var shader = Resources.Load<Shader>("VFX/LankaFire");
            string[] names = {"Fire • tongues","Fire • smoke","Fire • embers"};
            for(int i=0;i<plumes.Length;i++)
            {
                var go=new GameObject(names[i]);
                go.SetActive(false);
                go.transform.SetParent(transform,false);
                var ps=plumes[i]=go.AddComponent<ParticleSystem>();
                var main=ps.main;
                main.playOnAwake=false;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                main.maxParticles=i==1?120:320;
                var emission=ps.emission;
                emission.enabled=false;
                var shape=ps.shape;
                shape.enabled=false;
                var size=ps.sizeOverLifetime;
                size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,i==1?AnimationCurve.Linear(0,.36f,1,1):
                    AnimationCurve.EaseInOut(0,1,1,.08f));
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.83f,.48f),new GradientAlphaKey(0,1)});
                var fade=ps.colorOverLifetime;
                fade.enabled=true;
                fade.color=gradient;
                var renderer=ps.GetComponent<ParticleSystemRenderer>();
                var mat=fireMaterials[i]=new Material(shader);
                mat.SetFloat("_Layer",i);
                renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.sortingOrder=i==1?0:i+1;
                if(i==2)
                {
                    renderer.renderMode=ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale=.045f;
                    renderer.lengthScale=1.2f;
                }
                go.SetActive(true);
                ps.Play();
            }
        }

        void Puff(int layer, Vector3 p, Vector3 velocity, float size, float life, float opacity)
        {
            var particle=new ParticleSystem.EmitParams
            {
                position=p,velocity=velocity,startLifetime=life,startSize=size,
                startColor=new Color(1,Noise(),1,opacity)
            };
            plumes[layer].Emit(particle,1);
        }

        void LateUpdate()
        {
            if(stage!=Stage.Dahan || !plumes[0] || Time.deltaTime<=0) return;
            if(tailLit && Time.time>=nextTail)
            {
                nextTail=Time.time+.024f;
                var tip=tailTip.position;
                Puff(0,tip+Up*.19f,Up*(.9f+Noise()),.63f+Noise()*.35f,.36f,.9f);
                Puff(2,tip,new Vector3(Noise()-.5f,1+Noise()*2,Noise()-.5f),.058f,.5f,1);
            }
            if(!cityBurning || Time.time<nextRoof) return;
            nextRoof=Time.time+.085f;
            for(int i=0;i<roofs.Length;i++)
            {
                if(!activated[i] || !Military(i)) continue;
                var roof=roofs[i].position;
                for(int j=0;j<4;j++)
                {
                    var p=roof+new Vector3((Noise()-.5f)*8,1.2f,2.4f+Noise()*2);
                    Puff(0,p,new Vector3(.4f,2+Noise()*3,0),3.1f+Noise()*3,.95f,.91f);
                    Puff(2,p,new Vector3(Noise()*3,5+Noise()*5,Noise()-.5f),.13f,1.23f,1);
                }
                Puff(1,roof+new Vector3(Noise()*5-2,3,3),new Vector3(2,4+Noise()*2,.8f),7+Noise()*4,2,.36f);
            }
        }

        void IgniteTail()
        {
            tailLit=true;
            crackle.Play();
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(Body.position+Up*.09f,new Color(1,.79f,.23f),1.65f,.9f);
        }

        void Quench()
        {
            tailLit=false;
            cityBurning=false;
            crackle.Stop();
            foreach(var ps in plumes) if(ps) ps.Clear();
        }

        void OnDisable() { if(crackle) Quench(); }

        void OnDestroy()
        {
            if(mobileInteractGo!=null) Destroy(mobileInteractGo);
            foreach(var mat in fireMaterials) if(mat) Destroy(mat);
        }
    }
}
