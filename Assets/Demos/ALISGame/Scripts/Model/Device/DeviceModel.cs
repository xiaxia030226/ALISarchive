using UnityEngine;

namespace SkyDeck
{
    // 依据进度推导各类机关是否可用，通知显示层。
    public enum Device { Exit, Clinic, Cache, Switch, Barrier, Core, Lift, Archive, Console, Beam }

    internal sealed class DeviceModel
    {
        public readonly Device type;
        public readonly int id;
        public readonly Vector3 Point;
        public bool Active { get; private set; }
        public event System.Action<bool> VisibilityChanged;
        public event System.Action<bool> BeamChanged;

        public DeviceModel(Device type, int id, Vector3 point, bool active = true)
        {
            this.type = type;
            this.id = id;
            Point = point;
            Active = active;
        }

        public void Refresh(int area, Progress progress)
        {
            bool show = type switch
            {
                Device.Cache => !progress.Has(id, progress.found),
                Device.Switch => !progress.Has(id, progress.gates),
                Device.Barrier => !progress.Has(area, progress.gates),
                Device.Core => progress.won && !progress.dash,
                Device.Lift => progress.won,
                Device.Archive => !progress.HasPower,
                _ => true
            };
            if (Active == show) return;
            Active = show;
            VisibilityChanged?.Invoke(show);
        }

        public void SetBeam(bool active) => BeamChanged?.Invoke(active);
    }
}
