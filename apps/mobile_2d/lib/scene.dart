/// The setting of a square, chosen by the backend from the rounded position.
/// The id is stable, so scenery drawing and any future real map can rely on it.
enum SceneSetting {
  lakesideVillage('lakeside_village'),
  pineForest('pine_forest'),
  stoneHarbour('stone_harbour'),
  windmillMeadow('windmill_meadow'),
  lookoutHill('lookout_hill'),
  villageSquare('village_square'),
  unknown('unknown');

  const SceneSetting(this.id);

  final String id;

  /// Unknown or missing ids give [unknown] so a newer backend cannot break the app.
  static SceneSetting fromId(Object? id) {
    for (final setting in values) {
      if (setting.id == id) return setting;
    }
    return unknown;
  }
}

/// A story scene returned by the scene API.
class Scene {
  const Scene({
    required this.title,
    required this.text,
    required this.mood,
    this.setting = SceneSetting.unknown,
  });

  /// Validates the server response at the app boundary.
  factory Scene.fromJson(Object? json) {
    if (json is! Map<String, dynamic>) {
      throw const FormatException('Scene response is not an object');
    }
    final title = json['title'];
    final text = json['text'];
    final mood = json['mood'];
    if (title is! String || text is! String || mood is! String) {
      throw const FormatException('Scene response has missing fields');
    }
    if (title.trim().isEmpty || text.trim().isEmpty) {
      throw const FormatException('Scene response has empty fields');
    }
    return Scene(
      title: title,
      text: text,
      mood: mood,
      setting: SceneSetting.fromId(json['setting']),
    );
  }

  final String title;
  final String text;
  final String mood;
  final SceneSetting setting;
}

/// Language code sent to the backend. Only languages the backend accepts.
String sceneLanguage(String deviceLanguageCode) =>
    deviceLanguageCode == 'fi' ? 'fi' : 'en';

/// Time-of-day label sent to the backend.
String timeOfDayFor(DateTime time) {
  final hour = time.hour;
  if (hour >= 5 && hour < 12) return 'morning';
  if (hour >= 12 && hour < 17) return 'afternoon';
  if (hour >= 17 && hour < 22) return 'evening';
  return 'night';
}
