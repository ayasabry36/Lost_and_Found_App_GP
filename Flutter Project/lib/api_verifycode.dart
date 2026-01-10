import 'dart:convert';
import 'dart:io';
import 'package:testuser/config.dart';
import 'package:http/io_client.dart';

class VerifyResetCodeRequest {
  final String email;
  final String code;

  VerifyResetCodeRequest({
    required this.email,
    required this.code,
  });

  Map<String, dynamic> toJson() => {
        'Email': email,
        'verificationCode': code,
      };
}

class ApiVerifyCodeHandler {
  late String baseUri;

  void setBaseUri() {
    if (Platform.isAndroid || Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/verify-reset-code";
    } else {
      baseUri = "http://localhost:5000/Auth/verify-reset-code";
    }
  }

  Future<Map<String, dynamic>> sendVerifyResetCodeRequest(
      VerifyResetCodeRequest request) async {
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
          'message': data['message'] ?? 'Verification successfull',
          'data': data,
        };
      } else {
        final errorResponse = json.decode(response.body);
        final errorMessage = errorResponse['message'] ?? 'Verification failed';
        return {'success': false, 'message': errorMessage};
      }
    } catch (e) {
      print('Error: $e');
      return {'success': false, 'message': 'Error: $e'};
    }
  }
}
