import 'dart:async';
import 'dart:math' as math;

import 'package:sensors_plus/sensors_plus.dart';

/// A 3D vector in the phone's own axes (x right, y up the screen, z out of the screen).
class Vec3 {
  const Vec3(this.x, this.y, this.z);

  final double x;
  final double y;
  final double z;

  double get length => math.sqrt(x * x + y * y + z * z);

  /// Null for a zero-length vector, which has no direction.
  Vec3? get normalized {
    final l = length;
    return l < 1e-9 ? null : Vec3(x / l, y / l, z / l);
  }

  double dot(Vec3 o) => x * o.x + y * o.y + z * o.z;

  Vec3 cross(Vec3 o) =>
      Vec3(y * o.z - z * o.y, z * o.x - x * o.z, x * o.y - y * o.x);
}

/// The direction the phone is facing, in degrees (0 = north, 90 = east).
///
/// [gravity] is the accelerometer reading and [magnetic] the magnetometer
/// reading, both in the phone's axes. Held upright like a camera, the facing
/// direction is where the back camera points. Held flat, it is where the top
/// edge points. Returns null when the sensors give no usable direction.
double? headingFromSensors({required Vec3 gravity, required Vec3 magnetic}) {
  final up = gravity.normalized;
  if (up == null) return null;
  final east = magnetic.cross(up).normalized;
  if (east == null) return null;
  final north = up.cross(east);

  final facing = up.z.abs() < 0.7 ? const Vec3(0, 0, -1) : const Vec3(0, 1, 0);
  final degrees = math.atan2(facing.dot(east), facing.dot(north)) * 180 / math.pi;
  return (degrees + 360) % 360;
}

/// Moves [previous] towards [next] by [amount] (0 to 1) along the shortest way
/// round the circle, so 350 to 10 degrees passes through 0 and not 180.
double smoothHeading(double previous, double next, double amount) {
  final difference = ((next - previous + 540) % 360) - 180;
  return (previous + difference * amount + 360) % 360;
}

/// A short name for a heading: N, NE, E, SE, S, SW, W or NW.
String compassLabel(double degrees) {
  const names = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
  return names[(((degrees % 360) + 360) % 360 / 45).round() % 8];
}

abstract class CompassService {
  /// Headings in degrees while listened to. Cancel the subscription to stop the sensors.
  Stream<double> headings();
}

/// Reads the phone's accelerometer and magnetometer. Compass direction is not a
/// location; nothing here is stored or sent.
class SensorsCompassService implements CompassService {
  const SensorsCompassService();

  static const _smoothing = 0.2;

  @override
  Stream<double> headings() {
    late final StreamController<double> controller;
    StreamSubscription<AccelerometerEvent>? accelerometer;
    StreamSubscription<MagnetometerEvent>? magnetometer;
    Vec3? gravity;
    double? smoothed;

    controller = StreamController<double>(
      onListen: () {
        accelerometer = accelerometerEventStream(
          samplingPeriod: SensorInterval.uiInterval,
        ).listen(
          (event) => gravity = Vec3(event.x, event.y, event.z),
          onError: controller.addError,
        );
        magnetometer = magnetometerEventStream(
          samplingPeriod: SensorInterval.uiInterval,
        ).listen((event) {
          final g = gravity;
          if (g == null) return;
          final raw = headingFromSensors(
            gravity: g,
            magnetic: Vec3(event.x, event.y, event.z),
          );
          if (raw == null) return;
          final previous = smoothed;
          final value = previous == null
              ? raw
              : smoothHeading(previous, raw, _smoothing);
          smoothed = value;
          controller.add(value);
        }, onError: controller.addError);
      },
      onCancel: () async {
        await accelerometer?.cancel();
        await magnetometer?.cancel();
      },
    );
    return controller.stream;
  }
}
