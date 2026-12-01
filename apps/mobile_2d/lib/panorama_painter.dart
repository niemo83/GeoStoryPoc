import 'dart:math' as math;

import 'package:material_ui/material_ui.dart';

import 'panorama.dart';
import 'square_motion.dart';

/// Horizontal field of view of the look-around view, in degrees.
const lookAroundFov = 100.0;

/// Sky colours (top, bottom) and a tint laid over the whole view, by time of day.
const _skies = {
  'morning': (0xFF90CAF9, 0xFFFFE0B2, 0x11FFB74D),
  'afternoon': (0xFF4FC3F7, 0xFFE1F5FE, 0x00000000),
  'evening': (0xFF5C6BC0, 0xFFFFAB91, 0x22FF7043),
  'night': (0xFF0D1B3E, 0xFF283593, 0x66000030),
};

Paint _solid(int argb) => Paint()..color = Color(argb);

Paint _stroke(int argb, double width) => Paint()
  ..color = Color(argb)
  ..style = PaintingStyle.stroke
  ..strokeWidth = math.max(1, width)
  ..strokeCap = StrokeCap.round;

Paint _gradient(Rect area, int top, int bottom) => Paint()
  ..shader = LinearGradient(
    begin: Alignment.topCenter,
    end: Alignment.bottomCenter,
    colors: [Color(top), Color(bottom)],
  ).createShader(area);

Path _polygon(List<Offset> points) {
  final path = Path()..moveTo(points.first.dx, points.first.dy);
  for (final point in points.skip(1)) {
    path.lineTo(point.dx, point.dy);
  }
  return path..close();
}

/// Draws the first-person view of [panorama] for a viewer facing [heading].
void paintPanorama(
  Canvas canvas,
  Size size,
  Panorama panorama, {
  required double heading,
  required String timeOfDay,
  double fov = lookAroundFov,
  SquareOffset offset = SquareOffset.zero,
}) {
  final sprites = spritesSeenFrom(panorama, offset);
  final w = size.width;
  final h = size.height;
  final horizon = h * 0.56;
  final sky = _skies[timeOfDay] ?? _skies['afternoon']!;

  canvas.save();
  canvas.clipRect(Offset.zero & size);

  final skyArea = Rect.fromLTWH(0, 0, w, horizon + 1);
  canvas.drawRect(skyArea, _gradient(skyArea, sky.$1, sky.$2));
  _paintSky(canvas, size, horizon, heading, fov, timeOfDay);

  _paintHills(canvas, size, horizon, heading, fov,
      color: panorama.farHills,
      height: panorama.hillHeight * 0.75,
      cycles: 3,
      phase: panorama.phase);
  _paintHills(canvas, size, horizon, heading, fov,
      color: panorama.nearHills,
      height: panorama.hillHeight,
      cycles: 5,
      phase: panorama.phase + 2);

  final ground = Rect.fromLTWH(0, horizon, w, h - horizon);
  canvas.drawRect(
    ground,
    _gradient(ground, panorama.groundTop, panorama.groundBottom),
  );

  // Lakes, water and trails lie on the ground, so they go under every object.
  for (final sprite in sprites.where(_isGroundFeature)) {
    _paintSprite(canvas, size, horizon, heading, fov, sprite);
  }
  for (final sprite in sprites.where((s) => !_isGroundFeature(s))) {
    _paintSprite(canvas, size, horizon, heading, fov, sprite);
  }

  canvas.drawRect(Offset.zero & size, _solid(sky.$3));
  canvas.restore();
}

bool _isGroundFeature(Sprite sprite) =>
    sprite.kind == SpriteKind.lake ||
    sprite.kind == SpriteKind.water ||
    sprite.kind == SpriteKind.trail;

void _paintSky(
  Canvas canvas,
  Size size,
  double horizon,
  double heading,
  double fov,
  String timeOfDay,
) {
  final w = size.width;

  if (timeOfDay == 'night') {
    final random = math.Random(7);
    for (var i = 0; i < 60; i++) {
      final azimuth = random.nextDouble() * 360;
      final elevation = 0.1 + random.nextDouble() * 0.85;
      final x = screenX(azimuth, heading, fov, w);
      final y = horizon * (1 - elevation);
      canvas.drawCircle(Offset(x, y), 0.8 + random.nextDouble() * 0.8, _solid(0xCCFFFFFF));
    }
  }

  final (azimuth, elevation, color, glow) = switch (timeOfDay) {
    'morning' => (100.0, 0.25, 0xFFFFF176, 0x55FFF59D),
    'evening' => (270.0, 0.12, 0xFFFFB74D, 0x55FF8A65),
    'night' => (40.0, 0.6, 0xFFF5F5DC, 0x33FFFFFF),
    _ => (200.0, 0.7, 0xFFFFF59D, 0x44FFFFFF),
  };
  final centre = Offset(
    screenX(azimuth, heading, fov, w),
    horizon * (1 - elevation),
  );
  canvas.drawCircle(centre, size.height * 0.09, _solid(glow));
  canvas.drawCircle(centre, size.height * 0.045, _solid(color));
}

void _paintHills(
  Canvas canvas,
  Size size,
  double horizon,
  double heading,
  double fov, {
  required int color,
  required double height,
  required int cycles,
  required double phase,
}) {
  final w = size.width;
  final h = size.height;
  // Whole numbers of cycles over 360 degrees keep the hills joined all the way round.
  final k1 = 2 * math.pi * cycles / 360;
  final k2 = 2 * math.pi * (cycles * 2 + 1) / 360;

  final path = Path()..moveTo(0, horizon);
  for (var x = 0.0; x <= w + 3; x += 3) {
    final azimuth = heading + (x - w / 2) / w * fov;
    final wave = math.sin(azimuth * k1 + phase) + 0.5 * math.sin(azimuth * k2 + phase * 1.7);
    final lift = 0.02 + height * (0.5 + 0.5 * wave / 1.5);
    path.lineTo(x, horizon - h * lift);
  }
  path
    ..lineTo(w + 3, horizon)
    ..close();
  canvas.drawPath(path, _solid(color));
}

void _paintSprite(
  Canvas canvas,
  Size size,
  double horizon,
  double heading,
  double fov,
  Sprite sprite,
) {
  final w = size.width;
  final h = size.height;
  final angle = angleFromHeading(sprite.azimuth, heading);
  if (angle.abs() > fov / 2 + sprite.widthDegrees / 2 + 12) return;

  final x = screenX(sprite.azimuth, heading, fov, w);
  final y = horizon + (1 - sprite.distance) * (h - horizon) * 0.8;
  final scale = 1 - 0.8 * sprite.distance;
  final height = h * 0.45 * sprite.size * scale;
  final widthPx = sprite.widthDegrees / fov * w;

  switch (sprite.kind) {
    case SpriteKind.pine:
      _pine(canvas, x, y, height, sprite.variant);
    case SpriteKind.cottage:
      _cottage(canvas, x, y, height * 0.7, sprite.variant);
    case SpriteKind.windmill:
      _windmill(canvas, x, y, height * 1.1, sprite.variant);
    case SpriteKind.lighthouse:
      _lighthouse(canvas, x, y, height * 1.2);
    case SpriteKind.boat:
      _boat(canvas, x, y, height * 0.6);
    case SpriteKind.lookoutTower:
      _lookoutTower(canvas, x, y, height * 1.1);
    case SpriteKind.clockTower:
      _clockTower(canvas, x, y, height * 1.2);
    case SpriteKind.fountain:
      _fountain(canvas, x, y, height * 0.5);
    case SpriteKind.flower:
      _flower(canvas, x, y, height * 0.18, sprite.variant);
    case SpriteKind.lake:
      _lake(canvas, x, y, widthPx, (h - horizon) * 0.35 * scale);
    case SpriteKind.water:
      _water(canvas, x, horizon, y, widthPx);
    case SpriteKind.trail:
      _trail(canvas, x, horizon, h, w);
  }
}

void _shadow(Canvas canvas, double x, double y, double rx, double ry) {
  canvas.drawOval(
    Rect.fromCenter(center: Offset(x, y), width: rx * 2, height: ry * 2),
    _solid(0x33000000),
  );
}

void _pine(Canvas canvas, double x, double y, double hp, int variant) {
  _shadow(canvas, x, y, hp * 0.22, hp * 0.04);
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.035, y - hp * 0.2, hp * 0.07, hp * 0.2),
    _solid(0xFF6D4C41),
  );
  const palettes = [
    [0xFF2E7D32, 0xFF388E3C, 0xFF43A047],
    [0xFF1B5E20, 0xFF2E7D32, 0xFF388E3C],
    [0xFF33691E, 0xFF558B2F, 0xFF689F38],
  ];
  final colors = palettes[variant % 3];
  for (var i = 0; i < 3; i++) {
    final top = y - hp + i * hp * 0.2;
    final half = hp * (0.16 + i * 0.07);
    canvas.drawPath(
      _polygon([
        Offset(x - half, top + hp * 0.36),
        Offset(x, top),
        Offset(x + half, top + hp * 0.36),
      ]),
      _solid(colors[i]),
    );
  }
}

void _cottage(Canvas canvas, double x, double y, double hp, int variant) {
  const walls = [0xFFFFE0B2, 0xFFFFF3E0, 0xFFB3E5FC, 0xFFF8BBD0];
  const roofs = [0xFFC62828, 0xFF5D4037, 0xFF455A64, 0xFFD84315];
  final width = hp * 1.25;
  final wallHeight = hp * 0.55;
  _shadow(canvas, x, y, width * 0.6, hp * 0.04);
  canvas.drawRect(
    Rect.fromLTWH(x - width / 2, y - wallHeight, width, wallHeight),
    _solid(walls[variant % walls.length]),
  );
  canvas.drawPath(
    _polygon([
      Offset(x - width * 0.6, y - wallHeight),
      Offset(x, y - hp),
      Offset(x + width * 0.6, y - wallHeight),
    ]),
    _solid(roofs[(variant ~/ 4) % roofs.length]),
  );
  canvas.drawRect(
    Rect.fromLTWH(x + width * 0.22, y - hp * 0.95, width * 0.1, hp * 0.3),
    _solid(0xFF6D4C41),
  );
  canvas.drawRect(
    Rect.fromLTWH(x - width * 0.09, y - wallHeight * 0.65, width * 0.18, wallHeight * 0.65),
    _solid(0xFF6D4C41),
  );
  for (final dx in [-0.34, 0.2]) {
    canvas.drawRect(
      Rect.fromLTWH(x + width * dx, y - wallHeight * 0.75, width * 0.14, wallHeight * 0.3),
      _solid(0xFF90CAF9),
    );
  }
}

void _windmill(Canvas canvas, double x, double y, double hp, int variant) {
  _shadow(canvas, x, y, hp * 0.25, hp * 0.04);
  canvas.drawPath(
    _polygon([
      Offset(x - hp * 0.2, y),
      Offset(x - hp * 0.12, y - hp * 0.6),
      Offset(x + hp * 0.12, y - hp * 0.6),
      Offset(x + hp * 0.2, y),
    ]),
    _gradient(Rect.fromLTWH(x - hp * 0.2, y - hp * 0.6, hp * 0.4, hp * 0.6), 0xFFEFEBE9, 0xFFBCAAA4),
  );
  canvas.drawPath(
    _polygon([
      Offset(x - hp * 0.15, y - hp * 0.6),
      Offset(x, y - hp * 0.78),
      Offset(x + hp * 0.15, y - hp * 0.6),
    ]),
    _solid(0xFF8D6E63),
  );
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.04, y - hp * 0.17, hp * 0.08, hp * 0.17),
    _solid(0xFF6D4C41),
  );

  final hub = Offset(x, y - hp * 0.66);
  final turn = (variant % 8) * math.pi / 16;
  for (var i = 0; i < 4; i++) {
    canvas.save();
    canvas.translate(hub.dx, hub.dy);
    canvas.rotate(turn + i * math.pi / 2);
    final blade = Rect.fromLTWH(hp * 0.02, -hp * 0.035, hp * 0.45, hp * 0.07);
    canvas.drawRect(blade, _solid(0xFFF5F0E1));
    canvas.drawRect(blade, _stroke(0xFF795548, hp * 0.012));
    canvas.restore();
  }
  canvas.drawCircle(hub, hp * 0.03, _solid(0xFF5D4037));
}

void _lighthouse(Canvas canvas, double x, double y, double hp) {
  _shadow(canvas, x, y, hp * 0.14, hp * 0.03);
  final tower = _polygon([
    Offset(x - hp * 0.09, y),
    Offset(x - hp * 0.06, y - hp * 0.7),
    Offset(x + hp * 0.06, y - hp * 0.7),
    Offset(x + hp * 0.09, y),
  ]);
  canvas.drawPath(tower, _solid(0xFFFFFFFF));
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.08, y - hp * 0.5, hp * 0.16, hp * 0.12),
    _solid(0xFFE53935),
  );
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.08, y - hp * 0.28, hp * 0.16, hp * 0.1),
    _solid(0xFFE53935),
  );
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.06, y - hp * 0.82, hp * 0.12, hp * 0.12),
    _solid(0xFFFFF176),
  );
  canvas.drawPath(
    _polygon([
      Offset(x - hp * 0.09, y - hp * 0.82),
      Offset(x, y - hp * 0.95),
      Offset(x + hp * 0.09, y - hp * 0.82),
    ]),
    _solid(0xFFE53935),
  );
}

void _boat(Canvas canvas, double x, double y, double hp) {
  canvas.drawOval(
    Rect.fromCenter(center: Offset(x, y + hp * 0.05), width: hp * 1.6, height: hp * 0.14),
    _solid(0x55FFFFFF),
  );
  canvas.drawLine(Offset(x, y - hp * 0.1), Offset(x, y - hp * 1.1), _stroke(0xFF4E342E, hp * 0.04));
  canvas.drawPath(
    _polygon([
      Offset(x + hp * 0.06, y - hp * 1.05),
      Offset(x + hp * 0.06, y - hp * 0.25),
      Offset(x + hp * 0.6, y - hp * 0.25),
    ]),
    _solid(0xFFFFFFFF),
  );
  canvas.drawPath(
    _polygon([
      Offset(x - hp * 0.7, y - hp * 0.15),
      Offset(x + hp * 0.7, y - hp * 0.15),
      Offset(x + hp * 0.5, y + hp * 0.12),
      Offset(x - hp * 0.5, y + hp * 0.12),
    ]),
    _solid(0xFF8D6E63),
  );
}

void _lookoutTower(Canvas canvas, double x, double y, double hp) {
  _shadow(canvas, x, y, hp * 0.2, hp * 0.03);
  for (final dx in [-0.12, 0.12]) {
    canvas.drawLine(
      Offset(x + hp * dx, y),
      Offset(x + hp * dx * 0.7, y - hp * 0.55),
      _stroke(0xFF5D4037, hp * 0.035),
    );
  }
  canvas.drawLine(Offset(x - hp * 0.12, y), Offset(x + hp * 0.08, y - hp * 0.4), _stroke(0xFF5D4037, hp * 0.02));
  canvas.drawRect(
    Rect.fromLTWH(x - hp * 0.14, y - hp * 0.72, hp * 0.28, hp * 0.17),
    _solid(0xFF8D6E63),
  );
  for (final dx in [-0.09, 0.03]) {
    canvas.drawRect(
      Rect.fromLTWH(x + hp * dx, y - hp * 0.68, hp * 0.06, hp * 0.07),
      _solid(0xFF90CAF9),
    );
  }
  canvas.drawPath(
    _polygon([
      Offset(x - hp * 0.19, y - hp * 0.72),
      Offset(x, y - hp * 0.88),
      Offset(x + hp * 0.19, y - hp * 0.72),
    ]),
    _solid(0xFFC62828),
  );
  canvas.drawLine(Offset(x, y - hp * 0.88), Offset(x, y - hp * 1.0), _stroke(0xFF4E342E, hp * 0.015));
  canvas.drawPath(
    _polygon([
      Offset(x, y - hp),
      Offset(x + hp * 0.1, y - hp * 0.96),
      Offset(x, y - hp * 0.92),
    ]),
    _solid(0xFFFFEB3B),
  );
}

void _clockTower(Canvas canvas, double x, double y, double hp) {
  _shadow(canvas, x, y, hp * 0.2, hp * 0.03);
  final width = hp * 0.26;
  canvas.drawRect(
    Rect.fromLTWH(x - width / 2, y - hp * 0.75, width, hp * 0.75),
    _solid(0xFFA1887F),
  );
  canvas.drawRect(
    Rect.fromLTWH(x - width / 2, y - hp * 0.75, width, hp * 0.04),
    _solid(0xFF8D6E63),
  );
  canvas.drawPath(
    _polygon([
      Offset(x - width * 0.65, y - hp * 0.74),
      Offset(x, y - hp),
      Offset(x + width * 0.65, y - hp * 0.74),
    ]),
    _solid(0xFF6D4C41),
  );
  final face = Offset(x, y - hp * 0.58);
  canvas.drawCircle(face, hp * 0.085, _solid(0xFFFFFFFF));
  canvas.drawCircle(face, hp * 0.085, _stroke(0xFF5D4037, hp * 0.012));
  canvas.drawLine(face, face.translate(0, -hp * 0.06), _stroke(0xFF3E2723, hp * 0.012));
  canvas.drawLine(face, face.translate(hp * 0.045, hp * 0.01), _stroke(0xFF3E2723, hp * 0.012));
}

void _fountain(Canvas canvas, double x, double y, double hp) {
  _shadow(canvas, x, y, hp * 0.9, hp * 0.12);
  canvas.drawOval(
    Rect.fromCenter(center: Offset(x, y - hp * 0.1), width: hp * 1.6, height: hp * 0.4),
    _solid(0xFFB0BEC5),
  );
  canvas.drawOval(
    Rect.fromCenter(center: Offset(x, y - hp * 0.14), width: hp * 1.35, height: hp * 0.3),
    _solid(0xFF4FC3F7),
  );
  canvas.drawLine(Offset(x, y - hp * 0.1), Offset(x, y - hp * 0.75), _stroke(0xFFB0BEC5, hp * 0.1));
  for (final dx in [-1.0, 1.0]) {
    final arc = Path()
      ..moveTo(x, y - hp * 0.75)
      ..quadraticBezierTo(x + dx * hp * 0.35, y - hp * 0.8, x + dx * hp * 0.5, y - hp * 0.2);
    canvas.drawPath(arc, _stroke(0xCC81D4FA, hp * 0.04)..style = PaintingStyle.stroke);
  }
}

void _flower(Canvas canvas, double x, double y, double hp, int variant) {
  const heads = [0xFFF48FB1, 0xFFFFFFFF, 0xFFFFF176, 0xFFCE93D8];
  canvas.drawLine(Offset(x, y), Offset(x, y - hp), _stroke(0xFF558B2F, hp * 0.12));
  canvas.drawCircle(Offset(x, y - hp), hp * 0.22, _solid(heads[variant % heads.length]));
}

void _lake(Canvas canvas, double x, double y, double width, double band) {
  final area = Rect.fromLTWH(x - width / 2, y - band, width, band);
  canvas.drawOval(area.inflate(band * 0.05), _solid(0xFFE6D5A8));
  canvas.drawOval(area, _gradient(area, 0xFF81D4FA, 0xFF0288D1));
  for (var i = 0; i < 5; i++) {
    final ripple = Rect.fromLTWH(
      area.left + width * (0.15 + i * 0.15),
      area.top + band * (0.25 + (i % 3) * 0.2),
      width * 0.12,
      band * 0.08,
    );
    canvas.drawArc(ripple, 0.2, 2.7, false, _stroke(0x99FFFFFF, band * 0.03));
  }
}

void _water(Canvas canvas, double x, double horizon, double y, double width) {
  final area = Rect.fromLTRB(x - width / 2, horizon, x + width / 2, y);
  canvas.drawRect(area, _gradient(area, 0xFF81D4FA, 0xFF0277BD));
  for (var i = 0; i < 8; i++) {
    final ripple = Rect.fromLTWH(
      area.left + width * (0.05 + i * 0.12),
      horizon + (y - horizon) * (0.2 + (i % 4) * 0.2),
      width * 0.08,
      (y - horizon) * 0.06,
    );
    canvas.drawArc(ripple, 0.2, 2.7, false, _stroke(0x88FFFFFF, (y - horizon) * 0.03));
  }
}

void _trail(Canvas canvas, double x, double horizon, double h, double w) {
  canvas.drawPath(
    _polygon([
      Offset(x - 3, horizon),
      Offset(x + 3, horizon),
      Offset(x + w * 0.14, h),
      Offset(x - w * 0.14, h),
    ]),
    _solid(0xCCE6CFA0),
  );
}
