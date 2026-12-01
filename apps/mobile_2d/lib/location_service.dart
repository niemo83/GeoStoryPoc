import 'dart:async';

import 'package:geolocator/geolocator.dart';

/// A position rounded to 3 decimals (about 100 m).
///
/// This is the only position type the rest of the app can create, so raw GPS
/// coordinates cannot be sent to the backend by accident.
class RoundedPosition {
  const RoundedPosition._(this.lat, this.lon);

  factory RoundedPosition.fromRaw(double lat, double lon) =>
      RoundedPosition._(_round(lat), _round(lon));

  final double lat;
  final double lon;

  static double _round(double value) => (value * 1000).round() / 1000;
}

enum LocationFailure {
  permissionDenied,
  permissionDeniedForever,
  serviceDisabled,
  timeout,
  unavailable,
}

class LocationException implements Exception {
  const LocationException(this.failure);

  final LocationFailure failure;
}

abstract class LocationService {
  Future<RoundedPosition> currentPosition();

  /// A stream of rounded positions while the app is open. Checks permission and
  /// GPS first and throws [LocationException]. Cancel the subscription to stop.
  Future<Stream<RoundedPosition>> positionUpdates();
}

/// A raw fix from the platform. It never leaves this file unrounded.
class RawFix {
  const RawFix(this.lat, this.lon, this.timestamp);

  final double lat;
  final double lon;
  final DateTime timestamp;
}

abstract class FixSource {
  /// Throws [TimeoutException] when no fix arrives in time.
  Future<RawFix> currentFix();

  Future<RawFix?> lastKnownFix();
}

/// How old a last known position may be and still be used after a timeout.
const maxLastKnownAge = Duration(minutes: 2);

/// Gets a position from [source], rounded to 3 decimals.
///
/// When a fresh fix times out (for example when the phone has been standing
/// still), a last known position younger than [maxAge] is used instead. An
/// older position is never used, so a stale location cannot give a scene for
/// the wrong place.
Future<RoundedPosition> resolvePosition(
  FixSource source, {
  DateTime Function() clock = DateTime.now,
  Duration maxAge = maxLastKnownAge,
}) async {
  try {
    final fix = await source.currentFix();
    return RoundedPosition.fromRaw(fix.lat, fix.lon);
  } on TimeoutException {
    final last = await _lastKnownOrNull(source);
    if (last != null && clock().difference(last.timestamp) <= maxAge) {
      return RoundedPosition.fromRaw(last.lat, last.lon);
    }
    throw const LocationException(LocationFailure.timeout);
  } on Exception {
    throw const LocationException(LocationFailure.unavailable);
  }
}

Future<RawFix?> _lastKnownOrNull(FixSource source) async {
  try {
    return await source.lastKnownFix();
  } on Exception {
    return null;
  }
}

class GeolocatorFixSource implements FixSource {
  const GeolocatorFixSource();

  @override
  Future<RawFix> currentFix() async {
    final position = await Geolocator.getCurrentPosition(
      locationSettings: const LocationSettings(
        accuracy: LocationAccuracy.medium,
        timeLimit: Duration(seconds: 15),
      ),
    );
    return RawFix(position.latitude, position.longitude, position.timestamp);
  }

  @override
  Future<RawFix?> lastKnownFix() async {
    final position = await Geolocator.getLastKnownPosition();
    if (position == null) return null;
    return RawFix(position.latitude, position.longitude, position.timestamp);
  }
}

class GeolocatorLocationService implements LocationService {
  const GeolocatorLocationService();

  /// Distance the phone must move before the next position update.
  static const _updateDistanceMeters = 20;

  @override
  Future<RoundedPosition> currentPosition() async {
    await _ensureReady();
    return resolvePosition(const GeolocatorFixSource());
  }

  @override
  Future<Stream<RoundedPosition>> positionUpdates() async {
    await _ensureReady();
    // No foreground-service settings are given, so updates run only while the app is open.
    return Geolocator.getPositionStream(
      locationSettings: const LocationSettings(
        accuracy: LocationAccuracy.medium,
        distanceFilter: _updateDistanceMeters,
      ),
    ).map(
      (position) =>
          RoundedPosition.fromRaw(position.latitude, position.longitude),
    );
  }

  Future<void> _ensureReady() async {
    if (!await Geolocator.isLocationServiceEnabled()) {
      throw const LocationException(LocationFailure.serviceDisabled);
    }

    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
    }
    if (permission == LocationPermission.deniedForever) {
      throw const LocationException(LocationFailure.permissionDeniedForever);
    }
    if (permission == LocationPermission.denied ||
        permission == LocationPermission.unableToDetermine) {
      throw const LocationException(LocationFailure.permissionDenied);
    }
  }
}
