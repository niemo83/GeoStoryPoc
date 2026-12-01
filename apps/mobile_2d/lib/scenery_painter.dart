import 'dart:math' as math;

import 'package:material_ui/material_ui.dart';

import 'scene.dart';

/// A stable number for a square. It makes decorations differ between tiles of
/// the same setting, and it never changes between repaints.
int tileSeed(int latCell, int lonCell) =>
    ((latCell * 73856093) ^ (lonCell * 19349663)) & 0x7fffffff;

/// Draws the scenery of one square inside [rect].
void paintSceneryTile(
  Canvas canvas,
  Rect rect,
  SceneSetting setting,
  int seed,
) {
  canvas.save();
  canvas.clipRect(rect);
  final tile = _Tile(canvas, rect, seed);
  switch (setting) {
    case SceneSetting.lakesideVillage:
      _lakeside(tile);
    case SceneSetting.pineForest:
      _pineForest(tile);
    case SceneSetting.stoneHarbour:
      _stoneHarbour(tile);
    case SceneSetting.windmillMeadow:
      _windmillMeadow(tile);
    case SceneSetting.lookoutHill:
      _lookoutHill(tile);
    case SceneSetting.villageSquare:
      _villageSquare(tile);
    case SceneSetting.unknown:
      _unknown(tile);
  }
  canvas.restore();
}

/// Draws a square that has not been explored yet: soft fog with a few clouds.
void paintFogTile(Canvas canvas, Rect rect, int seed) {
  canvas.save();
  canvas.clipRect(rect);
  final tile = _Tile(canvas, rect, seed);
  tile.gradient(rect, 0xFFECEFF1, 0xFFCFD8DC);
  for (var i = 0; i < 3; i++) {
    final box = tile.box(
      tile.random(0, 0.6),
      tile.random(0.05, 0.75),
      tile.random(0.3, 0.45),
      tile.random(0.12, 0.2),
    );
    canvas.drawOval(box, tile.solid(0x99FFFFFF));
  }
  canvas.restore();
}

/// Drawing helpers for one tile, with positions given as fractions of the tile.
class _Tile {
  _Tile(this.canvas, this.rect, int seed) : _random = math.Random(seed);

  final Canvas canvas;
  final Rect rect;
  final math.Random _random;

  double get w => rect.width;
  double get h => rect.height;

  Offset at(double fx, double fy) =>
      Offset(rect.left + w * fx, rect.top + h * fy);

  Rect box(double fx, double fy, double fw, double fh) =>
      Rect.fromLTWH(rect.left + w * fx, rect.top + h * fy, w * fw, h * fh);

  double random(double min, double max) =>
      min + _random.nextDouble() * (max - min);

  Paint solid(int argb) => Paint()..color = Color(argb);

  Paint line(int argb, double widthFraction) => Paint()
    ..color = Color(argb)
    ..style = PaintingStyle.stroke
    ..strokeWidth = math.max(1, w * widthFraction)
    ..strokeCap = StrokeCap.round;

  Paint shaded(Rect area, int top, int bottom) => Paint()
    ..shader = LinearGradient(
      begin: Alignment.topCenter,
      end: Alignment.bottomCenter,
      colors: [Color(top), Color(bottom)],
    ).createShader(area);

  void gradient(Rect area, int top, int bottom) =>
      canvas.drawRect(area, shaded(area, top, bottom));

  void shadow(Offset center, double rx, double ry) {
    canvas.drawOval(
      Rect.fromCenter(center: center, width: rx * 2, height: ry * 2),
      solid(0x33000000),
    );
  }

  Path polygon(List<Offset> points) {
    final path = Path()..moveTo(points.first.dx, points.first.dy);
    for (final point in points.skip(1)) {
      path.lineTo(point.dx, point.dy);
    }
    return path..close();
  }

  void grassTufts(int argb, int count) {
    for (var i = 0; i < count; i++) {
      final base = at(random(0.04, 0.96), random(0.08, 0.96));
      final stroke = line(argb, 0.012);
      canvas.drawLine(base, base.translate(-w * 0.02, -h * 0.04), stroke);
      canvas.drawLine(base, base.translate(w * 0.02, -h * 0.045), stroke);
    }
  }

  void ripples(int argb, int count, double top, double height) {
    for (var i = 0; i < count; i++) {
      final area = box(
        random(0.05, 0.7),
        top + random(0, height),
        random(0.15, 0.3),
        0.05,
      );
      canvas.drawArc(area, 0.2, 2.7, false, line(argb, 0.02));
    }
  }

  void cottage(double fx, double fy, double size, int wall, int roof) {
    final width = size;
    final height = size * 0.55;
    shadow(at(fx + width / 2, fy + size * 0.95), width * w * 0.6, h * 0.025);
    canvas.drawRect(box(fx, fy + size * 0.4, width, height), solid(wall));
    canvas.drawPath(
      polygon([
        at(fx - width * 0.1, fy + size * 0.42),
        at(fx + width / 2, fy),
        at(fx + width * 1.1, fy + size * 0.42),
      ]),
      solid(roof),
    );
    canvas.drawRect(
      box(fx + width * 0.72, fy + size * 0.08, width * 0.1, size * 0.22),
      solid(0xFF6D4C41),
    );
    canvas.drawRect(
      box(fx + width * 0.4, fy + size * 0.65, width * 0.2, size * 0.3),
      solid(0xFF6D4C41),
    );
    canvas.drawRect(
      box(fx + width * 0.12, fy + size * 0.55, width * 0.2, size * 0.18),
      solid(0xFF90CAF9),
    );
    canvas.drawRect(
      box(fx + width * 0.68, fy + size * 0.55, width * 0.2, size * 0.18),
      solid(0xFF90CAF9),
    );
  }

  void pine(double fx, double fy, double size) {
    shadow(at(fx, fy + size * 0.55), size * w * 0.35, h * 0.02);
    canvas.drawRect(
      box(fx - size * 0.05, fy + size * 0.42, size * 0.1, size * 0.14),
      solid(0xFF6D4C41),
    );
    const greens = [0xFF2E7D32, 0xFF388E3C, 0xFF4CAF50];
    for (var layer = 0; layer < 3; layer++) {
      final top = fy - size * 0.02 + layer * size * 0.17;
      final spread = size * (0.26 + layer * 0.07);
      canvas.drawPath(
        polygon([
          at(fx - spread, top + size * 0.26),
          at(fx, top),
          at(fx + spread, top + size * 0.26),
        ]),
        solid(greens[layer]),
      );
    }
  }
}

void _lakeside(_Tile t) {
  t.gradient(t.rect, 0xFFAED581, 0xFF7CB342);
  t.grassTufts(0xFF558B2F, 9);

  final lake = t.box(0.04, 0.46, 0.92, 0.5);
  t.canvas.drawOval(lake.inflate(t.w * 0.012), t.solid(0xFFE6D5A8));
  t.canvas.drawOval(lake, t.shaded(lake, 0xFF81D4FA, 0xFF0288D1));
  t.ripples(0x99FFFFFF, 3, 0.58, 0.22);

  t.canvas.drawRect(t.box(0.46, 0.47, 0.09, 0.22), t.solid(0xFF8D6E63));
  for (var i = 0; i < 4; i++) {
    final y = 0.5 + i * 0.055;
    t.canvas.drawLine(t.at(0.46, y), t.at(0.55, y), t.line(0xFF5D4037, 0.01));
  }

  for (final fx in [0.07, 0.86]) {
    for (var i = 0; i < 3; i++) {
      final base = t.at(fx + i * 0.025, t.random(0.74, 0.82));
      t.canvas.drawLine(
        base,
        base.translate(t.w * 0.005, -t.h * 0.1),
        t.line(0xFF33691E, 0.015),
      );
    }
  }

  t.cottage(0.08, 0.1, 0.3, 0xFFFFE0B2, 0xFFC62828);
  t.cottage(0.62, 0.16, 0.24, 0xFFFFF3E0, 0xFF5D4037);
}

void _pineForest(_Tile t) {
  t.gradient(t.rect, 0xFF81C784, 0xFF388E3C);
  t.grassTufts(0xFF1B5E20, 8);

  final trail = Path()
    ..moveTo(t.at(0.55, 1.05).dx, t.at(0.55, 1.05).dy)
    ..cubicTo(
      t.at(0.25, 0.8).dx,
      t.at(0.25, 0.8).dy,
      t.at(0.8, 0.5).dx,
      t.at(0.8, 0.5).dy,
      t.at(0.45, -0.05).dx,
      t.at(0.45, -0.05).dy,
    );
  t.canvas.drawPath(trail, t.line(0xFFE6CFA0, 0.13));

  final trees = <(double, double, double)>[
    for (var i = 0; i < 3; i++)
      (t.random(0.04, 0.26), t.random(0.12, 0.62) + i * 0.05, t.random(0.28, 0.4)),
    for (var i = 0; i < 3; i++)
      (t.random(0.72, 0.94), t.random(0.12, 0.62) + i * 0.05, t.random(0.28, 0.4)),
  ]..sort((a, b) => a.$2.compareTo(b.$2));
  for (final (x, y, size) in trees) {
    t.pine(x, y, size);
  }

  final rock = t.box(t.random(0.3, 0.5), t.random(0.78, 0.9), 0.09, 0.06);
  t.canvas.drawOval(rock, t.solid(0xFF90A4AE));
}

void _stoneHarbour(_Tile t) {
  t.gradient(t.rect, 0xFF4FC3F7, 0xFF0277BD);
  t.ripples(0x88FFFFFF, 5, 0.05, 0.6);

  t.canvas.drawRect(t.box(0, 0.8, 1, 0.2), t.solid(0xFF9E9E9E));
  t.canvas.drawRect(t.box(0, 0.8, 1, 0.025), t.solid(0xFFBDBDBD));
  for (var row = 0; row < 2; row++) {
    final y = 0.86 + row * 0.07;
    t.canvas.drawLine(t.at(0, y), t.at(1, y), t.line(0xFF757575, 0.008));
    for (var i = 0; i < 6; i++) {
      final x = (i + (row.isEven ? 0.3 : 0.8)) / 6;
      t.canvas.drawLine(
        t.at(x, y),
        t.at(x, y + 0.07),
        t.line(0xFF757575, 0.008),
      );
    }
  }

  t.canvas.drawRect(t.box(0.62, 0.3, 0.1, 0.52), t.solid(0xFF8D6E63));
  for (var i = 0; i < 6; i++) {
    final y = 0.34 + i * 0.075;
    t.canvas.drawLine(t.at(0.62, y), t.at(0.72, y), t.line(0xFF5D4037, 0.01));
  }
  t.canvas.drawCircle(t.at(0.62, 0.3), t.w * 0.025, t.solid(0xFF4E342E));
  t.canvas.drawCircle(t.at(0.72, 0.3), t.w * 0.025, t.solid(0xFF4E342E));

  for (final (fx, fy, size) in [
    (t.random(0.06, 0.14), t.random(0.4, 0.5), 0.3),
    (t.random(0.3, 0.38), t.random(0.14, 0.22), 0.2),
  ]) {
    t.shadow(t.at(fx + size * 0.5, fy + size * 0.48), size * t.w * 0.5, t.h * 0.012);
    t.canvas.drawLine(
      t.at(fx + size * 0.5, fy + size * 0.45),
      t.at(fx + size * 0.5, fy - size * 0.35),
      t.line(0xFF4E342E, 0.012),
    );
    t.canvas.drawPath(
      t.polygon([
        t.at(fx + size * 0.55, fy - size * 0.3),
        t.at(fx + size * 0.55, fy + size * 0.35),
        t.at(fx + size * 0.95, fy + size * 0.35),
      ]),
      t.solid(0xFFFFFFFF),
    );
    t.canvas.drawPath(
      t.polygon([
        t.at(fx, fy + size * 0.4),
        t.at(fx + size, fy + size * 0.4),
        t.at(fx + size * 0.82, fy + size * 0.62),
        t.at(fx + size * 0.18, fy + size * 0.62),
      ]),
      t.solid(0xFF8D6E63),
    );
  }

  t.canvas.drawPath(
    t.polygon([
      t.at(0.06, 0.8),
      t.at(0.1, 0.5),
      t.at(0.2, 0.5),
      t.at(0.24, 0.8),
    ]),
    t.solid(0xFFFFFFFF),
  );
  t.canvas.drawRect(t.box(0.085, 0.58, 0.135, 0.07), t.solid(0xFFE53935));
  t.canvas.drawRect(t.box(0.1, 0.42, 0.1, 0.08), t.solid(0xFFFFF176));
  t.canvas.drawPath(
    t.polygon([t.at(0.09, 0.42), t.at(0.15, 0.34), t.at(0.21, 0.42)]),
    t.solid(0xFFE53935),
  );
}

void _windmillMeadow(_Tile t) {
  t.gradient(t.rect, 0xFFDCE775, 0xFF9CCC65);
  t.canvas.drawOval(t.box(-0.2, 0.7, 1.4, 0.6), t.solid(0x558BC34A));
  t.grassTufts(0xFF689F38, 8);

  const heads = [0xFFF48FB1, 0xFFFFFFFF, 0xFFFFF176, 0xFFCE93D8];
  for (var i = 0; i < 12; i++) {
    final base = t.at(t.random(0.05, 0.95), t.random(0.5, 0.97));
    t.canvas.drawLine(
      base,
      base.translate(0, -t.h * 0.05),
      t.line(0xFF558B2F, 0.01),
    );
    t.canvas.drawCircle(
      base.translate(0, -t.h * 0.055),
      t.w * 0.022,
      t.solid(heads[i % heads.length]),
    );
  }

  t.shadow(t.at(0.5, 0.94), t.w * 0.2, t.h * 0.03);
  t.canvas.drawPath(
    t.polygon([
      t.at(0.35, 0.93),
      t.at(0.43, 0.42),
      t.at(0.57, 0.42),
      t.at(0.65, 0.93),
    ]),
    t.shaded(t.box(0.35, 0.42, 0.3, 0.5), 0xFFEFEBE9, 0xFFBCAAA4),
  );
  t.canvas.drawPath(
    t.polygon([t.at(0.4, 0.43), t.at(0.5, 0.25), t.at(0.6, 0.43)]),
    t.solid(0xFF8D6E63),
  );
  t.canvas.drawRect(t.box(0.46, 0.78, 0.08, 0.15), t.solid(0xFF6D4C41));

  final hub = t.at(0.5, 0.36);
  final turn = t.random(0, math.pi / 2);
  for (var i = 0; i < 4; i++) {
    t.canvas.save();
    t.canvas.translate(hub.dx, hub.dy);
    t.canvas.rotate(turn + i * math.pi / 2);
    final length = t.w * 0.34;
    final blade = Rect.fromLTWH(t.w * 0.02, -t.w * 0.035, length, t.w * 0.07);
    t.canvas.drawRect(blade, t.solid(0xFFF5F0E1));
    t.canvas.drawRect(
      blade,
      t.line(0xFF795548, 0.01)..style = PaintingStyle.stroke,
    );
    for (var rung = 1; rung < 4; rung++) {
      final x = blade.left + length * rung / 4;
      t.canvas.drawLine(
        Offset(x, blade.top),
        Offset(x, blade.bottom),
        t.line(0xFF795548, 0.008),
      );
    }
    t.canvas.restore();
  }
  t.canvas.drawCircle(hub, t.w * 0.03, t.solid(0xFF5D4037));
}

void _lookoutHill(_Tile t) {
  t.gradient(t.rect, 0xFFB3E5FC, 0xFFE1F5FE);
  for (var i = 0; i < 2; i++) {
    final cloud = t.box(t.random(0.05, 0.6), t.random(0.04, 0.2), 0.3, 0.1);
    t.canvas.drawOval(cloud, t.solid(0xDDFFFFFF));
  }

  final back = t.box(-0.3, 0.45, 1.1, 0.9);
  t.canvas.drawOval(back, t.shaded(back, 0xFF9CCC65, 0xFF689F38));
  final front = t.box(0.1, 0.32, 1.1, 1.0);
  t.canvas.drawOval(front, t.shaded(front, 0xFF7CB342, 0xFF558B2F));

  final path = Path()
    ..moveTo(t.at(0.35, 1.0).dx, t.at(0.35, 1.0).dy)
    ..quadraticBezierTo(
      t.at(0.8, 0.8).dx,
      t.at(0.8, 0.8).dy,
      t.at(0.62, 0.5).dx,
      t.at(0.62, 0.5).dy,
    );
  t.canvas.drawPath(path, t.line(0xFFE6CFA0, 0.07));

  for (var i = 0; i < 4; i++) {
    final bush = t.at(t.random(0.05, 0.85), t.random(0.62, 0.95));
    t.canvas.drawCircle(bush, t.w * 0.04, t.solid(0xFF33691E));
    t.canvas.drawCircle(
      bush.translate(t.w * 0.03, t.h * 0.01),
      t.w * 0.03,
      t.solid(0xFF2E7D32),
    );
  }

  t.shadow(t.at(0.62, 0.45), t.w * 0.14, t.h * 0.02);
  for (final fx in [0.55, 0.69]) {
    t.canvas.drawLine(
      t.at(fx, 0.46),
      t.at(fx + (fx < 0.6 ? 0.02 : -0.02), 0.22),
      t.line(0xFF5D4037, 0.02),
    );
  }
  t.canvas.drawRect(t.box(0.53, 0.14, 0.18, 0.1), t.solid(0xFF8D6E63));
  t.canvas.drawRect(t.box(0.57, 0.17, 0.04, 0.04), t.solid(0xFF90CAF9));
  t.canvas.drawRect(t.box(0.63, 0.17, 0.04, 0.04), t.solid(0xFF90CAF9));
  t.canvas.drawPath(
    t.polygon([t.at(0.5, 0.14), t.at(0.62, 0.05), t.at(0.74, 0.14)]),
    t.solid(0xFFC62828),
  );
  t.canvas.drawLine(t.at(0.62, 0.05), t.at(0.62, -0.03), t.line(0xFF4E342E, 0.01));
  t.canvas.drawPath(
    t.polygon([t.at(0.62, -0.03), t.at(0.7, 0.0), t.at(0.62, 0.03)]),
    t.solid(0xFFFFEB3B),
  );
}

void _villageSquare(_Tile t) {
  t.canvas.drawRect(t.rect, t.solid(0xFFD7CCC8));
  const cobbles = [0xFFCFC3BE, 0xFFE0D6D2, 0xFFC9BDB8];
  for (var row = 0; row < 7; row++) {
    for (var col = 0; col < 7; col++) {
      final shift = row.isEven ? 0.0 : 0.07;
      final stone = t.box(col / 7 + shift - 0.02, row / 7, 0.12, 0.12);
      t.canvas.drawRRect(
        RRect.fromRectAndRadius(stone, Radius.circular(t.w * 0.02)),
        t.solid(cobbles[(row * 3 + col + t.random(0, 3).floor()) % 3]),
      );
    }
  }

  const walls = [0xFFFFCC80, 0xFFB3E5FC, 0xFFF8BBD0];
  const roofs = [0xFFD84315, 0xFF455A64, 0xFF6D4C41];
  t.cottage(0.04, 0.6, 0.24, walls[t.random(0, 3).floor()], roofs[t.random(0, 3).floor()]);
  t.cottage(0.72, 0.6, 0.24, walls[t.random(0, 3).floor()], roofs[t.random(0, 3).floor()]);

  t.shadow(t.at(0.5, 0.5), t.w * 0.14, t.h * 0.025);
  t.canvas.drawRect(t.box(0.4, 0.14, 0.2, 0.36), t.solid(0xFFA1887F));
  t.canvas.drawRect(t.box(0.4, 0.14, 0.2, 0.03), t.solid(0xFF8D6E63));
  t.canvas.drawPath(
    t.polygon([t.at(0.37, 0.15), t.at(0.5, 0.0), t.at(0.63, 0.15)]),
    t.solid(0xFF6D4C41),
  );
  t.canvas.drawCircle(t.at(0.5, 0.29), t.w * 0.075, t.solid(0xFFFFFFFF));
  t.canvas.drawCircle(
    t.at(0.5, 0.29),
    t.w * 0.075,
    t.line(0xFF5D4037, 0.012)..style = PaintingStyle.stroke,
  );
  t.canvas.drawLine(t.at(0.5, 0.29), t.at(0.5, 0.235), t.line(0xFF3E2723, 0.012));
  t.canvas.drawLine(t.at(0.5, 0.29), t.at(0.54, 0.3), t.line(0xFF3E2723, 0.012));

  t.shadow(t.at(0.5, 0.74), t.w * 0.17, t.h * 0.03);
  t.canvas.drawOval(t.box(0.36, 0.64, 0.28, 0.12), t.solid(0xFFB0BEC5));
  t.canvas.drawOval(t.box(0.39, 0.655, 0.22, 0.085), t.solid(0xFF4FC3F7));
  t.canvas.drawLine(t.at(0.5, 0.7), t.at(0.5, 0.6), t.line(0xFFB0BEC5, 0.02));
  t.canvas.drawLine(t.at(0.5, 0.6), t.at(0.45, 0.67), t.line(0xCC81D4FA, 0.012));
  t.canvas.drawLine(t.at(0.5, 0.6), t.at(0.55, 0.67), t.line(0xCC81D4FA, 0.012));
}

void _unknown(_Tile t) {
  t.gradient(t.rect, 0xFFCFD8DC, 0xFFB0BEC5);
  for (var i = 0; i < 4; i++) {
    final x = 0.15 + i * 0.22;
    t.canvas.drawLine(t.at(x, 0.1), t.at(x - 0.2, 0.9), t.line(0x22FFFFFF, 0.04));
  }
}
