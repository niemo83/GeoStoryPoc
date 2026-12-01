import 'dart:math' as math;

import 'scene.dart';
import 'square_motion.dart';

enum SpriteKind {
  pine,
  cottage,
  windmill,
  lighthouse,
  boat,
  lookoutTower,
  clockTower,
  fountain,
  flower,
  lake,
  water,
  trail,
}

/// One object placed around the viewer.
class Sprite {
  const Sprite({
    required this.kind,
    required this.azimuth,
    required this.distance,
    this.size = 1,
    this.variant = 0,
    this.widthDegrees = 0,
  });

  final SpriteKind kind;

  /// Compass direction in degrees, 0 = north, 90 = east.
  final double azimuth;

  /// 0 is next to the viewer and 1 is at the horizon.
  final double distance;

  /// Size relative to a standard object of this kind.
  final double size;

  /// Picks colours and small differences between objects of the same kind.
  final int variant;

  /// How wide a lake, water band or trail is, in degrees of view.
  final double widthDegrees;
}

/// Everything needed to draw the first-person view of one square.
class Panorama {
  const Panorama({
    required this.setting,
    required this.sprites,
    required this.groundTop,
    required this.groundBottom,
    required this.farHills,
    required this.nearHills,
    required this.hillHeight,
    required this.phase,
  });

  final SceneSetting setting;

  /// Objects ordered from far to near, so nearer objects are drawn last.
  final List<Sprite> sprites;

  final int groundTop;
  final int groundBottom;
  final int farHills;
  final int nearHills;

  /// How tall the hills on the horizon are, as a fraction of the view height.
  final double hillHeight;

  final double phase;
}

/// The signed angle from the facing direction to [azimuth], from -180 to 180.
/// Positive means to the right of where you are facing.
double angleFromHeading(double azimuth, double heading) =>
    ((azimuth - heading + 540) % 360) - 180;

/// Horizontal screen position of [azimuth] when facing [heading] with a view
/// that is [fov] degrees wide on a screen [width] wide.
double screenX(double azimuth, double heading, double fov, double width) =>
    width / 2 + angleFromHeading(azimuth, heading) / fov * width;

/// How far the horizon is, in metres. A sprite at distance 1 is this far from
/// the centre of the square.
const horizonMeters = 50.0;

/// The closest an object can get, so one you walk through does not fill the view.
const _minDistance = 0.04;

/// The sprites as seen from [offset], a spot inside the square. Objects ahead
/// get closer and bigger as you walk to them, and slide sideways as you pass.
/// The result is ordered from far to near.
List<Sprite> spritesSeenFrom(Panorama panorama, SquareOffset offset) {
  if (offset == SquareOffset.zero) return panorama.sprites;

  final seen = <Sprite>[
    for (final sprite in panorama.sprites)
      () {
        final radians = sprite.azimuth * math.pi / 180;
        final east =
            math.sin(radians) * sprite.distance * horizonMeters -
            offset.eastMeters;
        final north =
            math.cos(radians) * sprite.distance * horizonMeters -
            offset.northMeters;
        final distance = math.sqrt(east * east + north * north) / horizonMeters;
        return Sprite(
          kind: sprite.kind,
          azimuth: (math.atan2(east, north) * 180 / math.pi + 360) % 360,
          distance: distance.clamp(_minDistance, 1.0),
          size: sprite.size,
          variant: sprite.variant,
          widthDegrees: sprite.widthDegrees,
        );
      }(),
  ]..sort((a, b) => b.distance.compareTo(a.distance));
  return seen;
}

/// Builds the view of a square. The same setting and seed always give the same
/// view, and different seeds give different arrangements of the same objects.
Panorama panoramaFor(SceneSetting setting, int seed) {
  final random = math.Random(seed);
  final sprites = <Sprite>[];

  double between(double min, double max) =>
      min + random.nextDouble() * (max - min);

  void add(
    SpriteKind kind, {
    double? azimuth,
    double near = 0.1,
    double far = 0.9,
    double size = 1,
    double widthDegrees = 0,
  }) {
    sprites.add(
      Sprite(
        kind: kind,
        azimuth: azimuth ?? between(0, 360),
        distance: between(near, far),
        size: size * between(0.85, 1.15),
        variant: random.nextInt(1000),
        widthDegrees: widthDegrees,
      ),
    );
  }

  Panorama build({
    required int groundTop,
    required int groundBottom,
    required int farHills,
    required int nearHills,
    double hillHeight = 0.1,
  }) {
    sprites.sort((a, b) => b.distance.compareTo(a.distance));
    return Panorama(
      setting: setting,
      sprites: List.unmodifiable(sprites),
      groundTop: groundTop,
      groundBottom: groundBottom,
      farHills: farHills,
      nearHills: nearHills,
      hillHeight: hillHeight,
      phase: between(0, 6.28),
    );
  }

  switch (setting) {
    case SceneSetting.lakesideVillage:
      final lake = between(0, 360);
      add(SpriteKind.lake, azimuth: lake, near: 0.4, far: 0.5, widthDegrees: 120);
      // Houses and trees stand on the shore, outside the directions the lake covers.
      for (var i = 0; i < 5; i++) {
        add(
          SpriteKind.cottage,
          azimuth: lake + between(75, 285),
          near: 0.25,
          far: 0.85,
          size: 1.1,
        );
      }
      for (var i = 0; i < 6; i++) {
        add(SpriteKind.pine, azimuth: lake + between(75, 285), near: 0.3, far: 0.9);
      }
      return build(
        groundTop: 0xFF8BC34A,
        groundBottom: 0xFF558B2F,
        farHills: 0xFF9FB8AD,
        nearHills: 0xFF7FA37A,
      );
    case SceneSetting.pineForest:
      add(SpriteKind.trail, near: 0.5, far: 0.5, widthDegrees: 16);
      for (var i = 0; i < 24; i++) {
        add(SpriteKind.pine, near: 0.1, far: 0.95, size: 1.25);
      }
      add(SpriteKind.cottage, near: 0.8, far: 0.9);
      return build(
        groundTop: 0xFF66BB6A,
        groundBottom: 0xFF2E7D32,
        farHills: 0xFF8FB39A,
        nearHills: 0xFF5E8C6A,
      );
    case SceneSetting.stoneHarbour:
      final centre = between(0, 360);
      add(
        SpriteKind.water,
        azimuth: centre,
        near: 0.3,
        far: 0.35,
        widthDegrees: 220,
      );
      for (var i = 0; i < 5; i++) {
        add(
          SpriteKind.boat,
          azimuth: centre + between(-95, 95),
          near: 0.4,
          far: 0.8,
          size: 0.9,
        );
      }
      add(SpriteKind.lighthouse, azimuth: centre + between(-60, 60), near: 0.55, far: 0.65);
      for (var i = 0; i < 3; i++) {
        add(SpriteKind.cottage, azimuth: centre + 180 + between(-60, 60), near: 0.5, far: 0.85);
      }
      return build(
        groundTop: 0xFFBDBDBD,
        groundBottom: 0xFF8D8D8D,
        farHills: 0xFFA7B8C8,
        nearHills: 0xFF8CA0B3,
      );
    case SceneSetting.windmillMeadow:
      add(SpriteKind.windmill, near: 0.2, far: 0.3, size: 1.2);
      add(SpriteKind.windmill, near: 0.55, far: 0.65);
      add(SpriteKind.windmill, near: 0.82, far: 0.9, size: 0.9);
      for (var i = 0; i < 70; i++) {
        add(SpriteKind.flower, near: 0.04, far: 0.7, size: 1.2);
      }
      for (var i = 0; i < 3; i++) {
        add(SpriteKind.pine, near: 0.5, far: 0.9);
      }
      return build(
        groundTop: 0xFFDCE775,
        groundBottom: 0xFF9CCC65,
        farHills: 0xFFB5C99A,
        nearHills: 0xFF8FB36F,
      );
    case SceneSetting.lookoutHill:
      add(SpriteKind.lookoutTower, near: 0.6, far: 0.7, size: 1.8);
      add(SpriteKind.lookoutTower, near: 0.85, far: 0.95, size: 1.4);
      add(SpriteKind.trail, near: 0.5, far: 0.5, widthDegrees: 14);
      for (var i = 0; i < 10; i++) {
        add(SpriteKind.pine, near: 0.2, far: 0.9);
      }
      return build(
        groundTop: 0xFF8BC34A,
        groundBottom: 0xFF558B2F,
        farHills: 0xFF90A4AE,
        nearHills: 0xFF6F9A6A,
        hillHeight: 0.18,
      );
    case SceneSetting.villageSquare:
      const houses = 10;
      for (var i = 0; i < houses; i++) {
        add(
          SpriteKind.cottage,
          azimuth: i * 360 / houses + between(-10, 10),
          near: 0.35,
          far: 0.7,
          size: 1.15,
        );
      }
      add(SpriteKind.clockTower, near: 0.5, far: 0.6, size: 1.3);
      add(SpriteKind.fountain, near: 0.08, far: 0.14, size: 1.2);
      for (var i = 0; i < 3; i++) {
        add(SpriteKind.pine, near: 0.4, far: 0.8, size: 0.8);
      }
      return build(
        groundTop: 0xFFD7CCC8,
        groundBottom: 0xFFB0A49F,
        farHills: 0xFFB0BEC5,
        nearHills: 0xFF90A4AE,
      );
    case SceneSetting.unknown:
      for (var i = 0; i < 8; i++) {
        add(SpriteKind.pine, near: 0.2, far: 0.9);
      }
      return build(
        groundTop: 0xFFB0BEC5,
        groundBottom: 0xFF90A4AE,
        farHills: 0xFFCFD8DC,
        nearHills: 0xFFB0BEC5,
      );
  }
}
