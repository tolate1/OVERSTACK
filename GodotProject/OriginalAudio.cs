using Godot;
using System;
using System.Linq;
namespace Overstack {
    public partial class ExpeditionGame {
        static readonly string[] AudioChannels={"Master","UI","Combat","Music","Ambience"};
        static readonly string[] AudioNames={"Общая громкость","Интерфейс","Бой","Музыка","Атмосфера"};
        AudioStreamPlayer musicLoop,ambienceLoop;
        bool audioUnlocked,openingHinge;
        double slotLast=-1000;
        string AudioBusName(int i)=>"OVERSTACK_"+AudioChannels[i];
        int AudioLevel(int i)=>i switch{0=>profile.master,1=>profile.ui,2=>profile.combat,3=>profile.music,_=>profile.ambience};
        void SetAudioLevel(int i,int level){
            level=Math.Clamp(level,0,100);
            switch(i){case 0:profile.master=level;break;case 1:profile.ui=level;break;case 2:profile.combat=level;break;case 3:profile.music=level;break;case 4:profile.ambience=level;break;}
        }
        void ApplyAudioMix(){
            if(profile==null)return;
            for(int i=0;i<5;i++){
                int bus=AudioServer.GetBusIndex(AudioBusName(i));
                if(bus<0)continue;
                int level=Math.Clamp(AudioLevel(i),0,100);
                AudioServer.SetBusMute(bus,level==0||i==0&&!profile.sound);
                AudioServer.SetBusVolumeDb(bus,level==0?-80:Mathf.LinearToDb(level/100f));
            }
        }
        AudioStream SoundAsset(string key){
            if(!sounds.TryGetValue(key,out var sound)){
                string path="res://Assets/Audio/overstack-"+key+".wav";
                sound=ResourceLoader.Exists(path)?GD.Load<AudioStream>(path):null;sounds[key]=sound;
            }
            return sound;
        }
        AudioStreamPlayer MakeLoop(string key,int channel){
            var player=new AudioStreamPlayer{Bus=AudioBusName(channel)};
            var stream=SoundAsset(key) as AudioStreamWav;
            if(stream==null)throw new InvalidOperationException("Original loop missing: "+key);
            var loop=(AudioStreamWav)stream.Duplicate();
            loop.LoopMode=AudioStreamWav.LoopModeEnum.Forward;
            loop.LoopBegin=0;loop.LoopEnd=Mathf.RoundToInt((float)loop.GetLength()*loop.MixRate);
            player.Stream=loop;AddChild(player);return player;
        }
        void InitOriginalAudio(){
            for(int i=0;i<5;i++){
                if(AudioServer.GetBusIndex(AudioBusName(i))>=0)continue;
                AudioServer.AddBus();int bus=AudioServer.BusCount-1;AudioServer.SetBusName(bus,AudioBusName(i));
                AudioServer.SetBusSend(bus,i==0?"Master":AudioBusName(0));
            }
            musicLoop=MakeLoop("music-loop",3);ambienceLoop=MakeLoop("ambience-loop",4);
            for(int i=0;i<16;i++){var player=new AudioStreamPlayer{Bus=AudioBusName(1)};AddChild(player);voices.Add(player);}
            ApplyAudioMix();
        }
        void SyncAudioLoops(){
            if(!audioUnlocked||profile==null||!GodotObject.IsInstanceValid(musicLoop))return;
            bool ambience=R!=null&&(screen=="world"||screen=="opening"||screen=="cargo"||screen=="reward"||screen=="supply"||screen=="trade"||screen=="receipt");
            if(profile.sound){
                if(!musicLoop.Playing)musicLoop.Play();
                if(ambience&&!ambienceLoop.Playing)ambienceLoop.Play();
                else if(!ambience&&ambienceLoop.Playing)ambienceLoop.Stop();
            }else{musicLoop.Stop();ambienceLoop.Stop();}
        }
        void UnlockOriginalAudio(){if(smoke||audioUnlocked)return;audioUnlocked=true;SyncAudioLoops();}
        void Cue(string key){
            if(profile==null||!profile.sound||smoke)return;
            var sound=SoundAsset(key);if(sound==null){GD.PushWarning("Missing sound "+key);return;}
            var voice=voices.FirstOrDefault(v=>!v.Playing);
            if(voice==null)return;
            bool fight=key is "pulse-shot" or "rail-shot" or "tesla-arc" or "enemy-break" or "player-hit" or "dash-burst" or "boss-impact";
            voice.Bus=AudioBusName(fight?2:1);voice.Stream=sound;voice.VolumeDb=0;voice.Play();
        }
        internal void CargoCue(string key){
            if(key=="slot"){double now=Time.GetTicksMsec()/1000.0;if(now-slotLast<.075)return;slotLast=now;}
            Cue("cargo-"+key);
        }
        void ToggleOriginalSound(){if(Commit(()=>profile.sound=!profile.sound)){ApplyAudioMix();SyncAudioLoops();}}
        void AudioSettings(float start,bool compact){
            int[] indices=compact?new[]{0,2}:new[]{0,1,2,3,4};
            for(int row=0;row<indices.Length;row++){
                int index=indices[row];float y=start+row*62;
                Text(page,AudioNames[index],22,y,265,24,16);
                var output=Text(page,AudioLevel(index)+"%",350,y,100,24,15,Muted);output.HorizontalAlignment=HorizontalAlignment.Right;
                var slider=new HSlider{Position=new Vector2(22,y+26),Size=new Vector2(436,30),MinValue=0,MaxValue=100,Step=1,Value=AudioLevel(index),FocusMode=Control.FocusModeEnum.None};
                page.AddChild(slider);slider.ValueChanged+=v=>{SetAudioLevel(index,(int)v);ApplyAudioMix();output.Text=(int)v+"%";};
                slider.DragEnded+=changed=>{if(changed&&!Save())message=ProfileStoreGodot.Error;};
            }
        }
        void VerifyOriginalAudio(){
            foreach(var key in new[]{"music-loop","ambience-loop","cargo-latch486","cargo-hinge486","cargo-seat486","cargo-grab","cargo-place","cargo-blocked","cargo-reveal-0","cargo-reveal-1","cargo-reveal-2","cargo-reveal-3","enemy-break","player-hit","dash-burst"})
                if(SoundAsset(key)==null)throw new InvalidOperationException("Original audio asset missing "+key);
            if(AudioServer.GetBusIndex(AudioBusName(4))<0||musicLoop.Stream==null||ambienceLoop.Stream==null)throw new InvalidOperationException("Original audio routing");
            GD.Print("G1_R_AUDIO_ROUTING_OK");
        }
    }
}
