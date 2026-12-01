import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/scheduler.dart';
import 'package:material_ui/material_ui.dart';

import 'compass_service.dart';
import 'panorama.dart';
import 'panorama_painter.dart';
import 'scene.dart';
import 'square_motion.dart';

/// A first-person view of the current square. It turns with the phone's compass,
/// or by dragging when the compass is off or not available. When you walk, the
/// objects come closer or move past.
///
/// Compass direction is not a location. It is used only to draw the view and is
/// never stored or sent. The compass is read only while the app is open. The
/// same goes for where you stand inside the square, which is kept in memory only.
class LookAroundView extends StatefulWidget {
  const LookAroundView({
    super.key,
    required this.setting,
    required this.seed,
    required this.timeOfDay,
    this.compass,
    this.motion,
    this.showOffset = false,
  });

  final SceneSetting setting;

  /// Shows where you stand in the square as text, to check the movement. Only
  /// used in debug builds.
  final bool showOffset;

  /// Makes the arrangement of objects different for each square.
  final int seed;

  /// "morning", "afternoon", "evening" or "night"; sets the sky.
  final String timeOfDay;

  /// Null means the view can only be turned by dragging.
  final CompassService? compass;

  /// Moves you inside the square as you walk. Null keeps you in the middle.
  final SquareMotionService? motion;

  @override
  State<LookAroundView> createState() => _LookAroundViewState();
}

class _LookAroundViewState extends State<LookAroundView>
    with WidgetsBindingObserver, SingleTickerProviderStateMixin {
  /// How quickly the view glides to a new position: it covers most of the
  /// distance in about this many seconds.
  static const _glideSeconds = 0.3;

  StreamSubscription<double>? _subscription;
  StreamSubscription<SquareOffset>? _motionSubscription;
  SquareOffset _offset = SquareOffset.zero;
  SquareOffset _target = SquareOffset.zero;
  late final Ticker _glide = createTicker(_glideStep);
  Duration _lastGlideTime = Duration.zero;
  late bool _compassOn = widget.compass != null;
  late Panorama _panorama = panoramaFor(widget.setting, widget.seed);
  double _heading = 0;
  String? _message;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    if (_compassOn) _listen();
    _listenToMotion();
  }

  @override
  void didUpdateWidget(LookAroundView oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.setting != widget.setting || oldWidget.seed != widget.seed) {
      _panorama = panoramaFor(widget.setting, widget.seed);
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _subscription?.cancel();
    _motionSubscription?.cancel();
    _glide.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused ||
        state == AppLifecycleState.hidden) {
      _stopListening();
      _stopMotion();
    } else if (state == AppLifecycleState.resumed) {
      if (_compassOn && _subscription == null) _listen();
      if (_motionSubscription == null) _listenToMotion();
    }
  }

  void _listenToMotion() {
    final motion = widget.motion;
    if (motion == null) return;
    _motionSubscription = motion.offsets().listen(
      (next) {
        if (!mounted) return;
        _target = next;
        if (!_glide.isActive) {
          _lastGlideTime = Duration.zero;
          _glide.start();
        }
      },
      // Without a position the view simply stays in the middle of the square.
      onError: (Object _) => _stopMotion(),
    );
  }

  // Moves the view part of the way to where you are on every frame, so a new
  // position is a smooth walk and not a jump.
  void _glideStep(Duration elapsed) {
    final seconds = (elapsed - _lastGlideTime).inMicroseconds / 1e6;
    _lastGlideTime = elapsed;
    final amount = 1 - math.exp(-seconds / _glideSeconds);
    final next = smoothOffset(_offset, _target, amount);
    final arrived =
        (next.eastMeters - _target.eastMeters).abs() < 0.05 &&
        (next.northMeters - _target.northMeters).abs() < 0.05;
    setState(() => _offset = arrived ? _target : next);
    if (arrived) _glide.stop();
  }

  void _stopMotion() {
    _motionSubscription?.cancel();
    _motionSubscription = null;
  }

  void _listen() {
    final compass = widget.compass;
    if (compass == null) return;
    _subscription = compass.headings().listen(
      (heading) {
        if (mounted) setState(() => _heading = heading);
      },
      onError: (Object _) {
        _stopListening();
        if (!mounted) return;
        setState(() {
          _compassOn = false;
          _message = 'The compass is not available. Drag the view to look around.';
        });
      },
    );
  }

  void _stopListening() {
    _subscription?.cancel();
    _subscription = null;
  }

  void _setCompass(bool on) {
    setState(() {
      _compassOn = on;
      _message = null;
    });
    if (on) {
      _listen();
    } else {
      _stopListening();
    }
  }

  void _drag(double dx, double width) {
    // Dragging the view to the right turns you to the left.
    if (_compassOn) _setCompass(false);
    setState(() {
      _heading = (_heading - dx / width * lookAroundFov + 360) % 360;
    });
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final panorama = _panorama;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Semantics(
          label: 'First-person view of this square. '
              'Facing ${compassLabel(_heading)}.',
          child: ClipRRect(
            borderRadius: BorderRadius.circular(12),
            child: AspectRatio(
              aspectRatio: 16 / 10,
              child: LayoutBuilder(
                builder: (context, constraints) => GestureDetector(
                  onHorizontalDragUpdate: (details) =>
                      _drag(details.delta.dx, constraints.maxWidth),
                  child: CustomPaint(
                    painter: PanoramaPainter(
                      panorama: panorama,
                      heading: _heading,
                      timeOfDay: widget.timeOfDay,
                      offset: _offset,
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
        const SizedBox(height: 4),
        Row(
          children: [
            Expanded(
              child: Text(
                'Facing ${compassLabel(_heading)} (${_heading.round()}°)',
                style: theme.textTheme.bodyMedium,
              ),
            ),
            if (widget.compass != null) ...[
              const Text('Compass'),
              Switch(value: _compassOn, onChanged: _setCompass),
            ],
          ],
        ),
        if (widget.showOffset)
          Text(
            'Debug: ${_offsetText(_offset)}',
            style: theme.textTheme.bodySmall,
          ),
        Text(
          _message ??
              (_compassOn
                  ? 'Turn around to look around, or drag the view.'
                  : 'Drag the view to look around.'),
          style: theme.textTheme.bodySmall,
        ),
      ],
    );
  }
}

String _offsetText(SquareOffset offset) {
  final north = offset.northMeters.round();
  final east = offset.eastMeters.round();
  return 'you are ${north.abs()} m ${north >= 0 ? 'north' : 'south'} and '
      '${east.abs()} m ${east >= 0 ? 'east' : 'west'} of the middle of the square';
}

class PanoramaPainter extends CustomPainter {
  const PanoramaPainter({
    required this.panorama,
    required this.heading,
    required this.timeOfDay,
    required this.offset,
  });

  final Panorama panorama;
  final double heading;
  final String timeOfDay;
  final SquareOffset offset;

  @override
  void paint(Canvas canvas, Size size) => paintPanorama(
    canvas,
    size,
    panorama,
    heading: heading,
    timeOfDay: timeOfDay,
    offset: offset,
  );

  @override
  bool shouldRepaint(PanoramaPainter oldDelegate) =>
      oldDelegate.heading != heading ||
      oldDelegate.offset != offset ||
      oldDelegate.timeOfDay != timeOfDay ||
      oldDelegate.panorama != panorama;
}
