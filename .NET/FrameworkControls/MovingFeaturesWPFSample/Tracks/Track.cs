using System;
using System.Drawing;

namespace MovingFeaturesWPFSample.Tracks
{
  // Wrapper class for TSLNTrack.
  public class Track
  {
    public uint Id { get; set; }

    public Envitia.MapLink.TSLNSymbol? Symbol { get; set; }

    public Tuple<double, double>? From { get; set; }
    public Tuple<double, double>? To { get; set; }
    public int Velocity { get; set; }
    public Tuple<double, double>? Location { get; internal set; }

    private Envitia.MapLink.TrackManager.TSLNTrack? MapLinkTrack { get; set; }

    public Envitia.MapLink.TrackManager.TSLNTrack GetTrack()
    {
      if (MapLinkTrack == null)
      {
        // Lazy-create a new track object.

        // Define how the track will be displayed on the map.
        var pointSymbol = Envitia.MapLink.TrackManager.TSLNTrackPointSymbol.create();
        pointSymbol.addSymbolEntity(Symbol, true);
        pointSymbol.rotateEntityToTrackHeading(0);

        MapLinkTrack = Envitia.MapLink.TrackManager.TSLNTrack.create(pointSymbol);
      }
      return MapLinkTrack;
    }

  }
}
