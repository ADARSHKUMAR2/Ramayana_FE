using Source.Combat;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Source.UI
{
    internal sealed partial class LankaAstraDisplay
    {
        static readonly Color VioletFire = new(.84f,.11f,1);
        static readonly Color Gale = new(.05f,.82f,1);
        Vector3 boltFrom, boltTo;
        Color boltTint;
        float boltLife;

        public void SkyBolt(Vector3 from,Vector3 to,bool reflected)
        {
            boltFrom=from;
            boltTo=to;
            boltTint=reflected ? Gale : VioletFire;
            boltLife=.33f;
        }

        // Geometry is rebuilt around the current bird and seal positions. The red target
        // stays visible through the charge and the incoming streak reaches it on impact.
        public void Sky(float dt,Vector3 bird,Vector3 seal,Vector3 target,
            float dash,float guard,float claw,float dive,float charge,bool sweep,bool vertical)
        {
            if (dash<=0 && dive<=0 && guard<=0 && claw<=0 && charge<=0 && boltLife<=0)
            {
                renderer.enabled=false;
                return;
            }
            age+=dt;
            scale=1;
            intensity=CombatHitVfxController.ReducedImpacts ? .42f : 1;
            vertices.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            if (dash>0 || dive>0)
            {
                float power=Clamp01(Max(dash,dive)*3);
                for(int j=-3;j<=3;j++)
                {
                    if(j==0) continue;
                    for(int i=0;i<=18;i++)
                    {
                        float u=i/18f;
                        var p=bird+Vector3.right*(j*(.64f+u*.5f))
                            +Vector3.forward*(.35f+u*5)
                            +Up*(1.02f+.2f*Abs(j)+Sin(age*9+u*5+j)*.21f+u*.9f);
                        Edge(p,eye.up*(.095f+.14f*u),u,Tint(dive>0?Gold:Foam,power*(1-u)),i==0);
                    }
                }
            }
            if (guard>0)
            {
                for(int j=0;j<3;j++)
                {
                    float t=Repeat(1-guard+j/3f,1);
                    SkyRing(bird+Vector3.back*(.7f+t*4),1.4f+t*2.4f,Gale,
                        Sin(t*PI)*Clamp01(guard*5),.19f);
                }
            }
            if (claw>0 || dive>0)
            {
                float t=Clamp01(Max(claw*2,dive/.9f));
                for(int j=-1;j<=1;j++)
                    for(int i=0;i<=16;i++)
                    {
                        float u=i/16f;
                        float tilt=(u-.5f)*4;
                        var p=seal+Vector3.right*(tilt*.7f+j*.52f)
                            +Up*(tilt+.48f*Sin(PI*u)+t-.5f)+Vector3.forward*.38f;
                        Edge(p,eye.right*(Sin(PI*u)*.21f),u,Tint(Gold,Clamp01(t*2)),i==0);
                    }
                if (dive>0)
                {
                    SkyRing(seal,1+4*(1-t),Gold,t,.28f);
                    Arc(bird,seal,Gold,t,.14f);
                }
            }
            if (charge>0)
            {
                var hazard = new Color(1,.016f,.004f);
                float width=.10f+.075f*charge;
                if (sweep)
                {
                    var axis=vertical ? Up : Vector3.right;
                    var cross=vertical ? Vector3.right : Up;
                    Edge(target-axis*12,cross*width,0,hazard,true);
                    Edge(target+axis*12,cross*width,1,hazard);
                }
                else
                {
                    // Same world XY plane and radius as the collision test.
                    for(int i=0;i<=64;i++)
                    {
                        var r=new Vector3(Cos(i*PI/32),Sin(i*PI/32),0);
                        Edge(target+r*2.35f,r*width,0,hazard,i==0);
                    }
                }
                SkyRing(seal,1.08f-.65f*charge,VioletFire,.85f,.16f);
                for(int i=0;i<3;i++)
                {
                    float a=age*6+i*PI*2/3;
                    Cloud(seal+(eye.right*Cos(a)+eye.up*Sin(a))*(1.65f-charge),
                        .68f,VioletFire,age+i,Surface.Spray);
                }
                float u=InverseLerp(.6f,1,charge);
                if (u>0)
                {
                    var p=Vector3.Lerp(seal,target,u);
                    Arc(seal,p,VioletFire,u,.15f);
                    Cloud(p,1.35f,VioletFire,age,Surface.Spray);
                    if (sweep)
                    {
                        var axis=vertical?Up:Vector3.right;
                        Arc(p-axis*12*u,p+axis*12*u,VioletFire,u,.17f);
                    }
                }
            }
            if (boltLife>0)
            {
                Arc(boltFrom,boltTo,boltTint,boltLife/.33f,.28f);
                boltLife-=dt;
            }
            Upload();
        }

        void SkyRing(Vector3 p,float radius,Color color,float alpha,float thickness)
        {
            for(int i=0;i<=56;i++)
            {
                float a=i*PI/28;
                var r=eye.right*Cos(a)+eye.up*Sin(a);
                Edge(p+r*(radius+.06f*Sin(7*a+age*9)),r*thickness,0,Tint(color,alpha),i==0);
            }
        }

        void Arc(Vector3 from,Vector3 to,Color tint,float alpha,float width)
        {
            var normal=Vector3.Cross(eye.forward,to-from).normalized;
            if(normal.sqrMagnitude<.01f) normal=eye.right;
            for(int k=0;k<2;k++)
                for(int i=0;i<=28;i++)
                {
                    float u=i/28f;
                    Vector3 p=Vector3.Lerp(from,to,u)+normal*(Sin(PI*u)*(.25f*Sin(i*7.12f+age*29+k*4)
                        +.25f*Cos(i*.54f+age*21+k*3)));
                    Edge(p,normal*width,u,Tint(tint,alpha),i==0);
                }
        }
    }
}
