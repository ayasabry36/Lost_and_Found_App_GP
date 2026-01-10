import 'dart:convert';
import 'dart:io';
import 'package:testuser/config.dart';
import 'package:http/io_client.dart';

class ForgotPasswordRequest {
  final String email;

  ForgotPasswordRequest({
    required this.email,
  });

  Map<String, dynamic> toJson() => {
        'Email': email,
      };
}

class ApiForgetPassHandler {
  late String baseUri;

  void setBaseUri() {
    if (Platform.isAndroid || Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/reset-password";
    } else {
      baseUri = "http://localhost:5000/Auth/reset-password";
    }
  }

  Future<Map<String, dynamic>> sendForgotPasswordRequest(
      ForgotPasswordRequest request) async {
    setBaseUri();

    try {
      final ioc = HttpClient();
      ioc.badCertificateCallback =
          (X509Certificate cert, String host, int port) => true;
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
        final data2 = data['message'] ?? 'Code sent successfully';
        return {'success': true, 'message': data2};
      } else {
        final errorResponse = json.decode(response.body);
        final errorMessage = errorResponse['message'] ?? 'Request failed';
        return {'success': false, 'message': errorMessage};
      }
    } catch (e) {
      print('Error: $e');
      return {'success': false, 'message': 'Error: $e'};
    }
  }
}
