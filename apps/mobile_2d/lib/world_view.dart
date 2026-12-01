import 'package:flutter/gestures.dart';
import 'package:material_ui/material_ui.dart';

import 'scenery_painter.dart';
import 'scene.dart';
import 'squares.dart';
import 'world_camera.dart';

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

/// Takes a touch as soon as it lands on the map, so dragging the map does not
/// scroll the page behind it.
class _ImmediatePanRecognizer extends PanGestureRecognizer {
  @override
  void addAllowedPointer(PointerDownEvent event) {
    super.addAllowedPointer(event);
    resolve(GestureDisposition.accepted);
  }
}

class DrawnWorldView extends StatefulWidget {
  const DrawnWorldView({super.key, required this.state, this.radius = 2});

  final WorldState state;

  /// Squares shown on each side of the centre one.
  final int radius;

  @override
  State<DrawnWorldView> createState() => _DrawnWorldViewState();
}

class _DrawnWorldViewState extends State<DrawnWorldView> {
  WorldCamera _camera = const WorldCamera.following();

  void _pan(Offset delta, double cellSize) {
    final current = widget.state.current;
    setState(() {
      _camera = _camera.panned(
        current: current,
        dxCells: delta.dx / cellSize,
        dyCells: delta.dy / cellSize,
        known: widget.state.visited.keys,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    final state = widget.state;
    final current = state.current;

    return Semantics(
      label: 'Scenery of the squares around you. Drag to look at other squares.',
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          ClipRRect(
            borderRadius: BorderRadius.circular(12),
            child: AspectRatio(
              aspectRatio: 1,
              child: LayoutBuilder(
                builder: (context, constraints) {
                  final cellSize =
                      constraints.maxWidth / (widget.radius * 2 + 1);
                  return Stack(
                    fit: StackFit.expand,
                    children: [
                      RawGestureDetector(
                        gestures: {
                          _ImmediatePanRecognizer:
                              GestureRecognizerFactoryWithHandlers<
                                _ImmediatePanRecognizer
                              >(_ImmediatePanRecognizer.new, (recognizer) {
                                recognizer.onUpdate = (details) =>
                                    _pan(details.delta, cellSize);
                              }),
                        },
                        child: CustomPaint(
                          painter: _WorldPainter(
                            state: state,
                            radius: widget.radius,
                            centerLat: _camera.latCenter(current),
                            centerLon: _camera.lonCenter(current),
                          ),
                        ),
                      ),
                      if (!_camera.following)
                        Positioned(
                          top: 8,
                          right: 8,
                          child: FilledButton.tonalIcon(
                            onPressed: () => setState(
                              () => _camera = _camera.recentered(),
                            ),
                            icon: const Icon(Icons.my_location),
                            label: const Text('Recenter'),
                          ),
                        ),
                    ],
                  );
                },
              ),
            ),
          ),
          const SizedBox(height: 6),
          Text(
            'Drag the map to see squares you have visited.',
            style: Theme.of(context).textTheme.bodySmall,
          ),
        ],
      ),
    );
  }
}

class _WorldPainter extends CustomPainter {
  const _WorldPainter({
    required this.state,
    required this.radius,
    required this.centerLat,
    required this.centerLon,
  });

  final WorldState state;
  final int radius;

  /// The view centre, in squares.
  final double centerLat;
  final double centerLon;

  static const _gridLine = Color(0x22000000);
  static const _highlight = Color(0xFF1565C0);
  static const _marker = Color(0xFFD32F2F);

  @override
  void paint(Canvas canvas, Size size) {
    canvas.clipRect(Offset.zero & size);
    final cell = size.width / (radius * 2 + 1);
    final gridLine = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1
      ..color = _gridLine;

    Rect rectOf(int lat, int lon) => Rect.fromCenter(
      center: Offset(
        size.width / 2 + (lon - centerLon) * cell,
        size.height / 2 - (lat - centerLat) * cell,
      ),
      width: cell,
      height: cell,
    );

    final minLat = (centerLat - radius - 1).floor();
    final maxLat = (centerLat + radius + 1).ceil();
    final minLon = (centerLon - radius - 1).floor();
    final maxLon = (centerLon + radius + 1).ceil();

    for (var lat = maxLat; lat >= minLat; lat--) {
      for (var lon = minLon; lon <= maxLon; lon++) {
        final rect = rectOf(lat, lon);
        final seed = tileSeed(lat, lon);
        final scene = state.visited[SquareId(lat, lon)];
        if (scene == null) {
          paintFogTile(canvas, rect, seed);
        } else {
          paintSceneryTile(canvas, rect, scene.setting, seed);
        }
        canvas.drawRect(rect, gridLine);
      }
    }

    final current = state.current;
    if (current != null) {
      final rect = rectOf(current.latCell, current.lonCell);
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
