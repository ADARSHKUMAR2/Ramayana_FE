using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;
using TMPro;

namespace Source.Editor
{
    public static class JanasthanaBossBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/Enemies/Janasthana_Boss.prefab";
        private const string Art = "Assets/Art/Characters/Enemies/Rakshasa/";
        private const int Gold = 0, Iron = 1, Ruby = 2;

        // Each profile is a series of elliptical rings, from bottom to top.
        private sealed class Armour
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int>[] indices = { new(), new(), new() };

            public void Profile(int material, Vector3 center, int sides,
                params (float y, float width, float depth, float shift)[] rings)
            {
                int start = vertices.Count;
                for (int j = 0; j < rings.Length; j++)
                {
                    var r = rings[j];
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = i * Mathf.PI * 2 / sides;
                        vertices.Add(center + new Vector3(r.shift + r.width * Mathf.Cos(angle),
                            r.y, r.depth * Mathf.Sin(angle)));
                        if (j == 0) continue;
                        int a = start + (j - 1) * sides + i;
                        int b = start + (j - 1) * sides + (i + 1) % sides;
                        indices[material].AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                    }
                }
            }

            public void Attach(Transform bone, string name, Material[] materials)
            {
                string path = Art + "Meshes/" + name + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh)
                {
                    mesh = new Mesh { name = name };
                    AssetDatabase.CreateAsset(mesh, path);
                }
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.subMeshCount = indices.Length;
                for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(bone, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterials = materials;
            }
        }

        private static Material Metal(string name, Color color, float metallic)
        {
            string path = Art + "Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", .52f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        [MenuItem("Project Ayodhya/Build Janasthana Boss")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab");
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                boss.name = "Janasthana_Boss";
                boss.transform.localScale = Vector3.one * 1.7f;
                var health = new SerializedObject(boss.GetComponent<Health>());
                health.FindProperty("_maximumHealth").floatValue = 405;
                health.ApplyModifiedPropertiesWithoutUndo();
                var ai = new SerializedObject(boss.GetComponent<RakshasaCombatAI>());
                ai.FindProperty("_requiredObjectiveId").intValue = (int)QuestObjectiveId.DefendPanchavatiHermitage;
                ai.FindProperty("_attackRange").floatValue = 3.1f;
                ai.FindProperty("_hitReach").floatValue = 3.9f;
                ai.FindProperty("_aggroRadius").floatValue = 26f;
                ai.ApplyModifiedPropertiesWithoutUndo();
                var bar = boss.transform.Find("OverheadHealthBar");
                bar.localScale *= .75f;
                bar.localPosition = Vector3.up * 2.64f;
                var title = bar.Find("Title").GetComponent<TMP_Text>();
                title.text = "RAKSHASA LORD";
                title.fontSize = 11;
                title.color = new Color(1f,.75f,.25f);
                var materials = new[] { Metal("Lord_Gold",new Color(.95f,.58f,.16f),.68f),
                    Metal("Lord_BlackSteel",new Color(.16f,.12f,.19f),.55f),
                    Metal("Lord_Ruby",new Color(.84f,.035f,.07f),.26f) };
                var chest = boss.transform.Find("Hips/Spine/Chest/UpperChest");
                var crown = new Armour();
                crown.Profile(Iron, Vector3.zero, 24, (.125f,.12f,.134f,0),(.19f,.14f,.15f,0),
                    (.255f,.113f,.128f,0),(.31f,.082f,.09f,0),(.35f,0,0,0));
                for (int i=0;i<4;i++)
                {
                    float y=.132f+i*.05f, r=.137f-.014f*i;
                    crown.Profile(Gold,Vector3.zero,24,(y,r,.014f+r,0),(y+.012f,r+.008f,r+.022f,0),
                        (y+.024f,r-.006f,r+.008f,0));
                }
                for (int i=-2;i<=2;i++)
                {
                    float h=.42f-.058f*Mathf.Abs(i);
                    var pos=new Vector3(i*.058f,0,.145f-.014f*i*i);
                    crown.Profile(Gold,pos,8,(.15f,.026f,.021f,0),(.207f,.038f,.03f,0),
                        (h-.06f,.017f,.015f,.012f*i),(h,0,0,.022f*i));
                    crown.Profile(Ruby,pos+Vector3.forward*.029f,6,(.168f,0,0,0),(.21f,.021f,.014f,0),(.255f,0,0,0));
                }
                crown.Attach(chest.Find("Neck/Head"),"Lord_Crown",materials);
                var mantle = new Armour();
                foreach(int side in new[]{-1,1})
                {
                    for(int j=0;j<3;j++)
                    {
                        var pos=new Vector3(side*(.29f-.021f*j),.008f+.047f*j,0);
                        float r=.173f-.016f*j;
                        mantle.Profile(Iron,pos,16,(-.04f,0,0,0),(-.039f,r,r,0),(.029f,r*.85f,r*.86f,0),(.09f,0,0,0));
                        mantle.Profile(Gold,pos,16,(-.04f,r,r,0),(-.024f,r+.007f,r+.007f,0),(-.01f,r*.96f,r*.96f,0));
                    }
                    for(int j=-1;j<=1;j++)
                    {
                        var pos=new Vector3(side*.32f,.086f,j*.088f);
                        mantle.Profile(Gold,pos,10,(0,.042f,.04f,0),(.059f,.034f,.031f,side*.054f),
                            (.14f,.018f,.016f,side*.102f),(.24f-.042f*Mathf.Abs(j),0,0,side*.127f));
                    }
                }
                mantle.Profile(Gold,new Vector3(0,0,.195f),8,(-.164f,0,0,0),(-.07f,.089f,.035f,0),(.03f,0,0,0));
                mantle.Profile(Ruby,new Vector3(0,0,.22f),8,(-.138f,0,0,0),(-.07f,.056f,.031f,0),(.005f,0,0,0));
                mantle.Attach(chest,"Lord_Mantle",materials);
                PrefabUtility.SaveAsPrefabAsset(boss, PrefabPath);
            }
            finally { Object.DestroyImmediate(boss); }
        }
    }
}
