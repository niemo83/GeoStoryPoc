import 'dart:async';
import 'dart:math' as math;

import 'package:geolocator/geolocator.dart';

/// Where you stand inside the current square, in metres from its centre.
///
/// This is finer than the 3-decimal rounding, so it is used only to draw the
/// look-around view on the phone. It holds no latitude or longitude, and it is
/// never stored, logged or sent.
class SquareOffset {
  const SquareOffset(this.eastMeters, this.northMeters);

  static const zero = SquareOffset(0, 0);

  final double eastMeters;
  final double northMeters;

  @override
  bool operator ==(Object other) =>
      other is SquareOffset &&
      other.eastMeters == eastMeters &&
      other.northMeters == northMeters;

  @override
  int get hashCode => Object.hash(eastMeters, northMeters);
}

const _metersPerDegree = 111320.0;

/// The offset of a raw position from the centre of the square it is in. The
/// square is the same one a [RoundedPosition] of this position belongs to.
SquareOffset squareOffsetOf(double lat, double lon) {
  final centreLat = (lat * 1000).round() / 1000;
  final centreLon = (lon * 1000).round() / 1000;
  final north = (lat - centreLat) * _metersPerDegree;
  final east =
      (lon - centreLon) * _metersPerDegree * math.cos(lat * math.pi / 180);
  return SquareOffset(east, north);
}

/// Moves [previous] part of the way to [next]. A small [amount] smooths out the
/// jumps in GPS readings.
SquareOffset smoothOffset(
  SquareOffset previous,
  SquareOffset next,
  double amount,
) => SquareOffset(
  previous.eastMeters + (next.eastMeters - previous.eastMeters) * amount,
  previous.northMeters + (next.northMeters - previous.northMeters) * amount,
);

abstract class SquareMotionService {
  /// Offsets while you walk. Listen only while the view is on screen and the app
  /// is open, and cancel the subscription to stop reading the position.
  Stream<SquareOffset> offsets();
}

/// Reads the position again, more often than walk mode does, and keeps only the
/// offset inside the square. The raw position never leaves this class.
class GeolocatorSquareMotionService implements SquareMotionService {
  const GeolocatorSquareMotionService();

  static const _updateDistanceMeters = 2;

  /// How far each reading moves the smoothed position, to ride out GPS jumps.
  static const _smoothing = 0.5;

  @override
  Stream<SquareOffset> offsets() async* {
    // No foreground-service settings are given, so updates run only while the
    // app is open. Permission was already asked for before the view is shown.
    final positions = Geolocator.getPositionStream(
      locationSettings: const LocationSettings(
        accuracy: LocationAccuracy.high,
        distanceFilter: _updateDistanceMeters,
      ),
    );
    SquareOffset? smoothed;
    await for (final position in positions) {
      final reading = squareOffsetOf(position.latitude, position.longitude);
      smoothed = smoothed == null
          ? reading
          : smoothOffset(smoothed, reading, _smoothing);
      yield smoothed;
    }
  }
}
