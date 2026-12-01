import 'scene.dart';
import 'squares.dart';

/// Memory of one app run: the scenes of the squares visited so far.
///
/// It is kept in memory only. Nothing is stored on the device or sent anywhere,
/// so the walk path is gone when the app closes.
class WalkSession {
  WalkSession({this.maxFetchesPerWalk = defaultMaxFetchesPerWalk});

  /// Cost limit: automatic scene requests allowed per walk-mode run.
  static const defaultMaxFetchesPerWalk = 20;

  final int maxFetchesPerWalk;
  final Map<SquareId, Scene> _scenes = {};
  int _automaticFetches = 0;

  Map<SquareId, Scene> get visited => Map.unmodifiable(_scenes);

  bool get limitReached => _automaticFetches >= maxFetchesPerWalk;

  /// A scene already fetched for [square], so a revisit needs no new request.
  Scene? sceneFor(SquareId square) => _scenes[square];

  /// Starts a new walk-mode run: the request counter restarts, visited squares stay.
  void startWalk() => _automaticFetches = 0;

  void record(SquareId square, Scene scene, {required bool automatic}) {
    _scenes[square] = scene;
    if (automatic) _automaticFetches++;
  }
}
