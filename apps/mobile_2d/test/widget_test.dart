import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'package:mobile_2d/debug_location_offset.dart';
import 'package:mobile_2d/explore_screen.dart';
import 'package:mobile_2d/location_service.dart';
import 'package:mobile_2d/scene.dart';
import 'package:mobile_2d/scene_client.dart';
import 'package:mobile_2d/speech_service.dart';
import 'package:mobile_2d/scenery_painter.dart';
import 'package:mobile_2d/squares.dart';
import 'package:mobile_2d/walk_session.dart';
import 'package:mobile_2d/world_camera.dart';
import 'package:mobile_2d/world_view.dart';

RoundedPosition at(double lat, double lon) => RoundedPosition.fromRaw(lat, lon);

class FakeLocationService implements LocationService {
  FakeLocationService({this.failure});

  final LocationFailure? failure;

  /// Position updates for walk mode are pushed through this controller.
  final updates = StreamController<RoundedPosition>();

  @override
  Future<RoundedPosition> currentPosition() async {
    if (failure != null) throw LocationException(failure!);
    return at(61.12345, 25.45678);
  }

  @override
  Future<Stream<RoundedPosition>> positionUpdates() async {
    if (failure != null) throw LocationException(failure!);
    return updates.stream;
  }
}

class FakeFixSource implements FixSource {
  FakeFixSource({this.current, this.currentError, this.lastKnown});

  final RawFix? current;
  final Exception? currentError;
  final RawFix? lastKnown;

  @override
  Future<RawFix> currentFix() async {
    if (currentError != null) throw currentError!;
    return current!;
  }

  @override
  Future<RawFix?> lastKnownFix() async => lastKnown;
}

class FakeSceneClient implements SceneClient {
  FakeSceneClient({this.failure, this.failFirst = 0});

  final SceneFailure? failure;

  /// Number of requests that fail before requests start to succeed.
  int failFirst;
  final requests = <SceneRequest>[];

  @override
  Future<Scene> fetchScene(SceneRequest request) async {
    requests.add(request);
    if (failure != null) throw SceneException(failure!);
    if (failFirst > 0) {
      failFirst--;
      throw const SceneException(SceneFailure.network);
    }
    return const Scene(
      title: 'The Whispering Shore',
      text: 'Mist curls over the water. A lantern flickers by the path.',
      mood: 'mysterious',
      setting: SceneSetting.pineForest,
    );
  }
}

class FakeSpeechService implements SpeechService {
  final spoken = <String>[];
  var stops = 0;

  @override
  Future<void> speak(String text, String lang) async => spoken.add(text);

  @override
  Future<void> stop() async => stops++;
}

/// Pumps the screen on a phone-sized surface so every button is on screen.
Future<void> pumpApp(
  WidgetTester tester, {
  LocationService? location,
  FakeSceneClient? scenes,
  FakeSpeechService? speech,
  DebugLocationOffset? debugOffset,
  WorldViewBuilder worldViewBuilder = drawnWorldViewBuilder,
  int maxFetchesPerWalk = WalkSession.defaultMaxFetchesPerWalk,
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);

  await tester.pumpWidget(
    MaterialApp(
      home: ExploreScreen(
        locationService: location ?? FakeLocationService(),
        sceneClient: scenes ?? FakeSceneClient(),
        speechService: speech ?? FakeSpeechService(),
        clock: () => DateTime(2026, 12, 1, 19),
        debugOffset: debugOffset,
        worldViewBuilder: worldViewBuilder,
        maxFetchesPerWalk: maxFetchesPerWalk,
      ),
    ),
  );
}

Future<void> turnWalkModeOn(WidgetTester tester) async {
  await tester.tap(find.text('Walk mode'));
  await tester.pumpAndSettle();
}

Future<void> walkTo(
  WidgetTester tester,
  FakeLocationService location,
  double lat,
  double lon,
) async {
  location.updates.add(at(lat, lon));
  await tester.pumpAndSettle();
}

bool walkSwitchIsOn(WidgetTester tester) =>
    tester.widget<Switch>(find.byType(Switch)).value;

void main() {
  group('location privacy', () {
    test('rounds raw coordinates to 3 decimals', () {
      final position = RoundedPosition.fromRaw(61.12345, -25.45678);
      expect(position.lat, 61.123);
      expect(position.lon, -25.457);
    });
  });

  group('position resolution', () {
    final now = DateTime(2026, 12, 1, 22, 10);
    RawFix fix(Duration age) => RawFix(61.12345, 25.45678, now.subtract(age));

    Future<RoundedPosition> resolve(FakeFixSource source) =>
        resolvePosition(source, clock: () => now);

    Future<LocationFailure> failureOf(FakeFixSource source) async {
      try {
        await resolve(source);
      } on LocationException catch (error) {
        return error.failure;
      }
      fail('expected a LocationException');
    }

    test('uses a fresh fix and rounds it', () async {
      final position = await resolve(FakeFixSource(current: fix(Duration.zero)));
      expect(position.lat, 61.123);
      expect(position.lon, 25.457);
    });

    test('falls back to a recent last known position after a timeout', () async {
      final position = await resolve(
        FakeFixSource(
          currentError: TimeoutException('no fix'),
          lastKnown: fix(const Duration(minutes: 1)),
        ),
      );
      expect(position.lat, 61.123);
      expect(position.lon, 25.457);
    });

    test('does not use a last known position older than 2 minutes', () async {
      final failure = await failureOf(
        FakeFixSource(
          currentError: TimeoutException('no fix'),
          lastKnown: fix(const Duration(minutes: 10)),
        ),
      );
      expect(failure, LocationFailure.timeout);
    });

    test('reports a timeout when there is no last known position', () async {
      final failure = await failureOf(
        FakeFixSource(currentError: TimeoutException('no fix')),
      );
      expect(failure, LocationFailure.timeout);
    });

    test('reports other errors as unavailable without using last known', () async {
      final failure = await failureOf(
        FakeFixSource(
          currentError: Exception('platform error'),
          lastKnown: fix(Duration.zero),
        ),
      );
      expect(failure, LocationFailure.unavailable);
    });
  });

  group('debug location offset', () {
    test('moves the position north and still rounds to 3 decimals', () async {
      final offset = DebugLocationOffset();
      final service = OffsetLocationService(FakeLocationService(), offset);

      expect((await service.currentPosition()).lat, 61.123);

      offset.moveNorth();
      final moved = await service.currentPosition();
      expect(moved.lat, 61.124);
      expect(moved.lon, 25.457);

      offset.reset();
      expect((await service.currentPosition()).lat, 61.123);
    });

    test('shifts position updates and emits again when the offset changes', () async {
      final offset = DebugLocationOffset();
      final inner = FakeLocationService();
      final updates = await OffsetLocationService(inner, offset).positionUpdates();
      final received = <double>[];
      final subscription = updates.listen((position) => received.add(position.lat));

      inner.updates.add(at(61.123, 25.457));
      await Future<void>.delayed(Duration.zero);
      offset.moveNorth();
      await Future<void>.delayed(Duration.zero);

      expect(received, [61.123, 61.124]);

      await subscription.cancel();
      expect(inner.updates.hasListener, isFalse);
    });

    testWidgets('hides the test controls unless an offset is provided', (tester) async {
      await pumpApp(tester);

      expect(find.text('Move 150 m north'), findsNothing);
    });

    testWidgets('the control shifts the position sent to the backend', (tester) async {
      final offset = DebugLocationOffset();
      final scenes = FakeSceneClient();
      await pumpApp(
        tester,
        location: OffsetLocationService(FakeLocationService(), offset),
        scenes: scenes,
        debugOffset: offset,
      );

      await tester.tap(find.text('Move 150 m north'));
      await tester.pump();
      expect(find.textContaining('moved 150 m north'), findsOneWidget);

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(scenes.requests.single.position.lat, 61.124);
    });
  });

  group('request values and parsing', () {
    test('maps the hour to a time of day', () {
      expect(timeOfDayFor(DateTime(2026, 1, 1, 5)), 'morning');
      expect(timeOfDayFor(DateTime(2026, 1, 1, 12)), 'afternoon');
      expect(timeOfDayFor(DateTime(2026, 1, 1, 19)), 'evening');
      expect(timeOfDayFor(DateTime(2026, 1, 1, 23)), 'night');
      expect(timeOfDayFor(DateTime(2026, 1, 1, 3)), 'night');
    });

    test('only sends languages the backend accepts', () {
      expect(sceneLanguage('fi'), 'fi');
      expect(sceneLanguage('sv'), 'en');
    });

    test('rejects a malformed scene response', () {
      expect(() => Scene.fromJson({'title': 'Only a title'}), throwsFormatException);
      expect(() => Scene.fromJson('not an object'), throwsFormatException);
    });

    test('reads the setting id and tolerates a missing or unknown one', () {
      Map<String, dynamic> json(Object? setting) => {
        'title': 'T',
        'text': 'One. Two.',
        'mood': 'calm',
        'setting': ?setting,
      };

      expect(Scene.fromJson(json('stone_harbour')).setting, SceneSetting.stoneHarbour);
      expect(Scene.fromJson(json('something_new')).setting, SceneSetting.unknown);
      expect(Scene.fromJson(json(null)).setting, SceneSetting.unknown);
    });
  });

  group('squares and walk session', () {
    test('a square is derived from a rounded position', () {
      expect(SquareId.of(at(61.12345, 25.45678)), const SquareId(61123, 25457));
      expect(SquareId.of(at(61.1234, 25.4574)), SquareId.of(at(61.123, 25.457)));
      expect(SquareId.of(at(61.124, 25.457)), isNot(SquareId.of(at(61.123, 25.457))));
    });

    test('visible squares run north to south and west to east', () {
      final rows = visibleSquares(const SquareId(100, 200), 1);

      expect(rows, hasLength(3));
      expect(rows.first.first, const SquareId(101, 199));
      expect(rows.first.last, const SquareId(101, 201));
      expect(rows[1][1], const SquareId(100, 200));
      expect(rows.last.first, const SquareId(99, 199));
    });

    test('only automatic requests count towards the walk limit', () {
      final session = WalkSession(maxFetchesPerWalk: 2);
      const scene = Scene(title: 'T', text: 'One. Two.', mood: 'calm');

      session.record(const SquareId(1, 1), scene, automatic: false);
      session.record(const SquareId(1, 2), scene, automatic: true);
      expect(session.limitReached, isFalse);
      session.record(const SquareId(1, 3), scene, automatic: true);
      expect(session.limitReached, isTrue);
    });

    test('a new walk resets the limit but keeps visited squares', () {
      final session = WalkSession(maxFetchesPerWalk: 1);
      const scene = Scene(title: 'T', text: 'One. Two.', mood: 'calm');
      session.record(const SquareId(1, 1), scene, automatic: true);
      expect(session.limitReached, isTrue);

      session.startWalk();

      expect(session.limitReached, isFalse);
      expect(session.sceneFor(const SquareId(1, 1)), scene);
      expect(session.sceneFor(const SquareId(9, 9)), isNull);
    });
  });

  group('explore screen', () {
    testWidgets('shows the scene and speaks it, sending rounded coordinates', (tester) async {
      final scenes = FakeSceneClient();
      final speech = FakeSpeechService();
      await pumpApp(tester, scenes: scenes, speech: speech);

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.text('The Whispering Shore'), findsOneWidget);
      expect(find.textContaining('lantern flickers'), findsOneWidget);
      expect(speech.spoken, hasLength(1));
      expect(scenes.requests.single.position.lat, 61.123);
      expect(scenes.requests.single.position.lon, 25.457);
      expect(scenes.requests.single.timeOfDay, 'evening');
    });

    testWidgets('replay speaks the scene again and stop stops speech', (tester) async {
      final speech = FakeSpeechService();
      await pumpApp(tester, speech: speech);
      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();
      final stopsBefore = speech.stops;

      await tester.tap(find.text('Replay'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Stop'));
      await tester.pumpAndSettle();

      expect(speech.spoken, hasLength(2));
      expect(speech.stops, stopsBefore + 1);
    });

    testWidgets('shows a friendly message and skips the backend when permission is denied', (tester) async {
      final scenes = FakeSceneClient();
      await pumpApp(
        tester,
        location: FakeLocationService(failure: LocationFailure.permissionDenied),
        scenes: scenes,
      );

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Location permission is needed'), findsOneWidget);
      expect(scenes.requests, isEmpty);
    });

    testWidgets('shows a message when GPS is off', (tester) async {
      await pumpApp(
        tester,
        location: FakeLocationService(failure: LocationFailure.serviceDisabled),
      );

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Turn on GPS'), findsOneWidget);
    });

    testWidgets('shows a message when there is no GPS fix in time', (tester) async {
      await pumpApp(
        tester,
        location: FakeLocationService(failure: LocationFailure.timeout),
      );

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('No GPS fix yet'), findsOneWidget);
    });

    testWidgets('shows a message when the network fails', (tester) async {
      await pumpApp(tester, scenes: FakeSceneClient(failure: SceneFailure.network));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Could not reach the story server'), findsOneWidget);
    });

    testWidgets('shows a message when the server fails', (tester) async {
      await pumpApp(tester, scenes: FakeSceneClient(failure: SceneFailure.server));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('story server had a problem'), findsOneWidget);
    });
  });

  group('walk mode', () {
    testWidgets('fetches a scene only when entering a new square, and reuses visited squares', (tester) async {
      final location = FakeLocationService();
      final scenes = FakeSceneClient();
      final speech = FakeSpeechService();
      await pumpApp(tester, location: location, scenes: scenes, speech: speech);
      await turnWalkModeOn(tester);
      expect(location.updates.hasListener, isTrue);

      await walkTo(tester, location, 61.123, 25.457);
      expect(scenes.requests, hasLength(1));
      expect(find.text('The Whispering Shore'), findsOneWidget);

      // Still the same rounded square: no new request.
      await walkTo(tester, location, 61.1234, 25.4574);
      expect(scenes.requests, hasLength(1));

      // A new square: a new request.
      await walkTo(tester, location, 61.124, 25.457);
      expect(scenes.requests, hasLength(2));
      expect(scenes.requests.last.position.lat, 61.124);

      // Back in the first square: its scene is shown again without a request.
      await walkTo(tester, location, 61.123, 25.457);
      expect(scenes.requests, hasLength(2));
      expect(speech.spoken, hasLength(3));
    });

    testWidgets('stops fetching after the walk limit and says so', (tester) async {
      final location = FakeLocationService();
      final scenes = FakeSceneClient();
      await pumpApp(tester, location: location, scenes: scenes, maxFetchesPerWalk: 1);
      await turnWalkModeOn(tester);

      await walkTo(tester, location, 61.123, 25.457);
      await walkTo(tester, location, 61.124, 25.457);

      expect(scenes.requests, hasLength(1));
      expect(find.textContaining('Walk limit reached'), findsOneWidget);
    });

    testWidgets('retries a square after a failed request on the next update', (tester) async {
      final location = FakeLocationService();
      final scenes = FakeSceneClient(failFirst: 1);
      await pumpApp(tester, location: location, scenes: scenes);
      await turnWalkModeOn(tester);

      await walkTo(tester, location, 61.123, 25.457);
      expect(find.textContaining('Could not reach the story server'), findsOneWidget);

      await walkTo(tester, location, 61.123, 25.457);
      expect(scenes.requests, hasLength(2));
      expect(find.text('The Whispering Shore'), findsOneWidget);
    });

    testWidgets('stops when the app goes to the background (foreground only)', (tester) async {
      final location = FakeLocationService();
      await pumpApp(tester, location: location);
      await turnWalkModeOn(tester);
      expect(walkSwitchIsOn(tester), isTrue);

      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.paused);
      await tester.pump();

      // Position updates stop at once. Flutter does not draw frames while the app
      // is paused, so the screen shows the change when the app is opened again.
      expect(location.updates.hasListener, isFalse);

      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await tester.pump();

      expect(walkSwitchIsOn(tester), isFalse);
      expect(find.textContaining('went to the background'), findsOneWidget);
    });

    testWidgets('turning walk mode off stops listening', (tester) async {
      final location = FakeLocationService();
      await pumpApp(tester, location: location);
      await turnWalkModeOn(tester);

      await tester.tap(find.text('Walk mode'));
      await tester.pumpAndSettle();

      expect(walkSwitchIsOn(tester), isFalse);
      expect(location.updates.hasListener, isFalse);
    });

    testWidgets('stays off and explains when location permission is denied', (tester) async {
      await pumpApp(
        tester,
        location: FakeLocationService(failure: LocationFailure.permissionDenied),
      );

      await turnWalkModeOn(tester);

      expect(walkSwitchIsOn(tester), isFalse);
      expect(find.textContaining('Location permission is needed'), findsOneWidget);
    });

    testWidgets('moving with the debug offset enters a new square in walk mode', (tester) async {
      final offset = DebugLocationOffset();
      final inner = FakeLocationService();
      final scenes = FakeSceneClient();
      await pumpApp(
        tester,
        location: OffsetLocationService(inner, offset),
        scenes: scenes,
        debugOffset: offset,
      );
      await turnWalkModeOn(tester);
      await walkTo(tester, inner, 61.123, 25.457);
      expect(scenes.requests, hasLength(1));

      await tester.tap(find.text('Move 150 m north'));
      await tester.pumpAndSettle();

      expect(scenes.requests, hasLength(2));
      expect(scenes.requests.last.position.lat, 61.124);
    });
  });

  group('world camera', () {
    const here = SquareId(100, 200);
    const known = [SquareId(100, 200), SquareId(101, 200), SquareId(100, 201)];

    test('follows the current square by default', () {
      const camera = WorldCamera.following();

      expect(camera.following, isTrue);
      expect(camera.latCenter(here), 100);
      expect(camera.lonCenter(here), 200);
    });

    test('dragging the map right moves the view west, dragging down moves it north', () {
      final camera = const WorldCamera.following().panned(
        current: here,
        dxCells: 0.5,
        dyCells: 0.25,
        known: known,
      );

      expect(camera.following, isFalse);
      expect(camera.lonCenter(here), 199.5);
      expect(camera.latCenter(here), 100.25);
    });

    test('stays where it was dragged when the current square changes', () {
      final camera = const WorldCamera.following().panned(
        current: here,
        dxCells: 0.5,
        dyCells: 0,
        known: known,
      );

      expect(camera.lonCenter(const SquareId(100, 201)), 199.5);
    });

    test('cannot be dragged further than one square outside the explored squares', () {
      final camera = const WorldCamera.following().panned(
        current: here,
        dxCells: -50,
        dyCells: -50,
        known: known,
      );

      expect(camera.lonCenter(here), 202);
      expect(camera.latCenter(here), 99);
    });

    test('recentering follows the current square again', () {
      final camera = const WorldCamera.following()
          .panned(current: here, dxCells: 1, dyCells: 1, known: known)
          .recentered();

      expect(camera.following, isTrue);
      expect(camera.lonCenter(here), 200);
    });
  });

  group('tile variation', () {
    test('a square always gets the same seed, and neighbouring squares differ', () {
      expect(tileSeed(61123, 25457), tileSeed(61123, 25457));
      expect(tileSeed(61124, 25457), isNot(tileSeed(61123, 25457)));
      expect(tileSeed(61123, 25458), isNot(tileSeed(61123, 25457)));
    });
  });

  group('scenery view', () {
    const scene = Scene(
      title: 'T',
      text: 'One. Two.',
      mood: 'calm',
      setting: SceneSetting.pineForest,
    );
    final visited = {
      const SquareId(100, 200): scene,
      const SquareId(100, 201): scene,
      const SquareId(101, 200): scene,
    };

    Future<void> pumpMap(WidgetTester tester, {bool inScrollView = false}) async {
      tester.view.physicalSize = const Size(400, 800);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final map = DrawnWorldView(
        state: WorldState(current: const SquareId(100, 200), visited: visited),
      );
      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: inScrollView
                ? SingleChildScrollView(
                    child: Column(children: [map, const SizedBox(height: 2000)]),
                  )
                : Center(child: SizedBox(width: 300, child: map)),
          ),
        ),
      );
    }

    Finder mapPaint() => find.descendant(
      of: find.byType(DrawnWorldView),
      matching: find.byType(CustomPaint),
    );

    testWidgets('dragging the map shows Recenter, and Recenter brings the view back', (tester) async {
      await pumpMap(tester);
      expect(find.text('Recenter'), findsNothing);

      await tester.drag(mapPaint().first, const Offset(-70, 0));
      await tester.pump();
      expect(find.text('Recenter'), findsOneWidget);

      await tester.tap(find.text('Recenter'));
      await tester.pump();
      expect(find.text('Recenter'), findsNothing);
    });

    testWidgets('dragging the map does not scroll the page behind it', (tester) async {
      await pumpMap(tester, inScrollView: true);

      await tester.drag(mapPaint().first, const Offset(0, -150));
      await tester.pump();

      final scrollable = tester.state<ScrollableState>(find.byType(Scrollable));
      expect(scrollable.position.pixels, 0);
      expect(find.text('Recenter'), findsOneWidget);
    });

    testWidgets('draws every setting without errors', (tester) async {
      var column = 25457;
      final visited = {
        for (final setting in SceneSetting.values)
          SquareId(61123, column++): Scene(
            title: 'T',
            text: 'One. Two.',
            mood: 'calm',
            setting: setting,
          ),
      };
      tester.view.physicalSize = const Size(400, 800);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);

      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: DrawnWorldView(
              state: WorldState(current: const SquareId(61123, 25460), visited: visited),
            ),
          ),
        ),
      );

      expect(find.byType(DrawnWorldView), findsOneWidget);
      expect(tester.takeException(), isNull);
    });

    testWidgets('draws before the first position is known', (tester) async {
      await tester.pumpWidget(
        const MaterialApp(
          home: Scaffold(
            body: Center(
              child: SizedBox(
                width: 280,
                child: DrawnWorldView(
                  state: WorldState(current: null, visited: {}),
                ),
              ),
            ),
          ),
        ),
      );

      expect(tester.takeException(), isNull);
    });

    testWidgets('another world view, such as a real map, can replace the drawing', (tester) async {
      final location = FakeLocationService();
      WorldState? lastState;
      await pumpApp(
        tester,
        location: location,
        worldViewBuilder: (context, state) {
          lastState = state;
          return const Text('custom map');
        },
      );
      expect(find.text('custom map'), findsOneWidget);
      expect(lastState!.current, isNull);

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(lastState!.current, const SquareId(61123, 25457));
      expect(lastState!.visited[const SquareId(61123, 25457)]?.setting, SceneSetting.pineForest);
    });
  });
}
