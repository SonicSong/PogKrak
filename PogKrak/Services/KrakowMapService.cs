using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using MapControl = Microsoft.Maui.Controls.Maps.Map;

namespace PogKrak.Services;

public sealed class KrakowMapService
{
    private static readonly Location Krakow = new(50.0647, 19.9450);

    public MapControl CreateMap()
    {
        var map = new MapControl
        {
            MapType = MapType.Street
        };

        map.MoveToRegion(MapSpan.FromCenterAndRadius(Krakow, Distance.FromKilometers(2)));
        map.Pins.Add(new Pin
        {
            Label = "Kraków",
            Location = Krakow,
            Type = PinType.Place
        });

        return map;
    }

    public void UpdateMarker(Pin pin, string details)
    {
        pin.Address = details;
    }
}
