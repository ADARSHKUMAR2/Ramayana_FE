using Source.Audio;
using Source.Combat;
using UnityEngine;
using Astra = Source.UI.LankaAstraDisplay.Astra;

namespace Source.UI
{
    // One reusable burst layer and at most one elemental mesh per battle camera.
    // Hit sparks can overlap. Area attacks only summon one wave, regardless of victim count.
    [DisallowMultipleComponent]
    internal sealed class BattleSpectacle : MonoBehaviour
    {
        LankaAstraDisplay display;
        LankaDuelParticles sparks;
        Camera lens;
        float nextWave, lastHit;
        int combo, lastFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            Health.OnDamageReceived -= OnDamage;
            Health.OnDamageReceived += OnDamage;
        }

        static void OnDamage(Health target, float damage)
        {
            if (!target || damage <= 0 || Time.timeScale <= 0) return;
            if (target.CompareTag("Player"))
            {
                Spark(Camera.main,target.transform.position+Vector3.up,LankaDuelParticles.Fire,.53f);
                return;
            }
            var strike = target.IncomingStrike;
            if (strike == StrikeKind.None || target.GetComponent<IRecoveryEnemy>() == null) return;
            var element = strike switch
            {
                StrikeKind.Empowered => Astra.Garuda,
                StrikeKind.Solar => Astra.Agneya,
                StrikeKind.Counter => Astra.Varuna,
                StrikeKind.Storm => Astra.Vayavya,
                StrikeKind.Scripted => Astra.Garuda,
                StrikeKind.Divine => DivineAstras.Equipped switch
                {
                    DivineAstra.Agni => Astra.Agneya,
                    DivineAstra.Varuna => Astra.Varuna,
                    DivineAstra.Indra => Astra.Vayavya,
                    _ => Astra.Garuda
                },
                _ => Astra.None
            };
            Strike(Camera.main,target.transform.position,element,target.CurrentHealth<=0);
        }

        static BattleSpectacle For(Camera camera)
        {
            if (!camera.TryGetComponent<BattleSpectacle>(out var layer))
            {
                layer = camera.gameObject.AddComponent<BattleSpectacle>();
                layer.lens = camera;
                layer.sparks = new LankaDuelParticles(layer.transform,camera);
            }
            return layer;
        }

        public static void Spark(Camera camera,Vector3 point,Color color,float strength=.7f)
        {
            if (!camera || !camera.isActiveAndEnabled) return;
            For(camera).sparks.Impact(point,color,CombatHitVfxController.ReducedImpacts ? strength*.45f : strength);
        }

        public static void Strike(Camera camera,Vector3 feet,Astra element=Astra.None,bool lethal=false,float height=1.15f)
        {
            if (!camera || !camera.isActiveAndEnabled) return;
            var layer = For(camera);
            Spark(camera,feet+Vector3.up*height,element switch
            {
                Astra.Varuna => new Color(.05f,.66f,1),
                Astra.Vayavya => new Color(.62f,.9f,1),
                Astra.Agneya => new Color(1,.23f,.025f),
                _ => LankaDuelParticles.Gold
            },lethal ? 1 : .68f);
            if (layer.lastFrame==Time.frameCount) return;
            layer.lastFrame = Time.frameCount;
            GameAudioManager.Instance?.PlayEffect(CombatSfx.HitSpark, lethal ? .52f : .36f);
            if (Time.time-layer.lastHit>3) layer.combo=0;
            layer.lastHit=Time.time;
            layer.combo++;
            if (element==Astra.None)
            {
                if (!lethal && layer.combo%3!=0) return;
                element = lethal ? Astra.Garuda : Astra.Vayavya;
            }
            layer.Wave(feet,element,lethal ? .69f : .5f);
        }

        void Wave(Vector3 feet,Astra element,float size)
        {
            if (Time.time<nextWave) return;
            nextWave=Time.time+1.15f;
            display ??= new LankaAstraDisplay(lens);
            display.Begin(element,feet-lens.transform.position,size);
            display.Land(feet);
        }

        bool wasVisible;

        void LateUpdate()
        {
            if (!lens || !lens.enabled)
            {
                if (wasVisible) ResetEffects();
                wasVisible=false;
                return;
            }
            wasVisible=true;
            display?.Tick(Vector3.zero,Time.deltaTime);
        }

        void ResetEffects()
        {
            display?.Clear();
            sparks?.Clear();
            combo=0;
            nextWave=0;
        }

        void OnDisable() => ResetEffects();
        void OnDestroy()
        {
            sparks?.Dispose();
            display?.Dispose();
        }
    }
}
