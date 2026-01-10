import 'dart:io';
import 'package:http/http.dart' as http;
import 'package:testuser/R_model.dart';
import 'package:testuser/config.dart';
import 'package:http_parser/http_parser.dart'; // Required for contentType in MultipartFile

class Apihandl {
  late String baseUri;

  // Set the base URI dynamically
  void setBaseUri() {
    if (Platform.isAndroid || Platform.isIOS) {
      baseUri = "${AppConfig.ip}/Auth/register";
    } else if (Platform.isWindows) {
      baseUri = "http://localhost:5000/Auth/register";
    } else {
      baseUri = "${AppConfig.ip}/Auth/register";
    }
  }

  // Register user with image
  Future<Map<String, dynamic>> registerUser(RegisterRequest request) async {
    setBaseUri();

    try {
      var uri = Uri.parse(baseUri);

      var requestMultipart = http.MultipartRequest("POST", uri);

      // Add form fields
      requestMultipart.fields['name'] = request.name;
      requestMultipart.fields['email'] = request.email;
      requestMultipart.fields['phone'] = request.phone;
      requestMultipart.fields['password'] = request.password;

      // Add image if available
      if (request.profilePicture != null) {
        var file = await http.MultipartFile.fromPath(
          'profilePicture',
          request.profilePicture!.path,
          contentType: MediaType('image', 'jpeg'), // Change type if needed
        );
        requestMultipart.files.add(file);
      }

      var streamedResponse = await requestMultipart.send();
      var response = await http.Response.fromStream(streamedResponse);

      if (response.statusCode >= 200 && response.statusCode <= 299) {
        return {
          'success': true,
          'message': 'User registered successfully'
        };
      } else {
        print('Server Error Response: ${response.body}');
        return {
          'success': false,
          'message': response.body.isNotEmpty ? response.body : 'Registration failed'
        };
      }
    } catch (e) {
      return {'success': false, 'message': 'Error: $e'};
    }
  }
}
