using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // Original 5.08 source-parts/000.part paint419Wreck and
        // source-parts/023.part damage(). Fragment only the actual rendered atlas;
        // never substitute generic debris or consume simulation RNG.
        const int WreckFragmentCount=6;
        static Vector2 WreckBoundary(float angle){
            var v=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            return v*(.5f/Math.Max(Math.Abs(v.X),Math.Abs(v.Y)));
        }
        // Exact intersection of an angular sector with the square source image.
        // Include intermediate square corners, preventing gaps and overlaps.
        static Vector2[] WreckPolygon(int index){
            float a=index*Mathf.Tau/WreckFragmentCount,b=(index+1)*Mathf.Tau/WreckFragmentCount;
            var polygon=new List<Vector2>{Vector2.Zero,WreckBoundary(a)};
            for(int i=0;i<4;i++){
                float corner=Mathf.Pi*.25f+i*Mathf.Pi*.5f;
                if(corner>a+.00001f&&corner<b-.00001f)polygon.Add(WreckBoundary(corner));
            }
            polygon.Add(WreckBoundary(b));return polygon.ToArray();
        }
        static ArrayMesh WreckSector(int index,Vector3 size){
            var polygon=WreckPolygon(index);var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            void Emit(Vector2 p){
                tool.SetUV(p+new Vector2(.5f,.5f));
                tool.AddVertex(new Vector3(-p.X*size.X,0,-p.Y*size.Z));
            }
            for(int i=1;i<polygon.Length-1;i++){Emit(polygon[0]);Emit(polygon[i]);Emit(polygon[i+1]);}
            return tool.Commit();
        }
        void OriginalWreck(EnemyState e){
            if(!originalEnemyVisuals.TryGetValue(e.id,out var visual))return;
            bool boss=e.kind=="boss";
            var root=FXRoot("OriginalWreckFragments");
            root.Position=P(e.x,e.z,.02f);
            var size=visual.body.GetAabb().Size;
            float radius=CombatRules.EnemyRadius(e)/ArtPixelsPerUnit;
            float life=boss?1.1f:.72f;
            var pivot=new Node3D{Name="FragmentPivot",Rotation=visual.pivot.Rotation};root.AddChild(pivot);
            string key=EnemyAtlas(e,Math.Max(0,visual.armor));
            var pieces=new MeshInstance3D[WreckFragmentCount];var shadows=new MeshInstance3D[WreckFragmentCount];
            var glow=FXLight(root,"WreckGroundLight","warm",radius*2.7f,Vector3.Zero,-6);
            for(int i=0;i<WreckFragmentCount;i++){
                var fragment=OriginalPlane(pivot,"Fragment"+i,key,size.X,size.Z,new Vector2(.5f,.5f),.23f,1);
                fragment.Mesh=WreckSector(i,size);SetPoseMaterial(fragment,OriginalTexture(key),visual.pose);pieces[i]=fragment;
                var shadow=GradientMesh(pivot,"FragmentShadow"+i,t=>Disc(t,Vector3.Zero,1,new Color("#070b0d"),20),.005f,-4);
                shadow.Scale=new Vector3(radius*.31f,1,radius*.14f);shadows[i]=shadow;
            }
            // Source spark offsets and fading; deterministic orientation from the
            // visual actor pivot in place of the unavailable original fa angle.
            int sparkCount=boss?10:5;var sparks=new MeshInstance3D[sparkCount];
            for(int i=0;i<sparkCount;i++){
                sparks[i]=GradientMesh(root,"FragmentSpark"+i,t=>Strip(t,Vector3.Zero,Vector3.Right*radius*.35f,1.2f/ArtPixelsPerUnit,new Color("#ffd3a0"),new Color("#ffd3a0")),.28f,2);
            }
            AddNativeFX(root,"wreck",life,3,(p,fade)=>{
                SetFXAlpha(glow,.35f*fade*fade);
                float easing=1-(1-p)*(1-p);
                // Screen-up displacement expressed in the rotated plane coordinates.
                var screenUp=pivot.Transform.Basis.Inverse()*Vector3.Back;
                var screenDown=-screenUp;
                for(int i=0;i<WreckFragmentCount;i++){
                    float mid=(i+.5f)*Mathf.Tau/WreckFragmentCount;
                    var direction=new Vector3(-Mathf.Cos(mid),0,-Mathf.Sin(mid));
                    float d=radius*(.18f+easing*(1.15f+i%3*.22f));
                    float h=Mathf.Sin(p*Mathf.Pi)*radius*(.5f+i%2*.22f);
                    var center=direction*d;
                    pieces[i].Position=center+screenUp*h+Vector3.Up*.23f;
                    pieces[i].Rotation=new Vector3(0,-p*(i%2==1?1.8f:-1.6f),0);
                    SetFXAlpha(pieces[i],Math.Min(1,fade*2.2f));
                    shadows[i].Position=center+screenDown*(3/ArtPixelsPerUnit)+Vector3.Up*.005f;
                    SetFXAlpha(shadows[i],fade*.35f);
                }
                for(int i=0;i<sparkCount;i++){
                    float angle=pivot.Rotation.Y+i*Mathf.Tau/7;
                    var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    sparks[i].Position=dir*radius*(.7f+2.25f*p)+Vector3.Up*.28f;
                    sparks[i].Rotation=new Vector3(0,Mathf.Pi-angle,0);SetFXAlpha(sparks[i],fade*.7f);
                }
            });
            // Original draw() only introduces ordinary wreck smoke during
            // dense effect load; boss smoke is created by OriginalKill.
            if(!boss&&nativeFX.Count>=32&&nativeFX.Count(f=>f.group=="smoke")<6)
                OriginalSmoke(P(e.x,e.z),radius,life,pivot.Rotation.Y);
        }
        async Task VerifyOriginalWreck(){
            // Mathematical area partition of the atlas square: each source
            // pixel belongs to one wedge (shared boundary has zero area).
            float area=0;
            for(int i=0;i<WreckFragmentCount;i++){
                var p=WreckPolygon(i);
                for(int j=1;j<p.Length-1;j++)area+=Math.Abs(p[j].Cross(p[j+1]))*.5f;
                if(p.Any(v=>Math.Abs(v.X)>.50001f||Math.Abs(v.Y)>.50001f))throw new Exception("Wreck UV outside tile");
            }
            if(Math.Abs(area-1)>.0001f)throw new Exception("Wreck square partition "+area);
            var e=R.enemies.FirstOrDefault(q=>originalEnemyVisuals.ContainsKey(q.id));
            if(e==null)throw new Exception("Wreck fixture requires rendered enemy");
            uint rng=R.combatRng;int kills=R.kills;float hp=R.hp,enemyHp=e.hp;
            OriginalWreck(e);
            var fx=nativeFX.Last(n=>n.group=="wreck");
            var pivot=fx.root.GetNode<Node3D>("FragmentPivot");
            var pieces=pivot.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Fragment")&&!n.Name.ToString().StartsWith("FragmentShadow")).ToArray();
            if(pieces.Length!=6||pivot.GetChildren().Count!=12)throw new Exception("Wreck fragment/shadow count");
            var first=pieces[0].Position;
            AdvanceNativeFX(fx.life*.45f);
            if(first.DistanceTo(pieces[0].Position)<.01f||Math.Abs(pieces[0].Rotation.Y)<.01f)throw new Exception("Wreck dispersal");
            await Capture("enemy_wreck_fragments");
            AdvanceNativeFX(fx.life);
            if(nativeFX.Contains(fx))throw new Exception("Wreck lifetime");
            if(R.combatRng!=rng||R.kills!=kills||R.hp!=hp||e.hp!=enemyHp)throw new Exception("Wreck mutated gameplay");
            GD.Print("G1_R_WRECK_FRAGMENTS_OK wedges=6 area=1 shadows=6 lifetime="+fx.life);
        }
    }
}
