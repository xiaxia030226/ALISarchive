using System;
using System.IO;
using UnityEngine;

namespace SkyDeck
{
    [Serializable]
    public sealed class Progress
    {
        public int visited, cleared, found, equipped, gates, checkpoint, secrets;
        public bool won, dash, lift, complete;
        public bool Has(int bit,int mask)=>(mask & (1<<bit))!=0;
        public bool Clear(int area)=>Has(area,cleared);
        public bool Using(int chip)=>Has(chip,equipped);
        public int Count(int mask){int n=0;for(int i=0;i<8;i++)if(Has(i,mask))n++;return n;}
        public int MaxHealth=>Using(0)?130:100;
    }

    public sealed class Expedition : MonoBehaviour
    {
        public GameObject sniper, mine, sentinel;
        [NonSerialized] public Progress data;
        public static readonly string[] Names={"强化装甲","超导弹头","快速充能","脉冲增幅","快速推进"};
        public static readonly string[] Effects={"生命上限 +30","普通射击伤害 +5","蓄力时间缩短 30%","脉冲半径 +35%","冲刺冷却缩短 35%"};
        public static readonly int[] Costs={1,2,1,1,1};
        public string SaveFile=>Path.Combine(Application.persistentDataPath,"Skyline-Chapter1.json");
        public bool SaveError{get;private set;}
        public void Load(){
            data=new Progress();
            if(!File.Exists(SaveFile)&&!File.Exists(SaveFile+".bak"))return;
            foreach(string path in new[]{SaveFile,SaveFile+".bak"}){
                if(!File.Exists(path))continue;
                try{
                    var p=JsonUtility.FromJson<Progress>(File.ReadAllText(path));
                    if(p!=null && (p.checkpoint==0||p.checkpoint==5)){data=p;return;}
                }catch(Exception e){Debug.LogWarning(e.Message);}
            }
            SaveError=true;
        }
        public void Save(){
            try{
                string path=SaveFile;
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(data,true));
                if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
                else File.Move(path+".tmp",path);
                SaveError=false;
            }catch(Exception e){Debug.LogWarning(e.Message);SaveError=true;}
        }
    }
}