import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import 'compass_service.dart';
import 'debug_location_offset.dart';
import 'explore_screen.dart';
import 'location_service.dart';
import 'scene_client.dart';
import 'speech_service.dart';
import 'square_motion.dart';

/// Backend address. Override with `--dart-define=SCENE_API_URL=http://HOST:3000`.
/// The default works over USB with `adb reverse tcp:3000 tcp:3000`.
const sceneApiUrl = String.fromEnvironment(
  'SCENE_API_URL',
  defaultValue: 'http://localhost:3000',
);

void main() {
  // The speech service registers a platform channel, which needs the bindings first.
  WidgetsFlutterBinding.ensureInitialized();
  // The test offset exists only in debug builds; release builds use the real position.
  final debugOffset = kDebugMode ? DebugLocationOffset() : null;
  const realLocation = GeolocatorLocationService();
  const realMotion = GeolocatorSquareMotionService();
  runApp(
    GeoStoryApp(
      locationService: debugOffset == null
          ? realLocation
          : OffsetLocationService(realLocation, debugOffset),
      sceneClient: HttpSceneClient(baseUrl: Uri.parse(sceneApiUrl)),
      speechService: TtsSpeechService(),
      compassService: const SensorsCompassService(),
      motionService: debugOffset == null
          ? realMotion
          : OffsetSquareMotionService(realMotion, debugOffset),
      debugOffset: debugOffset,
    ),
  );
}

class GeoStoryApp extends StatelessWidget {
  const GeoStoryApp({
    super.key,
    required this.locationService,
    required this.sceneClient,
    required this.speechService,
    this.compassService,
    this.motionService,
    this.debugOffset,
  });

  final LocationService locationService;
  final SceneClient sceneClient;
  final SpeechService speechService;
  final CompassService? compassService;
  final SquareMotionService? motionService;
  final DebugLocationOffset? debugOffset;

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'GeoStory',
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: Colors.teal),
      ),
      home: ExploreScreen(
        locationService: locationService,
        sceneClient: sceneClient,
        speechService: speechService,
        compassService: compassService,
        motionService: motionService,
        debugOffset: debugOffset,
      ),
    );
  }
}
