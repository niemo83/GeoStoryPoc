import 'location_service.dart';

/// Debug-only test aid: shifts the reported position north so a location
/// change can be tested without walking. Only wired up in debug builds.
class DebugLocationOffset {
  static const double stepMeters = 150;
  static const double _metersPerDegreeOfLatitude = 111320;

  double _northMeters = 0;

  double get northMeters => _northMeters;

  double get latitudeDegrees => _northMeters / _metersPerDegreeOfLatitude;

  void moveNorth() => _northMeters += stepMeters;

  void reset() => _northMeters = 0;
}

/// Applies a [DebugLocationOffset] to the position of another service.
/// The result is rounded again to 3 decimals, like every other position.
class OffsetLocationService implements LocationService {
  const OffsetLocationService(this._inner, this._offset);

  final LocationService _inner;
  final DebugLocationOffset _offset;

  @override
  Future<RoundedPosition> currentPosition() async {
    final position = await _inner.currentPosition();
    return RoundedPosition.fromRaw(
      position.lat + _offset.latitudeDegrees,
      position.lon,
    );
  }
}
