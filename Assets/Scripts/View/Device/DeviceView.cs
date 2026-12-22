using UnityEngine;

namespace SkyDeck
{
    internal static class DeviceView
    {
        public static DeviceModel Bind(Station station)
        {
            var visual = station.model;
            var model = new DeviceModel(station.type, station.id, station.Point, visual.gameObject.activeSelf);
            model.VisibilityChanged += visual.gameObject.SetActive;
            if (station.type == Device.Beam)
                model.BeamChanged += active => visual.localScale = new Vector3(1, active ? 1 : .04f, 1);
            return model;
        }
    }
}
