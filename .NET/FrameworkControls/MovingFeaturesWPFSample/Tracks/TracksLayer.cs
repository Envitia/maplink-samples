using Envitia.MapLink;
using System;
using System.Windows;

namespace MovingFeaturesWPFSample.Tracks
{
  /// <summary>
  ///  TracksLayer demonstrates the fundamentals of creating tracks using the Envitia.MapLink.TrackManager SDK.
  /// </summary>
  public class TracksLayer
  {
    private Envitia.MapLink.TSLN2DDrawingSurface? DrawingSurface { get; set; }

    private Action? RequestRender { get; set; }

    private Envitia.MapLink.TrackManager.TSLNTrackDisplayManager TrackDisplayManager { get; } = Envitia.MapLink.TrackManager.TSLNTrackDisplayManager.create();

    private System.Collections.Generic.List<Track> Tracks { get; } = new System.Collections.Generic.List<Tracks.Track>();

    private static System.Windows.Threading.DispatcherTimer DispatcherTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render);

    public string Identifier()
    {
      return "TracksLayer";
    }

    /// <summary>
    /// MIL-STD-2525D Military Symbology Generator. This object is used to generate MIL-STD-2525D symbols for the tracks.
    /// </summary>
    private Envitia.MapLink.TSLNMilitarySymbologyGenerator? MilSymGenerator { get; } = new Envitia.MapLink.TSLNMilitarySymbologyGenerator();

    // Creates a number of tracks moving between randomly assigned departure and destination airports.
    public void Start(Envitia.MapLink.TSLN2DDrawingSurface? surface, Action? requestRender = null)
    {
      ArgumentNullException.ThrowIfNull(surface);
      if (MilSymGenerator == null)
      {
        throw new Exception("Failed to create MIL-STD-2525D Military Symbology Generator.");
      }

      DrawingSurface = surface;
      RequestRender = requestRender;

      // Add the Track Display Manager to the drawing surface.
      // The Track Display Manager is a special type of data layer that is used to manage tracks in the MapLink SDK.
      if (TrackDisplayManager.addDrawingSurface(surface, Identifier()) == -1)
      {
        if (Envitia.MapLink.TSLNErrorStack.lastError(out int errorCode, out string errorMessage))
        {
          throw new Exception($"Failed to add drawing surface to track manager.\n{errorCode}: {errorMessage}");
        }
        else
        {
          throw new Exception("Failed to add drawing surface to track manager");
        }
      }

      // Make the Tracks layer visible and detectable.
      surface.setDataLayerProps(Identifier(), Envitia.MapLink.TSLNPropertyEnum.TSLNPropertyVisible, 1);
      surface.setDataLayerProps(Identifier(), Envitia.MapLink.TSLNPropertyEnum.TSLNPropertyDetect, 1);

      // Always draw this layer on top of other layers, otherwise it is useless
      surface.bringToFront(Identifier());

      // Lat/Long coordinates (approx.) of various destinations.
      double[,] airportLocations = {
                  { 37.62, -122.38 }, // SF
                  { 32.74, -117.20 }, // San Diego
                  { 33.94, -118.41 }, // LAX
                  { 38.69, -121.59 }, // Sacramento
                  { 38.95, -77.46  }, // Dulles
                  { 41.98, -87.91  }, // Chicago O'hare
                  { 21.33, -157.92 }, // Honolulu
                  { 37.72, -122.22 }, // Oakland
                  { 33.82, -118.15 }, // Long Beach
                  { 36.59, -121.85 }, // Monterey
                  { 37.36, -121.93 }, // San Jose
                  { 36.78, -119.71 }, // Fresno Yosemite
                  { 33.83, -116.51 }, // Palm Springs
                  { 38.51, -122.81 }, // Santa Rosa
                  { 35.44, -119.05 }, // Meadows Field
                  { 40.97, -124.11 }, // Redwood Coast
                  { 33.13, -117.28 }, // McClellan-Palomor
                  { 37.29, -120.52 }, // Merced
                  { 34.10, -117.25 }, // SBD
                  { 40.49, -122.32 }, // Redding
                  { 39.80, -121.86 }, // Chico
              };

      // A random selection of MIL-STD-2525D symbols to use for the tracks.
      // SIDC codes are a 20-character string that defines the symbol's identity, affiliation, and other attributes.
      string[] symbolIds = {
                "10031000001211000000",
                "10061000001211000000",
                "10031000001211010000",
                "10031000001630000000",
                "10030100001101000000",
                "10030100001201000000",
                "10060100001101000000",
                "10060100001201000000",
                "10034000001101070000",
                "10032000001208010000",
                "10131000001211000000",
                "10231000001630000000",
                "10031010001630000000",
                "10031020001630000000",
                "10031030001630000000",
                "10031040001630000000",
                "10031050001630000000",
                "10031007001630000000",
                "10031000001417000000",
                "10031000001417010000",
                "10031000001417020000",
                "10031000001417950000",
                "10031000001417960000",
                "10031000001417970000",
            };

      // Configure the MIL-STD-2525D Military Symbology Generator to use a scale of 0.1 for the symbols.
      // Used by MilSymGenerator.getSymbol() to configure the generation of symbols for the tracks.
      TSLNMilitarySymbologyOptions options = new TSLNMilitarySymbologyOptions();
      options.Scale = 0.1F;

      // We can define the location of the MIL-STD-2525D symbols in the App.config file.
      // This allows us to easily change the location of the symbols without having to recompile the application.
      var milSymLocation = System.Configuration.ConfigurationManager.AppSettings["MilSymLocation"];

      if (string.IsNullOrEmpty(milSymLocation))        
      {
        // Handle the case where the configuration is missing or empty; default to the installed symbols.
        milSymLocation = new MaplPathExtension(@"..\config\symbols\MILSTD_2525D").GetAbsolutePath();
      }
      
      if (!System.IO.Directory.Exists(milSymLocation))
      {
        // Handle the case where the directory does not exist
        MessageBox.Show($"The specified military symbol directory does not exist: {milSymLocation}. Please check the path in the App.config file.");
        return;
      }

      // Attempt to load the MIL-STD-2525D symbols from the specified location.
      // Instructing the MIL-STD-2525D Military Symbology Generator to load the symbols from the specified location
      // allows the application to specify custom symbols for the tracks.
      if (!MilSymGenerator.loadSymbols(milSymLocation))
      {
        // Handle the error if symbols fail to load
        MessageBox.Show($"Failed to load MIL-STD-2525D symbols from {milSymLocation}.");
        return;
      }

      // Play with this number to see how it performs. This is all done on the UI thread so you will start to see performance issues around 100,000 tracks.
      // With large numbers of tracks, move the management of track objects to a background thread to alleviate performance issues in the UI thread.
      int numTracks = 1000;
      int numAirports = airportLocations.GetLength(0);

      // We'll do a bulk move operation for optimisation
      var trackIds = new uint[numTracks];
      var lats = new double[numTracks];
      var lons = new double[numTracks];

      Random randomizer = new();

      for (int i = 0; i < numTracks; ++i)
      {
        // Construct a SIDC code for a MIL-STD-2525D symbol. The SIDC code is a 20-character string that defines the symbol's identity, affiliation, and other attributes.
        TSLNSidc2525d sidc = new TSLNSidc2525d(symbolIds[i % symbolIds.Length]);

        // Generate a military symbol using the SIDC code, the Military Symbology Generator and the configuration options we defined earlier.
        TSLNSymbol symbol = MilSymGenerator.getSymbol(sidc, TSLNSidc2525dSymbolSet.SeaSurface, options);
        if (symbol == null)
        {
          continue;
        }

        // Create a track.
        trackIds[i] = TrackDisplayManager.numberOfTracks(); // Get a unique ID for the track. Remember the track ID for the bulk move operation.
        var track = new Tracks.Track { 
          Id = trackIds[i], // Assign a unique ID to the track
          Symbol = symbol }; // Assign the generated MIL-STD-2525D symbol to the track

        TrackDisplayManager.addTrack(track.Id, track.GetTrack());
        Tracks.Add(track);

        // Randomly assign departure and destination airports.
        long departure = randomizer.Next(numAirports - 1);
        long destination = randomizer.Next(numAirports - 1);
        track.From = new Tuple<double, double>(airportLocations[departure, 0], airportLocations[departure, 1]);
        track.Location = track.From;
        lats[i] = track.From.Item1;
        lons[i] = track.From.Item2;
        track.To = new Tuple<double, double>(airportLocations[destination, 0], airportLocations[destination, 1]);

        // Randomly assign a velocity
        track.Velocity = randomizer.Next(2000, 10000);

        // Set the track's heading.
        // This does not affect how the military symbol is drawn because military symbols are always drawn in billboard mode.
        Envitia.MapLink.TSLNCoordinateConverter.greatCircleDistance(track.From.Item1, track.From.Item2, track.To.Item1, track.To.Item2, out double range, out double bearing);
        track.GetTrack().heading(bearing);
      }

      // Do the bulk move.
      TrackDisplayManager.moveTracks(trackIds, lats, lons);

      // Update every 100 ms. Play with this number to see how it performs. Again, track management should be done on a background thread.
      DispatcherTimer.Tick += new EventHandler(DispatcherTimer_Tick);
      DispatcherTimer.Interval = TimeSpan.FromMilliseconds(100);
      DispatcherTimer.Start();
    }

    /// <summary>
    /// Move the tracks towards their destination.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void DispatcherTimer_Tick(object? sender, EventArgs e)
    {
      ArgumentNullException.ThrowIfNull(sender);

      var numTracks = Tracks.Count;

      // We'll do a bulk move again.
      var trackIds = new uint[numTracks];
      var lats = new double[numTracks];
      var lons = new double[numTracks];

      int i = 0;
      foreach (var track in Tracks)
      {
        trackIds[i] = track.Id;

        // Get current location of the track. If the track has reached its destination, this will be the same as the destination.
        lats[i] = track.To?.Item1 ?? 0;
        lons[i] = track.To?.Item2 ?? 0;
        // How far away is the track from its destination?
        double latToGo = (track.To?.Item1 ?? 0) - (track.Location?.Item1 ?? 0);
        double lonToGo = (track.To?.Item2 ?? 0) - (track.Location?.Item2 ?? 0);

        // If the track has not reached its destination, move it along the same path towards its destination.
        bool notAtDestination = latToGo != 0 || lonToGo != 0;
        if (notAtDestination)
        {
          // Move the track along the same path towards its destination
          Envitia.MapLink.TSLNCoordinateConverter.greatCircleDistancePoint(track.Location?.Item1 ?? 0, track.Location?.Item2 ?? 0, track.GetTrack().heading(), track.Velocity, out double endLat, out double endLon);
          lats[i] = endLat;
          lons[i] = endLon;
          track.Location = new Tuple<double, double>(lats[i], lons[i]);
        }
        ++i;
      }

      // Do the bulk move.
      TrackDisplayManager.moveTracks(trackIds, lats, lons);

      // Request a render of the drawing surface to update the display with the new track positions.
      RequestRender?.Invoke();
    }
  }
}
