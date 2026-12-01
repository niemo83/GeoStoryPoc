import 'package:material_ui/material_ui.dart';

import 'debug_location_offset.dart';
import 'location_service.dart';
import 'scene.dart';
import 'scene_client.dart';
import 'speech_service.dart';

enum _Status { idle, loading, ready, failed }

class ExploreScreen extends StatefulWidget {
  const ExploreScreen({
    super.key,
    required this.locationService,
    required this.sceneClient,
    required this.speechService,
    this.clock = DateTime.now,
    this.debugOffset,
  });

  final LocationService locationService;
  final SceneClient sceneClient;
  final SpeechService speechService;
  final DateTime Function() clock;

  /// Shows test controls when set. Only passed in debug builds.
  final DebugLocationOffset? debugOffset;

  @override
  State<ExploreScreen> createState() => _ExploreScreenState();
}

class _ExploreScreenState extends State<ExploreScreen> {
  _Status _status = _Status.idle;
  Scene? _scene;
  String _lang = 'en';
  String? _message;
  String? _speechMessage;

  Future<void> _explore() async {
    final lang = sceneLanguage(Localizations.localeOf(context).languageCode);
    setState(() {
      _status = _Status.loading;
      _message = null;
      _speechMessage = null;
    });
    await _stopSpeech();

    try {
      final position = await widget.locationService.currentPosition();
      final scene = await widget.sceneClient.fetchScene(
        SceneRequest(
          position: position,
          lang: lang,
          timeOfDay: timeOfDayFor(widget.clock()),
        ),
      );
      if (!mounted) return;
      setState(() {
        _status = _Status.ready;
        _scene = scene;
        _lang = lang;
      });
      await _speak();
    } on LocationException catch (error) {
      _fail(_locationMessage(error.failure));
    } on SceneException catch (error) {
      _fail(_sceneMessage(error.failure));
    }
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
  void dispose() {
    widget.speechService.stop();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scene = _scene;
    final debugOffset = widget.debugOffset;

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
              const SizedBox(height: 24),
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
