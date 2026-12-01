import 'package:flutter_tts/flutter_tts.dart';

abstract class SpeechService {
  /// Speaks [text] in the voice for [lang] ("en" or "fi").
  Future<void> speak(String text, String lang);

  Future<void> stop();
}

class TtsSpeechService implements SpeechService {
  TtsSpeechService() : _tts = FlutterTts();

  final FlutterTts _tts;

  @override
  Future<void> speak(String text, String lang) async {
    await _tts.setLanguage(lang == 'fi' ? 'fi-FI' : 'en-US');
    await _tts.speak(text);
  }

  @override
  Future<void> stop() async {
    await _tts.stop();
  }
}
