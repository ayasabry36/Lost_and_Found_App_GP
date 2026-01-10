import 'dart:convert';
import 'dart:io';
import 'package:http/io_client.dart';
import 'package:testuser/config.dart';
class ResetPasswordRequest {
  final String email;
  final String newPassword;
  final String confirmNewPassword;

  ResetPasswordRequest({
    required this.email,
    required this.newPassword,
    required this.confirmNewPassword,
  });

  Map<String, dynamic> toJson() => {
        'email': email,
        'newPassword': newPassword,
        'confirmNewPassword': confirmNewPassword,
      };
}

class ApiResetPasswordHandler {
  late String baseUri;

  void setBaseUri() {
    if (Platform.isAndroid || Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/update-password";
    } else {
      baseUri = "http://localhost:5000/Auth/update-password";
    }
  }

  Future<Map<String, dynamic>> sendResetPasswordRequest(
      ResetPasswordRequest request) async {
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
        return {
          'success': true,
          'message': data['message'] ?? 'Password updated successfully',
          'data': data,
        };
      } else {
        final errorResponse = json.decode(response.body);
        final errorMessage =
            errorResponse['message'] ?? 'Password reset failed';
        return {'success': false, 'message': errorMessage};
      }
    } catch (e) {
      print('Error: $e');
      return {'success': false, 'message': 'Error: $e'};
    }
  }
}
