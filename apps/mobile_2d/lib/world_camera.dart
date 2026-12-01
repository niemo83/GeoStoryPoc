import 'squares.dart';

/// Where the scenery view is looking, in square units.
///
/// By default the camera follows your current square. Dragging the map stops
/// following and moves the view; [recentered] goes back to following.
class WorldCamera {
  const WorldCamera.following() : _lat = 0, _lon = 0, following = true;

  const WorldCamera._(this._lat, this._lon) : following = false;

  final double _lat;
  final double _lon;
  final bool following;

  /// Latitude of the view centre, in squares (north is larger).
  double latCenter(SquareId? current) =>
      following ? (current?.latCell ?? 0).toDouble() : _lat;

  /// Longitude of the view centre, in squares (east is larger).
  double lonCenter(SquareId? current) =>
      following ? (current?.lonCell ?? 0).toDouble() : _lon;

  /// The camera after the map is dragged by [dxCells] to the right and
  /// [dyCells] down, measured in squares. Dragging the map right moves the view
  /// west, and dragging it down moves the view north.
  ///
  /// The view cannot leave the area of [known] squares plus one square around
  /// it, so the map cannot be lost by dragging too far.
  WorldCamera panned({
    required SquareId? current,
    required double dxCells,
    required double dyCells,
    required Iterable<SquareId> known,
  }) {
    var lat = latCenter(current) + dyCells;
    var lon = lonCenter(current) - dxCells;

    final squares = [...known, ?current];
    if (squares.isNotEmpty) {
      var minLat = squares.first.latCell;
      var maxLat = minLat;
      var minLon = squares.first.lonCell;
      var maxLon = minLon;
      for (final square in squares) {
        if (square.latCell < minLat) minLat = square.latCell;
        if (square.latCell > maxLat) maxLat = square.latCell;
        if (square.lonCell < minLon) minLon = square.lonCell;
        if (square.lonCell > maxLon) maxLon = square.lonCell;
      }
      lat = lat.clamp(minLat - 1.0, maxLat + 1.0);
      lon = lon.clamp(minLon - 1.0, maxLon + 1.0);
    }
    return WorldCamera._(lat, lon);
  }

  WorldCamera recentered() => const WorldCamera.following();
}
