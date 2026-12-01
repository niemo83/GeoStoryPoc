import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'package:mobile_2d/debug_location_offset.dart';
import 'package:mobile_2d/explore_screen.dart';
import 'package:mobile_2d/location_service.dart';
import 'package:mobile_2d/scene.dart';
import 'package:mobile_2d/scene_client.dart';
import 'package:mobile_2d/speech_service.dart';

class FakeLocationService implements LocationService {
  FakeLocationService({this.failure});

  final LocationFailure? failure;

  @override
  Future<RoundedPosition> currentPosition() async {
    if (failure != null) throw LocationException(failure!);
    return RoundedPosition.fromRaw(61.12345, 25.45678);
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
  FakeSceneClient({this.failure});

  final SceneFailure? failure;
  final requests = <SceneRequest>[];

  @override
  Future<Scene> fetchScene(SceneRequest request) async {
    requests.add(request);
    if (failure != null) throw SceneException(failure!);
    return const Scene(
      title: 'The Whispering Shore',
      text: 'Mist curls over the water. A lantern flickers by the path.',
      mood: 'mysterious',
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

Widget app({
  required LocationService location,
  required FakeSceneClient scenes,
  required FakeSpeechService speech,
  DebugLocationOffset? debugOffset,
}) {
  return MaterialApp(
    home: ExploreScreen(
      locationService: location,
      sceneClient: scenes,
      speechService: speech,
      clock: () => DateTime(2026, 12, 1, 19),
      debugOffset: debugOffset,
    ),
  );
}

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

    test('falls back to a recent last known position after a timeout',
        () async {
      final position = await resolve(FakeFixSource(
        currentError: TimeoutException('no fix'),
        lastKnown: fix(const Duration(minutes: 1)),
      ));
      expect(position.lat, 61.123);
      expect(position.lon, 25.457);
    });

    test('does not use a last known position older than 2 minutes', () async {
      final failure = await failureOf(FakeFixSource(
        currentError: TimeoutException('no fix'),
        lastKnown: fix(const Duration(minutes: 10)),
      ));
      expect(failure, LocationFailure.timeout);
    });

    test('reports a timeout when there is no last known position', () async {
      final failure = await failureOf(
        FakeFixSource(currentError: TimeoutException('no fix')),
      );
      expect(failure, LocationFailure.timeout);
    });

    test('reports other errors as unavailable without using last known',
        () async {
      final failure = await failureOf(FakeFixSource(
        currentError: Exception('platform error'),
        lastKnown: fix(Duration.zero),
      ));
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

    testWidgets('hides the test controls unless an offset is provided',
        (tester) async {
      await tester.pumpWidget(app(
        location: FakeLocationService(),
        scenes: FakeSceneClient(),
        speech: FakeSpeechService(),
      ));

      expect(find.text('Move 150 m north'), findsNothing);
    });

    testWidgets('the control shifts the position sent to the backend',
        (tester) async {
      final offset = DebugLocationOffset();
      final scenes = FakeSceneClient();
      await tester.pumpWidget(app(
        location: OffsetLocationService(FakeLocationService(), offset),
        scenes: scenes,
        speech: FakeSpeechService(),
        debugOffset: offset,
      ));

      await tester.ensureVisible(find.text('Move 150 m north'));
      await tester.tap(find.text('Move 150 m north'));
      await tester.pump();
      expect(find.textContaining('moved 150 m north'), findsOneWidget);

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(scenes.requests.single.position.lat, 61.124);
    });
  });

  group('request values', () {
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
      expect(() => Scene.fromJson({'title': 'Only a title'}),
          throwsFormatException);
      expect(() => Scene.fromJson('not an object'), throwsFormatException);
    });
  });

  group('explore screen', () {
    testWidgets('shows the scene and speaks it, sending rounded coordinates',
        (tester) async {
      final scenes = FakeSceneClient();
      final speech = FakeSpeechService();
      await tester.pumpWidget(app(
        location: FakeLocationService(),
        scenes: scenes,
        speech: speech,
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.text('The Whispering Shore'), findsOneWidget);
      expect(find.textContaining('lantern flickers'), findsOneWidget);
      expect(speech.spoken, hasLength(1));
      expect(scenes.requests.single.position.lat, 61.123);
      expect(scenes.requests.single.position.lon, 25.457);
      expect(scenes.requests.single.timeOfDay, 'evening');
    });

    testWidgets('replay speaks the scene again and stop stops speech',
        (tester) async {
      final speech = FakeSpeechService();
      await tester.pumpWidget(app(
        location: FakeLocationService(),
        scenes: FakeSceneClient(),
        speech: speech,
      ));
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

    testWidgets('shows a friendly message and skips the backend when permission is denied',
        (tester) async {
      final scenes = FakeSceneClient();
      await tester.pumpWidget(app(
        location: FakeLocationService(failure: LocationFailure.permissionDenied),
        scenes: scenes,
        speech: FakeSpeechService(),
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Location permission is needed'),
          findsOneWidget);
      expect(scenes.requests, isEmpty);
    });

    testWidgets('shows a message when GPS is off', (tester) async {
      await tester.pumpWidget(app(
        location: FakeLocationService(failure: LocationFailure.serviceDisabled),
        scenes: FakeSceneClient(),
        speech: FakeSpeechService(),
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Turn on GPS'), findsOneWidget);
    });

    testWidgets('shows a message when there is no GPS fix in time',
        (tester) async {
      await tester.pumpWidget(app(
        location: FakeLocationService(failure: LocationFailure.timeout),
        scenes: FakeSceneClient(),
        speech: FakeSpeechService(),
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('No GPS fix yet'), findsOneWidget);
    });

    testWidgets('shows a message when the network fails', (tester) async {
      await tester.pumpWidget(app(
        location: FakeLocationService(),
        scenes: FakeSceneClient(failure: SceneFailure.network),
        speech: FakeSpeechService(),
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('Could not reach the story server'),
          findsOneWidget);
    });

    testWidgets('shows a message when the server fails', (tester) async {
      await tester.pumpWidget(app(
        location: FakeLocationService(),
        scenes: FakeSceneClient(failure: SceneFailure.server),
        speech: FakeSpeechService(),
      ));

      await tester.tap(find.text('Explore here'));
      await tester.pumpAndSettle();

      expect(find.textContaining('story server had a problem'),
          findsOneWidget);
    });
  });
}
