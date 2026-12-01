import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:http/http.dart' as http;

import 'location_service.dart';
import 'scene.dart';

/// Request for a scene. It takes a [RoundedPosition], never raw coordinates.
class SceneRequest {
  const SceneRequest({
    required this.position,
    required this.lang,
    required this.timeOfDay,
  });

  final RoundedPosition position;
  final String lang;
  final String timeOfDay;

  Map<String, Object> toJson() => {
    'lat': position.lat,
    'lon': position.lon,
    'lang': lang,
    'timeOfDay': timeOfDay,
  };
}

enum SceneFailure { network, server }

class SceneException implements Exception {
  const SceneException(this.failure);

  final SceneFailure failure;
}

abstract class SceneClient {
  Future<Scene> fetchScene(SceneRequest request);
}

class HttpSceneClient implements SceneClient {
  HttpSceneClient({required this.baseUrl, http.Client? client})
    : _client = client ?? http.Client();

  final Uri baseUrl;
  final http.Client _client;

  static const _timeout = Duration(seconds: 30);

  @override
  Future<Scene> fetchScene(SceneRequest request) async {
    final http.Response response;
    try {
      response = await _client
          .post(
            baseUrl.resolve('/scene'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode(request.toJson()),
          )
          .timeout(_timeout);
    } on SocketException {
      throw const SceneException(SceneFailure.network);
    } on http.ClientException {
      throw const SceneException(SceneFailure.network);
    } on TimeoutException {
      throw const SceneException(SceneFailure.network);
    }

    if (response.statusCode != 200) {
      throw const SceneException(SceneFailure.server);
    }
    try {
      return Scene.fromJson(jsonDecode(utf8.decode(response.bodyBytes)));
    } on FormatException {
      throw const SceneException(SceneFailure.server);
    }
  }
}
