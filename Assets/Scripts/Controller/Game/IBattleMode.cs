namespace SkyDeck
{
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
