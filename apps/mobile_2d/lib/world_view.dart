import 'package:material_ui/material_ui.dart';

import 'scene.dart';
import 'squares.dart';

/// What a world view needs to show: where you are and the scenes seen so far.
///
/// A real map can be added later by supplying another [WorldViewBuilder] that
/// uses the same state. Any tile source must first pass a privacy review,
/// because map tile requests reveal the area to the tile server.
class WorldState {
  const WorldState({required this.current, required this.visited});

  /// The square you are in, or null before the first position.
  final SquareId? current;

  /// Scenes by square. Squares not in this map are unexplored.
  final Map<SquareId, Scene> visited;
}

typedef WorldViewBuilder = Widget Function(
  BuildContext context,
  WorldState state,
);

/// The default world view: scenery drawn with Flutter, no network, no tiles.
Widget drawnWorldViewBuilder(BuildContext context, WorldState state) =>
    DrawnWorldView(state: state);

class DrawnWorldView extends StatelessWidget {
  const DrawnWorldView({super.key, required this.state, this.radius = 2});

  final WorldState state;

  /// Squares shown on each side of the current one.
  final int radius;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: 'Scenery of the squares around you',
      child: ClipRRect(
        borderRadius: BorderRadius.circular(12),
        child: AspectRatio(
          aspectRatio: 1,
          child: CustomPaint(
            painter: _WorldPainter(state: state, radius: radius),
          ),
        ),
      ),
    );
  }
}

class _WorldPainter extends CustomPainter {
  const _WorldPainter({required this.state, required this.radius});

  final WorldState state;
  final int radius;

  static const _fog = Color(0xFFECEFF1);
  static const _gridLine = Color(0x22000000);
  static const _highlight = Color(0xFF1565C0);
  static const _marker = Color(0xFFD32F2F);

  @override
  void paint(Canvas canvas, Size size) {
    final center = state.current ?? const SquareId(0, 0);
    final rows = visibleSquares(center, radius);
    final cell = size.width / (radius * 2 + 1);
    final gridLine = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1
      ..color = _gridLine;

    for (var row = 0; row < rows.length; row++) {
      for (var col = 0; col < rows[row].length; col++) {
        final rect = Rect.fromLTWH(col * cell, row * cell, cell, cell);
        final scene = state.visited[rows[row][col]];
        if (scene == null) {
          canvas.drawRect(rect, Paint()..color = _fog);
        } else {
          _paintScenery(canvas, rect, scene.setting);
        }
        canvas.drawRect(rect, gridLine);
      }
    }

    if (state.current != null) {
      final rect = Rect.fromLTWH(radius * cell, radius * cell, cell, cell);
      canvas.drawRect(
        rect.deflate(1.5),
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 3
          ..color = _highlight,
      );
      canvas.drawCircle(
        rect.center,
        cell * 0.16,
        Paint()..color = const Color(0xFFFFFFFF),
      );
      canvas.drawCircle(rect.center, cell * 0.12, Paint()..color = _marker);
    }
  }

  @override
  bool shouldRepaint(_WorldPainter oldDelegate) => true;
}

Paint _fill(int color) => Paint()..color = Color(color);

void _paintScenery(Canvas canvas, Rect r, SceneSetting setting) {
  Offset at(double fx, double fy) =>
      Offset(r.left + r.width * fx, r.top + r.height * fy);
  Rect box(double fx, double fy, double fw, double fh) => Rect.fromLTWH(
    r.left + r.width * fx,
    r.top + r.height * fy,
    r.width * fw,
    r.height * fh,
  );
  Path triangle(Offset a, Offset b, Offset c) => Path()
    ..moveTo(a.dx, a.dy)
    ..lineTo(b.dx, b.dy)
    ..lineTo(c.dx, c.dy)
    ..close();
  final stroke = Paint()
    ..style = PaintingStyle.stroke
    ..strokeWidth = (r.width * 0.05).clamp(1.0, 4.0)
    ..strokeCap = StrokeCap.round;

  switch (setting) {
    case SceneSetting.lakesideVillage:
      canvas.drawRect(r, _fill(0xFFAED581));
      canvas.drawOval(box(0.08, 0.5, 0.84, 0.42), _fill(0xFF4FC3F7));
      canvas.drawRect(box(0.14, 0.2, 0.26, 0.2), _fill(0xFFFFCC80));
      canvas.drawPath(
        triangle(at(0.1, 0.2), at(0.27, 0.05), at(0.44, 0.2)),
        _fill(0xFFD84315),
      );
      canvas.drawRect(box(0.62, 0.25, 0.22, 0.17), _fill(0xFFFFCC80));
      canvas.drawPath(
        triangle(at(0.58, 0.25), at(0.73, 0.1), at(0.88, 0.25)),
        _fill(0xFFD84315),
      );
    case SceneSetting.pineForest:
      canvas.drawRect(r, _fill(0xFF81C784));
      for (final fx in [0.2, 0.5, 0.8]) {
        final fy = fx == 0.5 ? 0.1 : 0.3;
        canvas.drawRect(box(fx - 0.03, fy + 0.5, 0.06, 0.15), _fill(0xFF6D4C41));
        canvas.drawPath(
          triangle(at(fx - 0.16, fy + 0.52), at(fx, fy), at(fx + 0.16, fy + 0.52)),
          _fill(0xFF2E7D32),
        );
      }
    case SceneSetting.stoneHarbour:
      canvas.drawRect(r, _fill(0xFF4FC3F7));
      canvas.drawRect(box(0, 0.78, 1, 0.22), _fill(0xFF9E9E9E));
      canvas.drawRect(box(0.62, 0.55, 0.1, 0.25), _fill(0xFFBDBDBD));
      canvas.drawPath(
        triangle(at(0.2, 0.55), at(0.2, 0.2), at(0.45, 0.55)),
        _fill(0xFFFFFFFF),
      );
      canvas.drawPath(
        Path()
          ..moveTo(r.left + r.width * 0.12, r.top + r.height * 0.55)
          ..lineTo(r.left + r.width * 0.52, r.top + r.height * 0.55)
          ..lineTo(r.left + r.width * 0.44, r.top + r.height * 0.7)
          ..lineTo(r.left + r.width * 0.2, r.top + r.height * 0.7)
          ..close(),
        _fill(0xFF8D6E63),
      );
    case SceneSetting.windmillMeadow:
      canvas.drawRect(r, _fill(0xFFDCE775));
      canvas.drawPath(
        Path()
          ..moveTo(r.left + r.width * 0.38, r.top + r.height * 0.9)
          ..lineTo(r.left + r.width * 0.45, r.top + r.height * 0.35)
          ..lineTo(r.left + r.width * 0.55, r.top + r.height * 0.35)
          ..lineTo(r.left + r.width * 0.62, r.top + r.height * 0.9)
          ..close(),
        _fill(0xFFBCAAA4),
      );
      stroke.color = const Color(0xFF795548);
      final hub = at(0.5, 0.33);
      canvas.drawLine(hub, at(0.25, 0.08), stroke);
      canvas.drawLine(hub, at(0.75, 0.58), stroke);
      canvas.drawLine(hub, at(0.75, 0.08), stroke);
      canvas.drawLine(hub, at(0.25, 0.58), stroke);
    case SceneSetting.lookoutHill:
      canvas.drawRect(r, _fill(0xFF8BC34A));
      canvas.drawOval(box(-0.1, 0.4, 1.2, 0.8), _fill(0xFF689F38));
      canvas.drawRect(box(0.44, 0.15, 0.12, 0.35), _fill(0xFF8D6E63));
      canvas.drawRect(box(0.38, 0.08, 0.24, 0.1), _fill(0xFF5D4037));
    case SceneSetting.villageSquare:
      canvas.drawRect(r, _fill(0xFFD7CCC8));
      canvas.drawRect(box(0.4, 0.2, 0.2, 0.6), _fill(0xFFA1887F));
      canvas.drawCircle(at(0.5, 0.35), r.width * 0.07, _fill(0xFFFFFFFF));
      canvas.drawPath(
        triangle(at(0.38, 0.2), at(0.5, 0.05), at(0.62, 0.2)),
        _fill(0xFF6D4C41),
      );
      canvas.drawRect(box(0.1, 0.65, 0.2, 0.2), _fill(0xFFFFCC80));
      canvas.drawRect(box(0.7, 0.65, 0.2, 0.2), _fill(0xFFFFCC80));
    case SceneSetting.unknown:
      canvas.drawRect(r, _fill(0xFFCFD8DC));
  }
}
