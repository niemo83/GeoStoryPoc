import 'dart:async';

import 'package:material_ui/material_ui.dart';

import 'compass_service.dart';
import 'debug_location_offset.dart';
import 'location_service.dart';
import 'look_around_view.dart';
import 'scene.dart';
import 'scene_client.dart';
import 'scenery_painter.dart';
import 'speech_service.dart';
import 'square_motion.dart';
import 'squares.dart';
import 'walk_session.dart';
import 'world_view.dart';

enum _Status { idle, loading, ready, failed }

class ExploreScreen extends StatefulWidget {
  const ExploreScreen({
    super.key,
    required this.locationService,
    required this.sceneClient,
    required this.speechService,
    this.clock = DateTime.now,
    this.debugOffset,
    this.worldViewBuilder = drawnWorldViewBuilder,
    this.maxFetchesPerWalk = WalkSession.defaultMaxFetchesPerWalk,
    this.compassService,
    this.motionService,
  });

  final LocationService locationService;
  final SceneClient sceneClient;
  final SpeechService speechService;
  final DateTime Function() clock;

  /// Shows test controls when set. Only passed in debug builds.
  final DebugLocationOffset? debugOffset;

  /// Draws the world around you. Replace it to try another view, such as a real map.
  final WorldViewBuilder worldViewBuilder;

  /// Cost limit for automatic scene requests per walk-mode run.
  final int maxFetchesPerWalk;

  /// Turns the look-around view with the phone. Null means dragging only.
  final CompassService? compassService;

  /// Moves you inside the look-around view as you walk. Null keeps you in the middle.
  final SquareMotionService? motionService;

  @override
  State<ExploreScreen> createState() => _ExploreScreenState();
}

class _ExploreScreenState extends State<ExploreScreen>
    with WidgetsBindingObserver {
  late final WalkSession _session = WalkSession(
    maxFetchesPerWalk: widget.maxFetchesPerWalk,
  );

  _Status _status = _Status.idle;
  Scene? _scene;
  String _lang = 'en';
  String? _message;
  String? _speechMessage;
  String? _walkMessage;
  SquareId? _currentSquare;

  bool _walking = false;
  StreamSubscription<RoundedPosition>? _walkSubscription;
  SquareId? _lastHandledSquare;
  bool _fetching = false;
  RoundedPosition? _queuedPosition;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _walkSubscription?.cancel();
    widget.speechService.stop();
    super.dispose();
  }

  /// Walk mode works only while the app is open: it stops when the app is hidden.
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (_walking &&
        (state == AppLifecycleState.paused ||
            state == AppLifecycleState.hidden)) {
      _stopWalk(
        'Walk mode stopped because the app went to the background. '
        'Turn it on again to continue.',
      );
    }
  }

  String _language() =>
      sceneLanguage(Localizations.localeOf(context).languageCode);

  // One-off scene for where you are now.
  Future<void> _explore() async {
    final lang = _language();
    setState(() {
      _status = _Status.loading;
      _message = null;
      _speechMessage = null;
    });
    await _stopSpeech();

    try {
      final position = await widget.locationService.currentPosition();
      if (!mounted) return;
      final square = SquareId.of(position);
      setState(() => _currentSquare = square);
      await _fetchScene(position, square, lang, automatic: false);
    } on LocationException catch (error) {
      _fail(_locationMessage(error.failure));
    }
  }

  Future<bool> _fetchScene(
    RoundedPosition position,
    SquareId square,
    String lang, {
    required bool automatic,
  }) async {
    try {
      final scene = await widget.sceneClient.fetchScene(
        SceneRequest(
          position: position,
          lang: lang,
          timeOfDay: timeOfDayFor(widget.clock()),
        ),
      );
      if (!mounted) return false;
      _session.record(square, scene, automatic: automatic);
      await _showScene(scene, lang);
      return true;
    } on SceneException catch (error) {
      _fail(_sceneMessage(error.failure));
      return false;
    }
  }

  Future<void> _showScene(Scene scene, String lang) async {
    setState(() {
      _status = _Status.ready;
      _scene = scene;
      _lang = lang;
      _message = null;
    });
    await _speak();
  }

  Future<void> _startWalk() async {
    setState(() => _walkMessage = null);
    try {
      final updates = await widget.locationService.positionUpdates();
      if (!mounted) return;
      _session.startWalk();
      _lastHandledSquare = null;
      _walkSubscription = updates.listen(
        _onPosition,
        onError: (Object _) =>
            _stopWalk('Position updates stopped. Turn walk mode on again.'),
      );
      setState(() => _walking = true);
    } on LocationException catch (error) {
      if (!mounted) return;
      setState(() => _walkMessage = _locationMessage(error.failure));
    }
  }

  void _stopWalk([String? message]) {
    _walkSubscription?.cancel();
    _walkSubscription = null;
    _queuedPosition = null;
    if (!mounted) return;
    setState(() {
      _walking = false;
      if (message != null) _walkMessage = message;
    });
  }

  void _onPosition(RoundedPosition position) {
    if (SquareId.of(position) == _lastHandledSquare) return;
    if (_fetching) {
      _queuedPosition = position;
      return;
    }
    unawaited(_enterSquare(position));
  }

  Future<void> _enterSquare(RoundedPosition position) async {
    if (!mounted) return;
    final square = SquareId.of(position);
    final lang = _language();
    _lastHandledSquare = square;
    setState(() {
      _currentSquare = square;
      _walkMessage = null;
    });

    // A square seen before needs no new request.
    final known = _session.sceneFor(square);
    if (known != null) {
      await _stopSpeech();
      await _showScene(known, lang);
      return;
    }

    if (_session.limitReached) {
      setState(() {
        _walkMessage =
            'Walk limit reached (${widget.maxFetchesPerWalk} new scenes). '
            'Turn walk mode off and on again to continue.';
      });
      return;
    }

    _fetching = true;
    setState(() {
      _status = _Status.loading;
      _message = null;
      _speechMessage = null;
    });
    await _stopSpeech();
    final fetched = await _fetchScene(position, square, lang, automatic: true);
    _fetching = false;
    // Let the next position update try this square again after a failure.
    if (!fetched) _lastHandledSquare = null;

    final next = _queuedPosition;
    _queuedPosition = null;
    if (next != null && mounted && _walking) _onPosition(next);
  }

  void _fail(String message) {
    if (!mounted) return;
    setState(() {
      _status = _Status.failed;
      _message = message;
    });
  }

  Future<void> _speak() async {
    final scene = _scene;
    if (scene == null) return;
    try {
      await widget.speechService.speak(scene.text, _lang);
    } on Exception {
      if (!mounted) return;
      setState(() {
        _speechMessage =
            'Speech is not available on this device. You can still read the scene.';
      });
    }
  }

  Future<void> _stopSpeech() async {
    try {
      await widget.speechService.stop();
    } on Exception {
      // Nothing is playing or speech is unavailable; there is nothing to stop.
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scene = _scene;
    final debugOffset = widget.debugOffset;
    final square = _currentSquare;
    final lookAroundSetting =
        square == null ? null : _session.sceneFor(square)?.setting;

    return Scaffold(
      appBar: AppBar(title: const Text('GeoStory')),
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              FilledButton.icon(
                onPressed: _status == _Status.loading ? null : _explore,
                icon: const Icon(Icons.explore),
                label: const Text('Explore here'),
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Walk mode'),
                subtitle: const Text(
                  'Get a new scene when you enter a new square. '
                  'Works only while the app is open.',
                ),
                value: _walking,
                onChanged: (on) {
                  if (on) {
                    _startWalk();
                  } else {
                    _stopWalk();
                  }
                },
              ),
              if (_walkMessage != null)
                Padding(
                  padding: const EdgeInsets.only(bottom: 8),
                  child: Text(
                    _walkMessage!,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: theme.colorScheme.error,
                    ),
                  ),
                ),
              Center(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 280),
                  child: widget.worldViewBuilder(
                    context,
                    WorldState(
                      current: _currentSquare,
                      visited: _session.visited,
                    ),
                  ),
                ),
              ),
              if (square != null && lookAroundSetting != null) ...[
                const SizedBox(height: 16),
                Text('Look around', style: theme.textTheme.titleMedium),
                const SizedBox(height: 8),
                LookAroundView(
                  setting: lookAroundSetting,
                  seed: tileSeed(square.latCell, square.lonCell),
                  timeOfDay: timeOfDayFor(widget.clock()),
                  compass: widget.compassService,
                  motion: widget.motionService,
                  showOffset: debugOffset != null,
                ),
              ],
              const SizedBox(height: 16),
              if (_status == _Status.loading)
                const Center(child: CircularProgressIndicator()),
              if (_status == _Status.failed && _message != null)
                Text(
                  _message!,
                  style: theme.textTheme.bodyLarge?.copyWith(
                    color: theme.colorScheme.error,
                  ),
                ),
              if (_status == _Status.ready && scene != null) ...[
                Text(scene.title, style: theme.textTheme.headlineSmall),
                const SizedBox(height: 12),
                Text(scene.text, style: theme.textTheme.bodyLarge),
                const SizedBox(height: 12),
                Align(
                  alignment: Alignment.centerLeft,
                  child: Chip(label: Text(scene.mood)),
                ),
                if (_speechMessage != null) ...[
                  const SizedBox(height: 12),
                  Text(_speechMessage!, style: theme.textTheme.bodyMedium),
                ],
                const SizedBox(height: 16),
                Row(
                  children: [
                    Expanded(
                      child: OutlinedButton.icon(
                        onPressed: _stopSpeech,
                        icon: const Icon(Icons.stop),
                        label: const Text('Stop'),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: OutlinedButton.icon(
                        onPressed: _speak,
                        icon: const Icon(Icons.replay),
                        label: const Text('Replay'),
                      ),
                    ),
                  ],
                ),
              ],
              if (debugOffset != null) ...[
                const SizedBox(height: 32),
                const Divider(),
                Text(
                  'Debug: test location, moved '
                  '${debugOffset.northMeters.round()} m north',
                  style: theme.textTheme.bodySmall,
                ),
                const SizedBox(height: 8),
                Row(
                  children: [
                    Expanded(
                      child: OutlinedButton(
                        onPressed: () => setState(debugOffset.moveNorth),
                        child: const Text('Move 150 m north'),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: OutlinedButton(
                        onPressed: () => setState(debugOffset.reset),
                        child: const Text('Reset'),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),
                Text(
                  'Debug: step inside the square '
                  '(${debugOffset.stepNorthMeters.round()} m north, '
                  '${debugOffset.stepEastMeters.round()} m east)',
                  style: theme.textTheme.bodySmall,
                ),
                const SizedBox(height: 8),
                Wrap(
                  spacing: 12,
                  runSpacing: 8,
                  children: [
                    OutlinedButton(
                      onPressed: () => setState(() => debugOffset.step(north: 1)),
                      child: const Text('Step 10 m north'),
                    ),
                    OutlinedButton(
                      onPressed: () => setState(() => debugOffset.step(east: 1)),
                      child: const Text('Step 10 m east'),
                    ),
                    OutlinedButton(
                      onPressed: () => setState(() => debugOffset.step(north: -1)),
                      child: const Text('Step 10 m south'),
                    ),
                    OutlinedButton(
                      onPressed: () => setState(() => debugOffset.step(east: -1)),
                      child: const Text('Step 10 m west'),
                    ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

String _locationMessage(LocationFailure failure) => switch (failure) {
  LocationFailure.permissionDenied =>
    'Location permission is needed to find a scene for your area. '
        'Please allow it and try again.',
  LocationFailure.permissionDeniedForever =>
    'Location permission is blocked. Turn it on for GeoStory in the '
        "phone's app settings, then try again.",
  LocationFailure.serviceDisabled =>
    'Location is turned off. Turn on GPS and try again.',
  LocationFailure.timeout =>
    'No GPS fix yet. Wait a moment, preferably outdoors, and try again.',
  LocationFailure.unavailable =>
    'Could not get your position. Try again, preferably outdoors.',
};

String _sceneMessage(SceneFailure failure) => switch (failure) {
  SceneFailure.network =>
    'Could not reach the story server. Check your connection and try again.',
  SceneFailure.server =>
    'The story server had a problem. Please try again in a moment.',
};
