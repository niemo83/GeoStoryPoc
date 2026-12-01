import 'dart:async';

import 'package:flutter/foundation.dart';

import 'location_service.dart';
import 'square_motion.dart';

/// Debug-only test aid: shifts the reported position north so a location
/// change can be tested without walking. Only wired up in debug builds.
class DebugLocationOffset extends ChangeNotifier {
  static const double stepMeters = 150;
  static const double _metersPerDegreeOfLatitude = 111320;

  /// Size of one step inside the square, and how far from the middle of the
  /// square the steps can take you (the square is about 110 m by 50 m).
  static const innerStepMeters = 10.0;
  static const _innerLimitMeters = 30.0;

  double _northMeters = 0;
  double _stepEast = 0;
  double _stepNorth = 0;
  bool _stepsUsed = false;

  double get northMeters => _northMeters;

  double get latitudeDegrees => _northMeters / _metersPerDegreeOfLatitude;

  /// Whether the buttons have been used since the last reset. Until then the
  /// real position inside the square is used.
  bool get stepsUsed => _stepsUsed;

  double get stepEastMeters => _stepEast;

  double get stepNorthMeters => _stepNorth;

  void moveNorth() {
    _northMeters += stepMeters;
    notifyListeners();
  }

  /// Moves you [innerStepMeters] inside the current square, for testing the
  /// look-around view indoors where GPS is too inaccurate to show a walk.
  void step({int east = 0, int north = 0}) {
    _stepsUsed = true;
    _stepEast = (_stepEast + east * innerStepMeters).clamp(
      -_innerLimitMeters,
      _innerLimitMeters,
    );
    _stepNorth = (_stepNorth + north * innerStepMeters).clamp(
      -_innerLimitMeters,
      _innerLimitMeters,
    );
    notifyListeners();
  }

  void reset() {
    _northMeters = 0;
    _stepEast = 0;
    _stepNorth = 0;
    _stepsUsed = false;
    notifyListeners();
  }
}

/// Replaces the position inside the square with the debug steps once a step
/// button has been used, and passes the real position through until then.
class OffsetSquareMotionService implements SquareMotionService {
  const OffsetSquareMotionService(this._inner, this._offset);

  final SquareMotionService _inner;
  final DebugLocationOffset _offset;

  @override
  Stream<SquareOffset> offsets() {
    late final StreamController<SquareOffset> controller;
    StreamSubscription<SquareOffset>? subscription;
    SquareOffset? real;

    void emit() {
      if (controller.isClosed) return;
      if (_offset.stepsUsed) {
        controller.add(
          SquareOffset(_offset.stepEastMeters, _offset.stepNorthMeters),
        );
      } else if (real != null) {
        controller.add(real!);
      } else if (_offset.stepEastMeters == 0 && _offset.stepNorthMeters == 0) {
        // A reset before any real reading: back to the middle of the square.
        controller.add(SquareOffset.zero);
      }
    }

    controller = StreamController<SquareOffset>(
      onListen: () {
        subscription = _inner.offsets().listen(
          (reading) {
            real = reading;
            emit();
          },
          // The steps work without a position, so an error matters only before them.
          onError: (Object error, StackTrace stack) {
            if (!_offset.stepsUsed) controller.addError(error, stack);
          },
          onDone: controller.close,
        );
        _offset.addListener(emit);
        if (_offset.stepsUsed) emit();
      },
      onCancel: () async {
        _offset.removeListener(emit);
        await subscription?.cancel();
      },
    );
    return controller.stream;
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
