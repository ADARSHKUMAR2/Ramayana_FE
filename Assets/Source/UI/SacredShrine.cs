using Source.Combat;
using Source.Interaction;
using UnityEngine;

namespace Source.UI
{
    public sealed class SacredShrine : Interactable
    {
        private GameObject _lights;
        private Transform _heart;
        private float _nextSpark;
        public bool Spent { get; private set; }

        internal static void Place(Vector3 point, Transform player)
        {
            var model = Resources.Load<GameObject>("Recovery/LotusSanctuary");
            if (!model) return;
            var root = new GameObject("Sacred Shrine", typeof(SphereCollider));
            root.transform.SetPositionAndRotation(point, Quaternion.LookRotation(Vector3.ProjectOnPlane(player.position-point,Vector3.up)));
            var shrine = root.AddComponent<SacredShrine>();
            shrine.ConfigureOptionalInteraction("Pray at the lotus shrine", "Restore all health • One blessing per chapter");
            root.GetComponent<SphereCollider>().radius = .85f;
            var altar = Instantiate(model, root.transform, false);
            var skin = player.GetComponentInChildren<SkinnedMeshRenderer>();
            foreach (var renderer in altar.GetComponentsInChildren<MeshRenderer>())
            {
                if (!skin) continue;
                var slots = renderer.sharedMaterials;
                var block = new MaterialPropertyBlock();
                for (int i = 0; i < slots.Length; i++)
                {
                    string id = slots[i].name;
                    Color color = id.Contains("Gold") ? new Color(1,.64f,.18f) :
                        id.Contains("Jade") ? new Color(.05f,.27f,.22f) : new Color(.99f,.21f,.43f);
                    slots[i] = skin.sharedMaterial;
                    block.SetColor("_BaseColor",color);
                    block.SetColor("_Color",color);
                    renderer.SetPropertyBlock(block,i);
                }
                renderer.sharedMaterials = slots;
            }
            shrine.LightLamps();
        }

        private void LightLamps()
        {
            _lights = new GameObject("Blessing");
            _lights.transform.SetParent(transform,false);
            _heart = new GameObject("Lotus heart").transform;
            _heart.SetParent(_lights.transform,false);
            PranaOrb.CreateJewel(_heart);
            _heart.localScale = Vector3.one * 1.5f;
            var fx = DivineCombatVfxRuntime.Instance;
            for (int i=0; i<6; i++)
            {
                float a = Mathf.PI*i/3;
                var lamp = new GameObject("Diya");
                lamp.transform.SetParent(_lights.transform,false);
                lamp.transform.localPosition = new Vector3(Mathf.Cos(a)*.804f,.48f,Mathf.Sin(a)*.804f);
                var flame = fx.CreateGlowingBeamLine(lamp,.112f,Color.yellow,new Color(1,.24f,.05f,.14f));
                flame.useWorldSpace = false;
                flame.positionCount = 2;
                flame.SetPosition(0, Vector3.zero);
                flame.SetPosition(1, Vector3.up*.22f);
                flame.endWidth = .003f;
            }
        }

        private void Update()
        {
            if (Spent) return;
            _heart.localPosition = Vector3.up*(1.58f+.09f*Mathf.Sin(Time.time*3));
            _heart.Rotate(Vector3.up,Time.deltaTime*90);
            if (Time.time < _nextSpark) return;
            _nextSpark = Time.time + 1.8f;
            var cam = Camera.main;
            if (cam && (cam.transform.position-transform.position).sqrMagnitude < 900)
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(_heart.position,Vector3.up,
                    PlayerCombat.Jade,PlayerCombat.Amber,6,2,.95f);
        }

        public override bool CanInteract(GameObject interactor) =>
            !Spent && interactor && interactor.TryGetComponent<PlayerCombat>(out var player) && player.Wounded;

        protected override void OnInteractionPerformed(GameObject interactor)
        {
            if (!interactor.GetComponent<PlayerCombat>().RestoreLife(float.MaxValue,true)) return;
            Spent = true;
            GetComponent<SphereCollider>().enabled = false;
            _lights.SetActive(false);
            var fx = DivineCombatVfxRuntime.Instance;
            fx.SpawnShockwaveDome(transform.position, PlayerCombat.Amber, 2.8f, .7f);
            fx.SpawnMandalaPulse(transform.position, PlayerCombat.Jade, 4,.85f);
        }
    }
}
