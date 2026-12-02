using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Overstack {
    public partial class ExpeditionGame {
        // Source evolvedHull() is executed offline on the sealed 5.08 renderer.
        // Tile 0 is the original base resampled by that same Canvas; tiles
        // 1..26 are its individual alpha layers; tile 27 is an independent
        // direct-render golden reference. Runtime needs no browser or JS.
        static readonly string[] EvolutionIds={"edge","shell","stride","spark","reflect","focus","damper","outpost","rocket","lance"};
        static readonly string[] EvolutionHulls={"scout","tank","striker","vector","frontier"};
        const int EvolutionTile=272,EvolutionPitch=274,EvolutionColumns=7;
        static int EvolutionTier(int n)=>n>=6?3:n>=3?2:n>=1?1:0;
        sealed class EvolvedTexture {
            public ImageTexture texture;
            public Image pixels;
        }
        readonly Dictionary<string,EvolvedTexture> evolvedTextures=new();
        readonly Queue<string> evolutionOrder=new();
        string hullEvolutionKey;
        void ResetHullEvolution(){hullEvolutionKey=null;}
        Image LoadEvolutionAtlas(string hull){
            string key="combat_atlas/evolution_"+hull;
            var texture=OriginalTexture(key);
            var image=texture.GetImage();
            // The dummy rendering server can omit GPU readback; use original
            // PNG when available in the authoring/smoke project.
            if(image==null||image.IsEmpty())image=Image.LoadFromFile("res://Assets/OriginalArt/"+key+".png");
            if(image==null||image.IsEmpty())throw new InvalidOperationException("Evolution atlas missing "+hull);
            if(image.IsCompressed()&&image.Decompress()!=Error.Ok)throw new InvalidOperationException("Evolution atlas decompress "+hull);
            image.Convert(Image.Format.Rgba8);
            if(image.GetWidth()!=1918||image.GetHeight()!=1096)throw new InvalidOperationException("Evolution atlas dimensions "+hull);
            return image;
        }
        static Image EvolutionRegion(Image atlas,int index)=>atlas.GetRegion(new Rect2I(
            index%EvolutionColumns*EvolutionPitch+1,index/EvolutionColumns*EvolutionPitch+1,EvolutionTile,EvolutionTile));
        // Explicit straight-alpha source-over with integer rounding. Source
        // Canvas stores premultiplied color internally; compare in that space.
        static void CompositeEvolution(byte[] dst,byte[] src){
            for(int p=0;p<dst.Length;p+=4){
                int sa=src[p+3];if(sa==0)continue;
                int da=dst[p+3];if(sa==255||da==0){for(int k=0;k<4;k++)dst[p+k]=src[p+k];continue;}
                int den=sa*255+da*(255-sa);
                for(int k=0;k<3;k++)dst[p+k]=(byte)((src[p+k]*sa*255+dst[p+k]*da*(255-sa)+den/2)/den);
                dst[p+3]=(byte)((den+127)/255);
            }
        }
        EvolvedTexture ComposeHull(string hull,int[] tiers,string key){
            if(evolvedTextures.TryGetValue(key,out var result))return result;
            var atlas=LoadEvolutionAtlas(hull);var data=EvolutionRegion(atlas,0).GetData();
            for(int j=0;j<tiers.Length;j++){
                if(tiers[j]==0)continue;
                int index=j<8?1+j*3+tiers[j]-1:25+j-8;
                CompositeEvolution(data,EvolutionRegion(atlas,index).GetData());
            }
            var image=Image.CreateFromData(EvolutionTile,EvolutionTile,false,Image.Format.Rgba8,data);
            result=new EvolvedTexture{pixels=image,texture=ImageTexture.CreateFromImage(image)};
            if(evolvedTextures.Count>=48)evolvedTextures.Remove(evolutionOrder.Dequeue());
            evolvedTextures.Add(key,result);evolutionOrder.Enqueue(key);
            return result;
        }
        int[] CurrentEvolutionTiers()=>EvolutionIds.Select((id,i)=>i<8?EvolutionTier(R.Stacks(id)):R.Stacks(id)>0?1:0).ToArray();
        void SyncHullEvolution(){
            if(!GodotObject.IsInstanceValid(originalHull)||R==null)return;
            var tiers=CurrentEvolutionTiers();string key=R.hull+":"+string.Join("",tiers);
            if(key==hullEvolutionKey)return;
            var material=(StandardMaterial3D)originalHull.MaterialOverride;
            material.AlbedoTexture=tiers.Any(t=>t>0)?ComposeHull(R.hull,tiers,key).texture:OriginalTexture("actor_"+R.hull);
            hullEvolutionKey=key;
        }
        static void VerifyEvolutionPixels(Image actual,Image expected,string hull){
            var a=actual.GetData();var b=expected.GetData();
            if(a.Length!=b.Length)throw new Exception("Evolution dimensions");
            double sum=0,peak=0;
            for(int p=0;p<a.Length;p+=4)for(int k=0;k<4;k++){
                double v=k==3?Math.Abs(a[p+3]-b[p+3]):Math.Abs(a[p+k]*a[p+3]/255.0-b[p+k]*b[p+3]/255.0);
                sum+=v;peak=Math.Max(peak,v);
            }
            if(peak>16||sum/a.Length>.30)throw new Exception("Evolution source pixel mismatch "+hull+" peak "+peak+" mean "+sum/a.Length);
            GD.Print("G1_R_EVOLUTION_PIXEL_DIFF "+hull+" peak="+peak+" mean="+sum/a.Length);
        }
        async Task VerifyHullEvolution(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                if(!new[]{0,1,2,3,5,6,7}.Select(EvolutionTier).SequenceEqual(new[]{0,1,1,2,2,3,3}))throw new Exception("Evolution tier thresholds");
                foreach(string hull in EvolutionHulls){
                    R.hull=hull;R.artifacts.Clear();R.invulnerability=0;Rebuild();
                    var material=(StandardMaterial3D)originalHull.MaterialOverride;
                    var original=OriginalTexture("actor_"+hull);
                    if(material.AlbedoTexture!=original)throw new Exception("Empty evolution");
                    for(int tier=1;tier<=3;tier++){
                        R.artifacts.Clear();
                        foreach(string id in EvolutionIds)R.artifacts.Add(new ArtifactStack{id=id,count=tier==1?1:tier==2?3:6});
                        SyncArt(0);
                        var old=material.AlbedoTexture;
                        if(old==null||old==original||old.GetWidth()!=272||old.GetHeight()!=272)throw new Exception("Evolution texture "+hull+"/"+tier);
                        SyncArt(0);if(material.AlbedoTexture!=old)throw new Exception("Evolution rebuilt unchanged");
                        if(tier==3){
                            VerifyEvolutionPixels(evolvedTextures[hullEvolutionKey].pixels,EvolutionRegion(LoadEvolutionAtlas(hull),27),hull);
                            await Capture("evolution_"+hull+"_tier3");
                        }
                    }
                    R.invulnerability=.2f;SyncArt(0);
                    if(Math.Abs(material.AlbedoColor.A-.78f)>.001f)throw new Exception("Evolution invulnerability");
                    R.artifacts.Clear();SyncArt(0);if(material.AlbedoTexture!=original)throw new Exception("Evolution removal");
                }
                GD.Print("G1_R_HULL_EVOLUTION_OK hulls=5 tiers=3 modules=10 source_composited=true");
            }finally{profile=snapshot;Rebuild();}
        }
    }
}
