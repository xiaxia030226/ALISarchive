using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        static Color Fade(Color c,float alpha){c.a*=Clamp01(alpha);return c;}
        void HealthBar(float x,float y,float width,float height,int life,float loss,int max,Color tint){
            Fill(x,y,width*Min(1,(life+loss)/max),height,Snow);
            Fill(x,y,width*life/max,height,tint);
        }

        void CombatHud(float bottom,float mid){
            int max=chapter?State.MaxHealth:100;
            bool low=hp<=max*.28f;
            if(low&&!finished){
                for(int i=0;i<10;i++){
                    Color tint=Fade(Red,(.34f+.1f*Sin(clock*6))*(1-i*.1f));
                    Fill(0,i*5,uiWidth,5,tint);Fill(0,uiHeight-(i+1)*5,uiWidth,5,tint);
                    Fill(i*5,0,5,uiHeight,tint);Fill(uiWidth-(i+1)*5,0,5,uiHeight,tint);
                }
            }
            foreach(var label in labels){
                if(label.age<0)continue;
                var p=Pixel(label.point);
                float y=p.y-55-label.age*97;
                float alpha=(.68f-label.age)*5;
                int size=label.size+RoundToInt(6*Max(0,1-label.age*9));
                Text(label.text,p.x-79,y+2,160,40,size+1,Fade(Navy,alpha));
                Text(label.text,p.x-80,y,160,40,size,Fade(label.color,alpha));
            }
            if(combo>=2){
                float a=comboTime*2;
                Fill(uiWidth-187,94,161,45,Fade(Navy,a));
                Text(combo+"   连续击破",uiWidth-187,93,161,44,20,Fade(Amber,a));
                Fill(uiWidth-187,136,161*comboTime/3.2f,3,Fade(Amber,a));
            }

            float y0=bottom-25;
            Panel(26,y0,291,79,low?Red:Aqua);
            Text("爱丽丝",39,y0+1,82,35,19,Snow);
            Text("HP   "+hp+" / "+max,142,y0+1,165,35,18,low?Red:Snow);
            Fill(40,y0+38,263,8,new Color(.18f,.33f,.5f));
            HealthBar(40,y0+38,263,8,hp,playerLoss,max,low?Red:Aqua);
            for(int i=0;i<3;i++){
                Fill(40+i*89,y0+58,85,9,new Color(.18f,.33f,.5f));
                Fill(40+i*89,y0+58,85*Clamp01(power*.03f-i),9,power==100?Amber:Aqua);
            }
            Skill(uiWidth-426,y0,0,"空格",chapter&&State.dash?"电磁冲刺":"翻滚",dash,DashLimit);
            Skill(uiWidth-291,y0,1,"E",CanPulse?"脉冲":"未解锁",pulse,pulseCooldown);
            Skill(uiWidth-156,y0,2,"Q","光之剑",100-power,100);
            if(help){
                float x=mid-369;
                Fill(x,bottom+7,632,43,Navy);
                string keys=chapter?"F 互动    M 地图    Tab 芯片    Esc 暂停":"空格 翻滚    E 脉冲    Q 必杀    H 隐藏";
                Text("WASD 移动    左键 射击    "+(CanCharge?"右键 蓄力":"滚轮 缩放")+"    "+keys,x,bottom+7,632,43,16,Snow);
            }
            if(paused||finished)return;
            if(evadeFlash>0){
                float a=evadeFlash*4;
                Fill(mid-116,uiHeight*.72f,232,39,Fade(Navy,a));
                Text("极限闪避" + (power<100?"    +20":""),mid-116,uiHeight*.72f,232,39,21,Fade(Aqua,a));
            }
            if(arrival>0&&rewardTime<=0){
                float a=Min(arrival*3,(2.6f-arrival)*3);
                float x=24-280*Pow(1-Clamp01(a),3);
                Fill(x,89,259,39,Fade(Navy,a));
                Text("初次抵达  /  "+Sector.Titles[Area],x,89,259,39,17,Fade(Aqua,a));
            }
            if(rewardTime>0){
                float x=26-340*Pow(1-Clamp01(Min(rewardTime,3.6f-rewardTime)*4),3);
                Panel(x,96,326,95,Amber);
                Text(rewardName,x+8,99,147,39,21,Amber);
                Text(rewardKey,x+149,100,170,39,17,Aqua);
                Text(rewardEffect,x+5,140,316,37,17,Snow);
            }
            if(Casting)CutIn();
        }
        void Skill(float x,float y,int id,string key,string name,float left,float limit){
            bool locked=id==1&&!CanPulse;
            bool lit=id==2&&power==100;
            Color tint=lit?Amber:left>0||locked?new Color(.53f,.68f,.81f):Aqua;
            if(lit)Fill(x-4,y-4,136,87,Fade(Amber,.5f+.3f*Sin(clock*10)));
            Panel(x,y,128,79,tint);
            Fill(x+12,y+10,40,26,lit?Amber:Snow);
            Text(key,x+12,y+9,40,26,16,Navy);
            Text(name,x+45,y+7,82,31,16,lit?Amber:Snow);
            if(id==0){
                for(int i=0;i<2;i++)for(int j=-1;j<=1;j+=2)
                    Take<Image>(x+21+i*10,y+51+j*4,13,4,tint,-j*42);
            }else if(id==1){
                Take<Image>(x+23,y+44,17,17,tint,45);
                Take<Image>(x+27,y+48,9,9,Navy,45);
            }else{
                Take<Image>(x+30,y+40,5,24,tint,39);
                Take<Image>(x+20,y+56,15,3,tint,39);
            }
            string state=locked?"仓库":id==2?(lit?"就绪":power+"%"):left>0?left.ToString("0.0")+" s":"就绪";
            Text(state,x+47,y+36,77,32,18,tint);
            if(!locked)Fill(x+10,y+70,110*Clamp01(1-left/limit),4,lit?Amber:Aqua);
        }
        void CutIn(){
            float t=1-windup/Windup;
            // Keep the portrait on the side opposite the locked shot.
            float slide=510*Pow(1-Clamp01(Min(t,1-t)*5),3);
            float x=Pixel(lockedTarget).x<uiWidth*.5f?uiWidth-428+slide:-slide;
            float y=uiHeight*.32f;
            Take<Image>(x-40,y,464,164,Navy,-5);
            Take<Image>(x-20,y+164,466,6,Aqua,-5);
            Take<Image>(x-20,y-6,478,4,Snow,-5);
            Take<Image>(x+5,y-19,203,203,Snow,-5);
            if(portrait){
                var pic=Take<RawImage>(x+10,y-14,193,193,Snow,-5);
                pic.texture=portrait;
                pic.uvRect=new Rect(.05f+t*.04f,.035f,.88f,.88f);
            }
            Text("光 之 剑   /   EX",x+207,y+11,199,39,19,Aqua,-5);
            Text("光啊！",x+222,y+52,200,80,58,Snow,-5);
            for(int i=0;i<5;i++)Take<Image>(x+363+i*18,y+126-i*2,10,10,i==4?Amber:Aqua,40);
        }
    }
}
