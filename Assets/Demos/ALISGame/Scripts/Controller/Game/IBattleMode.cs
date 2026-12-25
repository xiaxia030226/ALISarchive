namespace SkyDeck
{
    // 定义训练和冒险共同需要回答的问题，包括射程、脉冲和必杀许可。
    internal interface IBattleMode
    {
        void Begin();
        bool HandleInput(in GameInput input);
        void Tick(float dt);
        bool AllowSword { get; }

        void Move(UnityEngine.Vector3 step);
        void Pulse();
        float ShotDistance(UnityEngine.Vector3 origin, UnityEngine.Vector3 direction, bool strong);
    }
}
