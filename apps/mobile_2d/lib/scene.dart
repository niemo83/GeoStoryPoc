/// A story scene returned by the scene API.
class Scene {
  const Scene({required this.title, required this.text, required this.mood});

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
    return Scene(title: title, text: text, mood: mood);
  }

  final String title;
  final String text;
  final String mood;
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
