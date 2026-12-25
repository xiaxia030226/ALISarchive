using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // 处理滚轮缩放、相机目标、边界、特写和震动。
    internal sealed class BattleCamera
    {
        readonly Camera camera;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        public BattleCamera(Camera camera, BattleArena arena, PlayerModel combat)
        {
            this.camera = camera;
            this.arena = arena;
            this.combat = combat;
            GroundContacts.Attach(camera, arena);
        }

        Vector3 focus;
        float zoom = 5.15f;
        Quaternion? beforeIntro;
        public void FrameCampus()
        {
            beforeIntro=camera.transform.rotation;
            camera.transform.SetPositionAndRotation(arena.Pos+new Vector3(-8,5,-3),Quaternion.Euler(10,86,0));
        }
        public void FrameBoss()
        {
            beforeIntro = camera.transform.rotation;
            camera.transform.rotation = Quaternion.Euler(18, 14, 0);
            camera.orthographicSize = 4.35f;
            camera.transform.position = new Vector3(1.75f, 2.75f, 0) - camera.transform.forward * 23;
        }
        public void EndIntro()
        {
            if (!beforeIntro.HasValue) return;
            camera.transform.rotation = beforeIntro.Value;
            beforeIntro = null;
            Follow(0);
        }
        public void Scroll(float delta) => zoom = Clamp(zoom - delta * .42f, 3.25f, 6.1f);
        public void Reset(float offset)
        {
            EndIntro();
            focus = arena.Pos + Vector3.right * offset;
            Follow(0);
        }

        public void Follow(float dt)
        {
            if(arena.Chapter)
            {
                camera.orthographic=false;
                camera.fieldOfView=43;
                camera.farClipPlane=250;
                camera.transform.rotation=Quaternion.Euler(50,0,0);
                float distance=zoom*2.85f;
                float width=2*distance*Tan(camera.fieldOfView*.5f*Deg2Rad)*camera.aspect;
                Vector3 offset=Vector3.ClampMagnitude(new Vector3(Input.mousePosition.x/Max(1,Screen.width)-.5f,0,Input.mousePosition.y/Max(1,Screen.height)-.5f)*.32f,.12f)*width;
                var aim=arena.Pos+offset;
                focus=dt==0?aim:Vector3.Lerp(focus,aim,1-Exp(-7*dt));
                camera.transform.position=focus+Vector3.up*.8f-camera.transform.forward*distance+Vector3.right*combat.shake*Sin(arena.clock*156);
                return;
            }
            // 沿朝向留出视野，再按当前模式限制镜头中心。
            var goal = arena.Pos + combat.look * 1.32f;
            goal.z = arena.Chapter ? Clamp(goal.z, -4.25f, 8.8f) : Clamp(goal.z * .7f, -3.45f, 3.45f);
            goal.x = Clamp(goal.x, -11.7f, 11.7f);
            bool boss = arena.room?.index == 6 && arena.Chapter && !arena.Chapter.data.won;
            if (boss) goal = new Vector3(arena.Pos.x * .25f, 1.25f, 0);
            focus = boss && dt == 0 ? goal : Vector3.Lerp(focus, goal, 1 - Exp(-6 * dt));
            camera.orthographicSize = Max(boss ? 7.6f : zoom, (boss ? 12 : 5.5f) / camera.aspect) * (1 - .18f * combat.closeUp);
            camera.transform.position = focus + Vector3.up * 1.28f - camera.transform.forward * 23 + camera.transform.right * (combat.shake * Sin(arena.clock * 156)) + camera.transform.up * (combat.shake * .56f * Cos(arena.clock * 198));
        }
    }
}
