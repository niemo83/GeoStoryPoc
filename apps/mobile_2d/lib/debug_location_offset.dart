import 'dart:async';

import 'package:flutter/foundation.dart';

import 'location_service.dart';

/// Debug-only test aid: shifts the reported position north so a location
/// change can be tested without walking. Only wired up in debug builds.
class DebugLocationOffset extends ChangeNotifier {
  static const double stepMeters = 150;
  static const double _metersPerDegreeOfLatitude = 111320;

  double _northMeters = 0;

  double get northMeters => _northMeters;

  double get latitudeDegrees => _northMeters / _metersPerDegreeOfLatitude;

  void moveNorth() {
    _northMeters += stepMeters;
    notifyListeners();
  }

  void reset() {
    _northMeters = 0;
    notifyListeners();
  }
}

/// Applies a [DebugLocationOffset] to the position of another service.
/// The result is rounded again to 3 decimals, like every other position.
class OffsetLocationService implements LocationService {
  const OffsetLocationService(this._inner, this._offset);

  final LocationService _inner;
  final DebugLocationOffset _offset;

  RoundedPosition _shift(RoundedPosition position) =>
      RoundedPosition.fromRaw(
        position.lat + _offset.latitudeDegrees,
        position.lon,
      );

  @override
  Future<RoundedPosition> currentPosition() async =>
      _shift(await _inner.currentPosition());

  /// Shifts every update, and emits the last position again when the offset
  /// changes, so a stationary tester can move in walk mode too.
  @override
  Future<Stream<RoundedPosition>> positionUpdates() async {
    final inner = await _inner.positionUpdates();
    late final StreamController<RoundedPosition> controller;
    StreamSubscription<RoundedPosition>? subscription;
    RoundedPosition? last;

    void emitShifted() {
      final base = last;
      if (base != null && !controller.isClosed) controller.add(_shift(base));
    }

    controller = StreamController<RoundedPosition>(
      onListen: () {
        subscription = inner.listen(
          (position) {
            last = position;
            emitShifted();
          },
          onError: controller.addError,
          onDone: controller.close,
        );
        _offset.addListener(emitShifted);
      },
      onCancel: () async {
        _offset.removeListener(emitShifted);
        await subscription?.cancel();
      },
    );
    return controller.stream;
  }
}
