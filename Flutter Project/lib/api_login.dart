import 'dart:convert';
import 'dart:io';
import 'package:testuser/config.dart';
import 'package:http/io_client.dart';
import 'package:shared_preferences/shared_preferences.dart';

class LoginRequest {
  final String email;
  final String password;

  LoginRequest({required this.email, required this.password});

  Map<String, dynamic> toJson() => {
        'email': email,
        'password': password,
      };
}

class ApiHandler {
  late String baseUri;

  void setBaseUri() {
    if (Platform.isAndroid || Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/login";
    } else {
      baseUri = "http://localhost:5000/Auth/login";
    }
  }

  Future<void> saveTokenAndProfile(String token, String? imageUrl) async {
    SharedPreferences prefs = await SharedPreferences.getInstance();
    await prefs.setString('token', token);
    if (imageUrl != null && imageUrl.isNotEmpty) {
      await prefs.setString('profileImageUrl', imageUrl);
    }
  }

  Future<Map<String, dynamic>> loginUser(LoginRequest request) async {
    setBaseUri();

    try {
      final ioc = HttpClient();
      ioc.badCertificateCallback = (X509Certificate cert, String host, int port) => true;
      final httpClient = IOClient(ioc);

      final response = await httpClient.post(
        Uri.parse(baseUri),
        headers: {'Content-Type': 'application/json; charset=UTF-8'},
        body: json.encode(request.toJson()),
      );

      print('Response Status: ${response.statusCode}');
      print('Response Body: ${response.body}');

      if (response.statusCode >= 200 && response.statusCode <= 299) {
        final data = json.decode(response.body);

        final token = data['data']?['token'] ?? data['token'];
        final profileImageUrl = data['data']?['user']?['profileImageUrl'];

        if (token != null) {
          await saveTokenAndProfile(token, profileImageUrl);
          return {
            'success': true,
            'message': 'Login successful',
            'data': data
          };
        } else {
          return {'success': false, 'message': 'Token not found in response'};
        }
      } else {
        final errorResponse = json.decode(response.body);
        final errorMessage = errorResponse['message'] ?? 'Login failed';
        return {'success': false, 'message': errorMessage};
      }
    } catch (e) {
      print('Login error: $e');
      return {'success': false, 'message': 'Error: $e'};
    }
  }
}
