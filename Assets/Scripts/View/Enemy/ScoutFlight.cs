using UnityEngine;

namespace SkyDeck
{
    // 管理侦察机的可动部件和开火反馈。
    // Advanced by DeckBattle, so paused menus and the map stop the moving parts.
    public sealed class ScoutFlight : MonoBehaviour
    {
        public Transform left, right, optic, cannon, muzzle;
        public Renderer[] surfaces;
        static readonly int Lock = Shader.PropertyToID("_Lock"), Flash = Shader.PropertyToID("_Flash");
        MaterialPropertyBlock tint;
        Vector3 rest;
        Quaternion lens, rotorL, rotorR;
        float firedAt = -1;
        bool lit;

        void Awake(){
            rest=cannon.localPosition;
            lens=optic.localRotation;
            rotorL=left.localRotation;
            rotorR=right.localRotation;
            tint=new MaterialPropertyBlock();
        }

        public void Shoot(float clock){ firedAt=clock; }

        public void Animate(float clock, float phase, float timer, float hit){
            float spin=Mathf.Repeat(clock*885f+phase*127,360f);
            left.localRotation=Quaternion.AngleAxis(spin,Vector3.up)*rotorL;
            right.localRotation=Quaternion.AngleAxis(-spin,Vector3.up)*rotorR;
            float aim=Mathf.Clamp01((.55f-timer)/.55f);
            optic.localRotation=Quaternion.Euler(-6,13*Mathf.Sin(clock*3+phase)*(1-aim),0)*lens;
            float recoil=1-Mathf.Clamp01((clock-firedAt)/.18f);
            cannon.localPosition=rest+Vector3.forward*(.045f*aim-.075f*recoil*recoil);
            bool active=aim>0||hit>0;
            if(active||lit){
                tint.SetFloat(Lock,aim*(.8f+.2f*Mathf.Cos(clock*39)));
                tint.SetFloat(Flash,Mathf.Clamp01(hit*6));
                foreach(var surface in surfaces)surface.SetPropertyBlock(active?tint:null);
            }
            lit=active;
        }
    }
}
